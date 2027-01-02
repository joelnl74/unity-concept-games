using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A spell that is only what it leaves on the floor, and that does something there.</summary>
    [Serializable]
    public struct RoamSettings
    {
        [Tooltip("On: there is no hit when it is cast. The hit above is the one at its end.")]
        public bool isOnlyFloor;
        [Min(0f), Tooltip("It moves away from the mage, metres per second.")]
        public float speed;
        [Tooltip("It stays around the mage.")]
        public bool followsMage;
        [Tooltip("It takes everybody along. It ends at a wall.")]
        public bool carries;
        [Tooltip("It waits until an enemy steps on it, and ends then.")]
        public bool isTrap;
        [Min(0f), Tooltip("A trap does nothing before this, seconds.")]
        public float armSeconds;
        [Min(0f), Tooltip("It drags enemies to its middle, metres per second.")]
        public float pull;
        [Min(0f), Tooltip("Size of the hit at its end, metres. 0: it just ends.")]
        public float endRadius;
        [Tooltip("What the end leaves, with the numbers of the plain spell that leaves the same.")]
        public ZoneKind leaves;
        [Min(0), Tooltip("Enemies that one of its strikes jumps on to.")]
        public int strikeJumps;
    }
}
