using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Owns every skeleton and dummy: walking, keeping apart, being pushed, marks and attacks.</summary>
    public sealed class EnemyCrowd
    {
        public const int Capacity = 160;

        private const float HurtFlashSeconds = 0.1f;
        private const float ComingShare = 0.9f;

        /// <summary>How long the weapon stays down after an attack.</summary>
        public const float StrikeSeconds = 0.35f;

        private readonly EnemySettings settings;
        private readonly Arena arena;
        private readonly BattleScore score;
        private readonly System.Random random;
        private readonly Enemy[] enemies = new Enemy[Capacity];
        private readonly int[] attackers = new int[Battle.PartySize];
        private EnemyMinds minds;
        private PartyPaths paths;

        public EnemyCrowd(in EnemySettings settings, Arena arena, BattleScore score, System.Random random)
        {
            this.settings = settings;
            this.arena = arena;
            this.score = score;
            this.random = random;
        }

        /// <summary>A mage was hit. The fight turns it into an event.</summary>
        public event Action<Mage> MageHit;

        /// <summary>An enemy was beaten. Its place in the array still holds what it was.</summary>
        public event Action<int> Died;

        /// <summary>Read it, never write to it. Places with IsAlive off are empty.</summary>
        public Enemy[] Enemies => enemies;
        public int SkeletonCount { get; private set; }

        /// <summary>Called once: the minds need the crowd, and the crowd needs them.</summary>
        public void Use(EnemyMinds enemyMinds) => minds = enemyMinds;

        /// <summary>Only on a dungeon floor. Without it everybody walks straight.</summary>
        public void Use(PartyPaths partyPaths) => paths = partyPaths;

        public EnemyId IdOf(int index) => new EnemyId(index, enemies[index].Generation);

        public bool TrySpawn(Vector2 position, EnemyKind kind)
        {
            EnemyKindSettings body = settings.Of(kind);
            bool isDummy = kind == EnemyKind.Dummy;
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
                    Kind = kind,
                    Radius = body.radius,
                    Position = arena.KeepInside(position, body.radius),
                    PreviousPosition = arena.KeepInside(position, body.radius),
                    Health = isDummy ? settings.DummyHealth : body.health,
                    Speed = body.speed * (1f + spread),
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

        /// <summary>Everybody who still stands falls.</summary>
        public void BeatAll()
        {
            for (int i = 0; i < Capacity; i++)
            {
                Hurt(i, float.MaxValue);
            }
        }

        /// <summary>It is gone by its own doing, so it does not count as beaten.</summary>
        public void Remove(int index)
        {
            enemies[index].IsAlive = false;
            SkeletonCount--;
        }

        /// <summary>Puts it somewhere else at once.</summary>
        public void Place(int index, Vector2 position)
        {
            enemies[index].Position = position;
            enemies[index].PreviousPosition = position;
            enemies[index].PushVelocity = Vector2.zero;
        }

        /// <summary>How many of this kind are about to land an attack.</summary>
        public int CountWarning(EnemyKind kind)
        {
            int count = 0;
            for (int i = 0; i < Capacity; i++)
            {
                count += enemies[i].IsAlive && enemies[i].Kind == kind && enemies[i].WarningSeconds > 0f ? 1 : 0;
            }
            return count;
        }

        /// <summary>Index of the boss, or -1.</summary>
        public int FindBoss()
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (enemies[i].IsAlive && enemies[i].Kind == EnemyKind.Boss)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>Index of the closest enemy whose body is within reach, or -1.</summary>
        public int FindNearest(Vector2 point, float reach)
        {
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < Capacity; i++)
            {
                if (!enemies[i].IsAlive)
                {
                    continue;
                }
                float distance = (enemies[i].Position - point).magnitude - enemies[i].Radius;
                if (distance <= reach && distance < best)
                {
                    best = distance;
                    nearest = i;
                }
            }
            return nearest;
        }

        public void StandStill()
        {
            for (int i = 0; i < Capacity; i++)
            {
                enemies[i].PreviousPosition = enemies[i].Position;
            }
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
            Died?.Invoke(index);
            return true;
        }

        /// <summary>Takes it along at this speed, as long as it is called in every step.</summary>
        public void Carry(int index, Vector2 velocity) => SetPush(index, velocity);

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

        /// <summary>Until this far from the middle. Whoever is closer stays there.</summary>
        public void PullTo(int index, Vector2 centre, float distance)
        {
            Vector2 away = enemies[index].Position - centre;
            float tooFar = away.magnitude - distance;
            if (tooFar > 0f)
            {
                SetPush(index, -away.normalized * (tooFar * settings.PushFadePerSecond));
            }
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

        public void UseUpMark(int index)
        {
            // Whose mark it was stays known until the next step
            enemies[index].Mark.RemainingSeconds = 0f;
            enemies[index].HasJustUsedMark = true;
        }

        public void SetChain(int index, int chainId) => enemies[index].ChainId = chainId;

        /// <summary>The slowest floor wins. It counts for one step only.</summary>
        public void SlowDown(int index, float speedShare)
        {
            enemies[index].SpeedShare = Mathf.Min(enemies[index].SpeedShare, speedShare);
        }

        public void Tick(Mage[] mages, float deltaSeconds)
        {
            CountAttackers();
            for (int i = 0; i < Capacity; i++)
            {
                ref Enemy enemy = ref enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }
                enemy.PreviousPosition = enemy.Position;
                enemy.HurtSeconds -= deltaSeconds;
                enemy.StrikeSeconds -= deltaSeconds;
                TickMark(ref enemy, mages, deltaSeconds);
                if (!enemy.IsDummy)
                {
                    TickSkeleton(ref enemy, IdOf(i), mages, deltaSeconds);
                }
                enemy.SpeedShare = 1f;
                enemy.HasJustUsedMark = false;
            }
            KeepApart(mages);
        }

        private void SetPush(int index, Vector2 velocity)
        {
            if (enemies[index].IsDummy)
            {
                return;
            }
            velocity *= settings.Of(enemies[index].Kind).pushShare;
            enemies[index].PushVelocity = velocity;
            if (velocity.sqrMagnitude > settings.StaggerSpeed * settings.StaggerSpeed)
            {
                enemies[index].WarningSeconds = 0f;
            }
        }

        private void CountAttackers()
        {
            System.Array.Clear(attackers, 0, attackers.Length);
            foreach (Enemy enemy in enemies)
            {
                if (enemy.IsAlive && enemy.IsWalker && enemy.WarningSeconds > 0f)
                {
                    attackers[enemy.TargetSlot]++;
                }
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

        private void TickSkeleton(ref Enemy enemy, EnemyId id, Mage[] mages, float deltaSeconds)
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
                Vector2 wanted = Think(ref enemy, id, mages);
                Vector2 direction = FindWay(enemy, wanted, mages);
                velocity += arena.WalkAround(enemy.Position, direction, enemy.Radius) * (enemy.Speed * enemy.SpeedShare);
            }
            Push(ref enemy, enemy.Position + velocity * deltaSeconds);
        }

        /// <summary>Whoever wants to walk to its mage takes the way around the walls.</summary>
        private Vector2 FindWay(in Enemy enemy, Vector2 wanted, Mage[] mages)
        {
            if (paths == null || enemy.TargetSlot < 0 || wanted == Vector2.zero)
            {
                return wanted;
            }
            Vector2 toTarget = mages[enemy.TargetSlot].Position - enemy.Position;
            bool isComing = Vector2.Dot(wanted, toTarget.normalized) > ComingShare;
            return isComing ? paths.DirectionTo(enemy.TargetSlot, enemy.Position, enemy.Radius, false) : wanted;
        }

        /// <summary>Starts an attack when it can. Returns where it wants to walk.</summary>
        private Vector2 Think(ref Enemy enemy, EnemyId id, Mage[] mages)
        {
            enemy.TargetSlot = FindTarget(enemy, mages);
            if (enemy.TargetSlot < 0)
            {
                return Vector2.zero;
            }
            if (!enemy.IsWalker)
            {
                return minds.Think(ref enemy, id, mages);
            }
            Vector2 toTarget = mages[enemy.TargetSlot].Position - enemy.Position;
            if (toTarget.magnitude > AttackDistance(enemy))
            {
                return toTarget.normalized;
            }
            if (enemy.AttackWaitSeconds <= 0f && attackers[enemy.TargetSlot] < AttackersOf(mages[enemy.TargetSlot]))
            {
                enemy.WarningSeconds = settings.Of(enemy.Kind).warningSeconds;
                attackers[enemy.TargetSlot]++;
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
            enemy.AttackWaitSeconds = settings.WaitOf(enemy.Kind);
            enemy.StrikeSeconds = StrikeSeconds;
            if (!enemy.IsWalker)
            {
                // Its attack has a place on the floor and lands by itself
                return;
            }
            Mage target = mages[enemy.TargetSlot];
            bool isInReach = (target.Position - enemy.Position).magnitude <= AttackDistance(enemy) + settings.Reach * 0.5f;
            if (isInReach && target.TryHurt(settings.Of(enemy.Kind).damage, enemy.Position))
            {
                MageHit?.Invoke(target);
            }
        }

        private int AttackersOf(Mage mage)
        {
            return mage.IsGuarding ? Mathf.Max(settings.AttackersPerMage, mage.Warrior.Guard.attackers) : settings.AttackersPerMage;
        }

        /// <summary>The closest one. A raised shield draws the walkers around it.</summary>
        private static int FindTarget(in Enemy enemy, Mage[] mages)
        {
            int nearest = -1;
            float best = float.MaxValue;
            foreach (Mage mage in mages)
            {
                float distance = (mage.Position - enemy.Position).sqrMagnitude;
                if (enemy.IsWalker && mage.IsGuarding && distance <= mage.Warrior.Guard.tauntReach * mage.Warrior.Guard.tauntReach)
                {
                    distance = 0f;
                }
                if (!mage.IsDown && !mage.IsHidden && distance < best)
                {
                    best = distance;
                    nearest = mage.Slot;
                }
            }
            return nearest;
        }

        // Both bodies and the reach. A mage is about as wide as a skeleton.
        private float AttackDistance(in Enemy enemy) => enemy.Radius + settings.Skeleton.radius + settings.Reach;

        private void KeepApart(Mage[] mages)
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (!enemies[i].IsAlive)
                {
                    continue;
                }
                for (int j = i + 1; j < Capacity; j++)
                {
                    Separate(ref enemies[i], ref enemies[j]);
                }
                foreach (Mage mage in mages)
                {
                    StayOutOf(ref enemies[i], mage);
                }
            }
        }

        private void Separate(ref Enemy first, ref Enemy second)
        {
            if (!second.IsAlive)
            {
                return;
            }
            float apart = (first.Radius + second.Radius) * Mathf.Max(1f, settings.Spacing);
            Vector2 between = second.Position - first.Position;
            float squared = between.sqrMagnitude;
            if (squared >= apart * apart)
            {
                return;
            }
            float distance = Mathf.Sqrt(squared);
            Vector2 direction = distance > 0.001f ? between / distance : Vector2.right;
            // The bigger one hardly moves aside
            float share = second.Radius / (first.Radius + second.Radius);
            Vector2 correction = direction * (apart - distance);
            if (!first.IsDummy)
            {
                Push(ref first, first.Position - correction * share);
            }
            if (!second.IsDummy)
            {
                Push(ref second, second.Position + correction * (1f - share));
            }
        }

        private void StayOutOf(ref Enemy enemy, Mage mage)
        {
            float apart = enemy.Radius + settings.Skeleton.radius + (enemy.Kind == EnemyKind.Boss ? 0f : settings.RoomAroundHero);
            Vector2 away = enemy.Position - mage.Position;
            if (mage.IsDown || enemy.IsDummy || away.sqrMagnitude >= apart * apart)
            {
                return;
            }
            Vector2 direction = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up;
            Push(ref enemy, mage.Position + direction * apart);
        }

        private void Push(ref Enemy enemy, Vector2 goal)
        {
            enemy.Position = arena.Push(enemy.Position, goal, enemy.Radius, false, enemy.Kind == EnemyKind.Boss);
        }
    }
}
