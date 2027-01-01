using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One move of a weapon.</summary>
    [System.Serializable]
    public struct WeaponMoveSettings
    {
        public WeaponShape shape;
        [Min(0f), Tooltip("Health points.")]
        public float damage;
        [Min(0f), Tooltip("Radius of a circle or an arc, length of a line, metres.")]
        public float reach;
        [Min(0f), Tooltip("Whole opening of an arc in degrees, half the width of a line in metres.")]
        public float width;
        [Min(0f), Tooltip("How far in front of the warrior the middle of a circle is, metres.")]
        public float ahead;
        [Min(0f), Tooltip("Time until the next move, seconds.")]
        public float seconds;
        [Min(0f), Tooltip("From the button to the hit, seconds.")]
        public float strikeSeconds;
        [Min(0f), Tooltip("Speed enemies are pushed away with, metres per second.")]
        public float push;
        [Min(0f), Tooltip("Above 0: pulls enemies to this distance instead of pushing them, metres.")]
        public float pullTo;
    }
}
