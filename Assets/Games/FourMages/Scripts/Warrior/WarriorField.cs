using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Lets the warriors fight: swings that land, magic that friends put in the weapon, and spells that bounce
    /// off the shield.
    /// </summary>
    public sealed class WarriorField
    {
        private readonly WarriorSettings settings;
        private readonly TalentSettings talents;
        private readonly Arena arena;
        private readonly EnemyCrowd crowd;
        private readonly SpellField spells;
        private readonly Mage[] mages;
        private readonly List<BattleEvent> events;
        private readonly List<int> hits = new List<int>(EnemyCrowd.Capacity);

        public WarriorField(
            in WarriorSettings settings, Arena arena, EnemyCrowd crowd, SpellField spells, Mage[] mages, List<BattleEvent> events,
            in TalentSettings talents = default)
        {
            this.talents = talents;
            this.settings = settings;
            this.arena = arena;
            this.crowd = crowd;
            this.spells = spells;
            this.mages = mages;
            this.events = events;
        }

        /// <summary>The buttons are in and the warrior starts the move.</summary>
        public void Begin(Mage warrior, bool isAround)
        {
            WeaponMove move = WeaponRules.Read(warrior, isAround, settings);
            WarriorStance stance = warrior.Warrior;
            if (move.First == WeaponKind.Chain && move.Weapon != WeaponKind.Chain)
            {
                PullAll(warrior.Position, settings.Mix.chainReach, settings.Mix.chainPullTo);
            }
            stance.LowerShield();
            if (move.Weapon == WeaponKind.Shield)
            {
                RaiseShield(stance, move);
            }
            else if (move.First == WeaponKind.Shield)
            {
                stance.RaiseShield(move.Settings.seconds, settings.Guard.angle);
            }
            stance.Begin(move);
            warrior.BeginMove(move.Settings.seconds);
            Add(BattleEventKind.WeaponSwung, warrior, warrior.Position + warrior.Facing * move.Settings.ahead, move.Settings.reach);
        }

        public void Tick(float deltaSeconds)
        {
            foreach (Mage mage in mages)
            {
                if (mage.Warrior == null)
                {
                    continue;
                }
                if (mage.IsDown)
                {
                    mage.Warrior.Stop();
                }
                else if (mage.Warrior.Tick(deltaSeconds))
                {
                    Strike(mage);
                }
            }
        }

        /// <summary>A friend casts around itself. True to its name, it reaches whoever stands close.</summary>
        public void MeetAround(Mage caster, SpellKind spell, float radius)
        {
            foreach (Mage mage in mages)
            {
                if (mage.Warrior != null && !mage.IsDown && mage != caster && (mage.Position - caster.Position).magnitude <= radius)
                {
                    Fill(mage, spell);
                }
            }
        }

        /// <summary>A spell flies on. True when a shield sent it another way.</summary>
        public bool Meet(ref SpellFlight flight)
        {
            foreach (Mage mage in mages)
            {
                if (mage.Warrior == null || mage.IsDown || mage.Slot == flight.OwnerSlot || mage.Slot == flight.MetSlot ||
                    DistanceToPath(flight, mage.Position) > settings.Charge.reach)
                {
                    continue;
                }
                flight.MetSlot = mage.Slot;
                Fill(mage, flight.Spell);
                if (!flight.IsRedirected && mage.Warrior.Covers(-flight.Velocity, mage.Facing))
                {
                    Redirect(ref flight, mage);
                    return true;
                }
            }
            return false;
        }

        private void RaiseShield(WarriorStance stance, in WeaponMove move)
        {
            if (move.IsAround)
            {
                stance.RaiseShield(move.IsHeavy ? settings.Guard.seconds : settings.Guard.aroundSeconds, 360f);
                return;
            }
            float angle = settings.Guard.angle * (move.First == WeaponKind.Sword ? settings.Mix.swordWidth : 1f);
            stance.RaiseShield(move.IsHeavy ? settings.Guard.heavySeconds : settings.Guard.seconds, angle);
        }

        private void Fill(Mage warrior, SpellKind spell)
        {
            if (!RecipeRules.TryGetMark(spell, out _))
            {
                return;
            }
            warrior.Warrior.Fill(spell, RecipeRules.TierOf(spell));
            Add(BattleEventKind.WeaponCharged, warrior, warrior.Position, 0f);
        }

        private void Redirect(ref SpellFlight flight, Mage warrior)
        {
            bool isStorm = RecipeRules.TryGetMark(flight.Spell, out Element element) && element == Element.Storm;
            int parts = isStorm ? settings.Guard.stormParts : 1;
            float power = flight.Power * (isStorm ? settings.Guard.stormPower : settings.Guard.spellPower);
            SpellFlight template = flight;
            for (int i = 0; i < parts; i++)
            {
                float angle = (i - (parts - 1) * 0.5f) * settings.Guard.stormAngle;
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * warrior.Facing;
                SpellFlight sent = template;
                sent.Position = warrior.Position;
                sent.PreviousPosition = warrior.Position;
                sent.Velocity = direction * template.Velocity.magnitude;
                sent.RemainingMetres = spells.ReachFrom(warrior, direction, template.Spell);
                sent.Power = power;
                sent.IsRedirected = true;
                if (i == 0)
                {
                    flight = sent;
                }
                else
                {
                    spells.Launch(sent);
                }
            }
            Add(BattleEventKind.SpellRedirected, warrior, warrior.Position + warrior.Facing, 0f);
        }

        private void Strike(Mage warrior)
        {
            WarriorStance stance = warrior.Warrior;
            WeaponMove move = stance.Move;
            WeaponMoveSettings numbers = move.Settings;
            Vector2 facing = warrior.Facing;
            FindHits(numbers, warrior.Position, facing);
            Vector2 centre = warrior.Position + facing * (numbers.shape == WeaponShape.Arc ? numbers.reach * 0.5f : numbers.ahead);
            Add(BattleEventKind.WeaponLanded, warrior, centre, numbers.reach);
            bool isPriest = warrior.Has(Talent.Priest) && move.Weapon == WeaponKind.Hammer;
            if (isPriest)
            {
                spells.Leave(new SpellZone
                {
                    Kind = ZoneKind.HealingCircle, OwnerSlot = warrior.Slot, Position = centre, Radius = numbers.reach,
                    RemainingSeconds = talents.circleSeconds, HealPerSecond = talents.circleHeal, SpeedShare = 1f
                });
            }
            if (hits.Count == 0)
            {
                return;
            }
            float damage = numbers.damage * warrior.DamageShare * (isPriest ? talents.circleHammerShare : 1f);
            float push = numbers.push;
            Element? charge = stance.Charge;
            bool hasFinished = false;
            if (charge.HasValue)
            {
                damage *= settings.Charge.power;
                push = charge == Element.Water ? Mathf.Max(push, settings.Charge.waterPush)
                    : charge == Element.Earth ? Mathf.Max(push, settings.Charge.earthPush) : push;
                stance.UseHit();
                hasFinished = spells.TryFinishMarks(stance.ChargeSpell, warrior, hits);
            }
            else if (stance.HasLight)
            {
                damage *= settings.Charge.power;
                stance.UseLight();
                spells.HealByMarks(warrior, hits);
            }
            if (!hasFinished && move.Weapon == WeaponKind.Chain)
            {
                TakeMark(warrior);
            }
            foreach (int index in hits)
            {
                Hit(index, warrior.Position, numbers.pullTo, push, damage);
            }
            if (charge.HasValue)
            {
                AddMagic(warrior, charge.Value, damage);
            }
        }

        private void FindHits(in WeaponMoveSettings move, Vector2 from, Vector2 facing)
        {
            hits.Clear();
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                ref readonly Enemy enemy = ref crowd.Enemies[i];
                if (enemy.IsAlive && WeaponRules.Covers(move, from, facing, enemy) && arena.CanSee(from, enemy.Position))
                {
                    hits.Add(i);
                }
            }
        }

        private void Hit(int index, Vector2 from, float pullTo, float push, float damage)
        {
            if (!crowd.Enemies[index].IsAlive)
            {
                return;
            }
            if (pullTo > 0f)
            {
                crowd.PullTo(index, from, pullTo);
            }
            else if (push > 0f)
            {
                crowd.PushAway(index, from, push);
            }
            crowd.Hurt(index, damage);
        }

        /// <summary>The chain brings a friend's element home from the first enemy it reaches.</summary>
        private void TakeMark(Mage warrior)
        {
            int first = NearestHit(warrior.Position);
            ElementMark mark = crowd.Enemies[first].Mark;
            if (!mark.IsActive || mark.OwnerSlot == warrior.Slot)
            {
                return;
            }
            crowd.UseUpMark(first);
            Fill(warrior, RecipeRules.Single(mark.Element));
        }

        private void AddMagic(Mage warrior, Element element, float damage)
        {
            Vector2 place = crowd.Enemies[NearestHit(warrior.Position)].Position;
            switch (element)
            {
                case Element.Fire:
                    spells.Leave(new SpellZone
                    {
                        Kind = ZoneKind.Magma,
                        OwnerSlot = warrior.Slot,
                        Position = place,
                        Radius = settings.Charge.fireRadius,
                        RemainingSeconds = settings.Charge.fireSeconds,
                        DamagePerSecond = settings.Charge.fireDamagePerSecond,
                        SpeedShare = 1f
                    });
                    break;
                case Element.Storm:
                    Jump(warrior, place, damage * settings.Charge.stormShare);
                    break;
                case Element.Earth:
                    warrior.Warrior.Toughen();
                    break;
            }
        }

        private void Jump(Mage warrior, Vector2 from, float damage)
        {
            for (int jump = 0; jump < settings.Charge.stormJumps; jump++)
            {
                int next = -1;
                float best = settings.Charge.stormRange;
                for (int i = 0; i < EnemyCrowd.Capacity; i++)
                {
                    float distance = (crowd.Enemies[i].Position - from).magnitude;
                    if (crowd.Enemies[i].IsAlive && distance < best && !hits.Contains(i))
                    {
                        best = distance;
                        next = i;
                    }
                }
                if (next < 0)
                {
                    return;
                }
                Vector2 to = crowd.Enemies[next].Position;
                events.Add(new BattleEvent
                {
                    Kind = BattleEventKind.ChainJump, Spell = SpellKind.ChainLightning, Slot = warrior.Slot, From = from, To = to
                });
                hits.Add(next);
                crowd.Hurt(next, damage);
                from = to;
            }
        }

        private int NearestHit(Vector2 from)
        {
            int nearest = hits[0];
            foreach (int index in hits)
            {
                if ((crowd.Enemies[index].Position - from).sqrMagnitude < (crowd.Enemies[nearest].Position - from).sqrMagnitude)
                {
                    nearest = index;
                }
            }
            return nearest;
        }

        private void PullAll(Vector2 centre, float reach, float pullTo)
        {
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                ref readonly Enemy enemy = ref crowd.Enemies[i];
                if (enemy.IsAlive && (enemy.Position - centre).magnitude <= reach + enemy.Radius && arena.CanSee(centre, enemy.Position))
                {
                    crowd.PullTo(i, centre, pullTo);
                }
            }
        }

        private void Add(BattleEventKind kind, Mage warrior, Vector2 to, float radius)
        {
            WeaponMove move = warrior.Warrior.Move;
            events.Add(new BattleEvent
            {
                Kind = kind,
                Slot = warrior.Slot,
                From = warrior.Position,
                To = to,
                Radius = radius,
                Weapon = move.Weapon,
                IsAround = move.IsAround,
                IsHeavy = move.IsHeavy,
                Charge = warrior.Warrior.Charge
            });
        }

        private static float DistanceToPath(in SpellFlight flight, Vector2 point)
        {
            Vector2 path = flight.Position - flight.PreviousPosition;
            float share = path.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - flight.PreviousPosition, path) / path.sqrMagnitude) : 0f;
            return Vector2.Distance(flight.PreviousPosition + path * share, point);
        }
    }
}
