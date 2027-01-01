using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What the shield of the warrior stops.</summary>
    [System.Serializable]
    public struct GuardSettings
    {
        [Range(0f, 360f), Tooltip("Whole opening in front, degrees.")]
        public float angle;
        [Min(0f), Tooltip("Seconds.")]
        public float seconds;
        [Min(0f), Tooltip("When the same button is pressed twice, seconds.")]
        public float heavySeconds;
        [Min(0f), Tooltip("All round, seconds.")]
        public float aroundSeconds;
        [Range(0f, 1f), Tooltip("Share of the damage that still comes through.")]
        public float damageShare;
        [Range(0f, 1f), Tooltip("Share of the walking speed that is left.")]
        public float speedShare;
        [Min(0f), Tooltip("Walkers this close go for the warrior, metres.")]
        public float tauntReach;
        [Min(0), Tooltip("How many may attack at the same time.")]
        public int attackers;
        [Min(0f), Tooltip("What an arrow that flies back does, points.")]
        public float arrowDamage;
        [Min(0f), Tooltip("How much stronger a friend's spell gets.")]
        public float spellPower;
        [Min(1), Tooltip("Into how many a storm spell splits.")]
        public int stormParts;
        [Min(0f), Tooltip("Between two of those, degrees.")]
        public float stormAngle;
        [Min(0f), Tooltip("Strength of each of those.")]
        public float stormPower;
    }
}
