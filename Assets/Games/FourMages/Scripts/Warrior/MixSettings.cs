using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What the first of two buttons does to the move of the second.</summary>
    [System.Serializable]
    public struct MixSettings
    {
        [Min(0f), Tooltip("The same button twice: times the damage.")]
        public float heavyPower;
        [Min(0f), Tooltip("The same button twice: times the size.")]
        public float heavySize;
        [Min(0f), Tooltip("The same button twice: this much slower, seconds.")]
        public float heavySeconds;
        [Min(0f), Tooltip("The hammer twice: speed of the push, metres per second.")]
        public float heavyHammerPush;
        [Min(0f), Tooltip("Sword first: times the width.")]
        public float swordWidth;
        [Min(0f), Tooltip("Hammer first: at least this push, metres per second.")]
        public float hammerPush;
        [Min(0f), Tooltip("Chain first: pulls in everything this close, metres.")]
        public float chainReach;
        [Min(0f), Tooltip("Chain first: to this distance, metres.")]
        public float chainPullTo;
        [Min(0f), Tooltip("Chain first: time between the pull and the hit, seconds.")]
        public float chainSeconds;
    }
}
