using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How a bomber blows up.</summary>
    [Serializable]
    public struct BombSettings
    {
        [Min(0.1f), Tooltip("It stops and lights the fuse this close to a mage, metres.")]
        public float lightDistance;
        [Min(0.1f), Tooltip("How far the blast reaches, metres.")]
        public float radius;
        [Min(0f), Tooltip("What the blast does to other enemies, points.")]
        public float enemyDamage;
        [Min(0f), Tooltip("How hard the blast pushes other enemies, metres per second.")]
        public float push;
    }
}
