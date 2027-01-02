using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How one secret spell looks when it lands. Empty pictures mean that there is nothing to see.</summary>
    [Serializable]
    public sealed class SecretSpellLook
    {
        [SerializeField, Tooltip("When it lands.")]
        private SizedStrips landing;
        [SerializeField, Tooltip("The hits after the first one. Empty: the same.")]
        private SizedStrips laterHits;
        [SerializeField, Tooltip("What comes down from the sky for a later hit. Empty: nothing shows.")]
        private SpriteStrip fall;
        [SerializeField, Tooltip("The place on the floor where that will land.")]
        private SpriteStrip target;
        [SerializeField, Tooltip("Drawn flat on the floor: lies under everybody.")]
        private bool isFlat;
        [SerializeField, Tooltip("What it leaves on the floor, when that is a kind that other spells leave too. Empty: looks like theirs.")]
        private SizedStrips floor;
        [SerializeField, Min(0f), Tooltip("How long the first picture stays, seconds. 0: as long as every other spell.")]
        private float landingSeconds;

        public SpriteStrip Fall => fall;
        public SpriteStrip Target => target;
        public bool IsFlat => isFlat;
        public SizedStrips Floor => floor;
        public float LandingSeconds => landingSeconds;

        /// <param name="hit">From 0.</param>
        public SizedStrips At(int hit) => hit > 0 && !laterHits.IsEmpty ? laterHits : landing;
    }
}
