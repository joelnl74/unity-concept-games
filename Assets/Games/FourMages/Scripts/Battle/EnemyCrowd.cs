using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Owns every skeleton and dummy: walking, keeping apart, being pushed, marks and attacks.</summary>
    public sealed class EnemyCrowd
    {
        public const int Capacity = 160;

        private const float HurtFlashSeconds = 0.1f;

        private readonly EnemySettings settings;
        private readonly Vector2 arenaHalfSize;
        private readonly BattleScore score;
        private readonly System.Random random;
        private readonly Enemy[] enemies = new Enemy[Capacity];

        public EnemyCrowd(in EnemySettings settings, Vector2 arenaHalfSize, BattleScore score, System.Random random)
        {
            this.settings = settings;
            this.arenaHalfSize = arenaHalfSize;
            this.score = score;
            this.random = random;
        }

        /// <summary>A mage was hit. The fight turns it into an event.</summary>
        public event Action<Mage> MageHit;

        /// <summary>Read it, never write to it. Places with IsAlive off are empty.</summary>
        public Enemy[] Enemies => enemies;
        public int SkeletonCount { get; private set; }
        public float Radius => settings.Radius;

        public EnemyId IdOf(int index) => new EnemyId(index, enemies[index].Generation);

        public bool TrySpawn(Vector2 position, bool isDummy)
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (enemies[i].IsAlive)
                {
                    continue;
                }
                float spread = ((float)random.NextDouble() * 2f - 1f) * settings.SpeedSpread;
                enemies[i] = new Enemy
                {
                    IsAlive = true,
                    IsDummy = isDummy,
                    Position = position,
                    PreviousPosition = position,
                    Health = isDummy ? settings.DummyHealth : settings.SkeletonHealth,
                    Speed = settings.Speed * (1f + spread),
                    SpeedShare = 1f,
                    TargetSlot = -1,
                    Generation = enemies[i].Generation + 1
                };
                SkeletonCount += isDummy ? 0 : 1;
                return true;
            }
            return false;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++)
            {
                enemies[i].IsAlive = false;
            }
            SkeletonCount = 0;
        }

        /// <summary>Index of the closest enemy whose body is within reach, or -1.</summary>
        public int FindNearest(Vector2 point, float reach)
        {
            int nearest = -1;
            float best = (reach + settings.Radius) * (reach + settings.Radius);
            for (int i = 0; i < Capacity; i++)
            {
                if (!enemies[i].IsAlive)
                {
                    continue;
                }
                float distance = (enemies[i].Position - point).sqrMagnitude;
                if (distance <= best)
                {
                    best = distance;
                    nearest = i;
                }
            }
            return nearest;
        }

        /// <summary>True when this killed it.</summary>
        public bool Hurt(int index, float damage)
        {
            ref Enemy enemy = ref enemies[index];
            if (damage <= 0f || !enemy.IsAlive)
            {
                return false;
            }
            enemy.Health -= damage;
            enemy.HurtSeconds = HurtFlashSeconds;
            if (enemy.Health > 0f)
            {
                return false;
            }
            if (enemy.IsDummy)
            {
                enemy.Health = settings.DummyHealth;
                return false;
            }
            enemy.IsAlive = false;
            SkeletonCount--;
            score.CountKill();
            return true;
        }

        public void PushAway(int index, Vector2 centre, float speed)
        {
            Vector2 away = enemies[index].Position - centre;
            Vector2 direction = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up;
            SetPush(index, direction * speed);
        }

        /// <summary>A share of 1 brings it all the way to the middle before the push has faded.</summary>
        public void Pull(int index, Vector2 centre, float share)
        {
            SetPush(index, (centre - enemies[index].Position) * (share * settings.PushFadePerSecond));
        }

        public void SetMark(int index, Element element, int ownerSlot, float seconds)
        {
            enemies[index].Mark = new ElementMark
            {
                Element = element,
                OwnerSlot = ownerSlot,
                RemainingSeconds = seconds
            };
        }

        public void ClearMark(int index) => enemies[index].Mark = default;

        public void SetChain(int index, int chainId) => enemies[index].ChainId = chainId;

        /// <summary>The slowest floor wins. It counts for one step only.</summary>
        public void SlowDown(int index, float speedShare)
        {
            enemies[index].SpeedShare = Mathf.Min(enemies[index].SpeedShare, speedShare);
        }

        public void Tick(Mage[] mages, float deltaSeconds)
        {
            for (int i = 0; i < Capacity; i++)
            {
                ref Enemy enemy = ref enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }
                enemy.PreviousPosition = enemy.Position;
                enemy.HurtSeconds -= deltaSeconds;
                TickMark(ref enemy, mages, deltaSeconds);
                if (!enemy.IsDummy)
                {
                    TickSkeleton(ref enemy, mages, deltaSeconds);
                }
                enemy.SpeedShare = 1f;
            }
            KeepApart(mages);
        }

        private void SetPush(int index, Vector2 velocity)
        {
            if (enemies[index].IsDummy)
            {
                return;
            }
            enemies[index].PushVelocity = velocity;
            if (velocity.sqrMagnitude > settings.StaggerSpeed * settings.StaggerSpeed)
            {
                enemies[index].WarningSeconds = 0f;
            }
        }

        private void TickMark(ref Enemy enemy, Mage[] mages, float deltaSeconds)
        {
            if (!enemy.Mark.IsActive)
            {
                return;
            }
            enemy.Mark.RemainingSeconds -= deltaSeconds;
            if (!enemy.Mark.IsActive && !mages[enemy.Mark.OwnerSlot].IsHuman)
            {
                score.CountMissedMark();
            }
        }

        private void TickSkeleton(ref Enemy enemy, Mage[] mages, float deltaSeconds)
        {
            enemy.AttackWaitSeconds -= deltaSeconds;
            Vector2 velocity = enemy.PushVelocity;
            bool isStaggered = velocity.sqrMagnitude > settings.StaggerSpeed * settings.StaggerSpeed;
            enemy.PushVelocity *= Mathf.Max(0f, 1f - settings.PushFadePerSecond * deltaSeconds);
            if (enemy.WarningSeconds > 0f)
            {
                TickAttack(ref enemy, mages, deltaSeconds);
            }
            else if (!isStaggered)
            {
                velocity += Walk(ref enemy, mages);
            }
            enemy.Position = KeepInside(enemy.Position + velocity * deltaSeconds);
        }

        private Vector2 Walk(ref Enemy enemy, Mage[] mages)
        {
            enemy.TargetSlot = FindTarget(enemy.Position, mages);
            if (enemy.TargetSlot < 0)
            {
                return Vector2.zero;
            }
            Vector2 toTarget = mages[enemy.TargetSlot].Position - enemy.Position;
            if (toTarget.magnitude > AttackDistance())
            {
                return toTarget.normalized * (enemy.Speed * enemy.SpeedShare);
            }
            if (enemy.AttackWaitSeconds <= 0f)
            {
                enemy.WarningSeconds = settings.WarningSeconds;
            }
            return Vector2.zero;
        }

        private void TickAttack(ref Enemy enemy, Mage[] mages, float deltaSeconds)
        {
            enemy.WarningSeconds -= deltaSeconds;
            if (enemy.WarningSeconds > 0f)
            {
                return;
            }
            enemy.AttackWaitSeconds = settings.AttackWaitSeconds;
            Mage target = mages[enemy.TargetSlot];
            bool isInReach = (target.Position - enemy.Position).magnitude <= AttackDistance() + settings.Reach * 0.5f;
            if (isInReach && target.TryHurt(settings.Damage))
            {
                MageHit?.Invoke(target);
            }
        }

        private static int FindTarget(Vector2 from, Mage[] mages)
        {
            int nearest = -1;
            float best = float.MaxValue;
            foreach (Mage mage in mages)
            {
                float distance = (mage.Position - from).sqrMagnitude;
                if (!mage.IsDown && !mage.IsHidden && distance < best)
                {
                    best = distance;
                    nearest = mage.Slot;
                }
            }
            return nearest;
        }

        // Both bodies and the reach. A mage is about as wide as a skeleton.
        private float AttackDistance() => settings.Radius * 2f + settings.Reach;

        private void KeepApart(Mage[] mages)
        {
            float apart = settings.Radius * 2f;
            for (int i = 0; i < Capacity; i++)
            {
                if (!enemies[i].IsAlive)
                {
                    continue;
                }
                for (int j = i + 1; j < Capacity; j++)
                {
                    Separate(ref enemies[i], ref enemies[j], apart);
                }
                foreach (Mage mage in mages)
                {
                    StayOutOf(ref enemies[i], mage, apart);
                }
            }
        }

        private void Separate(ref Enemy first, ref Enemy second, float apart)
        {
            if (!second.IsAlive)
            {
                return;
            }
            Vector2 between = second.Position - first.Position;
            float squared = between.sqrMagnitude;
            if (squared >= apart * apart)
            {
                return;
            }
            float distance = Mathf.Sqrt(squared);
            Vector2 direction = distance > 0.001f ? between / distance : Vector2.right;
            Vector2 correction = direction * ((apart - distance) * 0.5f);
            if (!first.IsDummy)
            {
                first.Position = KeepInside(first.Position - correction);
            }
            if (!second.IsDummy)
            {
                second.Position = KeepInside(second.Position + correction);
            }
        }

        private void StayOutOf(ref Enemy enemy, Mage mage, float apart)
        {
            Vector2 away = enemy.Position - mage.Position;
            if (mage.IsDown || enemy.IsDummy || away.sqrMagnitude >= apart * apart)
            {
                return;
            }
            Vector2 direction = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up;
            enemy.Position = KeepInside(mage.Position + direction * apart);
        }

        private Vector2 KeepInside(Vector2 position)
        {
            return new Vector2(
                Mathf.Clamp(position.x, -arenaHalfSize.x, arenaHalfSize.x),
                Mathf.Clamp(position.y, -arenaHalfSize.y, arenaHalfSize.y));
        }
    }
}
