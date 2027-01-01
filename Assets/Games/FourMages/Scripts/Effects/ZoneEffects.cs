using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What rises from steam, magma or mud while it lies on the floor.</summary>
    [Serializable]
    public sealed class ZoneEffects
    {
        [SerializeField] private ParticlePuff rising;
        [SerializeField, Min(0f), Tooltip("How many times per second, for every square metre.")]
        private float perSecond = 0.5f;
        [SerializeField] private Color lightColour = Color.white;
        [SerializeField, Min(0f), Tooltip("0 is no light.")]
        private float lightStrength;

        public ParticlePuff Rising => rising;
        public float PerSecond => perSecond;
        public Color LightColour => lightColour;
        public float LightStrength => lightStrength;
    }
}
