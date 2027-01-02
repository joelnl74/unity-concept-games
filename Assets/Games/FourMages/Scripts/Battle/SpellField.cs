using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Owns every spell once it has left the mage: the flight, the burst, what stays on the floor and,
    /// most of all, the combo when a different element hits a mark.
    /// </summary>
    public sealed class SpellField
    {
        private const int FlightCapacity = 80;
        private const int ZoneCapacity = 32;
        private const float StrikeHeight = 7f;
        private const float SlowestShare = 0.1f;
        private const float FlightWidth = 0.15f;
        private const int RapidShots = 3;
        private const float RapidWaitSeconds = 0.1f;

        /// <summary>A doubled element, or three of it, changes what lies on the floor. One alone does not.</summary>
        private const int StrongTier = 2;

        /// <summary>What drags enemies to its middle slows down close to it, per second.</summary>
        private const float DragPerSecond = 6f;

        private readonly SpellSettings[] spells;
        private readonly ComboSettings combo;
        private readonly TalentSettings talents;
        private readonly Arena arena;
        private readonly EnemyCrowd crowd;
        private readonly Mage[] mages;
        private readonly BattleScore score;
        private readonly List<BattleEvent> events;
        private readonly System.Random random;
        private readonly SpellFlight[] flights = new SpellFlight[FlightCapacity];
        private readonly SpellZone[] zones = new SpellZone[ZoneCapacity];
        private readonly HiddenCasts hidden;

        /// <summary>Lightning from enemies that fell in this step. It leaves in the next one, when nobody counts hits any more.</summary>
        private readonly List<LastSpark> sparks = new List<LastSpark>(EnemyCrowd.Capacity);

        /// <summary>Which spells a player has made on the floor in this run, one bit each.</summary>
        private int shownReactions;
        private WarriorField warriors;
        private int lastChainId;

        public SpellField(
            BattleSettings settings, Arena arena, EnemyCrowd crowd, Mage[] mages, BattleScore score, List<BattleEvent> events,
            System.Random random)
        {
            spells = settings.Spells;
            combo = settings.Combo;
            talents = settings.Talents;
            this.arena = arena;
            this.crowd = crowd;
            this.mages = mages;
            this.score = score;
            this.events = events;
            this.random = random;
            hidden = new HiddenCasts(this, arena, crowd, events);
        }

        /// <summary>Called once: the warriors need the spells, and the spells need them.</summary>
        public void Use(WarriorField warriorField) => warriors = warriorField;

        /// <summary>Read it, never write to it.</summary>
        public SpellFlight[] Flights => flights;

        /// <summary>Read it, never write to it.</summary>
        public SpellZone[] Zones => zones;

        /// <summary>A player has made this on the floor before, so the friends know it too.</summary>
        public bool HasShown(SpellKind reaction) => (shownReactions & (1 << HiddenRecipes.IndexOf(reaction))) != 0;

        public void CastForward(Mage caster, in SpellRecipe recipe)
        {
            ref readonly SpellSettings settings = ref spells[(int)recipe.Spell];
            if (TryCastHidden(caster, settings, false))
            {
                return;
            }
            Vector2 toAim = caster.AimPoint - caster.Position;
            Vector2 direction = toAim.sqrMagnitude > 0.0001f ? toAim.normalized : Vector2.up;
            float distance = arena.SpellReachOf(caster.Position, direction, DistanceOf(settings, toAim));
            float radius = settings.Radius * SizeOf(recipe);
            if (settings.FuseSeconds > 0f)
            {
                Drop(recipe.Spell, caster, caster.Position + direction * distance, radius, AlonePowerOf(recipe));
                return;
            }
            int shots = IsRapid(caster, recipe) ? RapidShots : 1;
            for (int i = 0; i < shots; i++)
            {
                Launch(new SpellFlight
                {
                    Spell = recipe.Spell,
                    OwnerSlot = caster.Slot,
                    Position = caster.Position,
                    PreviousPosition = caster.Position,
                    Velocity = direction * settings.FlightSpeed,
                    RemainingMetres = distance,
                    Radius = radius,
                    Power = AlonePowerOf(recipe) * (shots > 1 ? caster.Boons.Rapid.share : 1f),
                    DelaySeconds = i * RapidWaitSeconds
                });
            }
        }

        public void CastAround(Mage caster, in SpellRecipe recipe)
        {
            ref readonly SpellSettings settings = ref spells[(int)recipe.Spell];
            if (TryCastHidden(caster, settings, true))
            {
                return;
            }
            float radius = settings.AroundRadius * SizeOf(recipe);
            Strike(recipe.Spell, caster, caster.Position, radius, AlonePowerOf(recipe));
            warriors.MeetAround(caster, recipe.Spell, radius);
            if (caster.Has(Talent.StoneRing) && RecipeRules.TryGetMark(recipe.Spell, out Element element) && element == Element.Earth)
            {
                Leave(new SpellZone
                {
                    Kind = ZoneKind.StoneRing, OwnerSlot = caster.Slot, Position = caster.Position, Radius = radius,
                    RemainingSeconds = talents.ringSeconds, SpeedShare = 1f
                });
            }
        }

        /// <summary>A hidden spell then rests for this mage. False when it flies like every other one.</summary>
        private bool TryCastHidden(Mage caster, in SpellSettings settings, bool isAround)
        {
            if (!HiddenRecipes.IsHidden(settings.Kind))
            {
                return false;
            }
            caster.Rest(settings.Kind, settings.RestSeconds);
            return hidden.TryCast(caster, settings, isAround, combo.SecretPower);
        }

        /// <summary>A large spell takes longer with the upgrade that makes small ones fast, seconds.</summary>
        public float ExtraSecondsOf(Mage caster, in SpellRecipe recipe)
        {
            return caster.Boons.Rapid.share > 0f && RecipeRules.TierOf(recipe.Spell) == 3 ? caster.Boons.Rapid.amount : 0f;
        }

        /// <summary>A dodge began. With the upgrade for it, the ground burns where it did.</summary>
        public void LeaveSteps(Mage mage)
        {
            BoonSettings steps = mage.Boons.Steps;
            if (steps.share <= 0f)
            {
                return;
            }
            ref readonly SpellSettings magma = ref spells[(int)SpellKind.Magma];
            SpellZone zone = MakeZone(magma, mage, mage.PreviousPosition, steps.reach, 1f);
            zone.RemainingSeconds = magma.ZoneSeconds * steps.share;
            zone.DamagePerSecond = steps.amount * mage.DamageShare;
            Leave(zone);
        }

        /// <summary>
        /// Lightning leaves a fallen enemy with the storm mark of somebody who has the upgrade for it, also when a friend
        /// finished that mark just now.
        /// </summary>
        public void OnEnemyDied(in Enemy enemy)
        {
            if ((enemy.Mark.IsActive || enemy.HasJustUsedMark) && enemy.Mark.Element == Element.Storm && mages[enemy.Mark.OwnerSlot].Boons.Spark.share > 0f)
            {
                sparks.Add(new LastSpark { OwnerSlot = enemy.Mark.OwnerSlot, Place = enemy.Position });
            }
        }

        private void SendSparks()
        {
            // Who falls by a spark adds another one, and that has to wait for the next step
            int count = sparks.Count;
            for (int i = 0; i < count; i++)
            {
                Mage owner = mages[sparks[i].OwnerSlot];
                BoonSettings boon = owner.Boons.Spark;
                SpellSettings lightning = spells[(int)SpellKind.ChainLightning];
                lightning.ChainRange = boon.reach;
                lightning.Push = 0f;
                lastChainId++;
                Jump(
                    lightning, owner, sparks[i].Place, FindNextJump(sparks[i].Place, boon.reach), Mathf.RoundToInt(boon.amount),
                    lightning.Damage * boon.share * owner.DamageShare);
            }
            sparks.RemoveRange(0, count);
        }

        /// <summary>A ring of stone is around this place.</summary>
        public bool StopsArrow(Vector2 place)
        {
            foreach (SpellZone zone in zones)
            {
                if (zone.IsActive && zone.Kind == ZoneKind.StoneRing && (zone.Position - place).sqrMagnitude <= zone.Radius * zone.Radius)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Light in a weapon uses up the marks of friends and heals who made them, everybody once.</summary>
        public void HealByMarks(Mage healer, List<int> hits)
        {
            int healed = 0;
            foreach (int index in hits)
            {
                ElementMark mark = crowd.Enemies[index].Mark;
                if (!mark.IsActive || mark.OwnerSlot == healer.Slot)
                {
                    continue;
                }
                crowd.UseUpMark(index);
                if ((healed & (1 << mark.OwnerSlot)) == 0)
                {
                    healed |= 1 << mark.OwnerSlot;
                    mages[mark.OwnerSlot].Heal(talents.lightHeal);
                }
            }
        }

        /// <summary>The whole party casts one spell.</summary>
        public float CastTogether(Mage caller, in SpellRecipe recipe, Vector2 place, float sizeShare)
        {
            float radius = RadiusOf(recipe) * combo.PartySizeShare * caller.Boons.PartySize * sizeShare;
            float power = PowerOf(recipe) * combo.PartyPower * caller.Boons.PartyPower * combo.TeamUp.Power;
            Strike(recipe.Spell, caller, place, radius, power);
            return radius;
        }

        /// <summary>How far this spell flies when somebody else than its mage sends it on, metres.</summary>
        public float ReachFrom(Mage sender, Vector2 direction, SpellKind spell)
        {
            return arena.SpellReachOf(sender.Position, direction, DistanceOf(spells[(int)spell], sender.AimPoint - sender.Position));
        }

        /// <summary>
        /// A weapon with a friend's magic in it finishes the marks of friends on the enemies it hits, like a spell
        /// does. One combo per swing. False when there was nothing to finish.
        /// </summary>
        public bool TryFinishMarks(SpellKind spell, Mage finisher, List<int> hits)
        {
            int finished = -1;
            int marks = 0;
            float best = float.MaxValue;
            SpellRecipe made = default;
            int setterSlot = -1;
            foreach (int index in hits)
            {
                ElementMark mark = crowd.Enemies[index].Mark;
                if (!mark.IsActive || mark.OwnerSlot == finisher.Slot || !RecipeRules.TryFinish(spell, mark.Element, out SpellRecipe result))
                {
                    continue;
                }
                marks++;
                crowd.UseUpMark(index);
                float distance = (crowd.Enemies[index].Position - finisher.Position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    finished = index;
                    made = result;
                    setterSlot = mark.OwnerSlot;
                }
            }
            if (finished < 0)
            {
                return false;
            }
            Finish(made, setterSlot, marks, finisher, crowd.Enemies[finished].Position);
            return true;
        }

        /// <summary>Puts something on the floor. The one that ends first makes room for it.</summary>
        public void Leave(SpellZone zone)
        {
            zone.PreviousPosition = zone.Position;
            int place = 0;
            for (int i = 1; i < ZoneCapacity; i++)
            {
                if (zones[i].RemainingSeconds < zones[place].RemainingSeconds)
                {
                    place = i;
                }
            }
            zones[place] = zone;
        }

        /// <summary>
        /// The friend's mark that this mage would finish by casting now, for the hint on screen.
        /// False when nothing is typed or no friend's mark is there.
        /// </summary>
        public bool TryForesee(Mage caster, out int enemyIndex, out SpellRecipe made)
        {
            enemyIndex = -1;
            made = default;
            if (caster.IsDown || !caster.TryGetSpell(out SpellRecipe typed))
            {
                return false;
            }
            int found = FindMarkToFinish(typed.Spell, caster.Slot, FindLanding(caster, typed), RadiusOf(typed));
            if (found < 0 || crowd.Enemies[found].Mark.OwnerSlot == caster.Slot)
            {
                return false;
            }
            enemyIndex = found;
            return RecipeRules.TryFinish(typed.Spell, crowd.Enemies[found].Mark.Element, out made);
        }

        /// <summary>
        /// Where the spell would land if the mage cast it now: never beyond its range, and a spell that does not
        /// fly over enemies lands on the first one in its way.
        /// </summary>
        public Vector2 FindLanding(Mage caster, in SpellRecipe recipe)
        {
            ref readonly SpellSettings settings = ref spells[(int)recipe.Spell];
            Vector2 toAim = caster.AimPoint - caster.Position;
            Vector2 direction = toAim.sqrMagnitude > 0.0001f ? toAim.normalized : Vector2.up;
            float nearest = arena.SpellReachOf(caster.Position, direction, DistanceOf(settings, toAim));
            if (settings.FliesOver)
            {
                return caster.Position + direction * nearest;
            }
            foreach (Enemy enemy in crowd.Enemies)
            {
                Vector2 toEnemy = enemy.Position - caster.Position;
                float along = Vector2.Dot(toEnemy, direction);
                float reach = enemy.Radius + FlightWidth;
                float aside = (toEnemy - direction * along).sqrMagnitude;
                if (enemy.IsAlive && aside <= reach * reach && along > -reach)
                {
                    nearest = Mathf.Min(nearest, Mathf.Max(0f, along - Mathf.Sqrt(reach * reach - aside)));
                }
            }
            return caster.Position + direction * nearest;
        }

        public void Tick(float deltaSeconds)
        {
            SendSparks();
            for (int i = 0; i < FlightCapacity; i++)
            {
                if (flights[i].IsActive)
                {
                    TickFlight(ref flights[i], deltaSeconds);
                }
            }
            foreach (Mage mage in mages)
            {
                mage.IsHidden = false;
            }
            for (int i = 0; i < ZoneCapacity; i++)
            {
                if (zones[i].IsActive)
                {
                    TickZone(ref zones[i], deltaSeconds);
                }
            }
        }

        /// <summary>Nothing of a fight comes along to the next room.</summary>
        public void Clear()
        {
            System.Array.Clear(flights, 0, flights.Length);
            System.Array.Clear(zones, 0, zones.Length);
            sparks.Clear();
        }

        public float RadiusOf(in SpellRecipe recipe) => spells[(int)recipe.Spell].Radius * SizeOf(recipe);

        internal static float DistanceOf(in SpellSettings settings, Vector2 toAim)
        {
            return settings.FliesOver ? Mathf.Min(settings.Range, toAim.magnitude) : settings.Range;
        }

        /// <summary>One bit for every floor reaction that a player has shown in this run.</summary>
        public int ShownReactions => shownReactions;

        private static bool IsRapid(Mage caster, in SpellRecipe recipe) => caster.Boons.Rapid.share > 0f && recipe.Spell < SpellKind.FireBig;

        private float SizeOf(in SpellRecipe recipe) => recipe.IsCharged ? combo.ChargedSizeShare : 1f;

        private float PowerOf(in SpellRecipe recipe) => recipe.IsCharged ? combo.ChargedPower : 1f;

        private float AlonePowerOf(in SpellRecipe recipe)
        {
            bool isMixed = RecipeRules.ElementsOf(recipe.Spell).Length > 1;
            return PowerOf(recipe) * (HiddenRecipes.IsSecret(recipe.Spell) ? combo.SecretPower : isMixed ? combo.AlonePower : 1f);
        }

        /// <summary>Lost when too many are in the air already.</summary>
        public void Launch(SpellFlight flight)
        {
            flight.IsActive = true;
            for (int i = 0; i < FlightCapacity; i++)
            {
                if (!flights[i].IsActive)
                {
                    flights[i] = flight;
                    return;
                }
            }
        }

        /// <summary>It comes from the sky: everybody sees where before it hits.</summary>
        private void Drop(SpellKind spell, Mage caster, Vector2 place, float radius, float power)
        {
            DropLater(spell, caster, place, radius, power, spells[(int)spell].FuseSeconds, 0);
        }

        /// <param name="hit">Which hit of a spell that hits more than once, from 0.</param>
        internal void DropLater(SpellKind spell, Mage caster, Vector2 place, float radius, float power, float seconds, int hit)
        {
            Launch(new SpellFlight
            {
                Spell = spell,
                OwnerSlot = caster.Slot,
                Position = place,
                PreviousPosition = place,
                FuseSeconds = seconds,
                Radius = radius,
                Power = power,
                Repeat = hit
            });
        }

        private void Strike(SpellKind spell, Mage caster, Vector2 place, float radius, float power)
        {
            if (spells[(int)spell].FuseSeconds > 0f)
            {
                Drop(spell, caster, place, radius, power);
                return;
            }
            Burst(spell, caster, place, radius, power);
        }

        private void TickFlight(ref SpellFlight flight, float deltaSeconds)
        {
            if (flight.IsFalling)
            {
                flight.FuseSeconds -= deltaSeconds;
                if (!flight.IsFalling)
                {
                    Land(ref flight);
                }
                return;
            }
            if (flight.DelaySeconds > 0f)
            {
                flight.DelaySeconds -= deltaSeconds;
                return;
            }
            ref readonly SpellSettings settings = ref spells[(int)flight.Spell];
            float step = Mathf.Min(settings.FlightSpeed * deltaSeconds, flight.RemainingMetres);
            flight.PreviousPosition = flight.Position;
            flight.Position += flight.Velocity.normalized * step;
            flight.RemainingMetres -= step;
            if (warriors.Meet(ref flight))
            {
                return;
            }
            bool hasHit = !settings.FliesOver && crowd.FindNearest(flight.Position, FlightWidth) >= 0;
            if (hasHit || flight.RemainingMetres <= 0.001f)
            {
                Land(ref flight);
            }
        }

        private void Land(ref SpellFlight flight)
        {
            flight.IsActive = false;
            Burst(flight.Spell, mages[flight.OwnerSlot], flight.Position, flight.Radius, flight.Power, flight.Repeat);
        }

        private void TickZone(ref SpellZone zone, float deltaSeconds)
        {
            ref readonly RoamSettings roam = ref spells[(int)zone.Spell].Roam;
            zone.RemainingSeconds -= deltaSeconds;
            zone.ArmSeconds -= deltaSeconds;
            Roam(ref zone, roam, deltaSeconds);
            float reach = zone.Radius * zone.Radius;
            if (zone.Hides)
            {
                foreach (Mage mage in mages)
                {
                    mage.IsHidden |= (mage.Position - zone.Position).sqrMagnitude <= reach;
                }
            }
            if (zone.HealPerSecond > 0f)
            {
                foreach (Mage mage in mages)
                {
                    mage.Heal((mage.Position - zone.Position).sqrMagnitude <= reach ? zone.HealPerSecond * deltaSeconds : 0f);
                }
            }
            int standing = 0;
            int struck = -1;
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                ref readonly Enemy enemy = ref crowd.Enemies[i];
                if (!enemy.IsAlive || (enemy.Position - zone.Position).sqrMagnitude > reach)
                {
                    continue;
                }
                standing++;
                // Each one in the zone gets the same chance, without a list
                struck = zone.StrikesPerSecond > 0f && random.Next(standing) == 0 ? i : struck;
                crowd.SlowDown(i, zone.SpeedShare);
                Drag(i, zone, roam);
                crowd.Hurt(i, zone.DamagePerSecond * deltaSeconds);
            }
            TickStrikes(ref zone, struck, deltaSeconds);
            if (roam.isTrap && zone.ArmSeconds <= 0f && standing > 0)
            {
                zone.RemainingSeconds = 0f;
            }
            if (!zone.IsActive)
            {
                // A copy, because what the end leaves may take this place
                End(zone, roam);
            }
        }

        /// <summary>Stays with its mage, or goes its way and turns back at a wall.</summary>
        private void Roam(ref SpellZone zone, in RoamSettings roam, float deltaSeconds)
        {
            zone.PreviousPosition = zone.Position;
            if (roam.followsMage)
            {
                zone.Position = mages[zone.OwnerSlot].Position;
                zone.RemainingSeconds = mages[zone.OwnerSlot].IsDown ? 0f : zone.RemainingSeconds;
                return;
            }
            if (zone.Velocity == Vector2.zero)
            {
                return;
            }
            Vector2 step = zone.Velocity * deltaSeconds;
            if (!arena.IsBlocked(zone.Position + step))
            {
                zone.Position += step;
            }
            else if (roam.carries)
            {
                zone.RemainingSeconds = 0f;
            }
            else
            {
                bool isBeside = arena.IsBlocked(zone.Position + new Vector2(step.x, 0f));
                bool isAhead = arena.IsBlocked(zone.Position + new Vector2(0f, step.y));
                bool isCorner = isBeside == isAhead;
                zone.Velocity = new Vector2(isBeside || isCorner ? -zone.Velocity.x : zone.Velocity.x, isAhead || isCorner ? -zone.Velocity.y : zone.Velocity.y);
            }
        }

        private void Drag(int index, in SpellZone zone, in RoamSettings roam)
        {
            if (roam.carries)
            {
                // Cast around yourself it does not move, and then it only holds them
                crowd.Carry(index, zone.Velocity);
            }
            else if (roam.pull > 0f)
            {
                crowd.Carry(index, Vector2.ClampMagnitude((zone.Position - crowd.Enemies[index].Position) * DragPerSecond, roam.pull));
            }
        }

        private void End(SpellZone zone, in RoamSettings roam)
        {
            Mage caster = mages[zone.OwnerSlot];
            if (roam.endRadius > 0f)
            {
                Burst(zone.Spell, caster, zone.Position, roam.endRadius, zone.Power, 1);
            }
            for (int i = 0; roam.leaves != ZoneKind.None && i < (int)SpellKind.Pressure; i++)
            {
                if (spells[i].Zone == roam.leaves && spells[i].Kind != SpellKind.Meteor)
                {
                    Leave(MakeZone(spells[i], caster, zone.Position, zone.Radius, 1f));
                    return;
                }
            }
        }

        private void TickStrikes(ref SpellZone zone, int struck, float deltaSeconds)
        {
            zone.StrikeWaitSeconds -= deltaSeconds;
            if (struck < 0 || zone.StrikeWaitSeconds > 0f || !crowd.Enemies[struck].IsAlive)
            {
                return;
            }
            zone.StrikeWaitSeconds = 1f / zone.StrikesPerSecond;
            Vector2 place = crowd.Enemies[struck].Position;
            events.Add(new BattleEvent
            {
                Kind = BattleEventKind.ChainJump,
                Spell = SpellKind.Thunderstorm,
                Slot = zone.OwnerSlot,
                From = place + Vector2.up * StrikeHeight,
                To = place
            });
            crowd.Hurt(struck, zone.StrikeDamage);
            ref readonly SpellSettings settings = ref spells[(int)zone.Spell];
            if (settings.Roam.strikeJumps > 0)
            {
                lastChainId++;
                crowd.SetChain(struck, lastChainId);
                Jump(settings, mages[zone.OwnerSlot], place, FindNextJump(place, settings.ChainRange), settings.Roam.strikeJumps, zone.StrikeDamage);
            }
        }

        /// <param name="hit">Which hit of a spell that hits more than once, from 0.</param>
        private void Burst(SpellKind spell, Mage caster, Vector2 centre, float radius, float power, int hit = 0)
        {
            ref readonly SpellSettings settings = ref spells[(int)spell];
            events.Add(new BattleEvent
            {
                Kind = BattleEventKind.Burst,
                Spell = spell,
                Slot = caster.Slot,
                From = caster.Position,
                To = centre,
                Radius = radius,
                Hit = hit
            });
            int finished = FindMarkToFinish(spell, caster.Slot, centre, radius);
            ElementMark mark = finished >= 0 ? crowd.Enemies[finished].Mark : default;
            Vector2 comboCentre = finished >= 0 ? crowd.Enemies[finished].Position : default;
            int marks = finished >= 0 ? UseUpMarks(spell, caster.Slot, centre, radius) : 0;
            if (settings.ChainJumps > 0)
            {
                if (settings.Push < 0f)
                {
                    PullAll(centre, radius, -settings.Push);
                }
                Chain(settings, caster, centre, radius, power);
            }
            else
            {
                HitAll(settings, caster, centre, radius, power);
                if (!settings.Roam.isOnlyFloor && hit == (settings.Repeat.leavesLast ? settings.Repeat.count : 0))
                {
                    LeaveZone(settings, caster, centre, radius, power);
                }
            }
            if (hit == 0)
            {
                HitAgain(settings, caster, centre, radius, power);
            }
            // Before the combo: what that leaves on the floor is not something this spell landed on
            React(spell, caster, centre);
            if (finished >= 0)
            {
                RecipeRules.TryFinish(spell, mark.Element, out SpellRecipe made);
                Finish(made, mark.OwnerSlot, marks, caster, comboCentre);
            }
        }

        /// <summary>The later hits of a spell come down one after the other.</summary>
        private void HitAgain(in SpellSettings settings, Mage caster, Vector2 centre, float radius, float power)
        {
            RepeatSettings repeat = settings.Repeat;
            for (int i = 1; i <= repeat.count; i++)
            {
                Vector2 place = centre;
                float size = radius * (1f + repeat.growth * i);
                if (repeat.scatter > 0f)
                {
                    float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                    float away = Mathf.Sqrt((float)random.NextDouble()) * repeat.scatter;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    place = centre + direction * arena.SpellReachOf(centre, direction, away);
                    size = radius * repeat.scatterSize;
                }
                DropLater(settings.Kind, caster, place, size, power, repeat.seconds * i, i);
            }
        }

        /// <summary>
        /// A strong spell of one element lands in the middle of something else that lies there, and makes a new spell
        /// of it. The computer only does so after a player has shown it, or there would be nothing left to find.
        /// </summary>
        private void React(SpellKind spell, Mage caster, Vector2 centre)
        {
            if (!RecipeRules.TryGetMark(spell, out Element element) || RecipeRules.TierOf(spell) < StrongTier)
            {
                return;
            }
            int found = -1;
            SpellKind made = default;
            float best = float.MaxValue;
            for (int i = 0; i < ZoneCapacity; i++)
            {
                float distance = (zones[i].Position - centre).sqrMagnitude;
                if (zones[i].IsActive && distance <= zones[i].Radius * zones[i].Radius && distance < best &&
                    HiddenRecipes.TryReact(zones[i].Kind, element, out SpellKind reaction) && (caster.IsHuman || HasShown(reaction)))
                {
                    found = i;
                    made = reaction;
                    best = distance;
                }
            }
            if (found < 0)
            {
                return;
            }
            SpellZone lying = zones[found];
            zones[found].RemainingSeconds = 0f;
            shownReactions |= 1 << HiddenRecipes.IndexOf(made);
            ref readonly SpellSettings settings = ref spells[(int)made];
            float radius = settings.FloorShare > 0f ? lying.Radius * settings.FloorShare : settings.Radius;
            events.Add(new BattleEvent
            {
                Kind = BattleEventKind.Reaction, Spell = made, Slot = caster.Slot, From = caster.Position, To = lying.Position, Radius = radius
            });
            Strike(made, caster, lying.Position, radius, combo.SecretPower * (lying.OwnerSlot != caster.Slot ? combo.SecretFriendPower : 1f));
        }

        /// <summary>A friend's mark goes first. Of those, the one closest to the middle.</summary>
        private int FindMarkToFinish(SpellKind spell, int casterSlot, Vector2 centre, float radius)
        {
            int found = -1;
            bool isFriends = false;
            float best = float.MaxValue;
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                ref readonly Enemy enemy = ref crowd.Enemies[i];
                if (!IsHit(enemy, centre, radius) || !enemy.Mark.IsActive ||
                    !RecipeRules.TryFinish(spell, enemy.Mark.Element, out _))
                {
                    continue;
                }
                bool isFriendsMark = enemy.Mark.OwnerSlot != casterSlot;
                float distance = (enemy.Position - centre).sqrMagnitude;
                if ((isFriendsMark && !isFriends) || (isFriendsMark == isFriends && distance < best))
                {
                    found = i;
                    isFriends = isFriendsMark;
                    best = distance;
                }
            }
            return found;
        }

        /// <summary>Every mark the spell can finish goes into the one combo. Returns how many of them were a friend's.</summary>
        private int UseUpMarks(SpellKind spell, int casterSlot, Vector2 centre, float radius)
        {
            int friends = 0;
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                ref readonly Enemy enemy = ref crowd.Enemies[i];
                if (!IsHit(enemy, centre, radius) || !enemy.Mark.IsActive ||
                    !RecipeRules.TryFinish(spell, enemy.Mark.Element, out _))
                {
                    continue;
                }
                friends += enemy.Mark.OwnerSlot != casterSlot ? 1 : 0;
                crowd.UseUpMark(i);
            }
            return friends;
        }

        private void PullAll(Vector2 centre, float radius, float share)
        {
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                if (IsHit(crowd.Enemies[i], centre, radius))
                {
                    crowd.Pull(i, centre, share);
                }
            }
        }

        private void HitAll(in SpellSettings settings, Mage caster, Vector2 centre, float radius, float power)
        {
            bool leavesMark = RecipeRules.TryGetMark(settings.Kind, out Element element);
            // Around yourself it still pushes: nobody wants them all in their own arms
            bool isGathering = leavesMark && element == Element.Earth && caster.Boons.Stone.share > 0f && centre != caster.Position;
            if (isGathering)
            {
                PullAll(centre, radius + caster.Boons.Stone.reach, caster.Boons.Stone.share);
            }
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                ref readonly Enemy enemy = ref crowd.Enemies[i];
                if (!IsHit(enemy, centre, radius))
                {
                    continue;
                }
                if (settings.Push < 0f)
                {
                    crowd.Pull(i, centre, -settings.Push);
                }
                else
                {
                    crowd.PushAway(i, centre, settings.Push);
                    if (isGathering)
                    {
                        // The push stops an attack as ever, but then they come to the middle
                        crowd.Pull(i, centre, caster.Boons.Stone.share);
                    }
                }
                // An enemy whose mark just went into a combo does not get a new one from the same hit
                if (leavesMark && !enemy.HasJustUsedMark)
                {
                    crowd.SetMark(i, element, caster.Slot, combo.MarkSeconds + (caster.Has(Talent.LongMarks) ? talents.markSeconds : 0f));
                }
                crowd.Hurt(i, settings.Damage * power * caster.DamageShare);
            }
        }

        private void Finish(in SpellRecipe made, int setterSlot, int marks, Mage finisher, Vector2 centre)
        {
            bool isParty = setterSlot != finisher.Slot;
            float bonus = 1f + Mathf.Min(combo.LargestMarkBonus, combo.PowerPerExtraMark * Mathf.Max(0, marks - 1));
            float radius = spells[(int)made.Spell].Radius * SizeOf(made) * (isParty ? combo.PartySizeShare * finisher.Boons.PartySize * bonus : 1f);
            float power = isParty ? PowerOf(made) * combo.PartyPower * finisher.Boons.PartyPower * bonus : AlonePowerOf(made);
            score.CountCombo(mages[setterSlot], finisher, marks);
            events.Add(new BattleEvent
            {
                Kind = BattleEventKind.Combo,
                Spell = made.Spell,
                Slot = finisher.Slot,
                SetterSlot = setterSlot,
                Marks = marks,
                From = finisher.Position,
                To = centre,
                Radius = radius
            });
            Strike(made.Spell, finisher, centre, radius, power);
        }

        private void Chain(in SpellSettings settings, Mage caster, Vector2 centre, float radius, float power)
        {
            lastChainId++;
            Jump(
                settings, caster, centre, crowd.FindNearest(centre, radius), Mathf.RoundToInt(settings.ChainJumps * power),
                settings.Damage * power * caster.DamageShare);
        }

        private void Jump(in SpellSettings settings, Mage caster, Vector2 from, int current, int jumps, float damage)
        {
            while (current >= 0 && jumps > 0)
            {
                Vector2 to = crowd.Enemies[current].Position;
                events.Add(new BattleEvent
                {
                    Kind = BattleEventKind.ChainJump,
                    Spell = settings.Kind,
                    Slot = caster.Slot,
                    From = from,
                    To = to
                });
                crowd.SetChain(current, lastChainId);
                if (settings.Push > 0f)
                {
                    // A spell that pulls has done so already, and a push would end that
                    crowd.PushAway(current, from, settings.Push);
                }
                crowd.Hurt(current, damage);
                from = to;
                current = FindNextJump(to, settings.ChainRange);
                jumps--;
            }
        }

        /// <summary>A wet enemy counts as half as far, so the lightning goes looking for water.</summary>
        private int FindNextJump(Vector2 from, float range)
        {
            int next = -1;
            float best = range;
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                ref readonly Enemy enemy = ref crowd.Enemies[i];
                if (!enemy.IsAlive || enemy.ChainId == lastChainId)
                {
                    continue;
                }
                bool isWet = enemy.Mark.IsActive && enemy.Mark.Element == Element.Water;
                float distance = (enemy.Position - from).magnitude * (isWet ? 0.5f : 1f);
                if (distance < best)
                {
                    best = distance;
                    next = i;
                }
            }
            return next;
        }

        private void LeaveZone(in SpellSettings settings, Mage caster, Vector2 centre, float radius, float power)
        {
            if (settings.Zone == ZoneKind.None)
            {
                return;
            }
            Leave(MakeZone(settings, caster, centre, radius, power));
        }

        internal SpellZone MakeZone(in SpellSettings settings, Mage caster, Vector2 centre, float radius, float power)
        {
            return new SpellZone
            {
                Kind = settings.Zone,
                Spell = settings.Kind,
                Power = power,
                OwnerSlot = caster.Slot,
                Position = centre,
                Radius = radius,
                RemainingSeconds = settings.ZoneSeconds,
                HealPerSecond = settings.Kind == SpellKind.Steam ? caster.Boons.Steam.share : 0f,
                DamagePerSecond = settings.ZoneDamagePerSecond * power * caster.DamageShare,
                SpeedShare = Mathf.Clamp(1f - (1f - settings.ZoneSpeedShare) * power, SlowestShare, 1f),
                StrikesPerSecond = settings.ZoneStrikesPerSecond,
                StrikeDamage = settings.ZoneStrikeDamage * power * caster.DamageShare
            };
        }

        private bool IsHit(in Enemy enemy, Vector2 centre, float radius)
        {
            float reach = radius + enemy.Radius;
            return enemy.IsAlive && (enemy.Position - centre).sqrMagnitude <= reach * reach;
        }

        private struct LastSpark
        {
            public int OwnerSlot;
            public Vector2 Place;
        }
    }
}
