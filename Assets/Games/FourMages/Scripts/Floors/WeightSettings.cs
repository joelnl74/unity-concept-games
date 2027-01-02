using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A weight on a chain. A spell that hits the chain drops it on whoever stands below.</summary>
    [Serializable]
    public struct WeightSettings
    {
        public bool isThere;
        [Tooltip("Where it lands, metres from the middle of the floor.")]
        public Vector2 place;
        [Min(0.1f), Tooltip("Metres.")]
        public float radius;
        [Min(0f), Tooltip("From the hit on the chain until it lands, seconds.")]
        public float fallSeconds;
        [Min(0f)] public float enemyDamage;
        [Min(0f)] public float mageDamage;
        [Min(0f), Tooltip("Until it hangs again, seconds.")]
        public float liftSeconds;
    }
}
