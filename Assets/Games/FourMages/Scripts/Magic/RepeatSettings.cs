using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A spell that hits more than once: in rings, in a line or here and there.</summary>
    [Serializable]
    public struct RepeatSettings
    {
        [Min(0), Tooltip("Hits after the first one. 0: it hits once.")]
        public int count;
        [Min(0f), Tooltip("Between two hits, seconds.")]
        public float seconds;
        [Tooltip("Every hit is this much larger than the first one, as a share for each.")]
        public float growth;
        [Min(0f), Tooltip("Above 0: a line from the mage toward the aim, with this distance between the hits, metres.")]
        public float step;
        [Min(0f), Tooltip("Above 0: the later hits come down anywhere this close to the first one, metres.")]
        public float scatter;
        [Min(0f), Tooltip("Size of a later hit that comes down somewhere else, as a share of the first one.")]
        public float scatterSize;
        [Tooltip("What stays on the floor comes with the last hit and not with the first one.")]
        public bool leavesLast;
    }
}
