namespace ConceptGames.FourMages
{
    /// <summary>The numbers of the skeletons and the training dummies, as the rules use them.</summary>
    public struct EnemySettings
    {
        public EnemyKindSettings Skeleton;
        public EnemyKindSettings Runner;
        public EnemyKindSettings Brute;
        public float DummyHealth;
        public float SpeedSpread;
        public float Reach;
        public float AttackWaitSeconds;
        public float PushFadePerSecond;
        public float StaggerSpeed;
        public int AttackersPerMage;

        /// <summary>A dummy has the body of a skeleton.</summary>
        public EnemyKindSettings Of(EnemyKind kind)
        {
            return kind switch
            {
                EnemyKind.Runner => Runner,
                EnemyKind.Brute => Brute,
                _ => Skeleton
            };
        }
    }
}
