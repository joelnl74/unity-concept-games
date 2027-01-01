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
        [SerializeField, Min(0.1f), Tooltip("Body size, metres from the middle.")]
        private float radius = 0.38f;
        [SerializeField, Min(0f), Tooltip("Walking speed, metres per second.")]
        private float speed = 2.4f;
        [SerializeField, Range(0f, 0.5f), Tooltip("How much faster or slower one skeleton can be than another, as a share.")]
        private float speedSpread = 0.2f;

        [Header("Attack")]
        [SerializeField, Min(0f), Tooltip("Damage of a hit, points.")]
        private float damage = 8f;
        [SerializeField, Min(0f), Tooltip("Reach beyond both bodies, metres.")]
        private float reach = 0.5f;
        [SerializeField, Min(0f), Tooltip("How long the red warning shows before the hit, seconds.")]
        private float warningSeconds = 0.55f;
        [SerializeField, Min(0f), Tooltip("Time from a hit to the next warning, seconds.")]
        private float attackWaitSeconds = 1.1f;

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
                SkeletonHealth = skeletonHealth,
                DummyHealth = dummyHealth,
                Radius = radius,
                Speed = speed,
                SpeedSpread = speedSpread,
                Damage = damage,
                Reach = reach,
                WarningSeconds = warningSeconds,
                AttackWaitSeconds = attackWaitSeconds,
                PushFadePerSecond = pushFadePerSecond,
                StaggerSpeed = staggerSpeed
            };
        }
    }
}
