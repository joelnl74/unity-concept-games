using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Which limb is on the ground when: a walk in which every limb lands on its own (left foot, left hand, right foot, right
    /// hand) and a bound in which both hands land first and both feet follow. No transforms, so it can be tested on its own.
    /// </summary>
    public sealed class GaitClock
    {
        // hand left, hand right, foot left, foot right: the order of Limb
        static readonly float[] walkLands = { 0.25f, 0.75f, 0f, 0.5f };

        /// <summary>0 to 1 through one stride.</summary>
        public float Phase { get; private set; }
        /// <summary>0 is a walk, 1 a bound. In between the moments of landing slide from one to the other.</summary>
        public float Bound { get; private set; }
        /// <summary>The left hand and foot of the bound land first, so the right ones lead. For turns to the right.</summary>
        public bool IsMirrored { get; set; }

        public void Start(float phase, float bound)
        {
            Phase = Mathf.Repeat(phase, 1f);
            Bound = bound;
        }

        public void Advance(float seconds, float cycleSeconds, float wantedBound, float changeSeconds)
        {
            Phase = Mathf.Repeat(Phase + seconds / Mathf.Max(cycleSeconds, 0.05f), 1f);
            Bound = Mathf.MoveTowards(Bound, wantedBound, seconds / Mathf.Max(changeSeconds, 0.01f));
        }

        /// <summary>When this limb lands and how long it stays, as shares of a stride.</summary>
        public void Timing(int limb, MotionConfig motion, out float lands, out float stance)
        {
            bool isHand = limb < 2, isFirst = limb % 2 == 0 == IsMirrored;
            float bound = (isHand ? 0f : motion.BoundFeetLand) + (isFirst ? 0f : motion.BoundLead);
            float gap = Mathf.Repeat(bound - walkLands[limb] + 0.5f, 1f) - 0.5f;        // the short way round
            lands = Mathf.Repeat(walkLands[limb] + gap * Bound, 1f);
            stance = Mathf.Lerp(motion.WalkStance, isHand ? motion.BoundHandStance : motion.BoundFootStance, Bound);
        }

        /// <summary>How far this limb is since it landed, as a share of a stride.</summary>
        public float Since(float lands) => Mathf.Repeat(Phase - lands, 1f);

        /// <summary>Length of a stride in seconds. Faster means more strides as well as longer ones.</summary>
        public static float CycleSeconds(float speed, float runSpeed, MotionConfig motion)
        {
            float slow = 1f / motion.SlowestCycleSeconds, walk = 1f / motion.WalkCycleSeconds, run = 1f / motion.BoundCycleSeconds;
            float perSecond = speed < motion.WalkSpeed
                ? Mathf.Lerp(slow, walk, speed / motion.WalkSpeed)
                : Mathf.Lerp(walk, run, Mathf.InverseLerp(motion.WalkSpeed, runSpeed, speed));
            return 1f / perSecond;
        }
    }
}
