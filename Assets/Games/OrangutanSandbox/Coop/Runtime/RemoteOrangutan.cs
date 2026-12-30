using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// The orangutan of the other player: no motor, no input and no camera. It shows what that player's window reported a moment
    /// ago, and OrangutanPose draws the rest the same way as for one's own.
    /// </summary>
    [DefaultExecutionOrder(-20)]        // before the pose looks at it
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(OrangutanPose))]
    public sealed class RemoteOrangutan : MonoBehaviour, IOrangutan
    {
        private const float CentreHeight = 0.55f;       // torso above the feet, as in OrangutanController
        private const int DefaultStyle = -1;
        private const float StandsStill = 0.15f;        // m/s; slower than any walk

        [SerializeField] private CoopConfig config;
        [SerializeField] private OrangutanTuning tuning;
        [SerializeField] private OrangutanPose pose;
        [SerializeField] private CapsuleCollider capsule;

        private readonly SnapshotTrack<OrangutanSnapshot> track = new SnapshotTrack<OrangutanSnapshot>();
        private readonly Queue<MomentReport> moments = new Queue<MomentReport>();
        private SandboxGame game;
        private OrangutanSnapshot shown;
        private double stateSince;
        private float lookYaw, lookPitch;

        public int Number { get; private set; }
        public SnapshotTrack<OrangutanSnapshot> Track => track;

        public ApeState State { get; private set; } = ApeState.Air;
        public float StateTime => Mathf.Max(0f, (float)(track.PlayTime - stateSince));
        public Vector3 Centre => transform.position + Vector3.up * CentreHeight;
        public Vector3 Velocity { get; private set; }
        public float Facing { get; private set; }
        /// <summary>The other window does not report the stick, so this is read from how fast it goes.</summary>
        public Vector3 MoveInput
        {
            get
            {
                var flat = Vector3.ProjectOnPlane(Velocity, Vector3.up);
                return State != ApeState.Ground || flat.magnitude < StandsStill ? Vector3.zero : Vector3.ClampMagnitude(flat / RunLimit, 1f);
            }
        }
        public float RunLimit => tuning.RunSpeed;
        public bool CarriesHeavy => false;
        public Vector3 AimForward => Quaternion.Euler(lookPitch, lookYaw, 0f) * Vector3.forward;
        public bool LandedHard => shown.LandedHard;
        public Grip Hold { get; private set; }
        public Vector3 HoldPoint => Hold != null ? Hold.ToWorld(shown.HoldLocal) : Centre;
        public int HandSide => shown.HandSide;
        public Vector3 SwingUp => State == ApeState.Swing && Hold != null ? (HoldPoint - Centre).normalized : Vector3.up;
        public Grip Target { get; private set; }
        public Vector3 TargetPoint => shown.TargetPoint;
        public bool CartTargeted => shown.CartTargeted;
        public bool ReachingCart => shown.ReachingCart;
        public Vector3 ReachPoint => ReachingCart ? game.Cart.SeatPosition + Vector3.up * 0.8f : Hold != null ? HoldPoint : transform.position + Vector3.up * 2f;
        /// <summary>Carried things are not shared yet.</summary>
        public PropItem Carried => null;
        public bool Blowing => shown.Blowing;
        public OrangutanTuning Tuning => tuning;

        public void Foresee(float seconds, out Vector3 moved, out Vector3 velocity, out float facing)
        {
            velocity = Vector3.ProjectOnPlane(Velocity, Vector3.up);
            moved = velocity * seconds;
            facing = Facing;
        }

        public void Begin(SandboxGame town, int number)
        {
            game = town;
            Number = number;
            Facing = lookYaw = transform.eulerAngles.y;
            GetComponent<Rigidbody>().interpolation = RigidbodyInterpolation.None;      // placed every frame already
            pose.Init(this, game);
            // the cart is simulated by its owner; there it must not run into this one as if it were a wall
            foreach (var part in game.Cart.GetComponentsInChildren<Collider>())
            {
                Physics.IgnoreCollision(capsule, part);
            }
        }

        /// <summary>It takes up room: on its feet or in the air, not on a hold, in the cart or in the water.</summary>
        public bool IsSolid => capsule.enabled;

        /// <summary>The own orangutan keeps its distance by itself, see KeepDistance.</summary>
        public void PassThrough(Collider own) => Physics.IgnoreCollision(capsule, own);

        public void Receive(in OrangutanSnapshot snapshot)
        {
            if (snapshot.IsValid(game.Level.Grips.Count))
            {
                track.Add(snapshot, Time.unscaledTimeAsDouble);
            }
        }

        public void Receive(in MomentReport moment)
        {
            if (moment.IsValid)
            {
                moments.Enqueue(moment);
            }
        }

        private void LateUpdate()
        {
            if (!track.Sample(Time.unscaledTimeAsDouble, config.InterpolationDelay, config.MaxExtrapolation, config.JumpDistance,
                out shown, out var next, out float blend, out var position))
            {
                // Only the visible part turns. Not done in Begin: the host spawns first and sends this rotation to the owner after that.
                transform.rotation = Quaternion.identity;
                return;
            }
            if (shown.State != State)
            {
                State = shown.State;
                stateSince = track.PlayTime;
                capsule.enabled = State == ApeState.Ground || State == ApeState.Air || State == ApeState.Flop;
            }
            Hold = GripAt(shown.HoldIndex);
            Target = GripAt(shown.TargetIndex);
            pose.ExternalStyle = Hold != null ? shown.GrabStyle : DefaultStyle;
            Velocity = Vector3.Lerp(shown.Velocity, next.Velocity, blend);
            lookYaw = Mathf.LerpAngle(shown.LookYaw, next.LookYaw, blend);
            lookPitch = Mathf.Lerp(shown.LookPitch, next.LookPitch, blend);
            if (State == ApeState.Cart)
            {
                // the cart in this window decides, or it would sit beside the seat
                var cart = game.Cart.transform;
                transform.SetPositionAndRotation(game.Cart.SeatPosition, cart.rotation);
                Facing = cart.eulerAngles.y;
            }
            else
            {
                Facing = Mathf.LerpAngle(shown.Facing, next.Facing, blend);
                transform.SetPositionAndRotation(position, Quaternion.identity);
            }
            while (moments.Count > 0 && track.Unwrap(moments.Peek().Clock) <= track.PlayTime)
            {
                Repeat(moments.Dequeue().Read());
            }
        }

        private void Repeat(in SandboxFeedback.Report moment)
        {
            game.Feedback.Repeat(moment, pose);
            if (moment.Moment == Moment.HardLanding)
            {
                game.Noise(moment.Point, game.Rules.LandingNoiseMax);
            }
        }

        private Grip GripAt(int index) => index >= 0 && index < game.Level.Grips.Count ? game.Level.Grips[index] : null;
    }
}
