using System;
using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Owns every attack that has a place on the floor, from the warning until it lands, and the arrows.</summary>
    public sealed class ThreatField
    {
        private const int ThreatCapacity = 48;
        private const int ArrowCapacity = 32;
        private const float ChainSeconds = 0.12f;
        private const float HitRadius = 0.4f;

        private readonly EnemySettings settings;
        private readonly Arena arena;
        private readonly EnemyCrowd crowd;
        private readonly List<BattleEvent> events;
        private readonly Threat[] threats = new Threat[ThreatCapacity];
        private SpellField spells;
        private readonly ArrowFlight[] arrows = new ArrowFlight[ArrowCapacity];

        public ThreatField(in EnemySettings settings, Arena arena, EnemyCrowd crowd, List<BattleEvent> events)
        {
            this.settings = settings;
            this.arena = arena;
            this.crowd = crowd;
            this.events = events;
        }

        /// <summary>Called once: a ring of stone stops arrows.</summary>
        public void Use(SpellField spellField) => spells = spellField;

        /// <summary>A mage was hit. The fight turns it into an event.</summary>
        public event Action<Mage> MageHit;

        /// <summary>Read it, never write to it.</summary>
        public Threat[] Threats => threats;

        /// <summary>Read it, never write to it.</summary>
        public ArrowFlight[] Arrows => arrows;

        public void Add(Threat threat)
        {
            threat.IsActive = true;
            threat.RemainingSeconds = threat.TotalSeconds;
            for (int i = 0; i < ThreatCapacity; i++)
            {
                if (!threats[i].IsActive)
                {
                    threats[i] = threat;
                    return;
                }
            }
        }

        /// <summary>A bomber that is beaten takes the enemies beside it along, and never a mage.</summary>
        public void BlowUp(Vector2 place)
        {
            Add(new Threat
            {
                Shape = ThreatShape.Circle,
                Kind = EnemyKind.Bomber,
                Place = place,
                Reach = settings.Bomb.radius,
                TotalSeconds = ChainSeconds,
                EnemyDamage = settings.Bomb.enemyDamage,
                IsHarmless = true
            });
        }

        public void Clear()
        {
            Array.Clear(threats, 0, threats.Length);
            Array.Clear(arrows, 0, arrows.Length);
        }

        /// <summary>Call it before the crowd moves, so that an attack lands before its owner is done with it.</summary>
        public void Tick(Mage[] mages, float deltaSeconds)
        {
            for (int i = 0; i < ThreatCapacity; i++)
            {
                if (threats[i].IsActive)
                {
                    TickThreat(ref threats[i], mages, deltaSeconds);
                }
            }
            for (int i = 0; i < ArrowCapacity; i++)
            {
                if (arrows[i].IsActive)
                {
                    TickArrow(ref arrows[i], mages, deltaSeconds);
                }
            }
        }

        private void TickThreat(ref Threat threat, Mage[] mages, float deltaSeconds)
        {
            if (threat.HasOwner && !IsStillAttacking(threat.Owner))
            {
                threat.IsActive = false;
                return;
            }
            threat.RemainingSeconds -= deltaSeconds;
            if (threat.RemainingSeconds > 0f)
            {
                return;
            }
            threat.IsActive = false;
            if (threat.Shape == ThreatShape.Lane)
            {
                Shoot(threat);
                return;
            }
            Land(threat, mages);
        }

        private bool IsStillAttacking(EnemyId owner)
        {
            return owner.IsAlive(crowd.Enemies) && crowd.Enemies[owner.Index].WarningSeconds > 0f;
        }

        private void Land(in Threat threat, Mage[] mages)
        {
            events.Add(new BattleEvent
            {
                Kind = BattleEventKind.ThreatLanded,
                Enemy = threat.Kind,
                From = threat.Place,
                To = threat.Shape == ThreatShape.Cone ? threat.Place + threat.Direction * (threat.Reach * 0.6f) : threat.Place,
                Radius = threat.Reach
            });
            foreach (Mage mage in mages)
            {
                if (!threat.IsHarmless && threat.Covers(mage.Position, 0f))
                {
                    Hurt(mage, threat.Damage, threat.Place);
                }
            }
            if (threat.HasOwner && threat.Kind == EnemyKind.Bomber)
            {
                crowd.Remove(threat.Owner.Index);
                events.Add(new BattleEvent { Kind = BattleEventKind.EnemyDied, Enemy = threat.Kind, To = threat.Place });
            }
            if (threat.EnemyDamage > 0f)
            {
                HurtEnemies(threat);
            }
        }

        private void HurtEnemies(in Threat threat)
        {
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                if (crowd.Enemies[i].IsAlive && threat.Covers(crowd.Enemies[i].Position, crowd.Enemies[i].Radius))
                {
                    crowd.PushAway(i, threat.Place, settings.Bomb.push);
                    crowd.Hurt(i, threat.EnemyDamage);
                }
            }
        }

        private void Shoot(in Threat lane)
        {
            events.Add(new BattleEvent { Kind = BattleEventKind.ArrowShot, From = lane.Place, To = lane.Place });
            for (int i = 0; i < ArrowCapacity; i++)
            {
                if (!arrows[i].IsActive)
                {
                    arrows[i] = new ArrowFlight
                    {
                        IsActive = true,
                        Position = lane.Place,
                        PreviousPosition = lane.Place,
                        Velocity = lane.Direction * settings.Bow.arrowSpeed,
                        RemainingMetres = lane.Reach,
                        Damage = lane.Damage
                    };
                    return;
                }
            }
        }

        private void TickArrow(ref ArrowFlight arrow, Mage[] mages, float deltaSeconds)
        {
            Vector2 step = arrow.Velocity * deltaSeconds;
            arrow.PreviousPosition = arrow.Position;
            arrow.Position += step;
            arrow.RemainingMetres -= step.magnitude;
            if (arrow.IsReturned)
            {
                TickReturned(ref arrow);
                return;
            }
            if (spells.StopsArrow(arrow.Position))
            {
                arrow.IsActive = false;
                return;
            }
            foreach (Mage mage in mages)
            {
                if (mage.IsDown || DistanceToPath(arrow, mage.Position) >= HitRadius)
                {
                    continue;
                }
                if (mage.Covers(mage.Position - arrow.Velocity))
                {
                    SendBack(ref arrow, mage);
                    return;
                }
                if (Hurt(mage, arrow.Damage, mage.Position - arrow.Velocity))
                {
                    arrow.IsActive = false;
                    return;
                }
            }
            arrow.IsActive = arrow.RemainingMetres > 0f && !arena.IsBlocked(arrow.Position);
        }

        private void SendBack(ref ArrowFlight arrow, Mage mage)
        {
            mage.Warrior.OnBlocked();
            arrow.Velocity = -arrow.Velocity;
            arrow.Position = mage.Position;
            arrow.PreviousPosition = mage.Position;
            arrow.RemainingMetres = settings.Bow.arrowRange;
            arrow.Damage = mage.Warrior.Guard.arrowDamage;
            arrow.IsReturned = true;
            events.Add(new BattleEvent { Kind = BattleEventKind.Blocked, Slot = mage.Slot, From = mage.Position, To = mage.Position });
        }

        private void TickReturned(ref ArrowFlight arrow)
        {
            int hit = crowd.FindNearest(arrow.Position, HitRadius * 0.5f);
            if (hit >= 0)
            {
                crowd.Hurt(hit, arrow.Damage);
            }
            arrow.IsActive = hit < 0 && arrow.RemainingMetres > 0f && !arena.IsBlocked(arrow.Position);
        }

        private bool Hurt(Mage mage, float damage, Vector2 from)
        {
            bool isHit = mage.TryHurt(damage, from);
            if (isHit)
            {
                MageHit?.Invoke(mage);
            }
            return isHit;
        }

        private static float DistanceToPath(in ArrowFlight arrow, Vector2 point)
        {
            Vector2 path = arrow.Position - arrow.PreviousPosition;
            float share = Mathf.Clamp01(Vector2.Dot(point - arrow.PreviousPosition, path) / path.sqrMagnitude);
            return Vector2.Distance(arrow.PreviousPosition + path * share, point);
        }
    }
}
