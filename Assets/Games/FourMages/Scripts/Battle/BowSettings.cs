using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How an archer fights from a distance.</summary>
    [Serializable]
    public struct BowSettings
    {
        [Min(1f), Tooltip("It stops walking and aims from here, metres.")]
        public float aimDistance;
        [Min(0f), Tooltip("It walks away from a mage closer than this, metres.")]
        public float tooClose;
        [Min(1f), Tooltip("Metres per second.")]
        public float arrowSpeed;
        [Min(1f), Tooltip("Metres.")]
        public float arrowRange;
        [Min(0.1f), Tooltip("Half the width of the red line on the floor, metres.")]
        public float laneWidth;
        [Min(1), Tooltip("The most archers that aim at the same time, all together.")]
        public int atOnce;
        [Min(0f), Tooltip("From one shot to the next, seconds.")]
        public float waitSeconds;
    }
}
