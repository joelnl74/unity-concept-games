using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One wave of skeletons.</summary>
    [Serializable]
    public struct SwarmWave
    {
        [Min(1), Tooltip("Skeletons in the whole wave.")]
        public int total;
        [Min(1), Tooltip("Most skeletons alive at the same time.")]
        public int atOnce;
        [Min(0.1f), Tooltip("New skeletons per second, while there is room.")]
        public float perSecond;
    }
}
