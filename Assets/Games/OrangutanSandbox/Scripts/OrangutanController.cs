using UnityEngine;

namespace OrangutanSandbox
{
    public enum ApeState { Ground, Air, Reach, Swing, Cart, Flop }
    public enum Interaction { None, EnterCart, LeaveCart, PickUp, PutDown, Snatch, GiveBack }

    /// <summary>
    /// The orangutan. One traversal button (Space) does everything: jump, reach for a hold, let go towards the next one,
    /// or drop into the cart. The game picks the hold and the hand; momentum carries from one swing to the next.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(OrangutanPose))]
    public class OrangutanController : MonoBehaviour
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
        const float LeapTiming = 0.04f;      // a leap from the cart flies a little faster than a jump, but is no timed release

        [SerializeField] OrangutanTuning tuning;
        [SerializeField] AudioSource blower;

        /// <summary>Tests swap in a copy, so they never write to the asset.</summary>
        public OrangutanTuning Tuning { get => tuning; set => tuning = value; }
        /// <summary>Everything visible hangs under this.</summary>
        public Transform Visual => pose.Visual;
        public int GrabCount { get; private set; }
        public GrabReport LastGrab { get; private set; }
        public float AverageKept { get; private set; }       // share of the speed kept, over every grab since the start
        public float ArmStretch => State == ApeState.Swing ? Mathf.Max(0f, (swingPos - Hold.Position).magnitude - Tuning.ArmLength) : 0f;

        public ApeState State { get; private set; } = ApeState.Air;
        public Rigidbody Body { get; private set; }
        public Grip Hold { get; private set; }
        public Grip Target { get; private set; }          // the hold Space would go for right now
        public bool CartTargeted { get; private set; }    // Space would drop into the cart
        public Grip Upcoming { get; private set; }        // in mid-flight: the hold Space will go for after the grab
        public bool UpcomingCart { get; private set; }
        public bool ReachingCart => State == ApeState.Reach && reachCart;
        /// <summary>
        /// Whether the target is worth pointing out. Space works either way, but the marker would be in the way while
        /// aiming or blowing something on foot, and in a cart that is parked or already past the hold.
        /// </summary>
        public bool MarksTarget
        {
            get
            {
                if (State == ApeState.Reach) return false;
                if (State != ApeState.Cart) return CartTargeted || !(OnFeet && Carried != null);
                var v = cart.Body.linearVelocity;
                return Target != null && v.magnitude > 3f && Vector3.Dot(v, Target.Position - Centre) > 0f;
            }
        }
        public PropItem Carried { get; private set; }
        public PropItem NearProp { get; private set; }
        public bool NearCart { get; private set; }
        /// <summary>Somebody within reach who has something to take, or wants back what is being carried.</summary>
        public Townsperson NearPerson { get; private set; }
        /// <summary>What E does right now. The key and the prompt both go by this. The cart comes before a prop.</summary>
        public Interaction Interaction
        {
            get
            {
                if (State == ApeState.Cart && NearProp == null) return Interaction.LeaveCart;
                if (NearCart) return Interaction.EnterCart;
                if (NearPerson != null) return Carried != null ? Interaction.GiveBack : Interaction.Snatch;
                if (Carried != null) return Interaction.PutDown;
                return NearProp != null ? Interaction.PickUp : Interaction.None;
            }
        }
        public float GroundedTime { get; private set; }
        public bool Blowing { get; private set; }
        public Vector3 Velocity => State == ApeState.Swing ? swingVel : State == ApeState.Cart ? cart.Body.linearVelocity : Body.linearVelocity;
        public Vector3 Centre => transform.position + Vector3.up * CentreHeight;
        public Vector3 MoveInput { get; private set; }
        public Vector3 ReachPoint => reachCart ? cart.SeatPosition + Vector3.up * 0.8f : Hold != null ? Hold.Position : transform.position + Vector3.up * 2f;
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
        Vector3 swingVel, swingPos, groundNormal = Vector3.up;
        float reachLeft, stateAt, jumpQueued = -1f, peakY, ungroundUntil, blowSound, dropInUntil, reachGravity;
        bool reachCart, pressedInAir;
        bool leapt;             // out of the cart and not yet on a hold or the ground: one try at a grab, so a bad leap fails
        float reachStuck, reachSpeed, lastFall;
        Vector3 reachFrom;
        Grip lastHold;
        Transform homeParent;
        float standHeight;
        GrabReport grab;
        bool measuring;
        float stretch, stretchSpeed;
        Vector3 planned;        // velocity the current flight should arrive with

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
            blower.volume = 0f;
            peakY = transform.position.y;
        }

        void Enter(ApeState s)
        {
            State = s;
            stateAt = Time.time;
            if (s != ApeState.Ground) GroundedTime = 0f;
            peakY = transform.position.y;
            lastFall = 0f;
        }

        // ------------------------------------------------------------------ input
        void Update()
        {
            if (!ExternalInput) ReadInput();
            else Blowing = ExternalBlow && Carried != null && Carried.IsBlower;
            FindTargets();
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
                Blowing = false;
                if (State == ApeState.Cart) cart.Drive(0f, 0f, false);
                return;
            }
            var raw = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            raw = Vector2.ClampMagnitude(raw, 1f);
            var f = Vector3.ProjectOnPlane(game.Cam.Forward, Vector3.up).normalized;
            MoveInput = f * raw.y + Vector3.Cross(Vector3.up, f) * raw.x;
            if (State == ApeState.Cart) cart.Drive(raw.y, raw.x, Input.GetKey(KeyCode.LeftShift));
            if (Input.GetKeyDown(KeyCode.Space)) PressTraverse();
            if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C)) { if (State == ApeState.Swing) LetGo(false); }
            if (Input.GetKeyDown(KeyCode.E)) PressInteract();
            if (Input.GetKeyDown(KeyCode.R)) game.CallCart();
            bool fire = Input.GetMouseButton(0);
            Blowing = fire && Carried != null && Carried.IsBlower;
            if (Input.GetMouseButtonDown(0) && Carried != null && !Carried.IsBlower) Throw();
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
            }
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

        void Walk(float dt)
        {
            if (!CheckGround(out var hit)) { Enter(ApeState.Air); return; }
            GroundedTime += dt;
            groundNormal = hit.normal;
            var v = Body.linearVelocity;
            float cap = Carried != null && Carried.Body.mass > HeavyMass ? Tuning.RunSpeed * Tuning.HeavyCarry : Tuning.RunSpeed;
            var want = Vector3.ProjectOnPlane(MoveInput, groundNormal).normalized * (MoveInput.magnitude * cap);
            var flat = Vector3.ProjectOnPlane(v, groundNormal);
            // running starts quickly but a hard landing still slides
            float rate = MoveInput.sqrMagnitude > 0.01f ? Tuning.RunPull : Tuning.StopPull;
            if (flat.magnitude > cap + 0.5f) rate = 14f;
            flat = Vector3.MoveTowards(flat, want, rate * dt);
            float gap = hit.distance - 0.26f;
            Body.linearVelocity = flat - groundNormal * Mathf.Clamp(gap * 12f, -2f, 3f);
            if (MoveInput.sqrMagnitude > 0.02f) Turn(MoveInput, dt, 620f);
        }

        void Fly(float dt)
        {
            var v = Body.linearVelocity;
            peakY = Mathf.Max(peakY, transform.position.y);
            if (climbingOver)
            {
                Body.linearVelocity = v + Vector3.down * (Tuning.Gravity * dt);
                if (transform.position.y < ledgeY && v.y > 0f) return;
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
                    jumpQueued = -1f;
                    if (Target != null) StartReach(Target, 0f);
                    else Jump(Vector3.up * Tuning.JumpSpeed);
                    break;
                case ApeState.Air:
                    if (CartTargeted) { jumpQueued = -1f; StartReachCart(); }
                    else if (Target != null && !leapt) { jumpQueued = -1f; StartReach(Target, 0f); }
                    break;
                case ApeState.Swing:
                    if (StateTime < 0.10f) return;
                    jumpQueued = -1f;
                    LetGo(true);
                    break;
                case ApeState.Cart:
                    jumpQueued = -1f;
                    var target = Target;
                    var v = cart.Body.linearVelocity;
                    LeaveCart(v + Vector3.up * Tuning.CartLeapSpeed, true);
                    leapt = true;
                    game.OnLeapFromCart(v.magnitude);
                    if (target != null) StartReach(target, LeapTiming);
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

        void LetGo(bool onward)
        {
            var next = onward ? Target : null;
            bool toCart = onward && CartTargeted;
            lastHold = Hold;
            var v = swingVel;
            // a wide swing can end against a wall or ledge: the way ahead is clear, so do not let the body snag on what it touches
            bool over = next != null && (Blocked(Centre + Vector3.up * 0.4f, next.Position) || TouchesScenery());
            // well-timed releases (already moving towards the next hold) fly faster
            float timing = next != null ? Timing(v, lastHold, next) : 0f;
            Detach();
            game.Feedback.Release(lastHold.Position, v, timing > 0.75f && !toCart);
            if (toCart) { StartReachCart(); return; }
            if (next != null)
            {
                StartReach(next, timing);
                climbingOver = over;
                capsule.enabled = !over;
                return;
            }
            if (!onward) { Body.linearVelocity = v * Tuning.DropKeeps; return; }
            if (Mantle()) return;
            // nothing to grab: turn the swing into a hop, enough to clear a parapet from the hold below it
            var push = MoveInput.sqrMagnitude > 0.01f ? MoveInput * 3.6f : Vector3.zero;
            var outV = new Vector3(v.x, 0f, v.z) * Tuning.HopKeeps + push;
            Body.linearVelocity = outV + Vector3.up * Mathf.Max(Tuning.HopSpeed, v.y * 1.1f);
        }

        /// <summary>From a hold under an edge, climbs onto the surface above it: over a cornice to the roof, or over a balcony rail.</summary>
        bool Mantle()
        {
            var dir = MoveInput.sqrMagnitude > 0.01f ? MoveInput.normalized : Quaternion.Euler(0f, Facing, 0f) * Vector3.forward;
            for (float d = 1.0f; d < 1.9f; d += 0.4f)
            {
                var top = lastHold.Position + dir * d + Vector3.up * 2.4f;
                if (Physics.CheckSphere(top, 0.3f, Layers.World, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.SphereCast(top, 0.25f, Vector3.down, out var hit, 3.2f, Layers.World, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.9f) continue;
                var land = new Vector3(top.x, hit.point.y + 0.1f, top.z);
                var to = land - transform.position;
                float rise = Mathf.Max(to.y, 0f) + 0.55f, up = Mathf.Sqrt(2f * Tuning.Gravity * rise);
                float time = up / Tuning.Gravity + Mathf.Sqrt(2f * (rise - to.y) / Tuning.Gravity);
                Body.linearVelocity = new Vector3(to.x / time, up, to.z / time);
                climbingOver = true;
                capsule.enabled = false;
                ledgeY = land.y + 0.3f;
                return true;
            }
            return false;
        }

        void Detach()
        {
            Body.isKinematic = false;
            capsule.enabled = true;
            Hold = null;
            ungroundUntil = Time.time + 0.12f;
            Enter(ApeState.Air);
        }

        void StartReach(Grip g, float boost)
        {
            var to = HangPoint(g) - Centre;
            HandSide = Vector3.Dot(Vector3.Cross(Vector3.up, Quaternion.Euler(0f, Facing, 0f) * Vector3.forward), to) >= 0f ? 1 : -1;
            if (lastHold != null) HandSide = pose.LastHand > 0 ? -1 : 1;     // brachiate: swap hands every hold
            Hold = g;
            reachCart = false;
            reachLeft = FlightTime(to.magnitude, boost, out reachGravity);
            planned = ArcVelocity(to, reachLeft, 0f, reachGravity);
            capsule.height = ReachHeight;
            climbingOver = false;
            BeginReach();
        }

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
            bool released = lastHold != null && State == ApeState.Air && StateTime <= 0f;     // that has a sound of its own
            reachStuck = reachSpeed = 0f;
            Enter(ApeState.Reach);
            if (!released) game.Audio.Play("whoosh", 0.45f, 0.1f);
        }

        /// <summary>Where the torso rests below a hold.</summary>
        public static Vector3 HangPoint(Grip g) => g.Position + Vector3.down * (SandboxGame.Instance.Ape.Tuning.ArmLength * 0.92f);

        /// <summary>
        /// How long a flight takes. A slow one is a high lob. A fast one would be flat and catch on the edges of the roofs, so
        /// it keeps the height it has at ArcSpeedTimed and falls faster instead.
        /// </summary>
        float FlightTime(float distance, float boost, out float gravity)
        {
            float time = FlightTime(distance, boost, boost < 0f ? Tuning.ReachSpeedBackswing : Tuning.ReachSpeedTimed);
            gravity = Tuning.Gravity * Mathf.Max(1f, Mathf.Pow(FlightTime(distance, boost, Tuning.ArcSpeedTimed) / time, 2f));
            return time;
        }

        float FlightTime(float distance, float boost, float speed) => Mathf.Clamp(distance / Mathf.Lerp(Tuning.ReachSpeed, speed, Mathf.Abs(boost)), 0.28f, Tuning.LongestFlight);

        /// <summary>Velocity on the arc that covers "to" in "time" seconds, with "left" seconds still to fly.</summary>
        static Vector3 ArcVelocity(Vector3 to, float time, float left, float gravity) => to / time + Vector3.up * (gravity * (left - 0.5f * time));

        /// <summary>Flies a ballistic arc that is re-aimed every step, so it also works for the moving cart.</summary>
        void Reach(float dt)
        {
            var goal = reachCart ? cart.SeatPosition + cart.Body.linearVelocity * reachLeft + Vector3.up * CentreHeight : HangPoint(Hold);
            var to = goal - Centre;
            float t = Mathf.Max(reachLeft, dt);
            // moving much slower than it was told to: something is in the way, so do not wait for the arc to end
            var at = Body.position;
            reachStuck = reachSpeed > 1f && (at - reachFrom).magnitude < 0.35f * reachSpeed * dt ? reachStuck + dt : 0f;
            reachFrom = at;
            Body.linearVelocity = ArcVelocity(to, t, t, reachGravity);
            reachSpeed = Body.linearVelocity.magnitude;
            var flat = new Vector3(to.x, 0f, to.z);
            if (flat.sqrMagnitude > 0.05f) Turn(flat, dt, 540f);
            reachLeft -= dt;
            // solid again once past the rail it was hanging from, and not while still inside an edge: that would stop it dead
            if (climbingOver && (reachLeft < 0f || Centre.y > lastHold.Position.y + 0.5f && !TouchesScenery())) { climbingOver = false; capsule.enabled = true; }
            // the way was clear when it let go, so this is a post or an edge the body only brushes: slip past it
            else if (reachStuck > 0.05f && lastHold != null && !climbingOver && TouchesScenery()) { reachStuck = 0f; climbingOver = true; capsule.enabled = false; }
            float dist = (reachCart ? cart.SeatPosition + Vector3.up * CentreHeight - Centre : to).magnitude;
            if (dist < (reachCart ? 1.35f : CatchDistance)) { Arrive(); return; }
            if (reachLeft < -0.12f || reachStuck > 0.12f)
            {
                if (dist < 1.4f) { Arrive(); return; }
                game.Feedback.MissedGrab(Vector3.MoveTowards(Centre + Vector3.up * 0.4f, ReachPoint, 0.8f));
                Hold = null;                        // something was in the way: a missed grab is part of the comedy
                reachCart = false;
                capsule.height = standHeight;
                Body.linearVelocity = Vector3.ClampMagnitude(Body.linearVelocity, 5f);
                Enter(ApeState.Air);
            }
        }

        void Arrive()
        {
            capsule.height = standHeight;
            if (reachCart) { EnterCart(); return; }
            swingPos = Centre;
            TakeHold(Body.linearVelocity);
            Body.linearVelocity = Vector3.zero;
            Body.isKinematic = true;
            capsule.enabled = false;
            leapt = false;
            pose.LastHand = HandSide;
            Enter(ApeState.Swing);
            game.OnGrab(Hold, swingVel);
        }

        /// <summary>
        /// Turns the flight into a swing. The arm can only keep speed that is square to it; when that costs too much, part of
        /// the loss comes back along the swing and the arm gives a little.
        /// </summary>
        void TakeHold(Vector3 travel)
        {
            var arm = (swingPos - Hold.Position).normalized;
            // when the time is up, Reach only corrects the last bit of distance: after squeezing past an obstacle that can be
            // anything from standstill to 60 m/s, so swing with the speed the flight was planned to arrive with
            if (reachLeft < Time.fixedDeltaTime) travel = planned;
            planned = Vector3.zero;
            float before = travel.magnitude;
            var along = Vector3.ProjectOnPlane(travel, arm);
            float kept = along.magnitude, returned = 0f;
            if (kept < before * Tuning.KeepAtLeast)
            {
                var dir = SwingDirection(along, travel, arm);
                if (dir != Vector3.zero) returned = Mathf.Min((before - kept) * Tuning.ReturnShare, Tuning.MaxReturn);
                along = dir == Vector3.zero ? along : dir * (kept + returned);
            }
            // the limit comes last: limiting the flight speed first would charge for the same loss twice
            swingVel = Vector3.ClampMagnitude(along, Tuning.MaxSwingSpeed);
            stretchSpeed = Mathf.Abs(Vector3.Dot(travel, arm));
            stretch = Mathf.Min(stretchSpeed * Tuning.StretchPerSpeed, Tuning.MaxStretch);
            grab = new GrabReport { Hold = Hold.Name, Before = before, Returned = Mathf.Max(0f, Mathf.Min(returned, swingVel.magnitude - kept)), Stretch = stretch };
            measuring = before > 0.5f;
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
            grab.After = swingVel.magnitude;
            LastGrab = grab;
            GrabCount++;
            AverageKept += (grab.Kept - AverageKept) / GrabCount;
        }

        // ------------------------------------------------------------------ swinging
        void Swing(float dt)
        {
            var pivot = Hold.Position;
            swingVel += Vector3.down * (Tuning.Gravity * dt);
            var rope = (swingPos - pivot).normalized;
            if (MoveInput.sqrMagnitude > 0.01f)
            {
                // pumping only helps along the arc, and fades near the top so it never becomes a motor
                var push = Vector3.ProjectOnPlane(MoveInput, rope);
                float low = Mathf.Clamp01(-rope.y + 0.25f);
                swingVel += push * (Tuning.SwingPush * low * dt);
                Turn(MoveInput, dt, 260f);
            }
            if (Blowing) swingVel -= game.Cam.Forward * (9f * dt);
            swingVel *= 1f - (MoveInput.sqrMagnitude > 0.01f ? Tuning.DragPushing : Tuning.DragIdle) * dt;
            var p = swingPos + swingVel * dt;
            // the arm gives quickly, then pulls back in gently
            float length = (swingPos - pivot).magnitude, reach = Tuning.ArmLength + stretch;
            if (length >= reach - 0.01f) stretch = Mathf.MoveTowards(stretch, 0f, Tuning.StretchRecovery * dt);
            p = pivot + (p - pivot).normalized * Mathf.MoveTowards(length, reach, (stretch > 0f ? Mathf.Max(2.5f, stretchSpeed) : 2.5f) * dt);
            swingVel = Vector3.ClampMagnitude(Vector3.ProjectOnPlane((p - swingPos) / dt, (p - pivot).normalized), Tuning.MaxSwingSpeed);

            // do not swing through walls or the floor
            var step = p - swingPos;
            if (step.sqrMagnitude > 1e-6f && Physics.SphereCast(swingPos, 0.2f, step.normalized, out var hit, step.magnitude + 0.03f, Layers.World, QueryTriggerInteraction.Ignore)
                && (hit.point - pivot).magnitude > 0.55f)
            {
                // only the speed into the wall is lost. The bounce stays square to the arm: anything else would be turned back
                // into the wall by the next step, and leave the orangutan pinned there
                var away = Vector3.ProjectOnPlane(hit.normal, (swingPos - pivot).normalized);
                if (away.sqrMagnitude < 0.04f) swingVel *= -Tuning.WallBounce;
                else
                {
                    away.Normalize();
                    float into = Vector3.Dot(swingVel, away);
                    if (into < 0f) swingVel -= away * (into * (1f + Tuning.WallBounce));
                }
                p = swingPos;
            }
            swingPos = p;
            Body.MovePosition(p - Vector3.up * CentreHeight);
            if (measuring) ReportGrab();
        }

        public Vector3 SwingUp => State == ApeState.Swing && Hold != null ? (Hold.Position - Centre).normalized : Vector3.up;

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
            var want = (cam + MoveInput * 0.8f).normalized;
            if (State == ApeState.Reach)
            {
                // look one hold ahead, so the camera is already turning when the hand closes
                if (reachCart) return;
                var there = HangPoint(Hold);
                Upcoming = BestGrip(there, want, ApeState.Swing, Hold, lastHold, null);
                // the cart rolls on during the flight: judge by where it will be then
                UpcomingCart = CartBelow(there - cart.Body.linearVelocity * (Mathf.Max(0f, reachLeft) + 0.2f), want, Upcoming, game.HoldsThisStunt + 1);
                return;
            }

            Target = BestGrip(Centre, want, State, Hold, StateTime < 0.8f ? lastHold : null, before);
            if ((State == ApeState.Swing || State == ApeState.Air) && StateTime > 0.12f) CartTargeted = KeepDropIn(CartBelow(Centre, want, Target, game.HoldsThisStunt));
            NearCart = OnFeet && (cart.SeatPosition - Centre).magnitude < 2.4f;
            if (OnFeet || State == ApeState.Swing || State == ApeState.Cart) FindProp();
            if (OnFeet) NearPerson = TownspersonThings.WithinReach(game.Level, this);
        }

        Grip BestGrip(Vector3 centre, Vector3 want, ApeState state, Grip hold, Grip skip, Grip current)
        {
            float range = state == ApeState.Swing ? Tuning.RangeSwing : state == ApeState.Cart ? Tuning.RangeCart : state == ApeState.Air ? Tuning.RangeAir : Tuning.RangeOnFoot;
            var from = centre + Vector3.up * 0.4f;
            float best = float.MaxValue;
            Grip pick = null;
            float hurry = Mathf.Clamp01(Velocity.magnitude / Tuning.PerpendicularFullSpeed);
            foreach (var g in game.Level.Grips)
            {
                if (g == hold || g == skip || state == ApeState.Cart && g.Kind == GripKind.LampPost) continue;     // a lamp post is no way up from the cart
                var to = g.Position - from;
                float d = to.magnitude;
                if (d > range || to.y > 6.2f || to.y < (state == ApeState.Swing ? -7f : -1.5f)) continue;
                var flat = new Vector3(to.x, 0f, to.z);
                float side = flat.magnitude < 0.8f ? 0.6f : Vector3.Dot(flat.normalized, want);
                if (side < 0.15f) continue;
                float ideal = state == ApeState.Swing ? 8f : state == ApeState.Cart ? 5f : 2.5f;
                float score = Mathf.Abs(d - ideal) * 0.55f - side * 7f - Mathf.Clamp(to.y, -3f, 4f) * 0.45f + (g.Ledge ? 4f : 0f);
                score -= SpeedKept(centre, g, hold) * Tuning.PerpendicularWeight * hurry;
                if (g == current) score -= 1.5f;        // do not flicker between two equally good holds
                if (score >= best || !Clear(from, g.Position, state == ApeState.Swing ? hold : null)) continue;
                best = score;
                pick = g;
            }
            return pick;
        }

        /// <summary>
        /// The share of its speed the orangutan would keep if it went for this hold now: 1 when the arm would be square to
        /// the direction of travel. That is the direction it arrives in, which the current velocity sets through the timing
        /// of the release; the direction it moves in right now is gone by the time the hand closes.
        /// </summary>
        float SpeedKept(Vector3 centre, Grip g, Grip hold)
        {
            var hang = HangPoint(g);
            var to = hang - centre;
            float boost = hold != null ? Timing(Velocity, hold, g) : State == ApeState.Cart ? LeapTiming : 0f;
            var travel = ArcVelocity(to, FlightTime(to.magnitude, boost, out float gravity), 0f, gravity).normalized;
            var arm = (hang - travel * CatchDistance - g.Position).normalized;
            return Vector3.ProjectOnPlane(travel, arm).magnitude;
        }

        /// <summary>How well a release is timed: 1 at full speed towards the next hold, 0 when hanging still, -1 when swinging away from it.</summary>
        float Timing(Vector3 v, Grip from, Grip to)
        {
            float towards = Vector3.Dot(v, (to.Position - from.Position).normalized);
            return Mathf.Clamp(towards / (towards < 0f ? Tuning.BackswingSpeed : Tuning.TimedReleaseSpeed), -1f, 1f);
        }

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
            if (Carried != null) return;
            float best = OnFeet ? 1.9f : 2.2f;
            foreach (var p in game.Level.Props)
            {
                if (p == null || p.Held) continue;
                float d = (p.Centre - Centre).magnitude - (p.IsBlower ? 0.5f : 0f);
                if (d < best) { best = d; NearProp = p; }
            }
        }

        /// <summary>A free path for the body, or one that first climbs over the hold being held (such as a balcony rail).</summary>
        bool Clear(Vector3 from, Vector3 to, Grip hold) => !Blocked(from, to) || hold != null && !Blocked(hold.Position + Vector3.up * 0.6f, to);

        bool TouchesScenery() => Physics.CheckSphere(Centre, 0.45f, Layers.World, QueryTriggerInteraction.Ignore);

        static bool Blocked(Vector3 a, Vector3 b)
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
                cart.Body.AddForceAtPosition(Vector3.down * 700f, cart.SeatPosition, ForceMode.Impulse);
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
            var p = cart.transform.TransformPoint(keepRolling ? new Vector3(-0.24f, 1.72f, 0f) : new Vector3(-1.15f, 0.25f, 0f));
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
            switch (Interaction)
            {
                case Interaction.LeaveCart: if (Mathf.Abs(cart.Speed) < 30f) LeaveCart(cart.Body.linearVelocity * 0.6f, false); break;
                case Interaction.EnterCart: EnterCart(); break;
                case Interaction.GiveBack:
                    var returned = Carried;
                    Carried = null;
                    NearPerson.Things.TakeBack(returned.Belonging);
                    break;
                case Interaction.Snatch:
                    Carried = NearPerson.Things.Snatch(NearPerson.Things.Loot, transform).Item;
                    Carried.PickUp(pose.CarryHand);
                    game.Audio.Play("pickup", 0.6f, 0.1f);
                    break;
                case Interaction.PutDown: DropCarried(Velocity + Quaternion.Euler(0f, Facing, 0f) * Vector3.forward * 1.2f); break;
                case Interaction.PickUp:
                    Carried = NearProp;
                    Carried.PickUp(pose.CarryHand);
                    game.Audio.Play("pickup", 0.6f, 0.1f);
                    break;
            }
        }

        public void Throw()
        {
            var aim = (game.Cam.Forward + Vector3.up * Tuning.ThrowLift).normalized;
            float power = Mathf.Lerp(Tuning.ThrowLight, Tuning.ThrowHeavy, Mathf.Clamp01(Carried.Body.mass / 9f));
            game.Audio.Play("throw", 0.6f, 0.1f);
            pose.PlayThrow();
            DropCarried(aim * power + Velocity * 0.7f);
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
            p.Release(Centre + aim * (State == ApeState.Cart ? 1.5f : 0.75f) + Vector3.up * (State == ApeState.Cart ? 0.9f : 0.45f), v);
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
            foreach (var c in Physics.OverlapSphere(origin + dir * (Tuning.BlowRange * 0.45f), Tuning.BlowRange * 0.475f, (1 << Layers.Prop) | (1 << Layers.Person)))
            {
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
            var p = game.Level.NearestShore(transform.position);
            transform.position = p;
            Body.position = p;
            Body.linearVelocity = Vector3.up * 3f;
            Enter(ApeState.Air);
        }

        /// <summary>Hangs from a hold straight away. For the camera survey in the tests.</summary>
        public void HangFrom(Grip g)
        {
            Teleport(HangPoint(g) - Vector3.up * CentreHeight);
            Hold = g;
            lastHold = null;
            reachCart = climbingOver = false;
            Arrive();
        }

        public void Teleport(Vector3 p)
        {
            if (State == ApeState.Cart) LeaveCart(Vector3.zero, false);
            if (State == ApeState.Swing) Detach();
            planned = Vector3.zero;
            transform.position = p;
            Body.position = p;
            Body.linearVelocity = Vector3.zero;
            Enter(ApeState.Air);
        }
    }
}
