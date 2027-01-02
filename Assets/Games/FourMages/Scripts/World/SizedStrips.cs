using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The same animation drawn at several sizes. The game picks the best fit and never stretches one.
    /// Several of the same width are variants: it takes any of them.</summary>
    [Serializable]
    public sealed class SizedStrips
    {
        [SerializeField, Tooltip("From small to large.")]
        private SpriteStrip[] sizes;

        public bool IsEmpty => sizes == null || sizes.Length == 0;

        /// <param name="width">How wide it should look, metres.</param>
        public SpriteStrip Pick(float width)
        {
            SpriteStrip best = sizes[0];
            int variants = 0;
            foreach (SpriteStrip size in sizes)
            {
                if (Mathf.Abs(size.Width - width) < Mathf.Abs(best.Width - width))
                {
                    best = size;
                    variants = 1;
                }
                else if (Mathf.Approximately(size.Width, best.Width) && UnityEngine.Random.Range(0, ++variants) == 0)
                {
                    best = size;
                }
            }
            return best;
        }
    }
}
