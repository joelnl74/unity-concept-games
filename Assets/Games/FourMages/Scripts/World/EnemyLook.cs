using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The pictures of one kind of skeleton.</summary>
    [Serializable]
    public sealed class EnemyLook
    {
        [SerializeField] private WalkSheet sheet;
        [SerializeField, Tooltip("Falls apart, once.")]
        private SpriteStrip fall;
        [SerializeField, Tooltip("On the floor under it, while its attack is about to land.")]
        private Sprite warning;
        [SerializeField, Tooltip("Only the edge of it, drawn over the figures in front.")]
        private Sprite warningLine;
        [SerializeField, Min(0f), Tooltip("Height of the mark and the warning sign above its feet, metres.")]
        private float markHeight = 2f;

        public WalkSheet Sheet => sheet;
        public SpriteStrip Fall => fall;
        public Sprite Warning => warning;
        public Sprite WarningLine => warningLine;
        public float MarkHeight => markHeight;
    }
}
