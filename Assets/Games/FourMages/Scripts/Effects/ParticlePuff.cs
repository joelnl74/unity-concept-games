using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One handful of particles.</summary>
    [Serializable]
    public struct ParticlePuff
    {
        [SerializeField] private ParticleKind kind;
        [SerializeField, Min(0)] private int count;
        [SerializeField, Min(0f), Tooltip("How fast they fly apart, metres per second.")]
        private float speed;

        public ParticleKind Kind => kind;
        public int Count => count;
        public float Speed => speed;
    }
}
