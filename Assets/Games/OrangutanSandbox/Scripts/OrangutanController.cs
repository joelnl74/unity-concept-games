using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    public enum ApeState { Ground, Air, Reach, Swing, Cart, Flop, Climb, Mantle, Vault }
    public enum Interaction { None, EnterCart, LeaveCart, PickUp, PutDown, Snatch, GiveBack, Drink }

    /// <summary>
    /// The orangutan. One traversal button (Space) does everything: jump, reach for a hold, let go towards the next one,
    /// or drop into the cart. The game picks the hold and the hand; momentum carries from one swing to the next.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(OrangutanPose))]
    public partial class OrangutanController : MonoBehaviour, IOrangutan
    {
        /// <summary>What one grab did to the speed: Before is the last step of flight, After the first step on the hold.</summary>
        public struct GrabReport
        {
            public string Hold;
            public float Before, After, Returned, Stretch;
            public float Kept => After / Mathf.Max(Before, 0.01f);
        }

        const float CentreHeight = 0.55f;    // torso height above the feet
        const float CatchDistance = 0.45f;   // the hand closes this far before the hanging position
        const float ReachHeight = 0.8f;      // the capsule is this short while flying to a hold
        const float HeavyMass = 5f;          // kg; carried with both hands
        const float SunkHeight = -1.35f;
        const float GroundTurn = 620f;       // degrees per second
        const float MostLate = 0.4f;         // s, by which a flight may take longer than planned
        const float WallAhead = 0.6f;       // m
        const float SoftHit = 3f;           // m/s, into a wall next to a hold
        const float SlowestGrab = 3f;       // m/s; no slower than this at the end of a flight that ran into something
        const float ParkedBelow = 1f;       // m/s
        const float Bump = 4f;              // m/s, lost in one step: it ran into something
        const float LeapTiming = 0.04f;      // a leap from the cart flies a little faster than a jump, but is no timed release

        static readonly Collider[] blown = new Collider[64];     // props and people in the wind of the blower

        [SerializeField] OrangutanTuning tuning;
        [SerializeField] AudioSource blower;
        [SerializeField] PlayerInputReader input;

        /// <summary>Tests swap in a copy, so they never write to the asset.</summary>
        public OrangutanTuning Tuning { get => tuning; set => tuning = value; }
        /// <summary>Who plays this one. Switched off when that is somebody at another machine.</summary>
        public PlayerInputReader Input => input;
        /// <summary>Everything visible hangs under this.</summary>
        public Transform Visual => pose.Visual;
        public int GrabCount { get; private set; }
        public GrabReport LastGrab { get; private set; }
        public float AverageKept { get; private set; }       // share of the speed kept, over every grab since the start
        public float ArmStretch => State == ApeState.Swing ? Mathf.Max(0f, (swing.Position - HoldPoint).magnitude - Tuning.ArmLength) : 0f;

        public ApeState State { get; private set; } = ApeState.Air;
        public Rigidbody Body { get; private set; }
        /// <summary>Null from the moment it is switched off or removed.</summary>
        public Grip Hold
        {
            get => hold;
            private set
            {
                if (ReferenceEquals(hold, value))
                {
                    return;
                }
                if (hold is not null)
                {
                    hold.Lost -= OnHoldLost;
                }
                hold = value;
                if (hold is not null)
                {
                    hold.Lost += OnHoldLost;
                }
            }
        }
        /// <summary>Where the hand is or will be, in the world. On a long bar or a moving hold this is not Hold.Position.</summary>
        public Vector3 HoldPoint => Hold != null ? Hold.ToWorld(holdLocal) : Centre;
        /// <summary>How fast that point moves in the world, m/s. Zero on a building.</summary>
        public Vector3 HoldVelocity => Hold != null ? Hold.VelocityAt(HoldPoint) : Vector3.zero;
        public Grip Target { get => Grip.IsAlive(target) ? target : null; private set => target = value; }          // the hold Space would go for right now
        /// <summary>The spot on the target that the hand would go for.</summary>
        public Vector3 TargetPoint => Target != null ? target.ToWorld(targetLocal) : Centre;
        public bool CartTargeted { get; private set; }    // Space would drop into the cart
        public Grip Upcoming { get => Grip.IsAlive(upcoming) ? upcoming : null; private set => upcoming = value; }        // in mid-flight: the hold Space will go for after the grab
        public Vector3 UpcomingPoint => Upcoming != null ? upcoming.ToWorld(upcomingLocal) : Centre;
        public bool UpcomingCart { get; private set; }

        /// <summary>Finds the holds in reach. Another one has to give the same answers as LinearGripQuery.</summary>
        public IGripQuery GripSearch { get; set; } = new LinearGripQuery();
        /// <summary>The last question to it, and everything it found, with a reason for each rejection. Only read these.</summary>
        public GripQuery LastQuery { get; private set; }
        public List<GripCandidate> Candidates { get; } = new List<GripCandidate>(256);
        public GripRegistry Registry { get; } = new GripRegistry();
        /// <summary>For the overlay: also tests the path to holds that already lost, so that every reason is known.</summary>
        public bool ExplainsAll { get; set; }
        /// <summary>The room it needs to stand.</summary>
        public BodySize Size => new BodySize(capsule.radius, standHeight);
        /// <summary>Hands that could take the next hold. While hanging with something in the other hand, only the one that holds on now.</summary>
        public HandMask FreeHands
        {
            get
            {
                if (Carried == null)
                {
                    return HandMask.Both;
                }
                bool isHanging = State == ApeState.Swing || State == ApeState.Reach || State == ApeState.Climb || IsJustReleased;
                return isHanging && HandSide > 0 ? HandMask.Right : HandMask.Left;     // on foot things are carried on the right
            }
        }
        public bool ReachingCart => State == ApeState.Reach && reachCart;
        public bool RidesAlong => State == ApeState.Cart && cart.OwnSeat == CartSeat.Passenger;
        /// <summary>
        /// Whether the target is worth pointing out. Space works either way, but the marker would be in the way while
        /// aiming or blowing something on foot, and in a cart that is parked or already past the hold.
        /// </summary>
        public bool MarksTarget
        {
            get
            {
                if (State == ApeState.Reach || IsPhotographing) return false;
                if (State != ApeState.Cart) return CartTargeted || !(OnFeet && Carried != null);
                var v = cart.Body.linearVelocity;
                return Target != null && v.magnitude > 3f && Vector3.Dot(v, TargetPoint - Centre) > 0f;
            }
        }
        public PropItem Carried { get; private set; }
        public PropItem NearProp { get; private set; }
        public bool NearCart { get; private set; }
        /// <summary>Somebody within reach who has something to take, or wants back what is being carried.</summary>
        public Townsperson NearPerson { get; private set; }
        /// <summary>It sits in a cart that stands still or nearly so.</summary>
        bool IsParked => State == ApeState.Cart && Mathf.Abs(cart.Speed) < ParkedBelow;
        /// <summary>What E does right now. The key and the prompt both go by this. The cart comes before a prop, and getting out of a parked one too.</summary>
        public Interaction Interaction
        {
            get
            {
                if (State == ApeState.Cart && (NearProp == null || IsParked)) return Interaction.LeaveCart;
                if (NearCart) return Interaction.EnterCart;
                if (NearPerson != null && (Carried != null || NearPerson.Things.Loot != null)) return Carried != null ? Interaction.GiveBack : Interaction.Snatch;
                if (Carried != null) return pose.IsDrinking ? Interaction.None : State == ApeState.Ground && Carried.Drink != null && !Carried.Drink.IsEmpty ? Interaction.Drink : Interaction.PutDown;
                return NearProp != null ? Interaction.PickUp : Interaction.None;
            }
        }
        public float GroundedTime { get; private set; }
        public bool Blowing { get; private set; }
        public Vector3 Velocity => State == ApeState.Swing ? swing.Velocity : State == ApeState.Cart ? cart.Body.linearVelocity : IsOnPath ? moving : Body.linearVelocity;
        public Vector3 Centre => transform.position + Vector3.up * CentreHeight;
        public Vector3 MoveInput { get; private set; }
        public Vector3 ReachPoint => reachCart ? cart.SeatPosition + Vector3.up * 0.8f : Hold != null ? HoldPoint : transform.position + Vector3.up * 2f;
        public int HandSide { get; private set; } = 1;
        public float Facing { get; private set; }
        public float StateTime => Time.time - stateAt;
        /// <summary>Standing, or sprawled after a big fall. Sprawling never holds back input: any of it gets the orangutan up.</summary>
        public bool OnFeet => State == ApeState.Ground || State == ApeState.Flop;
        public bool LandedHard { get; private set; }

        SandboxGame game;
        GolfCart cart;
        CapsuleCollider capsule;
        bool climbingOver;
        float ledgeY;
        OrangutanPose pose;
        readonly SwingMotor swing = new SwingMotor();
        Vector3 groundNormal = Vector3.up;
        float reachLeft, stateAt, jumpQueued = -1f, peakY, ungroundUntil, blowSound, dropInUntil, reachGravity;
        bool reachCart, pressedInAir;
        bool leapt;             // out of the cart and not yet on a hold or the ground: one try at a grab, so a bad leap fails
        float reachStuck, reachSpeed, lastFall;
        Vector3 carry;                  // of the ground it stands on
        Collider carriedBy;
        ContactSupport carrier;
        Vector3 reachFrom;
        Grip lastHold, hold, target, upcoming;
        Vector3 holdLocal, targetLocal, upcomingLocal;      // on the hold, in its own space, so that they move along with it
        Vector3 releasedAt;     // where the hand was on lastHold when it let go
        Transform homeParent;
        float standHeight;
        float speedBeforeReach;         // m/s
        GrabReport grab;
        bool measuring;
        Vector3 openSide;       // of the hold in its hand, see OpenSide
        Vector3 armAtGrab;      // from the hand to where the body should be when it closes, in the world, m
        bool isLaunching;       // the hand has let go and the body is still being thrown
        Vector3 launch, launchTo;       // velocity it is thrown at; or, with time left, the spot to land on
        float launchLeft, launchUp;     // s; and m/s, upwards, as the last step left it
        Vector3 arrival;        // velocity the flight should end with, seen from the hold
        float reachAll, reachRise;      // s, all of the flight; and m, how far it bulges upwards
        Vector3 reachWanted;            // m/s, what the last step asked for
        bool reachBumped;               // it ran into something on the way, or brushed it
        float reachGap;                 // m, to where the hand closes, one step ago
        float reachLate;                // s, by how much something on the way made it longer

        // test hooks: the play mode test drives the same inputs a player would
        public bool ExternalInput;
        public Vector3 ExternalMove;
        public bool ExternalBlow;
        public Vector3 AimForward => game.Cam.Forward;

        /// <summary>It starts where it stands in the scene, facing the way it is turned there.</summary>
        public void Init(SandboxGame g, GolfCart c)
        {
            game = g;
            cart = c;
            homeParent = transform.parent;
            Body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
            standHeight = capsule.height;
            Facing = transform.eulerAngles.y;
            transform.rotation = Quaternion.identity;       // from here on only the visible part turns
            pose = GetComponent<OrangutanPose>();
            pose.Init(this, game);
            if (tuning.Climb == null || tuning.ClimbPose == null) Debug.LogError("[OrangutanSandbox] " + tuning.name + ": Climb or Climb Pose is empty, so it cannot climb. Assign Config/ClimbConfig and Config/ClimbPoseConfig.", tuning);
            blower.volume = 0f;
            peakY = transform.position.y;
        }

        void OnDestroy()
        {
            Hold = null;
        }

        /// <summary>The hold broke, folded away or was removed. Whoever hangs on it falls at once, with the speed they had.</summary>
        void OnHoldLost(Grip lost)
        {
            if (Body == null)
            {
                Hold = null;    // the whole scene is closing
                return;
            }
            leapt = false;      // it was not a bad leap, so another hold may still be caught
            if (State == ApeState.Swing)
            {
                Detach();
                return;
            }
            Hold = null;
            if (State != ApeState.Reach)
            {
                return;
            }
            capsule.height = standHeight;
            capsule.enabled = true;
            climbingOver = false;
            Enter(ApeState.Air);
        }

        void Enter(ApeState s)
        {
            State = s;
            stateAt = Time.time;
            isLaunching = false;
            if (s != ApeState.Ground) GroundedTime = 0f;
            peakY = transform.position.y;
            lastFall = 0f;
        }

        // ------------------------------------------------------------------ input
        void Update()
        {
            if (!ExternalInput) ReadInput();
            else
            {
                Blowing = ExternalBlow && Carried != null && Carried.IsBlower;
                HoldTraverse(ExternalTraverse);
            }
            FindTargets();
            FindOffer();
            UpdateBlower();
            if (jumpQueued <= 0f) return;
            if (Time.time - jumpQueued < Tuning.PressBuffer) { TryTraverse(); return; }
            jumpQueued = -1f;
            // pressed in mid-air with nothing in reach: a swipe at thin air, which costs nothing but dignity
            if (pressedInAir && State == ApeState.Air && !climbingOver)
                game.Feedback.MissedGrab(Centre + Quaternion.Euler(0f, Facing, 0f) * Vector3.forward * 0.7f + Vector3.up * 0.7f);
        }

        void ReadInput()
        {
            if (game.InputBlocked)
            {
                MoveInput = Vector3.zero;
                rawStick = Vector2.zero;
                Blowing = false;
                LowerCamera();
                ForgetTraverse();
                if (State == ApeState.Cart) cart.Drive(0f, 0f, false);
                return;
            }
            var now = input.Current;
            var use = State == ApeState.Cart ? now.CartUse : now.Use;
            var f = Vector3.ProjectOnPlane(game.Cam.StickForward, Vector3.up).normalized;
            rawStick = now.Move;
            MoveInput = f * now.Move.y + Vector3.Cross(Vector3.up, f) * now.Move.x;
            ReadCamera(ref now, ref use);
            if (State == ApeState.Cart) cart.Drive(now.Throttle, now.Steer, now.Handbrake);
            HoldTraverse(now.Traverse.Held);
            if (now.Traverse.Pressed) PressTraverse();
            if (now.Drop) PressDrop();
            if (now.Interact) PressInteract();
            if (now.CallCart) game.CallCart();
            bool holdsBlower = Carried != null && Carried.IsBlower;
            Blowing = use.Held && holdsBlower;
            if (use.Pressed && Carried != null && !holdsBlower) Throw();
            input.SetContext(State == ApeState.Cart, holdsBlower, State is ApeState.Swing or ApeState.Reach or ApeState.Air);
        }

        void FixedUpdate()
        {
            if (ExternalInput) MoveInput = ExternalMove;
            float dt = Time.fixedDeltaTime;
            switch (State)
            {
                case ApeState.Ground: Walk(dt); break;
                case ApeState.Air: Fly(dt); break;
                case ApeState.Reach: Reach(dt); break;
                case ApeState.Swing: Swing(dt); break;
                case ApeState.Flop: Flop(dt); break;
                case ApeState.Climb: Climb(dt); break;
                case ApeState.Mantle: Mantle(dt); break;
                case ApeState.Vault: Vault(dt); break;
            }
            SwingOn();
            if (State != ApeState.Cart && transform.position.y < SunkHeight) FallInBay();
        }

        // ------------------------------------------------------------------ moving
        bool CheckGround(out RaycastHit hit)
        {
            hit = default;
            if (Time.time < ungroundUntil) return false;
            return Physics.SphereCast(transform.position + Vector3.up * 0.5f, 0.24f, Vector3.down, out hit, 0.40f, Layers.Everything, QueryTriggerInteraction.Ignore)
                   && hit.normal.y > 0.55f;
        }

        /// <summary>How fast the ground it stands on moves over the map, m/s. Zero on anything without a Contact Support.</summary>
        public Vector3 GroundVelocity => State == ApeState.Ground ? carry : Vector3.zero;

        /// <summary>Only scenery that moves by itself: a loose prop or a person would run away under its feet.</summary>
        Vector3 CarryOf(RaycastHit hit)
        {
            if (hit.collider != carriedBy)
            {
                carriedBy = hit.collider;
                carrier = (Layers.World & 1 << hit.collider.gameObject.layer) != 0 ? hit.collider.GetComponentInParent<ContactSupport>() : null;
            }
            return carrier != null && carrier.CanMove ? Vector3.ProjectOnPlane(carrier.VelocityAt(hit.point), Vector3.up) : Vector3.zero;
        }

        void Walk(float dt)
        {
            if (!CheckGround(out var hit)) { Enter(ApeState.Air); return; }
            GroundedTime += dt;
            groundNormal = hit.normal;
            carry = CarryOf(hit);
            var v = Body.linearVelocity - carry;       // everything below is as seen from the ground it stands on
            float cap = RunLimit;
            var want = Vector3.ProjectOnPlane(MoveInput, groundNormal).normalized * (MoveInput.magnitude * cap);
            var flat = Vector3.ProjectOnPlane(v, groundNormal);
            // running starts quickly but a hard landing still slides
            float rate = MoveInput.sqrMagnitude > 0.01f ? Tuning.RunPull : Tuning.StopPull;
            if (flat.magnitude > cap + 0.5f) rate = 14f;
            flat = Vector3.MoveTowards(flat, want, rate * dt);
            float gap = hit.distance - 0.26f;
            Body.linearVelocity = carry + flat - groundNormal * Mathf.Clamp(gap * 12f, -2f, 3f);
            // at a walk the round foot of the capsule sticks at a kerb that it runs over without noticing
            if (MoveInput.sqrMagnitude > 0.01f && Vector3.Dot(v, MoveInput.normalized) < 0.6f * MoveInput.magnitude * cap && IsStepAhead(MoveInput.normalized))
                Body.linearVelocity = carry + flat + Vector3.up * Tuning.StepLift;
            if (IsPhotographing) Turn(AimForward, dt, GroundTurn);
            else if (MoveInput.sqrMagnitude > 0.02f) Turn(MoveInput, dt, GroundTurn);
        }

        /// <summary>A low edge right in front of the feet with flat ground and room to stand behind it.</summary>
        bool IsStepAhead(Vector3 way)
        {
            const float least = 0.03f;
            var above = transform.position + way * (capsule.radius + 0.06f) + Vector3.up * (Tuning.StepHeight + least);
            if (!Physics.Raycast(above, Vector3.down, out var hit, Tuning.StepHeight, Layers.World, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.9f) return false;
            var low = new Vector3(above.x, hit.point.y + capsule.radius + least, above.z);
            return !Physics.CheckCapsule(low, low + Vector3.up * (standHeight - 2f * capsule.radius), capsule.radius - least, Layers.World, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Fastest it runs with what it carries, m/s.</summary>
        public float RunLimit => CarriesHeavy ? Tuning.RunSpeed * Tuning.HeavyCarry : Tuning.RunSpeed;
        /// <summary>Carries something that takes both hands.</summary>
        public bool CarriesHeavy => Carried != null && Carried.Body.mass > HeavyMass;

        /// <summary>
        /// Where Walk will have brought it after some seconds with the stick held as it is, on level ground with nothing in the
        /// way. The gait uses it to put hands and feet where the body is going to be; it changes nothing. On ground that moves,
        /// moved includes the ride and velocity is as seen from that ground.
        /// </summary>
        public void Foresee(float seconds, out Vector3 moved, out Vector3 velocity, out float facing)
        {
            var from = Vector3.ProjectOnPlane(Body.linearVelocity - GroundVelocity, Vector3.up);
            var want = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(MoveInput, Vector3.up), 1f) * RunLimit;
            float rate = MoveInput.sqrMagnitude > 0.01f ? Tuning.RunPull : Tuning.StopPull;
            float changing = Mathf.Min(seconds, (want - from).magnitude / Mathf.Max(rate, 0.01f));
            velocity = Vector3.MoveTowards(from, want, rate * seconds);
            moved = (from + velocity) * (0.5f * changing) + velocity * (seconds - changing) + GroundVelocity * seconds;
            facing = MoveInput.sqrMagnitude > 0.02f ? Mathf.MoveTowardsAngle(Facing, Mathf.Atan2(MoveInput.x, MoveInput.z) * Mathf.Rad2Deg, GroundTurn * seconds) : Facing;
        }

        void Fly(float dt)
        {
            var v = Body.linearVelocity;
            peakY = Mathf.Max(peakY, transform.position.y);
            if (isLaunching) v = Launch(v, dt);
            if (climbingOver)
            {
                Body.linearVelocity = isLaunching ? v : v + Vector3.down * (Tuning.Gravity * dt);
                if (isLaunching || transform.position.y < ledgeY && v.y > 0f) return;
                climbingOver = false;
                capsule.enabled = true;
                return;
            }
            var flat = new Vector3(v.x, 0f, v.z);
            if (MoveInput.sqrMagnitude > 0.01f)
            {
                float speed = Mathf.Max(flat.magnitude, Tuning.RunSpeed);
                flat = Vector3.ClampMagnitude(flat + MoveInput * (Tuning.AirControl * dt), speed);
                Turn(MoveInput, dt, 300f);
            }
            else flat *= 1f - 0.35f * dt;
            v = new Vector3(flat.x, Mathf.Max(v.y - Tuning.Gravity * dt, -26f), flat.z);
            Body.linearVelocity = v;
            // in a fast fall the ground stops the body before this sees it, so the speed of the step before counts too
            float impact = Mathf.Max(-v.y, lastFall);
            lastFall = -v.y;

            // falling onto the cart always counts as getting in
            if (v.y < 0.5f && StateTime > 0.25f && (cart.SeatPosition + Vector3.up * 0.5f - Centre).magnitude < 1.5f) { EnterCart(); return; }
            if (CheckGround(out var hit))
            {
                if (hit.collider.gameObject.layer == Layers.Cart) EnterCart();     // landed on the roof: slide into the seat
                else Land(impact, hit);
            }
        }

        void Land(float impact, RaycastHit hit)
        {
            float fall = peakY - transform.position.y;
            carry = CarryOf(hit);
            Enter(ApeState.Ground);
            lastHold = null;
            game.OnApeLanded(impact);
            bool tumble = fall > Tuning.TumbleFall && impact > Tuning.TumbleImpact;
            leapt = false;
            LandedHard = impact > Tuning.HardImpact;
            if (LandedHard) game.Feedback.HardLanding(hit.point, impact, tumble);
            else if (impact > 4f)
            {
                game.Fx.Puff(hit.point, 4, 0.28f);
                game.Audio.PlayAt("land", transform.position, Mathf.Clamp01(impact / 14f));
            }
            if (tumble)     // too high: comedy tumble, no damage
            {
                Enter(ApeState.Flop);
                if (Carried != null) DropCarried(Body.linearVelocity + Vector3.up * 4f + Random.insideUnitSphere * 3f);
            }
        }

        void Flop(float dt)
        {
            if (MoveInput.sqrMagnitude > 0.01f) { Enter(ApeState.Ground); Walk(dt); return; }
            var v = Body.linearVelocity;
            v = Vector3.MoveTowards(new Vector3(v.x, 0f, v.z), Vector3.zero, 7f * dt) + Vector3.up * (v.y - Tuning.Gravity * dt);
            Body.linearVelocity = v;
            if (StateTime > 1.1f) Enter(ApeState.Air);
        }

        void Turn(Vector3 dir, float dt, float rate)
        {
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            Facing = Mathf.MoveTowardsAngle(Facing, yaw, rate * dt);
        }

        // ------------------------------------------------------------------ the one traversal button
        public void PressTraverse()
        {
            MeanTraverse();
            jumpQueued = Time.time;
            pressedInAir = State == ApeState.Air;
            TryTraverse();
        }

        void TryTraverse()
        {
            switch (State)
            {
                case ApeState.Ground:
                case ApeState.Flop:
                    if (PressOnGround()) { jumpQueued = -1f; break; }
                    jumpQueued = -1f;
                    if (Target != null) StartReach(Target, TargetPoint, 0f);
                    else Jump(Vector3.up * Tuning.JumpSpeed);
                    break;
                case ApeState.Air:
                    if (CartTargeted) { jumpQueued = -1f; StartReachCart(); }
                    else if (PressInAir()) jumpQueued = -1f;
                    else if (Target != null && !leapt) { jumpQueued = -1f; StartReach(Target, TargetPoint, 0f); }
                    break;
                case ApeState.Swing:
                    if (StateTime < 0.10f) return;
                    jumpQueued = -1f;
                    if (!PressOnHold() && !IsHopPutOff()) LetGo(true);
                    break;
                case ApeState.Climb: PressOnWall(); break;
                case ApeState.Cart:
                    jumpQueued = -1f;
                    var target = Target;
                    var spot = TargetPoint;
                    var v = cart.Body.linearVelocity;
                    LeaveCart(v + Vector3.up * Tuning.CartLeapSpeed, true);
                    leapt = true;
                    game.OnLeapFromCart(v.magnitude);
                    if (target != null) StartReach(target, spot, LeapTiming);
                    break;
            }
        }

        void Jump(Vector3 dv)
        {
            var v = Body.linearVelocity;
            v.y = Mathf.Max(0f, v.y);
            Body.linearVelocity = v + dv;
            ungroundUntil = Time.time + 0.15f;
            Enter(ApeState.Air);
            game.Audio.Play("jump", 0.5f, 0.08f);
            game.Fx.Puff(transform.position, 3, 0.2f);
        }

        /// <param name="mostBoost">The flight is no faster than after a release with this timing.</param>
        void LetGo(bool onward, bool mayTakeCart = true, float mostBoost = 1f)
        {
            var next = onward ? Target : null;
            bool toCart = onward && mayTakeCart && CartTargeted;
            var spot = TargetPoint;
            lastHold = Hold;
            releasedAt = HoldPoint;
            var v = swing.Velocity;
            // a wide swing can end against a wall or ledge: the way ahead is clear, so do not let the body snag on what it touches
            bool over = next != null && (Blocked(Centre + Vector3.up * 0.4f, spot) || TouchesScenery());
            // well-timed releases (already moving towards the next hold) fly faster
            float timing = next != null ? Mathf.Min(mostBoost, Timing(v, releasedAt, spot)) : 0f;
            Detach();
            game.Feedback.Release(releasedAt, v, timing > 0.75f && !toCart);
            if (toCart) { StartReachCart(); return; }
            if (next != null)
            {
                StartReach(next, spot, timing);
                climbingOver = over;
                capsule.enabled = !over;
                return;
            }
            if (!onward) { Body.linearVelocity = v * Tuning.DropKeeps; return; }
            if (HopOver()) return;
            // nothing to grab: turn the swing into a hop, enough to clear a parapet from the hold below it
            var push = MoveInput.sqrMagnitude > 0.01f ? MoveInput * 3.6f : Vector3.zero;
            var outV = new Vector3(v.x, 0f, v.z) * Tuning.HopKeeps + push;
            launch = outV + Vector3.up * Mathf.Max(Tuning.HopSpeed, v.y);
            launchLeft = launchUp = 0f;
            isLaunching = true;
        }

        /// <summary>
        /// The speed of the hand when it lets go is the speed of the body. A hop or a climb over the edge is a push on top of that,
        /// and takes a moment to work: this is one step of it. It ends at a ceiling, or it would press the body against that.
        /// </summary>
        Vector3 Launch(Vector3 v, float dt)
        {
            if (launchUp - v.y > Bump)
            {
                isLaunching = false;
                return v;
            }
            launchLeft -= dt;
            launch = launchLeft > dt ? GripRules.ArcVelocity(launchTo - transform.position, launchLeft, launchLeft, Tuning.Gravity) : launch + Vector3.down * (Tuning.Gravity * dt);
            v = Pulled(v, launch, dt);
            isLaunching = (v - launch).sqrMagnitude > 1e-4f;
            launchUp = v.y;
            return v;
        }

        /// <summary>One step towards another speed, with no more than the pull that hands and arms have. In free fall this changes nothing.</summary>
        Vector3 Pulled(Vector3 v, Vector3 want, float dt) => Vector3.MoveTowards(v + Vector3.down * (Tuning.Gravity * dt), want, Tuning.FlightPull * dt);

        /// <summary>From a hold under an edge, climbs onto the surface above it: over a cornice to the roof, or over a balcony rail.</summary>
        bool HopOver()
        {
            var dir = MoveInput.sqrMagnitude > 0.01f ? MoveInput.normalized : Quaternion.Euler(0f, Facing, 0f) * Vector3.forward;
            for (float d = 1.0f; d < 1.9f; d += 0.4f)
            {
                var top = releasedAt + dir * d + Vector3.up * 2.4f;
                if (Physics.CheckSphere(top, 0.3f, Layers.World, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.SphereCast(top, 0.25f, Vector3.down, out var hit, 3.2f, Layers.World, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.9f) continue;
                if (IsBarItself(hit.point, dir) || IsCeiling(hit.point.y, dir)) continue;
                var land = new Vector3(top.x, hit.point.y + 0.1f, top.z);
                var to = land - transform.position;
                float rise = Mathf.Max(to.y, 0f) + 0.55f, up = Mathf.Sqrt(2f * Tuning.Gravity * rise);
                float time = up / Tuning.Gravity + Mathf.Sqrt(2f * (rise - to.y) / Tuning.Gravity);
                launchTo = land;
                launchLeft = time;
                launchUp = 0f;
                isLaunching = true;
                climbingOver = true;
                capsule.enabled = false;
                ledgeY = land.y + 0.3f;
                return true;
            }
            return false;
        }

        /// <summary>The bar it just let go of, looked at along its length: about as high as the hand was, with nothing to either side.</summary>
        bool IsBarItself(Vector3 top, Vector3 along)
        {
            const float SameHeight = 0.4f, Beside = 0.3f;
            if (Mathf.Abs(top.y - releasedAt.y) > SameHeight) return false;
            var side = Vector3.Cross(Vector3.up, along).normalized * Beside;
            var from = top + Vector3.up * 0.2f;
            return !Physics.Raycast(from + side, Vector3.down, 0.45f, Layers.World, QueryTriggerInteraction.Ignore)
                && !Physics.Raycast(from - side, Vector3.down, 0.45f, Layers.World, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// The top it would land on belongs to a slab over its head. Past a cornice or a rail there is a way up just behind the hand, and
        /// past the bar it hung from there is one on both sides. Looked at from above, because many roofs have no underside.
        /// </summary>
        bool IsCeiling(float top, Vector3 dir)
        {
            const float Behind = 0.45f, Beside = 0.4f, Over = 0.5f;
            var side = Vector3.Cross(Vector3.up, dir) * Beside;
            bool IsOpen(Vector3 off)
            {
                var low = releasedAt + off;
                var high = new Vector3(low.x, Mathf.Max(top, low.y) + Over, low.z);
                return !Physics.Linecast(high, low, Layers.World, QueryTriggerInteraction.Ignore);
            }
            return !IsOpen(-dir * Behind) && !IsOpen(-dir * (2f * Behind)) && !(IsOpen(side) && IsOpen(-side));
        }

        /// <summary>Off the hold and into the air, with the speed the body has at this moment.</summary>
        void Detach()
        {
            Body.isKinematic = false;
            Body.linearVelocity = swing.Velocity;
            capsule.enabled = true;
            Hold = null;
            ungroundUntil = Time.time + 0.12f;
            Enter(ApeState.Air);
        }

        void StartReach(Grip g, Vector3 point, float boost)
        {
            var to = HangPoint(point) - Centre;
            HandSide = ChooseHand(g, to);
            Hold = g;
            holdLocal = g.ToLocal(point);
            reachCart = false;
            var rules = ScoreRules;
            reachLeft = GripRules.FlightTime(to.magnitude, boost, rules, out reachGravity);
            // whole steps, so that the last one ends right where the hand closes
            float step = Time.fixedDeltaTime;
            reachLeft = Mathf.Max(2f, Mathf.Round(reachLeft / step)) * step;
            reachAll = reachLeft;
            armAtGrab = ArmAtGrab(point);
            reachRise = FlightPath.Rise(reachGravity, reachAll, Body.linearVelocity, arrival + HoldVelocity);
            capsule.height = ReachHeight;
            climbingOver = false;
            BeginReach();
        }

        /// <summary>Which hand takes the next hold: 1 is right, -1 left. A hand that carries something is never asked.</summary>
        int ChooseHand(Grip g, Vector3 to)
        {
            var able = FreeHands & g.Hands;
            if (able == HandMask.Left || able == HandMask.Right)
            {
                return able == HandMask.Right ? 1 : -1;
            }
            if (lastHold != null)
            {
                return pose.LastHand > 0 ? -1 : 1;     // brachiate: swap hands every hold
            }
            return Vector3.Dot(Vector3.Cross(Vector3.up, Quaternion.Euler(0f, Facing, 0f) * Vector3.forward), to) >= 0f ? 1 : -1;
        }

        bool IsJustReleased => lastHold != null && State == ApeState.Air && StateTime <= 0f;

        void StartReachCart()
        {
            Hold = null;
            reachCart = true;
            var to = cart.SeatPosition + Vector3.up * CentreHeight - Centre;
            float drop = Mathf.Max(0f, -to.y);
            reachGravity = Tuning.Gravity;
            reachLeft = Mathf.Clamp(Mathf.Max(to.magnitude / 10f, Mathf.Sqrt(2f * drop / Tuning.Gravity) * 0.95f), 0.35f, 1.2f);
            BeginReach();
        }

        void BeginReach()
        {
            bool released = IsJustReleased;     // that has a sound of its own
            reachStuck = reachSpeed = reachLate = 0f;
            reachWanted = Body.linearVelocity;
            speedBeforeReach = reachWanted.magnitude;
            reachBumped = false;
            Enter(ApeState.Reach);
            if (!released) game.Audio.Play("whoosh", 0.45f, 0.1f);
        }

        /// <summary>Where the torso rests below a hold, or below the middle of a long one.</summary>
        public static Vector3 HangPoint(Grip g) => HangPoint(g.Position);
        /// <summary>Where the torso rests below a hand at this point.</summary>
        public static Vector3 HangPoint(Vector3 hand) => hand + Vector3.down * (SandboxGame.Instance.Ape.Tuning.ArmLength * 0.92f);

        /// <summary>Flies a ballistic arc that is re-aimed every step, so it also works for the moving cart.</summary>
        void Reach(float dt)
        {
            var goal = reachCart ? cart.SeatPosition + cart.Body.linearVelocity * reachLeft + Vector3.up * CentreHeight : HoldPoint + armAtGrab + HoldVelocity * Mathf.Max(0f, reachLeft);
            var to = goal - Centre;
            bool isTimeUp = reachLeft < 0.5f * dt;
            float t = Mathf.Max(reachLeft, dt, to.magnitude / Tuning.MaxFlightSpeed);
            // moving much slower than it was told to: something is in the way, so do not wait for the arc to end
            var at = Body.position;
            bool isHeldUp = reachSpeed > 1f && (at - reachFrom).magnitude < 0.35f * reachSpeed * dt;
            // off the ground it may also slide along under a slab, which is fast but gets it nowhere
            isHeldUp |= lastHold == null && !reachCart && StateTime > 0.1f && reachGap - to.magnitude < 0.25f * to.magnitude * dt / Mathf.Max(reachLeft, dt);
            reachStuck = isHeldUp ? reachStuck + dt : 0f;
            reachFrom = at;
            reachGap = to.magnitude;
            if (lastHold != null && !reachCart) GoOnAfterBump(to, dt);
            // the last part of a flight that was held up is the shortest way there
            Vector3 arc = reachCart || t > reachLeft + 1e-4f ? GripRules.ArcVelocity(to, t, t, reachGravity)
                : FlightPath.Velocity(to, Body.linearVelocity, arrival + HoldVelocity, reachLeft, reachAll, reachRise, dt);
            float reached = (reachCart ? cart.SeatPosition + Vector3.up * CentreHeight - Centre : to).magnitude;
            if (!reachCart && isTimeUp && reached < CatchDistance) { Arrive(); Swing(dt); return; }
            bool isLate = (arc - Body.linearVelocity).magnitude > 1.3f * Tuning.FlightPull * dt
                || reachBumped && reachLeft > 2f * dt && HasToRush(to);
            if (lastHold != null && !reachCart && reachLate < MostLate && isLate)
            {
                // held up, or turned round: it takes longer, instead of making up for it with a speed no arm can stop
                reachLate += dt;
                reachLeft += dt;
                reachAll += dt;
            }
            Body.linearVelocity = reachWanted = Pulled(Body.linearVelocity, arc, dt);
            // held up, its own speed says little: what counts is how fast it should be by now
            reachSpeed = Mathf.Min(arc.magnitude, StateTime > 0.1f ? Tuning.MaxFlightSpeed : Body.linearVelocity.magnitude);
            var flat = new Vector3(to.x, 0f, to.z);
            if (flat.sqrMagnitude > 0.05f) Turn(flat, dt, 540f);
            reachLeft -= dt;
            // solid again once past the rail it was hanging from, and not while still inside an edge: that would stop it dead
            if (climbingOver && (reachLeft < 0f || Centre.y > releasedAt.y + 0.5f && !TouchesScenery())) { climbingOver = false; capsule.enabled = true; }
            // the way was clear when it let go, so this is a post or an edge the body only brushes: slip past it
            else if (reachStuck > 0.05f && lastHold != null && !climbingOver && TouchesScenery()) { reachStuck = 0f; climbingOver = true; capsule.enabled = false; }
            float dist = reached;
            // on the roof of the cart it is there, as in Fly: aiming on through it would push the cart into the road
            if (reachCart && (dist < 1.35f || TouchesCart())) { Arrive(); return; }
            if (reachLeft < -0.12f || reachStuck > 0.12f)
            {
                if (dist < 1.4f) { Arrive(); return; }
                game.Feedback.MissedGrab(Vector3.MoveTowards(Centre + Vector3.up * 0.4f, ReachPoint, 0.8f));
                Hold = null;                        // something was in the way: a missed grab is part of the comedy
                reachCart = false;
                capsule.height = standHeight;
                // the flight it had goes on, without the speed that the reach added
                Body.linearVelocity = Vector3.ClampMagnitude(Body.linearVelocity, Mathf.Max(5f, speedBeforeReach));
                Enter(ApeState.Air);
            }
        }

        /// <summary>It would come in too fast to be stopped by an arm.</summary>
        bool HasToRush(Vector3 to)
        {
            var pull = FlightPath.PullAtEnd(to, Body.linearVelocity, arrival + HoldVelocity, reachLeft);
            return pull.magnitude > Tuning.FlightPull && Vector3.Dot(pull, arrival) < 0f;
        }

        /// <summary>
        /// Something on the way took speed or gave it another direction. From there it is a new flight to the same hold. With the time
        /// and the speed at the end that it had before, it could be there too early, and would stop in the air to wait and speed up
        /// again. So it arrives slower, and sooner if that is not enough. Being too late is another matter: see MostLate.
        /// </summary>
        void GoOnAfterBump(Vector3 to, float dt)
        {
            var now = Body.linearVelocity;
            bool isNew = (now - reachWanted).magnitude > Bump;
            reachBumped |= isNew;
            float way = to.magnitude;
            if (!reachBumped || reachLeft < 2.5f * dt || way < 0.05f) return;
            float has = Vector3.Dot(now, to) / way, end = Vector3.Dot(arrival + HoldVelocity, to) / way, all = reachLeft;
            float even = 2f * way / reachLeft - has;        // the speed at the end with which it never gets slower than at both ends
            if (end > 0.1f && end > even)
            {
                float slower = Mathf.Max(even, Mathf.Min(SlowestGrab, end));
                arrival *= slower / end;
                reachLeft = Mathf.Clamp(Mathf.Ceil(2f * way / ((has + slower) * dt)) * dt, 2f * dt, reachLeft);
            }
            if (!isNew)
            {
                reachAll -= all - reachLeft;
                return;
            }
            reachAll = reachLeft;
            reachRise = FlightPath.Rise(reachGravity, reachAll, now, arrival + HoldVelocity);
        }

        void Arrive()
        {
            capsule.height = standHeight;
            if (reachCart) { EnterCart(); return; }
            TakeHold(Body.position + Vector3.up * CentreHeight, Body.linearVelocity);
            Body.linearVelocity = Vector3.zero;
            Body.isKinematic = true;
            capsule.enabled = false;
            leapt = false;
            pose.LastHand = HandSide;
            Enter(ApeState.Swing);
            game.OnGrab(Hold, swing.Velocity);
        }

        /// <summary>
        /// Turns the flight into a swing. The arm can only keep speed that is square to it; when that costs too much, part of
        /// the loss comes back along the swing. Speed along the arm is taken out by the motor, over a short stretch.
        /// </summary>
        void TakeHold(Vector3 centre, Vector3 travel)
        {
            var arm = (centre - HoldPoint).normalized;
            var carry = HoldVelocity;
            travel -= carry;        // what counts is the speed past the hold, and that may be moving itself
            float before = travel.magnitude, outwards = Vector3.Dot(travel, arm);
            var along = Vector3.ProjectOnPlane(travel, arm);
            float kept = along.magnitude, returned = 0f;
            if (kept < before * Tuning.KeepAtLeast)
            {
                var dir = SwingDirection(along, travel, arm);
                if (dir != Vector3.zero) returned = Mathf.Min((before - kept) * Tuning.ReturnShare, Tuning.MaxReturn);
                along = dir == Vector3.zero ? along : dir * (kept + returned);
            }
            swing.Take(centre, along + arm * outwards + carry, openSide);
            grab = new GrabReport { Hold = Hold.Name, Before = before, Returned = returned, Stretch = Mathf.Clamp(outwards * Tuning.StretchPerSpeed, 0f, Tuning.MaxStretch) };
            measuring = before > 0.5f;
        }

        /// <summary>Away from the wall the hold is on; or else where it is deepest; or else the side it comes from.</summary>
        Vector3 OpenSide(Vector3 point)
        {
            if (Hold.SurfaceNormal == Vector3.zero && SwingMotor.FindOpenSide(point, out var open)) return open;
            var away = Hold.SurfaceNormal != Vector3.zero ? Hold.SurfaceNormal : Hold.ApproachNormal != Vector3.zero ? Hold.ApproachNormal : Centre - point;
            away.y = 0f;
            return away.sqrMagnitude > 0.04f ? away.normalized : Vector3.zero;
        }

        /// <summary>
        /// Where the body should be, seen from the hand, when it closes: square to the way it flies there, so that the swing
        /// starts with all of its speed. Never inside a wall or slab.
        /// </summary>
        Vector3 ArmAtGrab(Vector3 point)
        {
            float length = Tuning.ArmLength;
            Vector3 rope = Vector3.down, carry = HoldVelocity;
            for (int i = 0; i < 3; i++)
            {
                var to = point + rope * length - Centre;
                var travel = GripRules.ArcVelocity(to + carry * reachLeft, reachLeft, 0f, reachGravity) - carry;
                arrival = Vector3.ClampMagnitude(travel, Tuning.GrabSpeed);
                var square = Vector3.ProjectOnPlane(Vector3.down, travel);
                if (square.sqrMagnitude < 1e-4f) break;
                float most = travel.y > 0f ? Tuning.GrabTiltRising : Tuning.GrabTiltFalling;
                rope = Vector3.RotateTowards(Vector3.down, square.normalized, most * Mathf.Deg2Rad, 0f);
            }
            openSide = OpenSide(point);
            if (!SwingMotor.FindRoom(point, rope, length, openSide, out var free)) free = Vector3.down;
            // straight at a wall next to the hold: it slows down for that, instead of being stopped by it right after the grab
            if (arrival.sqrMagnitude > 1f && Physics.SphereCast(point + free * length, SwingMotor.BodyRadius, arrival.normalized, out var wall, WallAhead, Layers.World, QueryTriggerInteraction.Ignore))
            {
                arrival += wall.normal * Mathf.Max(0f, -Vector3.Dot(arrival, wall.normal) - SoftHit);
            }
            return free * length;
        }

        /// <summary>Which way a grab swings. Arriving straight along the arm leaves no direction, so fall back on where the flight or the stick points.</summary>
        Vector3 SwingDirection(Vector3 along, Vector3 travel, Vector3 arm)
        {
            if (along.sqrMagnitude > 0.25f) return along.normalized;
            var flat = Vector3.ProjectOnPlane(new Vector3(travel.x, 0f, travel.z), arm);
            if (flat.sqrMagnitude < 0.25f) flat = Vector3.ProjectOnPlane(MoveInput, arm);
            return flat.sqrMagnitude > 0.01f ? flat.normalized : Vector3.zero;
        }

        void ReportGrab()
        {
            measuring = false;
            grab.After = (swing.Velocity - HoldVelocity).magnitude;
            LastGrab = grab;
            GrabCount++;
            AverageKept += (grab.Kept - AverageKept) / GrabCount;
        }

        // ------------------------------------------------------------------ swinging
        void Swing(float dt)
        {
            bool isPushing = MoveInput.sqrMagnitude > 0.01f;
            if (isPushing) Turn(MoveInput, dt, 260f);
            Vector3 push = Pumped(MoveInput);        // nothing once it swings high enough with nowhere to go
            swing.Step(HoldPoint, HoldVelocity, push * Tuning.SwingPush, Blowing ? game.Cam.Forward * -9f : Vector3.zero, push.sqrMagnitude > 0.01f ? Tuning.DragPushing : Tuning.DragIdle, SwingsOn ? Tuning.SwingOnSpeed : Tuning.MaxSwingSpeed, Tuning, dt);
            Body.MovePosition(swing.Position - Vector3.up * CentreHeight);
            if (measuring) ReportGrab();
        }

        public Vector3 SwingUp => State == ApeState.Swing && Hold != null ? (HoldPoint - Centre).normalized : Vector3.up;

        // ------------------------------------------------------------------ choosing a hold
        void FindTargets()
        {
            var before = Target ?? Upcoming;       // keeps the hold the camera was already showing in flight
            Target = null;
            CartTargeted = false;
            Upcoming = null;
            UpcomingCart = false;
            NearProp = null;
            NearCart = false;
            NearPerson = null;

            var cam = Vector3.ProjectOnPlane(game.Cam.Forward, Vector3.up).normalized;
            var want = State == ApeState.Cart ? (cam + MoveInput * 0.8f).normalized : Wanted(cam);     // in the cart the stick steers
            wanted = want;
            if (State == ApeState.Mantle || State == ApeState.Vault) return;
            if (State == ApeState.Reach)
            {
                // look one hold ahead, so the camera is already turning when the hand closes
                if (reachCart) return;
                var there = HangPoint(HoldPoint);
                Upcoming = BestGrip(there, want, ApeState.Swing, Hold, lastHold, null, out upcomingLocal);
                // the cart rolls on during the flight: judge by where it will be then
                UpcomingCart = CartBelow(there - cart.Body.linearVelocity * (Mathf.Max(0f, reachLeft) + 0.2f), want, Upcoming, game.HoldsThisStunt + 1);
                return;
            }

            Target = BestGrip(Centre, want, State, Hold, StateTime < Tuning.IgnoreReleased ? lastHold : null, before, out targetLocal);
            if ((State == ApeState.Swing || State == ApeState.Air) && StateTime > 0.12f) CartTargeted = KeepDropIn(CartBelow(Centre, want, Target, game.HoldsThisStunt));
            NearCart = OnFeet && cart.IsWithinReach(Centre);
            if (OnFeet || State == ApeState.Swing || State == ApeState.Cart) FindProp();
            if (OnFeet && game.MayCarry) NearPerson = TownspersonThings.WithinReach(game.Level, this);
        }

        /// <summary>Where the player wants to go next: the view, turned towards the stick by as much as it is pushed. Straight back is straight back.</summary>
        Vector3 Wanted(Vector3 cam)
        {
            const float Sideways = 0.8f;        // of the angle, for a stick a little to the side. The view still counts there
            if (MoveInput.sqrMagnitude < 1e-4f) return cam;
            float angle = Vector3.SignedAngle(cam, MoveInput, Vector3.up);
            return Quaternion.AngleAxis(angle * Mathf.Clamp01(MoveInput.magnitude) * Mathf.Lerp(Sideways, 1f, Mathf.Abs(angle) / 180f), Vector3.up) * cam;
        }

        /// <summary>The best hold from here with a free path, and the spot on it in its own space.</summary>
        Grip BestGrip(Vector3 centre, Vector3 want, ApeState state, Grip holding, Grip released, Grip current, out Vector3 local)
        {
            var query = AskFor(centre, want, state, holding, released, current);
            LastQuery = query;
            Registry.Refresh(game.Level.Grips);
            GripSearch.SetGrips(Registry.Snapshots);
            GripSearch.Find(query, Candidates);
            Grip pick = null;
            local = default;
            // they come best first, so the first one with a free path is it
            for (int i = 0; i < Candidates.Count && (pick == null || ExplainsAll); i++)
            {
                var c = Candidates[i];
                if (c.Rejection != GripRejection.None)
                {
                    break;
                }
                var g = Registry.Find(c.Id);
                c.IsPathTested = true;
                if (g == null || !Clear(query.ShoulderNow, c.Point, state == ApeState.Swing ? holding : null))
                {
                    c.Rejection = GripRejection.Blocked;
                }
                else if (pick == null)
                {
                    pick = g;
                    local = c.LocalPoint;
                }
                Candidates[i] = c;
            }
            return pick;
        }

        GripQuery AskFor(Vector3 centre, Vector3 want, ApeState state, Grip holding, Grip released, Grip current)
        {
            bool isSwinging = state == ApeState.Swing, isInCart = state == ApeState.Cart;
            var from = centre + Vector3.up * 0.4f;
            return new GripQuery
            {
                Tick = Mathf.RoundToInt(Time.fixedTime / Time.fixedDeltaTime),
                ShoulderNow = from,
                ShoulderSoon = from + Velocity * Tuning.LookAhead + want * Tuning.SpanLead,
                BodyCentre = centre,
                Velocity = Velocity,
                Direction = want,
                Reach = isSwinging ? Tuning.RangeSwing : isInCart ? Tuning.RangeCart : state == ApeState.Air ? Tuning.RangeAir : Tuning.RangeOnFoot,
                IdealReach = isSwinging ? IdealSwing() : isInCart ? 5f : 2.5f,
                MaxRise = 6.2f,
                MaxDrop = isSwinging ? 7f : 1.5f,
                FreeHands = FreeHands,
                HasHeldItem = Carried != null,
                NeededActions = GripActions.Hang,
                IsFromCart = isInCart,
                Holding = holding != null ? holding.Id : default,
                HoldingPoint = holding != null ? HoldPoint : default,
                OutgoingGuard = released != null ? released.Id : default,
                CurrentTarget = current != null ? current.Id : default,
                Rules = ScoreRules,
            };
        }

        /// <summary>
        /// How far away the best hold is from a swing, m. Goes by the speed at the lowest point, which is the same all the way through a
        /// swing, so the choice does not go to and fro with it. In flight it is about the swing to come.
        /// </summary>
        float IdealSwing()
        {
            const float Near = 4f, Far = 8f, Still = 2f, Wide = 6.5f;      // m, m, m/s, m/s
            if (State != ApeState.Swing) return Far;
            return Mathf.Lerp(Near, Far, Mathf.InverseLerp(Still, Wide, FastestInSwing()));
        }

        /// <summary>The speed at the lowest point of this swing, m/s.</summary>
        float FastestInSwing()
        {
            float height = Mathf.Max(0f, Centre.y - HangPoint(HoldPoint).y);
            return Mathf.Sqrt((Velocity - HoldVelocity).sqrMagnitude + 2f * Tuning.Gravity * height);
        }

        /// <summary>The numbers for ranking holds and for flying to them, so both use the same.</summary>
        GripScoreRules ScoreRules => new GripScoreRules
        {
            PerpendicularWeight = Tuning.PerpendicularWeight,
            PerpendicularFullSpeed = Tuning.PerpendicularFullSpeed,
            OnwardWeight = Tuning.OnwardWeight,
            KeepTarget = Tuning.KeepTarget,
            ArmLength = Tuning.ArmLength,
            HangDrop = Tuning.ArmLength * 0.92f,
            CatchDistance = CatchDistance,
            Gravity = Tuning.Gravity,
            ReachSpeed = Tuning.ReachSpeed,
            ReachSpeedTimed = Tuning.ReachSpeedTimed,
            TimedReleaseSpeed = Tuning.TimedReleaseSpeed,
            ReachSpeedBackswing = Tuning.ReachSpeedBackswing,
            ArcSpeedTimed = Tuning.ArcSpeedTimed,
            LongestFlight = Tuning.LongestFlight,
            BackswingSpeed = Tuning.BackswingSpeed,
            LeapTiming = State == ApeState.Cart ? LeapTiming : 0f,
        };

        /// <summary>How well a release is timed: 1 at full speed towards the next hold, 0 when hanging still, -1 when swinging away from it.</summary>
        float Timing(Vector3 v, Vector3 from, Vector3 to) => GripRules.Timing(v, from, to, ScoreRules);

        /// <summary>Whether Space would drop into the cart from here instead of going for the hold.</summary>
        bool CartBelow(Vector3 centre, Vector3 want, Grip target, int holds)
        {
            var to = cart.SeatPosition - centre;
            var flat = new Vector3(to.x, 0f, to.z);
            if (to.y > -0.6f || flat.magnitude > 7.5f || to.magnitude > 12.5f || Blocked(centre, cart.SeatPosition + Vector3.up * 1.6f)) return false;
            // over the street the cart wins, unless the player is clearly heading for another hold. At the end of the stunt it always does
            return target == null || game.AtFinish(centre, holds) || holds >= 2 && flat.magnitude < 6f || Vector3.Dot(flat.normalized, want) > 0.55f && to.y > -5f;
        }

        /// <summary>At the end of the stunt an offer to drop in stays long enough to read and use it, also when the cart rolls on.</summary>
        bool KeepDropIn(bool offered)
        {
            if (!game.AtFinish(Centre, game.HoldsThisStunt)) return offered;
            if (offered && Time.time >= dropInUntil) dropInUntil = Time.time + game.Rules.DropInTime;
            return offered || Time.time < dropInUntil;
        }

        void FindProp()
        {
            if (Carried != null || !game.MayCarry) return;
            float best = OnFeet ? 1.9f : 2.2f;
            foreach (var p in game.Level.Props)
            {
                if (p == null || p.Held || p.IsForSale) continue;
                float d = (p.Centre - Centre).magnitude - (p.IsBlower ? 0.5f : 0f);
                if (d < best) { best = d; NearProp = p; }
            }
        }

        /// <summary>A free path for the body, or one that first climbs over the hold being held (such as a balcony rail).</summary>
        bool Clear(Vector3 from, Vector3 to, Grip hold) => !Blocked(from, to) || hold != null && !Blocked(HoldPoint + Vector3.up * 0.6f, to);

        /// <summary>The body lies against the cart, wherever that is.</summary>
        bool TouchesCart()
        {
            const float skin = 0.04f;
            Vector3 middle = Body.position + capsule.center, half = Vector3.up * Mathf.Max(0f, capsule.height * 0.5f - capsule.radius);
            return Physics.CheckCapsule(middle - half, middle + half, capsule.radius + skin, 1 << Layers.Cart, QueryTriggerInteraction.Ignore);
        }

        bool TouchesScenery() => Physics.CheckSphere(Centre, 0.45f, Layers.World, QueryTriggerInteraction.Ignore);

        /// <summary>Whether something solid is in the way of the body between two points. The hold at the end, and thin posts, do not count.</summary>
        public static bool Blocked(Vector3 a, Vector3 b)
        {
            var dir = (b - a).normalized;
            var right = Vector3.Cross(Vector3.up, dir).normalized;
            for (int i = 0; i < 4; i++)
            {
                float len = (b - a).magnitude - 0.6f;      // the bar itself is solid
                if (len <= 0.1f || !Physics.SphereCast(a, 0.16f, dir, out var hit, len, Layers.World, QueryTriggerInteraction.Ignore)) return false;
                var from = hit.point - dir * 0.3f;
                bool Solid(Vector3 off) => Physics.Raycast(from + off, dir, 0.8f, Layers.World, QueryTriggerInteraction.Ignore);
                // coming in along a bar or cable touches it well before the hold: that is the hold itself, not an obstacle
                bool ownBar = Mathf.Abs(hit.point.y - b.y) < 0.25f && (hit.point - b).magnitude < 4f && !Solid(Vector3.up * 0.35f) && !Solid(Vector3.down * 0.35f);
                // a thin post is no obstacle either, the body slides past it
                bool post = !Solid(right * 0.3f) && !Solid(right * -0.3f);
                if (!ownBar && !post) return true;
                a += dir * (hit.distance + 0.4f);
            }
            return true;
        }

        // ------------------------------------------------------------------ cart
        void EnterCart()
        {
            bool airborne = !OnFeet;
            Body.linearVelocity = Vector3.zero;
            Body.isKinematic = true;
            Body.interpolation = RigidbodyInterpolation.None;
            capsule.enabled = false;
            capsule.height = standHeight;
            Hold = null;
            lastHold = null;
            reachCart = false;
            transform.SetParent(cart.transform, true);
            Enter(ApeState.Cart);
            cart.SetOccupied(true, false);
            bool stunt = game.OnEnterCart(airborne);
            if (airborne)
            {
                cart.Press(cart.OwnSeat);
                game.Feedback.CartLanding(stunt);
            }
            else game.Audio.PlayAt("cart_sit", cart.transform.position, 0.8f);
        }

        /// <summary>Into the driver's seat from wherever it is, without counting as a landing. For another try at the stunt.</summary>
        public void SitInCart()
        {
            Teleport(cart.SeatPosition);
            climbingOver = leapt = false;
            jumpQueued = -1f;
            Enter(ApeState.Ground);
            EnterCart();
        }

        public void LeaveCart(Vector3 velocity, bool keepRolling)
        {
            if (State != ApeState.Cart) return;
            leapt = false;
            transform.SetParent(homeParent, true);
            transform.rotation = Quaternion.identity;
            // start above the roof so the leap never snags on it
            var p = cart.WayOut(keepRolling);
            transform.position = p;
            Body.position = p;
            Body.isKinematic = false;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            capsule.enabled = true;
            Body.linearVelocity = velocity;
            cart.SetOccupied(false, keepRolling);
            ungroundUntil = Time.time + 0.2f;
            Enter(ApeState.Air);
        }

        void LateUpdate()
        {
            if (State != ApeState.Cart) return;
            transform.position = Vector3.Lerp(transform.position, cart.SeatPosition, 1f - Mathf.Exp(-22f * Time.deltaTime));
            transform.rotation = cart.transform.rotation;
            Facing = cart.transform.eulerAngles.y;
        }

        // ------------------------------------------------------------------ props and the leaf blower
        public void PressInteract()
        {
            if (game.TryCollect(this) || game.TryShop(this)) return;
            switch (Interaction)
            {
                case Interaction.LeaveCart: if (Mathf.Abs(cart.Speed) < 30f) LeaveCart(cart.Body.linearVelocity * 0.6f, false); break;
                case Interaction.EnterCart: EnterCart(); break;
                case Interaction.GiveBack:
                    var returned = Carried;
                    Carried = null;
                    NearPerson.Things.TakeBack(returned.Belonging);
                    game.TellGaveBack(NearPerson);
                    break;
                case Interaction.Snatch:
                    Carried = NearPerson.Things.Snatch(NearPerson.Things.Loot, transform).Item;
                    Carried.PickUp(pose.CarryHand);
                    game.Audio.Play("pickup", 0.6f, 0.1f);
                    break;
                case Interaction.PutDown: PutDown(); break;
                case Interaction.Drink: pose.Drink(); break;
                case Interaction.PickUp:
                    Carried = NearProp;
                    Carried.PickUp(pose.CarryHand);
                    game.Audio.Play("pickup", 0.6f, 0.1f);
                    break;
            }
        }

        void PutDown() => DropCarried(Velocity + Quaternion.Euler(0f, Facing, 0f) * Vector3.forward * 1.2f);

        public void Throw()
        {
            var aim = (game.Cam.Forward + Vector3.up * Tuning.ThrowLift).normalized;
            float power = Mathf.Lerp(Tuning.ThrowLight, Tuning.ThrowHeavy, Mathf.Clamp01(Carried.Body.mass / 9f));
            game.Audio.Play("throw", 0.6f, 0.1f);
            pose.PlayThrow();
            DropCarried(aim * power + Velocity * 0.7f);
        }

        /// <summary>Something handed over a counter. False when the hands are full.</summary>
        public bool Receive(PropItem p)
        {
            if (Carried != null || !game.MayCarry) return false;
            Carried = p;
            Carried.PickUp(pose.CarryHand);
            return true;
        }

        /// <summary>Lets go of a prop that is about to be moved elsewhere.</summary>
        public void Forget(PropItem p)
        {
            if (Carried != p) return;
            DropCarried(Vector3.zero);
        }

        void DropCarried(Vector3 v)
        {
            var p = Carried;
            Carried = null;
            Blowing = false;
            var f = Quaternion.Euler(0f, Facing, 0f) * Vector3.forward;
            var aim = v.magnitude > 5f ? Vector3.ProjectOnPlane(v, Vector3.up).normalized : f;
            var from = Centre + aim * (State == ApeState.Cart ? 1.5f : 0.75f) + Vector3.up * (State == ApeState.Cart ? 0.9f : 0.45f);
            // a can falls from where the hand is: from the mouth always, else when it is only let go. Out of the cart it has to clear the side.
            bool isLetGo = p.Drink != null && State != ApeState.Cart && (v - Velocity).magnitude < 2f;
            if (isLetGo || pose.HoldsUp(p.Drink)) from = p.Drink.transform.TransformPoint(p.Drink.Middle);
            p.Release(from, v);
        }

        void UpdateBlower()
        {
            blowSound = Mathf.MoveTowards(blowSound, Blowing ? 1f : 0f, Time.deltaTime * 6f);
            blower.volume = blowSound * 0.5f;
            blower.pitch = 0.75f + blowSound * 0.35f;
            if (!Blowing) return;
            var origin = Centre + Vector3.up * 0.2f;
            var dir = game.Cam.Forward;
            if (Random.value < Time.deltaTime * 40f) game.Fx.Gust(Carried.transform.position + dir * 0.7f, dir);
            int count = Physics.OverlapSphereNonAlloc(origin + dir * (Tuning.BlowRange * 0.45f), Tuning.BlowRange * 0.475f, blown, (1 << Layers.Prop) | (1 << Layers.Person));
            for (int i = 0; i < count; i++)
            {
                var c = blown[i];
                var rb = c.attachedRigidbody;
                if (rb == null) continue;
                var to = rb.worldCenterOfMass - origin;
                if (Vector3.Angle(to, dir) > Tuning.BlowAngle) continue;
                float k = 1f - Mathf.Clamp01(to.magnitude / Tuning.BlowRange);
                var person = rb.GetComponent<Townsperson>();
                if (person != null) { person.Blow(dir, k); continue; }
                if (rb.isKinematic) continue;
                var push = (dir + Vector3.up * 0.22f) * (Mathf.Min(rb.mass, 4f) * Tuning.BlowPush * k * Time.deltaTime);
                var item = rb.GetComponent<PropItem>();
                if (item != null) item.Blow(push);
                else rb.AddForce(push, ForceMode.Impulse);
            }
            // it pushes back: a wobble on foot, real thrust in the air, a tailwind in the cart
            if (State == ApeState.Air) Body.linearVelocity -= dir * (Tuning.BlowThrustAir * Time.deltaTime);
            else if (State == ApeState.Ground) Body.linearVelocity -= Vector3.ProjectOnPlane(dir, groundNormal) * (Tuning.BlowThrustGround * Time.deltaTime);
            else if (State == ApeState.Cart) cart.Body.AddForce(-dir * (Tuning.BlowThrustCart * Time.deltaTime), ForceMode.Impulse);
        }

        void FallInBay()
        {
            game.Fx.Splash(transform.position);
            game.Audio.PlayAt("splash", transform.position, 1f);
            game.Audio.Play("hoot_low", 0.7f);
            game.OnApeLanded(0f);
            Hold = null;
            reachCart = false;
            if (IsOnPath) LetBodyGo();
            var p = game.Level.NearestShore(transform.position);
            transform.position = p;
            Body.position = p;
            Body.linearVelocity = Vector3.up * 3f;
            Enter(ApeState.Air);
        }

        /// <summary>Hangs from a hold straight away. For the camera survey in the tests.</summary>
        public void HangFrom(Grip g) => HangFrom(g, g.Closest(g.Position));

        public void HangFrom(Grip g, Vector3 point)
        {
            Teleport(HangPoint(point) - Vector3.up * CentreHeight);
            Hold = g;
            holdLocal = g.ToLocal(point);
            openSide = OpenSide(point);
            lastHold = null;
            reachCart = climbingOver = false;
            Arrive();
        }

        public void Teleport(Vector3 p)
        {
            if (State == ApeState.Cart) LeaveCart(Vector3.zero, false);
            if (State == ApeState.Swing) Detach();
            if (IsOnPath) LetBodyGo();
            transform.position = p;
            Body.position = p;
            Body.linearVelocity = Vector3.zero;
            Enter(ApeState.Air);
        }
    }
}
