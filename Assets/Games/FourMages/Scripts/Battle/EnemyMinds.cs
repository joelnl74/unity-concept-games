using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What the enemies do that fight in another way than walking up to a mage: archer, bomber and boss.</summary>
    public sealed class EnemyMinds
    {
        private readonly EnemySettings settings;
        private readonly Arena arena;
        private readonly EnemyCrowd crowd;
        private readonly ThreatField threats;
        private readonly BossMind boss;

        public EnemyMinds(
            in EnemySettings settings, Arena arena, EnemyCrowd crowd, ThreatField threats, System.Action<int> call, System.Random random)
        {
            this.settings = settings;
            this.arena = arena;
            this.crowd = crowd;
            this.threats = threats;
            boss = new BossMind(settings, arena, threats, call, random);
        }

        /// <summary>Starts an attack when it is time. Returns where the enemy wants to walk, as a direction.</summary>
        public Vector2 Think(ref Enemy enemy, EnemyId id, Mage[] mages)
        {
            Mage target = mages[enemy.TargetSlot];
            switch (enemy.Kind)
            {
                case EnemyKind.Archer:
                    return ThinkArcher(ref enemy, id, target);
                case EnemyKind.Bomber:
                    return ThinkBomber(ref enemy, id, target);
                default:
                    return boss.Think(ref enemy, id, target, mages);
            }
        }

        private Vector2 ThinkArcher(ref Enemy enemy, EnemyId id, Mage target)
        {
            Vector2 toTarget = target.Position - enemy.Position;
            float distance = toTarget.magnitude;
            Vector2 direction = toTarget.normalized;
            bool isNear = distance <= settings.Bow.aimDistance;
            if (!isNear || arena.ReachOf(enemy.Position, direction, distance) < distance)
            {
                return direction;
            }
            if (enemy.AttackWaitSeconds <= 0f && crowd.CountWarning(EnemyKind.Archer) < settings.Bow.atOnce)
            {
                Aim(ref enemy, direction);
                threats.Add(new Threat
                {
                    Shape = ThreatShape.Lane,
                    Kind = EnemyKind.Archer,
                    Place = enemy.Position,
                    Direction = direction,
                    Reach = arena.ReachOf(enemy.Position, direction, settings.Bow.arrowRange),
                    Width = settings.Bow.laneWidth,
                    TotalSeconds = settings.Archer.warningSeconds,
                    Damage = settings.Archer.damage,
                    Owner = id,
                    HasOwner = true
                });
                return Vector2.zero;
            }
            return distance < settings.Bow.tooClose ? -direction : Vector2.zero;
        }

        private Vector2 ThinkBomber(ref Enemy enemy, EnemyId id, Mage target)
        {
            Vector2 toTarget = target.Position - enemy.Position;
            if (toTarget.magnitude > settings.Bomb.lightDistance || !arena.CanSee(enemy.Position, target.Position))
            {
                return toTarget.normalized;
            }
            Aim(ref enemy, toTarget.normalized);
            threats.Add(new Threat
            {
                Shape = ThreatShape.Circle,
                Kind = EnemyKind.Bomber,
                Place = enemy.Position,
                Reach = settings.Bomb.radius,
                TotalSeconds = settings.Bomber.warningSeconds,
                Damage = settings.Bomber.damage,
                EnemyDamage = settings.Bomb.enemyDamage,
                Owner = id,
                HasOwner = true
            });
            return Vector2.zero;
        }

        private void Aim(ref Enemy enemy, Vector2 direction)
        {
            enemy.WarningSeconds = settings.Of(enemy.Kind).warningSeconds;
            enemy.AimDirection = direction;
            enemy.Act = EnemyAct.Strike;
        }
    }
}
