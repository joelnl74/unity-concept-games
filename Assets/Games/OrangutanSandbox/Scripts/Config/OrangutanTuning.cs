using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Every number that shapes jumping, grabbing, swinging, throwing and the leaf blower. Select Config/OrangutanTuning and
    /// edit it while the game runs: changes apply at once and, because this is an asset, they are kept when Play mode ends.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Tuning", fileName = "OrangutanTuning")]
    public class OrangutanTuning : ScriptableObject
    {

        [Header("On foot and in the air")]
        [Min(1f)] public float Gravity = 17f;
        [Min(0f)] public float RunSpeed = 6.6f;
        [Min(0f)] public float JumpSpeed = 7.8f;
        [Tooltip("Upward speed of the leap out of the cart, m/s.")]
        [Min(0f)] public float CartLeapSpeed = 8.2f;
        [Tooltip("Acceleration when starting to run and when stopping, m/s2.")]
        [Min(0f)] public float RunPull = 42f;
        [Min(0f)] public float StopPull = 30f;
        [Tooltip("A kerb or stair up to this high never stops it, however slowly it walks, m.")]
        [Range(0f, 0.4f)] public float StepHeight = 0.2f;
        [Tooltip("How fast it is lifted onto one when its own speed is not enough, m/s.")]
        [Min(0f)] public float StepLift = 1.6f;
        [Tooltip("Steering in mid-air, m/s2.")]
        [Min(0f)] public float AirControl = 15f;
        [Tooltip("Share of the run speed left while carrying something heavier than 5 kg.")]
        [Range(0f, 1f)] public float HeavyCarry = 0.8f;
        [Tooltip("A press of Space this many seconds too early still counts.")]
        [Range(0f, 0.5f)] public float PressBuffer = 0.16f;

        [Header("Landing")]
        [Tooltip("Landing speed that counts as hard, m/s. 10 is a fall of about 3 m.")]
        [Min(0f)] public float HardImpact = 10f;
        [Tooltip("A fall this deep, m, at the speed below, m/s, ends in a roll.")]
        [Min(0f)] public float TumbleFall = 7.5f;
        [Min(0f)] public float TumbleImpact = 13f;

        [Header("How far away a hold can be, m")]
        [Min(0f)] public float RangeOnFoot = 4.6f;
        [Min(0f)] public float RangeAir = 7.5f;
        [Min(0f)] public float RangeCart = 8.3f;
        [Min(0f)] public float RangeSwing = 11.5f;

        [Header("Flying to a hold")]
        [Tooltip("Average flight speed from a standstill: on foot, or after a release at the end of a swing, m/s.")]
        [Min(1f)] public float ReachSpeed = 9f;
        [Tooltip("The same after a badly timed release, while swinging away from the next hold, m/s.")]
        [Min(1f)] public float ReachSpeedBackswing = 5f;
        [Tooltip("Average flight speed after a well timed release, m/s.")]
        [Min(1f)] public float ReachSpeedTimed = 22f;
        [Tooltip("A well timed flight rises as high as one at this speed, however fast it is. Higher is flatter, and too flat clips the edges of the roofs, m/s.")]
        [Min(1f)] public float ArcSpeedTimed = 12.5f;
        [Tooltip("No flight takes longer than this, s. A longer flight is a higher arc.")]
        [Min(0.3f)] public float LongestFlight = 1.55f;
        [Tooltip("How fast the speed can change at a release, in flight and at a grab, m/s2. Divided by 50 it is the largest jump in speed within one physics step, m/s.")]
        [Range(50f, 400f)] public float FlightPull = 175f;
        [Tooltip("No flight goes faster than this, also when something held it up on the way, m/s.")]
        [Min(5f)] public float MaxFlightSpeed = 30f;
        [Tooltip("Top speed at which a hand closes, m/s. A faster flight slows down just before. All of this goes into the swing.")]
        [Min(3f)] public float GrabSpeed = 12f;
        [Tooltip("The hand closes when the arm is square to the flight, so that the swing starts with all of its speed. The most the arm leans for that when coming down on a hold, degrees from hanging straight down.")]
        [Range(0f, 80f)] public float GrabTiltFalling = 70f;
        [Tooltip("The same when coming up to it, degrees.")]
        [Range(0f, 80f)] public float GrabTiltRising = 30f;
        [Tooltip("Speed towards the next hold that counts as a perfectly timed release, m/s.")]
        [Min(0.1f)] public float TimedReleaseSpeed = 5f;
        [Tooltip("Speed away from the next hold that counts as a completely mistimed release, m/s.")]
        [Min(0.1f)] public float BackswingSpeed = 2f;

        [Header("Choosing a hold: favour grabs that keep speed")]
        [Tooltip("Score for a hold where the arm would be square to the direction of travel. 0 ignores velocity. For scale: looking straight at a hold is worth 7.")]
        [Range(0f, 15f)] public float PerpendicularWeight = 2f;
        [Tooltip("Current speed at which that score counts in full, m/s. Slower than this it fades out, so standing jumps are not affected.")]
        [Min(0.1f)] public float PerpendicularFullSpeed = 6f;

        [Header("Choosing a hold: long bars, walls and released holds")]
        [Tooltip("On a long bar the hand goes for the spot this many seconds further along the way it is moving.")]
        [Range(0f, 0.5f)] public float LookAhead = 0.2f;
        [Tooltip("And this much further the way the stick and camera point, m.")]
        [Range(0f, 3f)] public float SpanLead = 1.2f;
        [Tooltip("Score lost by a hold on a wall when the player wants to go on through that wall. For scale: looking straight at a hold is worth 7. Holds without a wall normal are not affected.")]
        [Range(0f, 15f)] public float OnwardWeight = 3f;
        [Tooltip("A hold that was just let go is left out for this long, s.")]
        [Range(0f, 2f)] public float IgnoreReleased = 0.8f;
        [Tooltip("Another hold has to score this much better before the target changes, so that it does not flicker.")]
        [Range(0f, 5f)] public float KeepTarget = 1.5f;

        [Header("Giving speed back after a bad grab")]
        [Tooltip("A grab that keeps less than this share of the speed gets some back.")]
        [Range(0f, 1f)] public float KeepAtLeast = 0.9f;
        [Tooltip("Share of the lost speed that is returned, along the swing.")]
        [Range(0f, 1f)] public float ReturnShare = 0.5f;
        [Tooltip("Never return more than this, m/s.")]
        [Min(0f)] public float MaxReturn = 2.5f;

        [Header("Arm")]
        [Tooltip("Hold to torso while hanging, m.")]
        [Range(0.6f, 1.3f)] public float ArmLength = 0.92f;
        [Tooltip("The most the arm gives on an imperfect grab, m. 0 is a stiff arm.")]
        [Range(0f, 0.4f)] public float MaxStretch = 0.16f;
        [Tooltip("Stretch per m/s of speed that the arm had to stop, m.")]
        [Range(0f, 0.1f)] public float StretchPerSpeed = 0.03f;
        [Tooltip("How fast a stretched arm pulls back in, m/s.")]
        [Min(0.05f)] public float StretchRecovery = 0.6f;

        [Header("Swinging")]
        [Tooltip("Top speed that pumping and falling can build up on a hold, m/s. A grab may bring more, see Grab Brake.")]
        [Min(1f)] public float MaxSwingSpeed = 10.5f;
        [Tooltip("How fast the arm brakes speed above that after a fast grab, m/s2. Speed that is still there at the release goes on into the next flight.")]
        [Min(1f)] public float GrabBrake = 120f;
        [Tooltip("Speed at which the body moves out of a slab or wall that it started in, m/s.")]
        [Min(0.1f)] public float WayOutSpeed = 3f;
        [Tooltip("Push from the stick, m/s2.")]
        [Min(0f)] public float SwingPush = 13f;
        [Tooltip("Speed lost per second while pushing.")]
        [Range(0f, 2f)] public float DragPushing = 0.25f;
        [Tooltip("Speed lost per second with the stick released.")]
        [Range(0f, 2f)] public float DragIdle = 0.9f;
        [Tooltip("Speed kept when bouncing off a wall. Speed along the wall is not touched.")]
        [Range(0f, 1f)] public float WallBounce = 0.35f;

        [Header("Swinging on while the button is held")]
        [Tooltip("A press longer than this is no tap any more: it swings on from hold to hold until the button comes up, s.")]
        [Range(0.1f, 0.6f)] public float KeepMovingAfter = 0.25f;
        [Tooltip("It stays on a hold for at least this long, s.")]
        [Range(0.04f, 0.6f)] public float SwingOnHang = 0.1f;
        [Tooltip("How well timed a release has to be, as a share of a perfect one.")]
        [Range(0.3f, 1f)] public float SwingOnTiming = 0.75f;
        [Tooltip("And how far the body has to be past the hold by then, m. More is a longer swing on every hold; the arm is 0.92.")]
        [Range(0f, 0.8f)] public float SwingOnPast = 0.66f;
        [Tooltip("Top speed on a hold, m/s. Lower than Max Swing Speed makes it calmer: every hold can be seen. Own timing with short presses stays faster.")]
        [Min(3f)] public float SwingOnSpeed = 7.5f;
        [Tooltip("How much faster than from a standstill it flies, as a share of what a perfectly timed press gives. 0 is a wide arc.")]
        [Range(0f, 1f)] public float SwingOnBoost = 0.12f;
        [Tooltip("When a swing forward gets slower again it lets go after all, if the release is at least this good. Lower starts sooner from hanging still.")]
        [Range(0.1f, 1f)] public float SwingOnLeast = 0.5f;
        [Tooltip("After this long on one hold any swing forward will do, s. For holds next to a wall, where a good one is not possible.")]
        [Min(0.5f)] public float SwingOnLongest = 2.5f;
        [Tooltip("Only holds this close to the direction of the stick, degrees.")]
        [Range(10f, 90f)] public float SwingOnWidth = 60f;
        [Tooltip("Help with swinging: the share of the push it gets on the way back, with the stick held forward. 0 leaves that to the player.")]
        [Range(0f, 1f)] public float SwingOnPump = 1f;

        [Header("Letting go")]
        [Tooltip("Share of the swing speed kept when just dropping (C or Ctrl).")]
        [Range(0f, 1f)] public float DropKeeps = 1f;
        [Tooltip("Share of the sideways speed kept when hopping off with nothing to grab.")]
        [Range(0f, 1f)] public float HopKeeps = 1f;
        [Tooltip("Upward speed of that hop, m/s. Enough to clear a parapet from the hold below it.")]
        [Min(0f)] public float HopSpeed = 9.4f;

        [Header("Throwing")]
        [Tooltip("Speed of the lightest and of a 9 kg prop, m/s.")]
        [Min(0f)] public float ThrowLight = 16f;
        [Min(0f)] public float ThrowHeavy = 10f;
        [Tooltip("How far above the middle of the picture a throw goes, m per m.")]
        [Range(0f, 1f)] public float ThrowLift = 0.16f;

        [Header("Leaf blower")]
        [Tooltip("How far the wind reaches, m.")]
        [Min(0.1f)] public float BlowRange = 8f;
        [Tooltip("Half the width of the jet, degrees.")]
        [Range(1f, 90f)] public float BlowAngle = 32f;
        [Tooltip("Push on a prop right in front, m/s2.")]
        [Min(0f)] public float BlowPush = 26f;
        [Tooltip("Push back on the orangutan in the air and on foot, m/s2.")]
        [Min(0f)] public float BlowThrustAir = 13f;
        [Min(0f)] public float BlowThrustGround = 9f;
        [Tooltip("Push back on the cart, N.")]
        [Min(0f)] public float BlowThrustCart = 420f;

        [Header("Walls, trunks, lips and low obstacles")]
        [Tooltip("How it moves on them.")]
        public ClimbConfig Climb;
        [Tooltip("How that looks.")]
        public ClimbPoseConfig ClimbPose;
    }
}
