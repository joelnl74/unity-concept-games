using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The attacks of the boss. Its body, its walk and the damage of its slam are in its EnemyKindSettings.</summary>
    [Serializable]
    public struct BossSettings
    {
        [Min(0f), Tooltip("Rest between two attacks, seconds.")]
        public float waitSeconds;

        [Header("Slam: a wedge in front of it")]
        [Min(0.1f), Tooltip("It slams when a mage is this close, metres.")]
        public float slamDistance;
        [Min(0.1f), Tooltip("How far the slam reaches, metres.")]
        public float slamReach;
        [Range(5f, 90f), Tooltip("Half the opening of the wedge, degrees.")]
        public float slamAngle;

        [Header("Bones from above: a circle under every mage, and some more")]
        [Min(0f), Tooltip("How long the circles show before they land, seconds.")]
        public float rainSeconds;
        [Min(0.1f), Tooltip("Metres.")]
        public float rainRadius;
        [Min(0f), Tooltip("Points.")]
        public float rainDamage;
        [Min(0), Tooltip("How many circles fall beside those under the mages.")]
        public int rainExtra;
        [Min(1), Tooltip("After this many slams it always does this once.")]
        public int slamsBeforeRain;

        [Header("Calls skeletons")]
        [Min(0), Tooltip("How often in the whole fight, spread evenly over its health.")]
        public int calls;
        [Min(0), Tooltip("How many come each time.")]
        public int called;
        [Min(0f), Tooltip("How long it stands still for that, seconds.")]
        public float callSeconds;
    }
}
