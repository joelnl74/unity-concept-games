using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What one element does besides its pictures. A mixed spell shows both of its elements.</summary>
    [Serializable]
    public sealed class ElementEffects
    {
        [SerializeField, Tooltip("When a spell lands. The counts are for a spell of one metre and grow with its size.")]
        private ParticlePuff[] landing;
        [SerializeField, Tooltip("At the staff when a spell is cast.")]
        private ParticlePuff casting;
        [SerializeField, Tooltip("Behind a spell in the air.")]
        private ParticlePuff trail;
        [SerializeField, Min(0f), Tooltip("How many times per second the trail is dropped.")]
        private float trailsPerSecond = 30f;
        [SerializeField] private LightFlash flash;

        public ParticlePuff[] Landing => landing;
        public ParticlePuff Casting => casting;
        public ParticlePuff Trail => trail;
        public float TrailsPerSecond => trailsPerSecond;
        public LightFlash Flash => flash;
    }
}
