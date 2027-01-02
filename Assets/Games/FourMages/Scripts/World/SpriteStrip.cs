using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A short animation: pictures that follow each other.</summary>
    [Serializable]
    public sealed class SpriteStrip
    {
        [SerializeField] private Sprite[] frames;

        public bool IsEmpty => frames == null || frames.Length == 0;

        /// <summary>Metres.</summary>
        public float Width => frames[0].bounds.size.x;

        /// <summary>For something that keeps moving, like a spell in the air.</summary>
        public Sprite Loop(float seconds, float framesPerSecond) => frames[(int)(seconds * framesPerSecond) % frames.Length];

        /// <param name="share">How far the animation is, 0 to 1.</param>
        public Sprite At(float share) => frames[Mathf.Clamp((int)(share * frames.Length), 0, frames.Length - 1)];
    }
}
