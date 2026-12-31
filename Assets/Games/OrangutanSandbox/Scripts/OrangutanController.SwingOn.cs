using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What "keep moving" means on a hold and in the air: it lets go by itself at the right moment and catches the next hold in
    /// the direction of the stick, until the button comes up. A short press does what it always did.
    /// </summary>
    public partial class OrangutanController
    {
        private const float CalmShare = 0.85f;      // of the speed that brings the body level with the hold

        private bool isHopWaiting;          // pressed on a hold with nothing ahead: a hop if it is a short press
        private float speedAhead;           // towards the next hold, one physics step ago, m/s
        private Vector3 wanted = Vector3.forward;

        /// <summary>It goes on from hold to hold by itself.</summary>
        public bool SwingsOn => KeepsMoving && State is ApeState.Swing or ApeState.Reach or ApeState.Air;

        /// <summary>It hangs over the cart at the end of the stunt and holds on. Letting go of the button drops it in.</summary>
        public bool WaitsAboveCart => State == ApeState.Swing && KeepsMoving && CartTargeted && game.AtFinish(Centre, game.HoldsThisStunt);

        /// <summary>The button comes up in this frame.</summary>
        private void BeforeTraverseUp()
        {
            bool isHop = isHopWaiting && !KeepsMoving, isAboveCart = WaitsAboveCart;
            isHopWaiting = false;
            if (State != ApeState.Swing)
            {
                return;     // in flight it still catches what it is going for, and hangs there
            }
            if (isHop)
            {
                LetGo(true);
            }
            else if (KeepsMoving)
            {
                LetGo(isAboveCart);
            }
        }

        /// <summary>
        /// With nothing ahead a press is a hop off the hold. Somebody who holds the button wants to go on swinging, so the hop
        /// waits until the button is up again.
        /// </summary>
        private bool IsHopPutOff()
        {
            isHopWaiting = held.IsHeld && CanKeepMoving && Target == null && !CartTargeted;
            return isHopWaiting;
        }

        /// <summary>After every physics step.</summary>
        private void SwingOn()
        {
            float before = speedAhead;
            speedAhead = float.NegativeInfinity;
            isHopWaiting &= State == ApeState.Swing;
            if (!SwingsOn || Target == null || !IsAhead(TargetPoint))
            {
                return;
            }
            if (State == ApeState.Air)
            {
                if (StateTime > Time.fixedDeltaTime && !leapt && !climbingOver && !isLaunching)
                {
                    StartReach(Target, TargetPoint, 0f);
                }
                return;
            }
            if (State != ApeState.Swing || WaitsAboveCart || IsSameString(Hold, Target))
            {
                return;
            }
            Vector3 ahead = Flat(TargetPoint - HoldPoint).normalized, speed = swing.Velocity - HoldVelocity;
            speedAhead = Vector3.Dot(speed, ahead);
            float past = Vector3.Dot(swing.Position - HoldPoint, ahead), timing = Timing(speed, HoldPoint, TargetPoint);
            bool isFarEnough = past >= Tuning.SwingOnPast && timing >= Tuning.SwingOnTiming;
            bool isBestItGets = past > 0f && speedAhead < before && timing >= Tuning.SwingOnLeast && !GetsFarEnough(past, speed.magnitude);
            bool isTooLong = StateTime > Tuning.SwingOnLongest && past > 0f && timing > 0f;      // a wall or a slab can be in the way of a better one
            if (StateTime >= Tuning.SwingOnHang && (isFarEnough || isBestItGets || isTooLong))
            {
                LetGo(true, false, Tuning.SwingOnBoost);
            }
        }

        /// <summary>Whether this swing will still be fast enough at the place where it should let go. A weak one never gets there.</summary>
        private bool GetsFarEnough(float past, float speed)
        {
            float arm = Tuning.ArmLength, there = Mathf.Min(Tuning.SwingOnPast, 0.99f * arm);
            float rise = Mathf.Sqrt(Mathf.Max(0f, arm * arm - past * past)) - Mathf.Sqrt(arm * arm - there * there);
            float left = Mathf.Sqrt(Mathf.Max(0f, speed * speed - 2f * Tuning.Gravity * rise)), level = Mathf.Sqrt(1f - there * there / (arm * arm));
            return past < there && left * level >= Tuning.SwingOnTiming * Tuning.TimedReleaseSpeed;
        }

        /// <summary>
        /// The stick, or against it while the body swings back, so that every pass gets faster. With nothing ahead it stays below
        /// the hold instead of going round it.
        /// </summary>
        private Vector3 Pumped(Vector3 stick)
        {
            if (SwingsOn && (Target == null || !IsAhead(TargetPoint)) && FastestInSwing() > Mathf.Sqrt(2f * Tuning.Gravity * Tuning.ArmLength) * CalmShare)
            {
                return Vector3.zero;
            }
            bool isGoingBack = Vector3.Dot(swing.Velocity - HoldVelocity, stick) < -0.1f;
            return isGoingBack && SwingsOn ? stick * -Tuning.SwingOnPump : stick;
        }

        /// <summary>Only what is clearly ahead: a held button must not grab things at the side.</summary>
        private bool IsAhead(Vector3 point)
        {
            Vector3 way = Flat(point - Centre);
            return way.sqrMagnitude > 0.25f && Vector3.Angle(way, wanted) < Tuning.SwingOnWidth;
        }

        /// <summary>Two stretches of one string: going from one to the other gets nobody any further.</summary>
        private static bool IsSameString(Grip a, Grip b) => a.Kind == GripKind.Rope && a.Support != null && a.Support == b.Support;

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
