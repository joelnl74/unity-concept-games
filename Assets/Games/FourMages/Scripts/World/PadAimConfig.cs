using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How a controller helps you aim, because a stick gives a direction and a spell needs a place.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Pad Aim Config", fileName = "PadAimConfig")]
    public sealed class PadAimConfig : ScriptableObject
    {
        [SerializeField, Range(0f, 0.9f), Tooltip("How far you push the stick before it counts.")]
        private float deadZone = 0.3f;
        [SerializeField, Min(1f), Tooltip("Enemies farther away are never picked, metres.")]
        private float range = 11f;
        [SerializeField, Range(1f, 90f), Tooltip("With the stick pushed: picks an enemy this close to its direction, degrees to each side.")]
        private float coneDegrees = 22f;
        [SerializeField, Min(1f), Tooltip("With no enemy there, you aim this far ahead, metres.")]
        private float freeMetres = 7f;

        [Header("Which enemy. The nearest is worth 1, one at the edge of the range 0")]
        [SerializeField, Min(0f), Tooltip("On top, for an enemy exactly where the stick points.")]
        private float angleWorth = 2f;
        [SerializeField, Min(0f), Tooltip("On top, for a friend's mark that you can finish.")]
        private float friendMarkWorth = 0.8f;
        [SerializeField, Min(0f), Tooltip("On top, for the enemy you aim at already. Keeps the aim from jumping.")]
        private float stayWorth = 0.35f;

        public PadAimSettings ToSettings()
        {
            return new PadAimSettings
            {
                DeadZone = deadZone,
                Range = range,
                ConeDegrees = coneDegrees,
                FreeMetres = freeMetres,
                AngleWorth = angleWorth,
                FriendMarkWorth = friendMarkWorth,
                StayWorth = stayWorth
            };
        }
    }
}
