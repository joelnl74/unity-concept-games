using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How every mage moves, casts, dodges and gets back up. The player and the AI mages share it.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Mage", fileName = "MageConfig")]
    public sealed class MageConfig : ScriptableObject
    {
        [SerializeField, Min(1f), Tooltip("Health, points.")]
        private float health = 100f;
        [SerializeField, Min(0.1f), Tooltip("Body size, metres from the middle.")]
        private float radius = 0.4f;
        [SerializeField, Min(0f), Tooltip("The computer never lets its mages stand closer to a friend than this, metres between the middles.")]
        private float friendRoom = 1.1f;
        [SerializeField, Min(0.1f), Tooltip("Walking speed, metres per second.")]
        private float speed = 5.5f;

        [Header("Casting")]
        [SerializeField, Min(0f), Tooltip("Time a cast takes before the next one, seconds.")]
        private float castSeconds = 0.18f;
        [SerializeField, Range(0f, 1f), Tooltip("Share of the speed that is left while casting.")]
        private float castSpeedShare = 0.5f;

        [Header("Dodge")]
        [SerializeField, Min(0f), Tooltip("Speed of a dodge, metres per second.")]
        private float dodgeSpeed = 15f;
        [SerializeField, Min(0f), Tooltip("Length of a dodge, seconds. Nothing hits the mage meanwhile.")]
        private float dodgeSeconds = 0.2f;
        [SerializeField, Min(0f), Tooltip("Time from one dodge to the next, seconds.")]
        private float dodgeWaitSeconds = 0.8f;

        [Header("Being hit")]
        [SerializeField, Min(0f), Tooltip("Time after a hit in which nothing else hits this mage, seconds. Gives the player time to react.")]
        private float hurtSafeSeconds = 0.4f;

        [Header("Falling and getting up")]
        [SerializeField, Min(0.1f), Tooltip("How long a friend stands beside a fallen mage, seconds.")]
        private float reviveSeconds = 3f;
        [SerializeField, Min(0.1f), Tooltip("How close that friend must be, metres.")]
        private float reviveRange = 1.6f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Share of the health after getting up.")]
        private float revivedHealthShare = 0.5f;
        [SerializeField, Range(0f, 1f), Tooltip("Share of the health that comes back after every wave.")]
        private float waveHealShare = 0.4f;

        /// <summary>A plain copy for the rules, so that a fight never touches the asset.</summary>
        public MageSettings ToSettings()
        {
            return new MageSettings
            {
                Health = health,
                Radius = radius,
                FriendRoom = friendRoom,
                Speed = speed,
                CastSeconds = castSeconds,
                CastSpeedShare = castSpeedShare,
                DodgeSpeed = dodgeSpeed,
                DodgeSeconds = dodgeSeconds,
                DodgeWaitSeconds = dodgeWaitSeconds,
                HurtSafeSeconds = hurtSafeSeconds,
                ReviveSeconds = reviveSeconds,
                ReviveRange = reviveRange,
                RevivedHealthShare = revivedHealthShare,
                WaveHealShare = waveHealShare
            };
        }
    }
}
