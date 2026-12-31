using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How the golf cart drives, slides, rights itself and rolls on without a driver. Read every physics step, so edits apply during Play mode.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Golf Cart Config", fileName = "GolfCartConfig")]
    public class GolfCartConfig : ScriptableObject
    {
        [Header("Speed")]
        [Tooltip("Top speed forwards, m/s.")]
        [Min(1f)] public float TopSpeed = 13.5f;
        [Tooltip("Top speed in reverse, m/s.")]
        [Min(0f)] public float ReverseSpeed = 4.5f;
        [Tooltip("Acceleration, m/s2. At 12.5, full speed takes about 7 m, less than the way to the cafe.")]
        [Min(0f)] public float Pull = 12.5f;
        [Tooltip("Braking when steering against the direction of travel, m/s2.")]
        [Min(0f)] public float BrakePull = 14f;

        [Header("Steering")]
        [Tooltip("Largest wheel angle at standstill, degrees.")]
        [Range(5f, 60f)] public float SteerSlow = 34f;
        [Tooltip("Largest wheel angle at top speed, degrees.")]
        [Range(1f, 60f)] public float SteerFast = 11f;
        [Tooltip("How quickly the wheels turn, degrees per second.")]
        [Min(1f)] public float SteerRate = 130f;

        [Header("Grip")]
        [Tooltip("Front tyre grip, in g.")]
        [Min(0f)] public float FrontGrip = 1.6f;
        [Tooltip("Rear tyre grip, in g. Lower than the front, so tight corners end in a small slide.")]
        [Min(0f)] public float RearGrip = 1f;
        [Tooltip("Rear tyre grip with the handbrake on, in g.")]
        [Min(0f)] public float HandbrakeGrip = 0.45f;
        [Tooltip("Degrees of slide before the cart starts to straighten itself.")]
        [Range(0f, 45f)] public float SlideCatch = 7f;

        [Header("Wheels and suspension")]
        [Tooltip("Wheel radius of the model, m.")]
        [Min(0.05f)] public float WheelRadius = 0.235f;
        [Tooltip("How far above the ground each wheel's ray starts, m.")]
        [Min(0.1f)] public float RayTop = 0.55f;
        [Tooltip("How far a wheel can drop to reach the ground, m.")]
        [Range(0.06f, 0.4f)] public float Slack = 0.10f;
        [Tooltip("Upward kick when a front wheel meets a kerb at top speed, m/s.")]
        [Min(0f)] public float KerbHop = 2.4f;

        [Header("Getting in")]
        [Tooltip("From the outside of the cart to the middle of the orangutan, at most, m.")]
        [Range(0.5f, 3f)] public float EnterReach = 1.7f;

        [Header("Falling over")]
        [Tooltip("Seconds on its side before the cart hops back up.")]
        [Min(0f)] public float RightingDelay = 0.25f;
        [Tooltip("Seconds it may take before the cart is put back on the road instead.")]
        [Min(0.1f)] public float RightingTime = 1.6f;
        [Tooltip("Upward speed of that hop, m/s.")]
        [Min(0f)] public float RightingHop = 3.6f;
        [Tooltip("Below this height the cart is in the bay and gets fished out, m.")]
        public float SinkHeight = -1.2f;

        [Header("Rolling on without a driver")]
        [Tooltip("Slowest speed at which a cart that was left keeps rolling, m/s.")]
        [Min(0f)] public float CruiseMinStart = 2f;
        [Tooltip("The cart matches the orangutan's progress over this many seconds, not each swing.")]
        [Min(0.5f)] public float PaceMemory = 5f;
        [Tooltip("Fastest it goes by itself, m/s.")]
        [Min(0f)] public float CruiseTopSpeed = 13.5f;
        [Tooltip("How quickly it speeds up, and how quickly once the orangutan is far ahead of it, m/s2.")]
        [Min(0.1f)] public float CruisePull = 2.5f;
        [Min(0.1f)] public float CatchUpPull = 6f;
        [Tooltip("How quickly it slows down, m/s2.")]
        [Min(0.1f)] public float CruiseBrake = 4.5f;
        [Tooltip("Fastest it goes by itself where the stunt ends, so that dropping in is no lottery, m/s. How big that area is, is in SandboxRules.")]
        [Min(0f)] public float FinishSpeed = 4f;
        [Tooltip("It only takes its time there once the orangutan is less than this far ahead, m.")]
        [Min(0f)] public float FinishGap = 10f;
        [Tooltip("How far it drifts across the lane, m.")]
        [Min(0f)] public float CruiseDrift = 2.2f;
        [Tooltip("It slows down for a bend that is too tight for its wheels at that speed, but never below this, m/s.")]
        [Min(0.5f)] public float TightBendSpeed = 2.5f;
        [Tooltip("It stops by itself after this many seconds.")]
        [Min(1f)] public float CruiseTimeout = 75f;
        [Tooltip("It stops once the orangutan has stood on the ground for this many seconds.")]
        [Min(0f)] public float CruiseGiveUp = 5f;

        [Header("Which loop it follows")]
        [Tooltip("Only a loop whose middle is less than this far away counts, m.")]
        [Min(0.5f)] public float LoopReach = 6f;
        [Tooltip("How well the cart has to head along it: 1 is exactly, 0 is straight across.")]
        [Range(0f, 1f)] public float LoopHeading = 0.3f;
        [Tooltip("Where two loops meet, it keeps the one it has until the other is this much nearer, m.")]
        [Min(0f)] public float LoopHold = 1.5f;

        [Header("Crashes")]
        [Tooltip("Slowest hit that counts as a crash, m/s.")]
        [Min(0f)] public float CrashSpeed = 3.5f;
        [Tooltip("How far a crash is heard, m per m/s.")]
        [Min(0f)] public float NoisePerSpeed = 1.5f;
        [Tooltip("The furthest a crash is ever heard, m.")]
        [Min(0f)] public float NoiseMax = 14f;

        [Header("Motor sound")]
        [Range(0f, 1f)] public float MotorIdleVolume = 0.10f;
        [Range(0f, 1f)] public float MotorSpeedVolume = 0.22f;
        [Range(0.1f, 3f)] public float MotorIdlePitch = 0.7f;
        [Range(0f, 3f)] public float MotorSpeedPitch = 1.1f;
    }
}
