using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A light that flares up and dies out.</summary>
    [Serializable]
    public struct LightFlash
    {
        [SerializeField] private Color colour;
        [SerializeField, Min(0f), Tooltip("How far it shines, as a multiple of the size of the spell.")]
        private float reach;
        [SerializeField, Min(0f)] private float strength;
        [SerializeField, Min(0.05f), Tooltip("Seconds until it is dark again.")]
        private float seconds;

        public Color Colour => colour;
        public float Reach => reach;
        public float Strength => strength;
        public float Seconds => seconds;
    }
}
