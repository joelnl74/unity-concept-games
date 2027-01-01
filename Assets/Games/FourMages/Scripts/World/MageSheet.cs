using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The pictures of one mage in four directions: standing, walking and casting. The wand is in the picture.</summary>
    [Serializable]
    public sealed class MageSheet
    {
        /// <summary>The cast: pointing, pointing a little less, on the way back.</summary>
        private const int CastPoses = 3;

        [SerializeField, Tooltip("For each direction (down, left, right, up): standing, walking, then the three of a cast.")]
        private Sprite[] poses;
        [SerializeField, Min(1)] private int standingPoses = 4;
        [SerializeField, Min(1)] private int walkingPoses = 6;
        [SerializeField, Min(0.01f), Tooltip("Seconds per picture while standing.")]
        private float standingSeconds = 0.14f;
        [SerializeField, Min(0.01f), Tooltip("Seconds per picture while walking.")]
        private float walkingSeconds = 0.09f;
        [SerializeField, Range(0f, 1f), Tooltip("The part of a cast that shows the first picture.")]
        private float firstCastShare = 0.35f;
        [SerializeField, Min(0f), Tooltip("How long the arm takes to come back after a cast, seconds.")]
        private float returnSeconds = 0.1f;

        public float ReturnSeconds => returnSeconds;

        private int PerDirection => standingPoses + walkingPoses + CastPoses;

        /// <param name="seconds">A running clock. Give every mage its own start, or they all march in step.</param>
        public Sprite Pick(Vector2 facing, bool isWalking, float seconds)
        {
            int pose = isWalking
                ? standingPoses + (int)(seconds / walkingSeconds) % walkingPoses
                : (int)(seconds / standingSeconds) % standingPoses;
            return poses[FirstOf(facing) + pose];
        }

        /// <param name="share">How far the cast is, 0 to 1.</param>
        public Sprite PickCasting(Vector2 facing, float share) => poses[FirstCastOf(facing) + (share < firstCastShare ? 0 : 1)];

        public Sprite PickReturning(Vector2 facing) => poses[FirstCastOf(facing) + CastPoses - 1];

        private int FirstOf(Vector2 facing) => WalkSheet.RowOf(facing) * PerDirection;

        private int FirstCastOf(Vector2 facing) => FirstOf(facing) + standingPoses + walkingPoses;
    }
}
