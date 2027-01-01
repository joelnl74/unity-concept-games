using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What a friend's spell does to the weapon of the warrior.</summary>
    [System.Serializable]
    public struct ChargeSettings
    {
        [Min(0f), Tooltip("How close a spell has to fly past, metres.")]
        public float reach;
        [Min(1), Tooltip("Hits from a spell of one, and as many more for every further press of the same element.")]
        public int hits;
        [Min(0f), Tooltip("Seconds.")]
        public float seconds;
        [Min(0f), Tooltip("Times the damage of the weapon.")]
        public float power;
        [Min(0f), Tooltip("Fire: radius of the burning ground, metres.")]
        public float fireRadius;
        [Min(0f)] public float fireSeconds;
        [Min(0f)] public float fireDamagePerSecond;
        [Min(0f), Tooltip("Water: speed of the push, metres per second.")]
        public float waterPush;
        [Min(0), Tooltip("Storm: to how many more enemies it jumps.")]
        public int stormJumps;
        [Min(0f), Tooltip("Metres.")]
        public float stormRange;
        [Range(0f, 1f), Tooltip("Share of the damage of the hit.")]
        public float stormShare;
        [Min(0f), Tooltip("Earth: speed of the push, metres per second.")]
        public float earthPush;
        [Min(0f), Tooltip("Earth: how long the warrior takes less damage, seconds.")]
        public float earthSeconds;
        [Range(0f, 1f), Tooltip("Earth: share of the damage that still comes through.")]
        public float earthDamageShare;
    }
}
