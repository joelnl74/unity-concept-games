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

        public SpriteStrip Fall => fall;
        public SpriteStrip Target => target;
        public bool IsFlat => isFlat;

        /// <param name="hit">From 0.</param>
        public SizedStrips At(int hit) => hit > 0 && !laterHits.IsEmpty ? laterHits : landing;
    }
}
