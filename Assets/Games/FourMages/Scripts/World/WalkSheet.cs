using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The pictures of one walking figure: four directions of three steps, the middle step is standing still.</summary>
    [Serializable]
    public sealed class WalkSheet
    {
        private const int StepCount = 3;
        private const int StandingStep = 1;
        private static readonly int[] StepOrder = { 0, 1, 2, 1 };

        [SerializeField, Tooltip("Three steps down, three left, three right, three up.")]
        private Sprite[] steps;
        [SerializeField, Min(0.1f), Tooltip("Steps per second while walking.")]
        private float stepsPerSecond = 7f;

        /// <param name="seconds">A running clock. Give every figure its own start, or they all march in step.</param>
        public Sprite Pick(Vector2 facing, bool isWalking, float seconds)
        {
            int step = isWalking ? StepOrder[(int)(seconds * stepsPerSecond) % StepOrder.Length] : StandingStep;
            return steps[RowOf(facing) * StepCount + step];
        }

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
