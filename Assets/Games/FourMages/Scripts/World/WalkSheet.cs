using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The pictures of one walking figure in four directions. For each direction, in this order: walking (or a step,
    /// standing still and the other step), the poses of an attack or a cast, the poses right after an attack, being
    /// hit, and calling for help.
    /// </summary>
    [Serializable]
    public sealed class WalkSheet
    {
        private const int StandingPose = 1;
        private const int ShortWalk = 3;
        private static readonly int[] StepOrder = { 0, 1, 2, 1 };

        [SerializeField, Tooltip("All poses down, then left, right and up.")]
        private Sprite[] poses;
        [SerializeField, Min(0.1f), Tooltip("Steps per second while walking.")]
        private float stepsPerSecond = 7f;
        [SerializeField, Min(3), Tooltip("3: a step, standing still, the other step. More: one after the other, and it stands on the first.")]
        private int walkingPoses = ShortWalk;
        [SerializeField, Min(1), Tooltip("Pictures of a cast, or of an attack that is about to land.")]
        private int actingPoses = 1;
        [SerializeField, Min(0), Tooltip("Pictures of an attack that has just landed. 0: it goes straight back to standing.")]
        private int strikingPoses;
        [SerializeField, Min(0.01f), Tooltip("How long each picture of a warning shows, seconds. The last one stays.")]
        private float warningStepSeconds = 0.2f;
        [SerializeField, Tooltip("There is one picture of being hit.")]
        private bool hasHit;
        [SerializeField, Tooltip("The last pictures of each direction are calling for help.")]
        private bool hasCall;
        [SerializeField, Min(1), Tooltip("Pictures of calling for help. The last one stays.")]
        private int callingPoses = 1;

        public bool HasHit => hasHit;

        private int HitPose => walkingPoses + actingPoses + strikingPoses;
        private int PerDirection => HitPose + (hasHit ? 1 : 0) + (hasCall ? callingPoses : 0);

        /// <param name="seconds">A running clock. Give every figure its own start, or they all march in step.</param>
        public Sprite Pick(Vector2 facing, bool isWalking, float seconds)
        {
            int step = (int)(seconds * stepsPerSecond);
            int pose = walkingPoses == ShortWalk
                ? (isWalking ? StepOrder[step % StepOrder.Length] : StandingPose)
                : (isWalking ? step % walkingPoses : 0);
            return poses[FirstOf(facing) + pose];
        }

        /// <param name="share">How far the cast or the warning is, 0 to 1.</param>
        public Sprite PickActing(Vector2 facing, float share) => poses[FirstOf(facing) + walkingPoses + IndexOf(share, actingPoses)];

        /// <param name="seconds">How long the warning has been on.</param>
        public Sprite PickWarning(Vector2 facing, float seconds)
        {
            return poses[FirstOf(facing) + walkingPoses + Mathf.Min((int)(seconds / warningStepSeconds), actingPoses - 1)];
        }

        public Sprite PickHit(Vector2 facing) => poses[FirstOf(facing) + HitPose];

        /// <param name="share">How long ago the attack landed, 0 to 1.</param>
        public Sprite PickStriking(Vector2 facing, float share)
        {
            return strikingPoses == 0
                ? Pick(facing, false, 0f)
                : poses[FirstOf(facing) + walkingPoses + actingPoses + IndexOf(share, strikingPoses)];
        }

        /// <param name="seconds">How long it has been calling.</param>
        public Sprite PickCalling(Vector2 facing, float seconds)
        {
            int first = FirstOf(facing) + PerDirection - callingPoses;
            return hasCall ? poses[first + Mathf.Min((int)(seconds / warningStepSeconds), callingPoses - 1)] : PickActing(facing, 1f);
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
