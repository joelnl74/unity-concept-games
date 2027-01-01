using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What makes one kind of skeleton different from another.</summary>
    [Serializable]
    public struct EnemyKindSettings
    {
        [Min(1f), Tooltip("Health, points.")]
        public float health;
        [Min(0.1f), Tooltip("Body size, metres from the middle.")]
        public float radius;
        [Min(0f), Tooltip("Walking speed, metres per second.")]
        public float speed;
        [Min(0f), Tooltip("Damage of a hit, points.")]
        public float damage;
        [Min(0f), Tooltip("How long the red warning shows before the hit, seconds.")]
        public float warningSeconds;
        [Range(0f, 1f), Tooltip("How far it lets itself be pushed and pulled. 0 is not at all.")]
        public float pushShare;
    }
}
