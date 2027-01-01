using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The pictures of one walking figure in four directions. For each direction, in this order: a step, standing
    /// still, the other step, the poses of an attack or a cast, the poses right after an attack, and calling for help.
    /// </summary>
    [Serializable]
    public sealed class WalkSheet
    {
        private const int StandingPose = 1;
        private const int ActingPose = 3;
        private static readonly int[] StepOrder = { 0, 1, 2, 1 };

        [SerializeField, Tooltip("All poses down, then left, right and up.")]
        private Sprite[] poses;
        [SerializeField, Min(0.1f), Tooltip("Steps per second while walking.")]
        private float stepsPerSecond = 7f;
        [SerializeField, Min(1), Tooltip("Pictures of a cast, or of an attack that is about to land.")]
        private int actingPoses = 1;
        [SerializeField, Min(0), Tooltip("Pictures of an attack that has just landed. 0: it goes straight back to standing.")]
        private int strikingPoses;
        [SerializeField, Tooltip("The last picture of each direction is calling for help.")]
        private bool hasCall;

        private int PerDirection => ActingPose + actingPoses + strikingPoses + (hasCall ? 1 : 0);

        /// <param name="seconds">A running clock. Give every figure its own start, or they all march in step.</param>
        public Sprite Pick(Vector2 facing, bool isWalking, float seconds)
        {
            int pose = isWalking ? StepOrder[(int)(seconds * stepsPerSecond) % StepOrder.Length] : StandingPose;
            return poses[FirstOf(facing) + pose];
        }

        /// <param name="share">How far the cast or the warning is, 0 to 1.</param>
        public Sprite PickActing(Vector2 facing, float share) => poses[FirstOf(facing) + ActingPose + IndexOf(share, actingPoses)];

        /// <param name="share">How long ago the attack landed, 0 to 1.</param>
        public Sprite PickStriking(Vector2 facing, float share)
        {
            return strikingPoses == 0
                ? Pick(facing, false, 0f)
                : poses[FirstOf(facing) + ActingPose + actingPoses + IndexOf(share, strikingPoses)];
        }

        public Sprite PickCalling(Vector2 facing)
        {
            return hasCall ? poses[FirstOf(facing) + PerDirection - 1] : PickActing(facing, 1f);
        }

        private static int IndexOf(float share, int count) => Mathf.Clamp((int)(share * count), 0, count - 1);

        private int FirstOf(Vector2 facing) => RowOf(facing) * PerDirection;

        /// <summary>0 down, 1 left, 2 right, 3 up.</summary>
        public static int RowOf(Vector2 facing)
        {
            if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
            {
                return facing.x < 0f ? 1 : 2;
            }
            return facing.y > 0f ? 3 : 0;
        }
    }
}
