using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The same animation drawn at several sizes. The game picks the best fit and never stretches one.</summary>
    [Serializable]
    public sealed class SizedStrips
    {
        [SerializeField, Tooltip("From small to large.")]
        private SpriteStrip[] sizes;

        /// <param name="width">How wide it should look, metres.</param>
        public SpriteStrip Pick(float width)
        {
            SpriteStrip best = sizes[0];
            foreach (SpriteStrip size in sizes)
            {
                if (Mathf.Abs(size.Width - width) < Mathf.Abs(best.Width - width))
                {
                    best = size;
                }
            }
            return best;
        }
    }
}
