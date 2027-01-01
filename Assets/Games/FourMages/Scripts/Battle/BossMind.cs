using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The boss walks at the nearest mage and has three attacks: a slam in front of it, bones that fall on every
    /// mage, and a call for skeletons when it has lost a part of its health.
    /// </summary>
    public sealed class BossMind
    {
        private const float ExtraSpread = 7f;

        private readonly EnemySettings settings;
        private readonly BossSettings attacks;
        private readonly Arena arena;
        private readonly ThreatField threats;
        private readonly Action<int> call;
        private readonly System.Random random;
        private int generation = -1;
        private int slams;
        private int calls;

        /// <param name="call">Brings so many skeletons.</param>
        public BossMind(
            in EnemySettings settings, Arena arena, ThreatField threats, Action<int> call, System.Random random)
        {
            this.settings = settings;
            attacks = settings.BossAttacks;
            this.arena = arena;
            this.threats = threats;
            this.call = call;
            this.random = random;
        }

        /// <summary>Starts an attack when it is time. Returns where the boss wants to walk, as a direction.</summary>
        public Vector2 Think(ref Enemy boss, EnemyId id, Mage target, Mage[] mages)
        {
            if (generation != boss.Generation)
            {
                generation = boss.Generation;
                slams = 0;
                calls = 0;
            }
            Vector2 toTarget = target.Position - boss.Position;
            bool isNear = toTarget.magnitude <= attacks.slamDistance;
            if (boss.AttackWaitSeconds > 0f)
            {
                return isNear ? Vector2.zero : toTarget.normalized;
            }
            boss.AimDirection = toTarget.normalized;
            if (boss.Health < settings.Boss.health * (1f - (calls + 1f) / (attacks.calls + 1f)) && calls < attacks.calls)
            {
                calls++;
                boss.Act = EnemyAct.Call;
                boss.WarningSeconds = attacks.callSeconds;
                call(attacks.called);
            }
            else if (isNear && slams < attacks.slamsBeforeRain)
            {
                Slam(ref boss, id);
            }
            else
            {
                Rain(ref boss, mages);
            }
            return Vector2.zero;
        }

        private void Slam(ref Enemy boss, EnemyId id)
        {
            slams++;
            boss.Act = EnemyAct.Strike;
            boss.WarningSeconds = settings.Boss.warningSeconds;
            threats.Add(new Threat
            {
                Shape = ThreatShape.Cone,
                Kind = EnemyKind.Boss,
                Place = boss.Position,
                Direction = boss.AimDirection,
                Reach = attacks.slamReach,
                Width = attacks.slamAngle,
                TotalSeconds = settings.Boss.warningSeconds,
                Damage = settings.Boss.damage,
                Owner = id,
                HasOwner = true
            });
        }

        private void Rain(ref Enemy boss, Mage[] mages)
        {
            slams = 0;
            boss.Act = EnemyAct.Call;
            boss.WarningSeconds = attacks.rainSeconds;
            foreach (Mage mage in mages)
            {
                if (!mage.IsDown)
                {
                    DropBones(mage.Position);
                }
            }
            for (int i = 0; i < attacks.rainExtra; i++)
            {
                Mage beside = mages[random.Next(mages.Length)];
                DropBones(arena.KeepInside(beside.Position + new Vector2(Between(-1f, 1f), Between(-1f, 1f)) * ExtraSpread, 0f));
            }
        }

        private void DropBones(Vector2 place)
        {
            threats.Add(new Threat
            {
                Shape = ThreatShape.Circle,
                Kind = EnemyKind.Boss,
                Place = place,
                Reach = attacks.rainRadius,
                TotalSeconds = attacks.rainSeconds,
                Damage = attacks.rainDamage
            });
        }

        private float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
    }
}
