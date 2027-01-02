using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How something that a secret spell leaves on the floor looks.</summary>
    [Serializable]
    public sealed class SecretZoneLook
    {
        [SerializeField] private SizedStrips pictures;
        [SerializeField] private Color tint = Color.white;
        [SerializeField, Tooltip("It stands up from the floor, so a wall does not cut it off.")]
        private bool isUpright;
        [SerializeField] private ZoneEffects effects;

        public SizedStrips Pictures => pictures;
        public Color Tint => tint;
        public bool IsUpright => isUpright;
        public ZoneEffects Effects => effects;
    }
}
