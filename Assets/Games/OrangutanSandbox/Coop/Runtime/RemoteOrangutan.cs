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
        private const float HeavyMass = 5f;             // kg, as in OrangutanController
        private const float BlowerVolume = 0.5f, BlowerFade = 6f, GustsPerSecond = 40f;

        [SerializeField] private CoopConfig config;
        [SerializeField] private OrangutanTuning tuning;
        [SerializeField] private OrangutanPose pose;
        [SerializeField] private CapsuleCollider capsule;
        [SerializeField, Tooltip("The sound of the leaf blower on this orangutan")]
        private AudioSource blower;

        private readonly SnapshotTrack<OrangutanSnapshot> track = new SnapshotTrack<OrangutanSnapshot>(CoopTime.Partner);
        private readonly Queue<MomentReport> moments = new Queue<MomentReport>();
        private SandboxGame game;
        private OrangutanSnapshot shown;
        private double stateSince, actSince;
        private IdleAct act;
        private int actHand;
        private float lookYaw, lookPitch, blowSound;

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
        public bool CarriesHeavy => Carried != null && Carried.Body.mass > HeavyMass;
        public bool RidesAlong => State == ApeState.Cart && Seat == CartSeat.Passenger;
        /// <summary>Until its window has told which, the seat that is left.</summary>
        public CartSeat Seat => game.Cart.OtherSeat != CartSeat.None ? game.Cart.OtherSeat : game.Cart.OwnSeat == CartSeat.Driver ? CartSeat.Passenger : CartSeat.Driver;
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
        public Vector3 ReachPoint => ReachingCart ? game.Cart.SeatAt(Seat).position + Vector3.up * 0.8f : Hold != null ? HoldPoint : transform.position + Vector3.up * 2f;
        public PropItem Carried { get; private set; }
        public bool Blowing => shown.UsesTool && Carried != null && Carried.IsBlower;
        public bool IsPhotographing => shown.UsesTool && Carried != null && Carried.IsCamera;
        public bool IsSelfie => shown.IsSelfie && IsPhotographing;
        public Vector3 WallNormal { get; private set; }
        /// <summary>Of the thing it climbs on, as that moves in this window.</summary>
        public Vector3 WallVelocity { get; private set; }
        public bool IsHeldBack => shown.IsHeldBack;
        public Vector3 LedgePoint => shown.HasLedgePoint ? shown.LedgePoint : Centre;
        public float MoveShare { get; private set; }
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
            pose.Follow(IdleAct.None, 1, 0f);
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
                track.Add(snapshot, CoopTime.Heard);
            }
        }

        public void Receive(in MomentReport moment)
        {
            if (moment.IsValid)
            {
                moments.Enqueue(moment);
            }
        }

        /// <summary>It has this in hand now.</summary>
        public void Take(PropItem prop)
        {
            Carried = prop;
            prop.PickUp(pose.CarryHand);
            game.Audio.PlayAt("pickup", Centre, 0.6f);
        }

        /// <summary>And no longer. Where it goes from there is told about the prop itself.</summary>
        public void LetGo(bool isThrown)
        {
            Carried = null;
            if (isThrown)
            {
                pose.PlayThrow();
                game.Audio.PlayAt("throw", Centre, 0.6f);
            }
        }

        private void LateUpdate()
        {
            if (!track.Sample(CoopTime.Now, config.InterpolationDelay, config.MaxExtrapolation, config.JumpDistance,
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
            WallNormal = next.State == State ? Vector3.Slerp(shown.WallNormal, next.WallNormal, blend) : shown.WallNormal;
            FollowMover(next, blend, ref position);
            MoveShare = next.State == State ? Mathf.Lerp(shown.MoveShare, next.MoveShare, blend) : Mathf.Lerp(shown.MoveShare, next.State == ApeState.Climb ? 0f : 1f, blend);
            pose.ExternalStyle = Hold != null ? shown.GrabStyle : DefaultStyle;
            Velocity = Vector3.Lerp(shown.Velocity, next.Velocity, blend);
            lookYaw = Mathf.LerpAngle(shown.LookYaw, next.LookYaw, blend);
            lookPitch = Mathf.Lerp(shown.LookPitch, next.LookPitch, blend);
            if (State == ApeState.Cart)
            {
                // the cart in this window decides, or it would sit beside the seat
                var cart = game.Cart.transform;
                transform.SetPositionAndRotation(game.Cart.SeatAt(Seat).position, cart.rotation);
                Facing = cart.eulerAngles.y;
            }
            else
            {
                Facing = Mathf.LerpAngle(shown.Facing, next.Facing, blend);
                transform.SetPositionAndRotation(position, Quaternion.identity);
            }
            FollowAct();
            Blow(Time.deltaTime);
            while (moments.Count > 0 && track.Clock.Unwrap(moments.Peek().Clock) <= track.PlayTime)
            {
                Repeat(moments.Dequeue().Read());
            }
        }

        /// <summary>
        /// A wave, sitting down and all that: its own window decides, here it only starts and ends with it. The first report of an act
        /// was sent as it began. Somebody who comes in the middle knows roughly since when, and better with every step of the age.
        /// </summary>
        private void FollowAct()
        {
            double told = track.Clock.Unwrap(shown.Clock), from = told - shown.ActAge - OrangutanSnapshot.ActAgeStep, until = told - shown.ActAge;
            if (shown.Act != act || shown.ActHand != actHand)
            {
                act = shown.Act;
                actHand = shown.ActHand;
                actSince = until;
            }
            actSince = System.Math.Min(shown.IsActAgeOpen ? actSince : System.Math.Max(actSince, from), until);
            pose.Follow(act, actHand, Mathf.Max(0f, (float)(track.PlayTime - actSince)));
        }

        private void Repeat(in SandboxFeedback.Report moment)
        {
            game.Feedback.Repeat(moment, pose);
            if (moment.Moment == Moment.CartLanding)
            {
                game.Cart.Press(Seat);
            }
            if (moment.Moment == Moment.HardLanding)
            {
                game.Noise(moment.Point, game.Rules.LandingNoiseMax);
            }
        }

        /// <summary>
        /// Its window blows the props about. Here it is heard and seen, and the townspeople and the cart feel it where they are decided.
        /// </summary>
        private void Blow(float dt)
        {
            blowSound = Mathf.MoveTowards(blowSound, Blowing ? 1f : 0f, dt * BlowerFade);
            blower.volume = blowSound * BlowerVolume;
            blower.pitch = 0.75f + blowSound * 0.35f;
            if (!Blowing)
            {
                return;
            }
            var way = AimForward;
            if (Random.value < dt * GustsPerSecond)
            {
                game.Fx.Gust(Carried.transform.position + way * 0.7f, way);
            }
            if (State == ApeState.Cart && !game.Cart.IsMirror)
            {
                game.Cart.Body.AddForce(-way * (tuning.BlowThrustCart * dt), ForceMode.Impulse);
            }
            if (!game.DecidesWorld)
            {
                return;
            }
            var from = Centre + Vector3.up * 0.2f;
            foreach (var person in game.Level.People)
            {
                var to = person.transform.position + Vector3.up * 0.8f - from;
                float near = 1f - Mathf.Clamp01(to.magnitude / tuning.BlowRange);
                if (near > 0f && Vector3.Angle(to, way) < tuning.BlowAngle)
                {
                    person.Blow(way, near);
                }
            }
        }

        /// <summary>On something that moves, its place on that counts, or it would hang beside it.</summary>
        private void FollowMover(in OrangutanSnapshot next, float blend, ref Vector3 position)
        {
            WallVelocity = Vector3.zero;
            if (shown.Mover == 0u)
            {
                return;
            }
            foreach (ContactSupport support in game.Level.Movers)
            {
                if (support != null && OrangutanSnapshot.MoverId(support) == shown.Mover)
                {
                    Vector3 local = next.Mover == shown.Mover ? Vector3.Lerp(shown.OnMoverAt, next.OnMoverAt, blend) : shown.OnMoverAt;
                    position = ContactSupport.ToWorld(support.transform, local);
                    WallVelocity = support.VelocityAt(position);
                    return;
                }
            }
        }

        private Grip GripAt(int index) => index >= 0 && index < game.Level.Grips.Count ? game.Level.Grips[index] : null;
    }
}
