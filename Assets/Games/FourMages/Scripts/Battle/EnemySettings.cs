namespace ConceptGames.FourMages
{
    /// <summary>The numbers of the skeletons and the training dummies, as the rules use them.</summary>
    public struct EnemySettings
    {
        public EnemyKindSettings Skeleton;
        public EnemyKindSettings Runner;
        public EnemyKindSettings Brute;
        public EnemyKindSettings Archer;
        public EnemyKindSettings Bomber;
        public EnemyKindSettings Boss;
        public BowSettings Bow;
        public BombSettings Bomb;
        public BossSettings BossAttacks;
        /// <summary>How much room skeletons leave between each other. 1 is none.</summary>
        public float Spacing;
        /// <summary>Free floor between a hero and the skeletons around it, metres. They stand around it, not inside.</summary>
        public float RoomAroundHero;
        public float DummyHealth;
        public float SpeedSpread;
        public float Reach;
        public float AttackWaitSeconds;
        public float PushFadePerSecond;
        public float StaggerSpeed;
        public int AttackersPerMage;

        /// <summary>From the end of an attack to the next warning, seconds.</summary>
        public float WaitOf(EnemyKind kind)
        {
            return kind switch
            {
                EnemyKind.Archer => Bow.waitSeconds,
                EnemyKind.Boss => BossAttacks.waitSeconds,
                _ => AttackWaitSeconds
            };
        }

        /// <summary>A dummy has the body of a skeleton.</summary>
        public EnemyKindSettings Of(EnemyKind kind)
        {
            return kind switch
            {
                EnemyKind.Runner => Runner,
                EnemyKind.Brute => Brute,
                EnemyKind.Archer => Archer,
                EnemyKind.Bomber => Bomber,
                EnemyKind.Boss => Boss,
                _ => Skeleton
            };
        }
    }
}
