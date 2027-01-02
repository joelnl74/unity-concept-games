using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The skeleton swarm and the training dummies.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Enemies", fileName = "EnemyConfig")]
    public sealed class EnemyConfig : ScriptableObject
    {
        [SerializeField, Min(1f), Tooltip("Health of a skeleton, points.")]
        private float skeletonHealth = 24f;
        [SerializeField, Min(1f), Tooltip("Health of a training dummy, points. An emptied dummy is whole again at once.")]
        private float dummyHealth = 200f;
        [SerializeField, Range(1f, 2f), Tooltip("How much room skeletons leave between each other. 1 is none.")]
        private float spacing = 1.8f;
        [SerializeField, Min(0f), Tooltip("Free floor between a hero and the skeletons around it, metres. Keep it below the reach of an attack.")]
        private float roomAroundHero = 0.4f;
        [SerializeField, Min(0.1f), Tooltip("Body size, metres from the middle.")]
        private float radius = 0.38f;
        [SerializeField, Min(0f), Tooltip("Walking speed, metres per second.")]
        private float speed = 2.4f;
        [SerializeField, Range(0f, 0.5f), Tooltip("How much faster or slower one skeleton can be than another, as a share.")]
        private float speedSpread = 0.2f;

        [Header("Other skeletons")]
        [SerializeField, Tooltip("Fast and weak. They reach you first.")]
        private EnemyKindSettings runner = new EnemyKindSettings
        {
            health = 20f, radius = 0.34f, speed = 6.2f, damage = 6f, warningSeconds = 0.5f, pushShare = 1f
        };
        [SerializeField, Tooltip("Slow and strong. It takes spells that two mages make together.")]
        private EnemyKindSettings brute = new EnemyKindSettings
        {
            health = 320f, radius = 0.7f, speed = 2.2f, damage = 26f, warningSeconds = 0.9f, pushShare = 0.25f
        };

        [SerializeField, Tooltip("Keeps away from you and shoots. Its damage is that of an arrow.")]
        private EnemyKindSettings archer = new EnemyKindSettings
        {
            health = 30f, radius = 0.38f, speed = 2.6f, damage = 14f, warningSeconds = 1f, pushShare = 1f
        };
        [SerializeField]
        private BowSettings bow = new BowSettings
        {
            aimDistance = 10f, tooClose = 5f, arrowSpeed = 17f, arrowRange = 18f, laneWidth = 0.35f, atOnce = 3, waitSeconds = 2.4f
        };
        [SerializeField, Tooltip("Runs at you and blows up. Its damage is that of the blast.")]
        private EnemyKindSettings bomber = new EnemyKindSettings
        {
            health = 34f, radius = 0.4f, speed = 4.4f, damage = 24f, warningSeconds = 1.1f, pushShare = 1f
        };
        [SerializeField]
        private BombSettings bomb = new BombSettings { lightDistance = 1.9f, radius = 2.7f, enemyDamage = 60f, push = 7f };

        [Header("Boss")]
        [SerializeField, Tooltip("Its damage is that of the slam.")]
        private EnemyKindSettings boss = new EnemyKindSettings
        {
            health = 6000f, radius = 1.3f, speed = 1.7f, damage = 28f, warningSeconds = 1.25f, pushShare = 0f
        };
        [SerializeField]
        private BossSettings bossAttacks = new BossSettings
        {
            waitSeconds = 1.6f, slamDistance = 4.5f, slamReach = 6.5f, slamAngle = 38f, rainSeconds = 1.5f, rainRadius = 1.9f,
            rainDamage = 18f, rainExtra = 4, slamsBeforeRain = 2, calls = 2, called = 12, callSeconds = 1.4f
        };

        [Header("Attack")]
        [SerializeField, Min(0f), Tooltip("Damage of a hit, points.")]
        private float damage = 8f;
        [SerializeField, Min(0f), Tooltip("Reach beyond both bodies, metres.")]
        private float reach = 0.5f;
        [SerializeField, Min(0f), Tooltip("How long the red warning shows before the hit, seconds.")]
        private float warningSeconds = 0.55f;
        [SerializeField, Min(0f), Tooltip("Time from a hit to the next warning, seconds.")]
        private float attackWaitSeconds = 1.1f;
        [SerializeField, Min(1), Tooltip("How many may attack the same mage at once. The others wait their turn, so a hit can always be seen coming.")]
        private int attackersPerMage = 3;

        [Header("Being pushed")]
        [SerializeField, Min(0.1f), Tooltip("How quickly a push fades. Higher is shorter.")]
        private float pushFadePerSecond = 6f;
        [SerializeField, Min(0f), Tooltip("Pushed faster than this, a skeleton cannot walk and its attack is broken off, metres per second.")]
        private float staggerSpeed = 3f;

        /// <summary>A plain copy for the rules, so that a fight never touches the asset.</summary>
        public EnemySettings ToSettings()
        {
            return new EnemySettings
            {
                Skeleton = new EnemyKindSettings
                {
                    health = skeletonHealth,
                    radius = radius,
                    speed = speed,
                    damage = damage,
                    warningSeconds = warningSeconds,
                    pushShare = 1f
                },
                Runner = runner,
                Brute = brute,
                Archer = archer,
                Bow = bow,
                Bomber = bomber,
                Bomb = bomb,
                Boss = boss,
                BossAttacks = bossAttacks,
                DummyHealth = dummyHealth,
                Spacing = spacing,
                RoomAroundHero = Mathf.Min(roomAroundHero, reach),
                SpeedSpread = speedSpread,
                Reach = reach,
                AttackWaitSeconds = attackWaitSeconds,
                PushFadePerSecond = pushFadePerSecond,
                StaggerSpeed = staggerSpeed,
                AttackersPerMage = attackersPerMage
            };
        }
    }
}
