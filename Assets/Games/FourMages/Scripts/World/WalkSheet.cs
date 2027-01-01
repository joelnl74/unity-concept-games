using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The pictures of one walking figure: four directions, and for each a step, standing still, the other step
    /// and the pose of an attack or a cast.
    /// </summary>
    [Serializable]
    public sealed class WalkSheet
    {
        private const int PosesPerDirection = 4;
        private const int StandingPose = 1;
        private const int ActingPose = 3;
        private static readonly int[] StepOrder = { 0, 1, 2, 1 };

        [SerializeField, Tooltip("Four poses down, four left, four right, four up.")]
        private Sprite[] poses;
        [SerializeField, Min(0.1f), Tooltip("Steps per second while walking.")]
        private float stepsPerSecond = 7f;

        /// <param name="seconds">A running clock. Give every figure its own start, or they all march in step.</param>
        public Sprite Pick(Vector2 facing, bool isWalking, float seconds)
        {
            int pose = isWalking ? StepOrder[(int)(seconds * stepsPerSecond) % StepOrder.Length] : StandingPose;
            return poses[RowOf(facing) * PosesPerDirection + pose];
        }

        public Sprite PickActing(Vector2 facing) => poses[RowOf(facing) * PosesPerDirection + ActingPose];

        private static int RowOf(Vector2 facing)
        {
            if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
            {
                return facing.x < 0f ? 1 : 2;
            }
            return facing.y > 0f ? 3 : 0;
        }
    }
}
