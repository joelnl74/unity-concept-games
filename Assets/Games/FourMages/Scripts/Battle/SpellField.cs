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
        private const int FlightCapacity = 48;
        private const int ZoneCapacity = 32;

        private readonly SpellSettings[] spells;
        private readonly ComboSettings combo;
        private readonly EnemyCrowd crowd;
        private readonly Mage[] mages;
        private readonly BattleScore score;
        private readonly List<BattleEvent> events;
        private readonly SpellFlight[] flights = new SpellFlight[FlightCapacity];
        private readonly SpellZone[] zones = new SpellZone[ZoneCapacity];
        private int lastChainId;

        public SpellField(
            BattleSettings settings, EnemyCrowd crowd, Mage[] mages, BattleScore score, List<BattleEvent> events)
        {
            spells = settings.Spells;
            combo = settings.Combo;
            this.crowd = crowd;
            this.mages = mages;
            this.score = score;
            this.events = events;
        }

        /// <summary>Read it, never write to it.</summary>
        public SpellFlight[] Flights => flights;

        /// <summary>Read it, never write to it.</summary>
        public SpellZone[] Zones => zones;

        public void CastForward(Mage caster, SpellKind spell)
        {
            ref readonly SpellSettings settings = ref spells[(int)spell];
            Vector2 toAim = caster.AimPoint - caster.Position;
            Vector2 direction = toAim.sqrMagnitude > 0.0001f ? toAim.normalized : Vector2.up;
            float distance = settings.FliesOver ? Mathf.Min(settings.Range, toAim.magnitude) : settings.Range;
            for (int i = 0; i < FlightCapacity; i++)
            {
                if (flights[i].IsActive)
                {
                    continue;
                }
                flights[i] = new SpellFlight
                {
                    IsActive = true,
                    Spell = spell,
                    OwnerSlot = caster.Slot,
                    Position = caster.Position,
                    PreviousPosition = caster.Position,
                    Velocity = direction * settings.FlightSpeed,
                    RemainingMetres = distance
                };
                return;
            }
        }

        public void CastAround(Mage caster, SpellKind spell)
        {
            Burst(spell, caster, caster.Position, spells[(int)spell].AroundRadius, 1f);
        }

        public void Tick(float deltaSeconds)
        {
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

        private void TickFlight(ref SpellFlight flight, float deltaSeconds)
        {
            ref readonly SpellSettings settings = ref spells[(int)flight.Spell];
            float step = Mathf.Min(settings.FlightSpeed * deltaSeconds, flight.RemainingMetres);
            flight.PreviousPosition = flight.Position;
            flight.Position += flight.Velocity.normalized * step;
            flight.RemainingMetres -= step;
            bool hasHit = !settings.FliesOver && crowd.FindNearest(flight.Position, 0.15f) >= 0;
            if (hasHit || flight.RemainingMetres <= 0.001f)
            {
                flight.IsActive = false;
                Burst(flight.Spell, mages[flight.OwnerSlot], flight.Position, settings.Radius, 1f);
            }
        }

        private void TickZone(ref SpellZone zone, float deltaSeconds)
        {
            zone.RemainingSeconds -= deltaSeconds;
            float reach = zone.Radius * zone.Radius;
            if (zone.Kind == ZoneKind.Steam)
            {
                foreach (Mage mage in mages)
                {
                    mage.IsHidden |= (mage.Position - zone.Position).sqrMagnitude <= reach;
                }
            }
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                ref readonly Enemy enemy = ref crowd.Enemies[i];
                if (!enemy.IsAlive || (enemy.Position - zone.Position).sqrMagnitude > reach)
                {
                    continue;
                }
                crowd.SlowDown(i, zone.SpeedShare);
                Hurt(i, zone.DamagePerSecond * deltaSeconds, zone.OwnerSlot);
            }
        }

        private void Burst(SpellKind spell, Mage caster, Vector2 centre, float radius, float power)
        {
            ref readonly SpellSettings settings = ref spells[(int)spell];
            events.Add(new BattleEvent
            {
                Kind = BattleEventKind.Burst,
                Spell = spell,
                Slot = caster.Slot,
                From = caster.Position,
                To = centre,
                Radius = radius
            });
            if (settings.ChainJumps > 0)
            {
                Chain(settings, caster, centre, radius, power);
                return;
            }

            bool leavesMark = RecipeRules.TryGetMark(spell, out Element element);
            int finished = leavesMark ? FindMarkToFinish(element, caster.Slot, centre, radius) : -1;
            ElementMark mark = finished >= 0 ? crowd.Enemies[finished].Mark : default;
            Vector2 comboCentre = finished >= 0 ? crowd.Enemies[finished].Position : default;
            HitAll(settings, caster, centre, radius, power, leavesMark, element);
            LeaveZone(settings, caster, centre, radius, power);
            if (finished >= 0)
            {
                Finish(mark, element, caster, comboCentre);
            }
        }

        /// <summary>A friend's mark goes first. Of those, the one closest to the middle.</summary>
        private int FindMarkToFinish(Element element, int casterSlot, Vector2 centre, float radius)
        {
            int found = -1;
            bool isFriends = false;
            float best = float.MaxValue;
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                ref readonly Enemy enemy = ref crowd.Enemies[i];
                if (!IsHit(enemy, centre, radius) || !enemy.Mark.IsActive || enemy.Mark.Element == element)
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

        private void HitAll(
            in SpellSettings settings, Mage caster, Vector2 centre, float radius, float power, bool leavesMark, Element element)
        {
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
                }
                if (leavesMark)
                {
                    Mark(i, element, caster.Slot);
                }
                Hurt(i, settings.Damage * power, caster.Slot);
            }
        }

        /// <summary>A mark of another element is used up by the hit. Otherwise the new one takes its place.</summary>
        private void Mark(int index, Element element, int ownerSlot)
        {
            ElementMark old = crowd.Enemies[index].Mark;
            if (old.IsActive && old.Element != element)
            {
                crowd.ClearMark(index);
                return;
            }
            crowd.SetMark(index, element, ownerSlot, combo.MarkSeconds);
        }

        private void Finish(in ElementMark mark, Element element, Mage finisher, Vector2 centre)
        {
            SpellKind spell = RecipeRules.Combine(mark.Element, element);
            bool isParty = mark.OwnerSlot != finisher.Slot;
            float radius = spells[(int)spell].Radius * (isParty ? combo.PartySizeShare : 1f);
            score.CountCombo(mages[mark.OwnerSlot], finisher);
            events.Add(new BattleEvent
            {
                Kind = BattleEventKind.Combo,
                Spell = spell,
                Slot = finisher.Slot,
                SetterSlot = mark.OwnerSlot,
                From = finisher.Position,
                To = centre,
                Radius = radius
            });
            Burst(spell, finisher, centre, radius, isParty ? combo.PartyPower : 1f);
        }

        private void Chain(in SpellSettings settings, Mage caster, Vector2 centre, float radius, float power)
        {
            lastChainId++;
            int jumps = Mathf.RoundToInt(settings.ChainJumps * power);
            int current = crowd.FindNearest(centre, radius);
            Vector2 from = centre;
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
                crowd.PushAway(current, from, settings.Push);
                Hurt(current, settings.Damage * power, caster.Slot);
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
            int place = 0;
            for (int i = 1; i < ZoneCapacity; i++)
            {
                if (zones[i].RemainingSeconds < zones[place].RemainingSeconds)
                {
                    place = i;
                }
            }
            zones[place] = new SpellZone
            {
                Kind = settings.Zone,
                OwnerSlot = caster.Slot,
                Position = centre,
                Radius = radius,
                RemainingSeconds = settings.ZoneSeconds,
                DamagePerSecond = settings.ZoneDamagePerSecond * power,
                SpeedShare = settings.ZoneSpeedShare
            };
        }

        private void Hurt(int index, float damage, int slot)
        {
            if (crowd.Hurt(index, damage))
            {
                events.Add(new BattleEvent
                {
                    Kind = BattleEventKind.EnemyDied,
                    Slot = slot,
                    To = crowd.Enemies[index].Position
                });
            }
        }

        private bool IsHit(in Enemy enemy, Vector2 centre, float radius)
        {
            float reach = radius + crowd.Radius;
            return enemy.IsAlive && (enemy.Position - centre).sqrMagnitude <= reach * reach;
        }
    }
}
