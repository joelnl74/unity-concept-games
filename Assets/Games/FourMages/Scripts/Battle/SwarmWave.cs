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
        [Min(0), Tooltip("How many of them are runners: fast and weak.")]
        public int runners;
        [Min(0), Tooltip("How many of them are brutes: slow and strong.")]
        public int brutes;
        [Min(0), Tooltip("How many doors they use. 0 is all of them.")]
        public int doors;
        [Min(1), Tooltip("Most skeletons alive at the same time.")]
        public int atOnce;
        [Min(0.1f), Tooltip("New skeletons per second, while there is room.")]
        public float perSecond;
    }
}
