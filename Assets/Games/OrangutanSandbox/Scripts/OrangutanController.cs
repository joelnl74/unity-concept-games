using UnityEngine;

namespace OrangutanSandbox
{
    public enum ApeState { Ground, Air, Reach, Swing, Cart, Flop }

    /// <summary>
    /// The orangutan. One traversal button (Space) does everything: jump, reach for a hold, let go towards the next one,
    /// or drop into the cart. The game picks the hold and the hand; momentum carries from one swing to the next.
    /// </summary>
    public class OrangutanController : MonoBehaviour
    {
        const float Gravity = 17f, RunSpeed = 6.6f, JumpSpeed = 7.8f;
        const float CentreHeight = 0.55f;    // torso height above the feet
        const float ArmLength = 0.92f;       // hold to torso while hanging

        public ApeState State { get; private set; } = ApeState.Air;
        public Rigidbody Body { get; private set; }
        public Grip Hold { get; private set; }
        public Grip Target { get; private set; }          // the hold Space would go for right now
        public bool CartTargeted { get; private set; }    // Space would drop into the cart
        public PropItem Carried { get; private set; }
        public PropItem NearProp { get; private set; }
        public bool NearCart { get; private set; }
        public float GroundedTime { get; private set; }
        public bool Blowing { get; private set; }
        public Vector3 Velocity => State == ApeState.Swing ? swingVel : State == ApeState.Cart ? cart.Body.linearVelocity : Body.linearVelocity;
        public Vector3 Centre => transform.position + Vector3.up * CentreHeight;
        public Vector3 MoveInput { get; private set; }
        public Vector3 ReachPoint => reachCart ? cart.SeatPosition + Vector3.up * 0.8f : Hold != null ? Hold.Position : transform.position + Vector3.up * 2f;
        public int HandSide { get; private set; } = 1;
        public float Facing { get; private set; }
        public float StateTime => Time.time - stateAt;

        SandboxGame game;
        GolfCart cart;
        CapsuleCollider capsule;
        bool climbingOver;
        float ledgeY;
        OrangutanPose pose;
        Vector3 swingVel, swingPos, groundNormal = Vector3.up;
        float reachLeft, stateAt, jumpQueued = -1f, peakY, ungroundUntil, blowSound;
        bool reachCart;
        Grip lastHold;
        AudioSource blower;

        // test hooks: the play mode test drives the same inputs a player would
        public bool ExternalInput;
        public Vector3 ExternalMove;
        public Vector3 AimForward => game.Cam.Forward;

        public void Init(SandboxGame g, GolfCart c, Vector3 spawn)
        {
            game = g;
            cart = c;
            transform.position = spawn;
            gameObject.layer = Layers.Ape;
            Body = gameObject.AddComponent<Rigidbody>();
            Body.mass = 45f;
            Body.useGravity = false;
            Body.constraints = RigidbodyConstraints.FreezeRotation;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.radius = 0.30f;
            capsule.height = 1.16f;
            capsule.center = new Vector3(0f, 0.58f, 0f);
            capsule.sharedMaterial = new PhysicsMaterial("Ape") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
            pose = gameObject.AddComponent<OrangutanPose>();
            pose.Init(this, game);
            blower = game.Audio.Loop("blower_loop", transform, 0f, 20f);
            Facing = 90f;
            peakY = spawn.y;
        }

        void Enter(ApeState s)
        {
            State = s;
            stateAt = Time.time;
            if (s != ApeState.Ground) GroundedTime = 0f;
            peakY = transform.position.y;
        }

        // ------------------------------------------------------------------ input
        void Update()
        {
            if (!ExternalInput) ReadInput();
            FindTargets();
            UpdateBlower();
            if (jumpQueued > 0f && Time.time - jumpQueued < 0.16f) TryTraverse();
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
            if (State != ApeState.Cart && transform.position.y < -1.35f) FallInBay();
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
            float cap = Carried != null && Carried.Body.mass > 5f ? RunSpeed * 0.8f : RunSpeed;
            var want = Vector3.ProjectOnPlane(MoveInput, groundNormal).normalized * (MoveInput.magnitude * cap);
            var flat = Vector3.ProjectOnPlane(v, groundNormal);
            // running starts quickly but a hard landing still slides
            float rate = MoveInput.sqrMagnitude > 0.01f ? 42f : 30f;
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
                Body.linearVelocity = v + Vector3.down * (Gravity * dt);
                if (transform.position.y < ledgeY && v.y > 0f) return;
                climbingOver = false;
                capsule.enabled = true;
                return;
            }
            var flat = new Vector3(v.x, 0f, v.z);
            if (MoveInput.sqrMagnitude > 0.01f)
            {
                float speed = Mathf.Max(flat.magnitude, RunSpeed);
                flat = Vector3.ClampMagnitude(flat + MoveInput * (15f * dt), speed);
                Turn(MoveInput, dt, 300f);
            }
            else flat *= 1f - 0.35f * dt;
            v = new Vector3(flat.x, Mathf.Max(v.y - Gravity * dt, -26f), flat.z);
            Body.linearVelocity = v;

            // falling onto the cart always counts as getting in
            if (v.y < 0.5f && StateTime > 0.25f && (cart.SeatPosition + Vector3.up * 0.5f - Centre).magnitude < 1.5f) { EnterCart(); return; }
            if (CheckGround(out var hit))
            {
                if (hit.collider.gameObject.layer == Layers.Cart) EnterCart();     // landed on the roof: slide into the seat
                else Land(-v.y, hit);
            }
        }

        void Land(float impact, RaycastHit hit)
        {
            float fall = peakY - transform.position.y;
            Enter(ApeState.Ground);
            lastHold = null;
            game.OnApeLanded(impact);
            if (impact > 4f)
            {
                game.Fx.Puff(hit.point, impact > 11f ? 9 : 4, 0.28f);
                game.Audio.PlayAt("land", transform.position, Mathf.Clamp01(impact / 14f));
            }
            if (fall > 7.5f && impact > 13f)     // too high: comedy tumble, no damage
            {
                Enter(ApeState.Flop);
                game.Cam.Shake(0.4f);
                game.Audio.Play("hoot_low", 0.8f);
                if (Carried != null) DropCarried(Body.linearVelocity + Vector3.up * 4f + Random.insideUnitSphere * 3f);
            }
        }

        void Flop(float dt)
        {
            var v = Body.linearVelocity;
            v = Vector3.MoveTowards(new Vector3(v.x, 0f, v.z), Vector3.zero, 7f * dt) + Vector3.up * (v.y - Gravity * dt);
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
            TryTraverse();
        }

        void TryTraverse()
        {
            switch (State)
            {
                case ApeState.Ground:
                    jumpQueued = -1f;
                    if (Target != null) StartReach(Target, 0f);
                    else Jump(Vector3.up * JumpSpeed);
                    break;
                case ApeState.Air:
                    if (CartTargeted) { jumpQueued = -1f; StartReachCart(); }
                    else if (Target != null) { jumpQueued = -1f; StartReach(Target, 0f); }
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
                    LeaveCart(v + Vector3.up * 8.2f, true);
                    game.OnLeapFromCart(v.magnitude);
                    if (target != null) StartReach(target, 0.15f);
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
            bool over = next != null && Blocked(Centre + Vector3.up * 0.4f, next.Position);
            Detach();
            if (toCart) { StartReachCart(); return; }
            if (next != null)
            {
                // well-timed releases (already moving towards the next hold) fly faster
                var dir = (next.Position - lastHold.Position).normalized;
                float timing = Mathf.Clamp01(Vector3.Dot(v, dir) / 6f);
                StartReach(next, timing);
                climbingOver = over;
                capsule.enabled = !over;
                if (timing > 0.75f) game.Audio.Play("whoosh_big", 0.6f, 0.08f);
                return;
            }
            if (!onward) { Body.linearVelocity = v * 0.6f; return; }
            if (Mantle()) return;
            // nothing to grab: turn the swing into a hop, enough to clear a parapet from the hold below it
            var push = MoveInput.sqrMagnitude > 0.01f ? MoveInput * 3.6f : Vector3.zero;
            var outV = new Vector3(v.x, 0f, v.z) * 0.8f + push;
            Body.linearVelocity = outV + Vector3.up * Mathf.Max(9.4f, v.y * 1.1f);
            game.Audio.Play("jump", 0.5f, 0.08f);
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
                float rise = Mathf.Max(to.y, 0f) + 0.55f, up = Mathf.Sqrt(2f * Gravity * rise);
                float time = up / Gravity + Mathf.Sqrt(2f * (rise - to.y) / Gravity);
                Body.linearVelocity = new Vector3(to.x / time, up, to.z / time);
                climbingOver = true;
                capsule.enabled = false;
                ledgeY = land.y + 0.3f;
                game.Audio.Play("jump", 0.5f, 0.08f);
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
            reachLeft = Mathf.Clamp(to.magnitude / Mathf.Lerp(9f, 12.5f, boost), 0.28f, 1.0f);
            capsule.height = 0.8f;
            climbingOver = false;
            Enter(ApeState.Reach);
            game.Audio.Play("whoosh", 0.45f, 0.1f);
        }

        void StartReachCart()
        {
            Hold = null;
            reachCart = true;
            var to = cart.SeatPosition + Vector3.up * CentreHeight - Centre;
            float drop = Mathf.Max(0f, -to.y);
            reachLeft = Mathf.Clamp(Mathf.Max(to.magnitude / 10f, Mathf.Sqrt(2f * drop / Gravity) * 0.95f), 0.35f, 1.2f);
            Enter(ApeState.Reach);
            game.Audio.Play("whoosh", 0.5f, 0.1f);
        }

        static Vector3 HangPoint(Grip g) => g.Position + Vector3.down * (ArmLength * 0.92f);

        /// <summary>Flies a ballistic arc that is re-aimed every step, so it also works for the moving cart.</summary>
        void Reach(float dt)
        {
            var goal = reachCart ? cart.SeatPosition + cart.Body.linearVelocity * reachLeft + Vector3.up * CentreHeight : HangPoint(Hold);
            var to = goal - Centre;
            float t = Mathf.Max(reachLeft, dt);
            Body.linearVelocity = to / t + Vector3.up * (0.5f * Gravity * t);
            var flat = new Vector3(to.x, 0f, to.z);
            if (flat.sqrMagnitude > 0.05f) Turn(flat, dt, 540f);
            reachLeft -= dt;
            // solid again once past the rail it was hanging from
            if (climbingOver && (reachLeft < 0f || Centre.y > lastHold.Position.y + 0.5f)) { climbingOver = false; capsule.enabled = true; }
            float dist = (reachCart ? cart.SeatPosition + Vector3.up * CentreHeight - Centre : to).magnitude;
            if (dist < (reachCart ? 1.35f : 0.45f)) { Arrive(); return; }
            if (reachLeft < -0.12f)
            {
                if (dist < 1.4f) { Arrive(); return; }
                Hold = null;                        // something was in the way: a missed grab is part of the comedy
                reachCart = false;
                capsule.height = 1.16f;
                Body.linearVelocity = Vector3.ClampMagnitude(Body.linearVelocity, 5f);
                Enter(ApeState.Air);
            }
        }

        void Arrive()
        {
            capsule.height = 1.16f;
            if (reachCart) { EnterCart(); return; }
            swingVel = Vector3.ClampMagnitude(Body.linearVelocity, 10.5f);
            swingPos = Centre;
            Body.linearVelocity = Vector3.zero;
            Body.isKinematic = true;
            capsule.enabled = false;
            pose.LastHand = HandSide;
            Enter(ApeState.Swing);
            game.OnGrab(Hold);
        }

        // ------------------------------------------------------------------ swinging
        void Swing(float dt)
        {
            var pivot = Hold.Position;
            swingVel += Vector3.down * (Gravity * dt);
            var rope = (swingPos - pivot).normalized;
            if (MoveInput.sqrMagnitude > 0.01f)
            {
                // pumping only helps along the arc, and fades near the top so it never becomes a motor
                var push = Vector3.ProjectOnPlane(MoveInput, rope);
                float low = Mathf.Clamp01(-rope.y + 0.25f);
                swingVel += push * (13f * low * dt);
                Turn(MoveInput, dt, 260f);
            }
            if (Blowing) swingVel -= game.Cam.Forward * (9f * dt);
            swingVel *= 1f - (MoveInput.sqrMagnitude > 0.01f ? 0.25f : 0.9f) * dt;
            var p = swingPos + swingVel * dt;
            p = pivot + (p - pivot).normalized * Mathf.MoveTowards((swingPos - pivot).magnitude, ArmLength, 2.5f * dt);
            swingVel = Vector3.ClampMagnitude(Vector3.ProjectOnPlane((p - swingPos) / dt, (p - pivot).normalized), 10.5f);

            // do not swing through walls or the floor
            var step = p - swingPos;
            if (step.sqrMagnitude > 1e-6f && Physics.SphereCast(swingPos, 0.2f, step.normalized, out var hit, step.magnitude + 0.03f, Layers.World, QueryTriggerInteraction.Ignore)
                && (hit.point - pivot).magnitude > 0.55f)
            {
                if (Vector3.Dot(swingVel, hit.normal) < 0f) swingVel = Vector3.Reflect(swingVel, hit.normal) * 0.35f;
                p = swingPos;
            }
            swingPos = p;
            Body.MovePosition(p - Vector3.up * CentreHeight);
        }

        public Vector3 SwingUp => State == ApeState.Swing && Hold != null ? (Hold.Position - Centre).normalized : Vector3.up;

        // ------------------------------------------------------------------ choosing a hold
        void FindTargets()
        {
            Target = null;
            CartTargeted = false;
            NearProp = null;
            NearCart = false;
            if (State == ApeState.Reach || State == ApeState.Flop) return;

            float range = State == ApeState.Swing ? 11.5f : State == ApeState.Cart ? 9.5f : State == ApeState.Air ? 7.5f : 4.6f;
            var cam = Vector3.ProjectOnPlane(game.Cam.Forward, Vector3.up).normalized;
            var want = (cam + MoveInput * 0.8f).normalized;
            var from = Centre + Vector3.up * 0.4f;
            float best = float.MaxValue;
            foreach (var g in game.Level.Grips)
            {
                if (g == Hold || (g == lastHold && StateTime < 0.8f)) continue;
                var to = g.Position - from;
                float d = to.magnitude;
                if (d > range || to.y > 6.2f || to.y < (State == ApeState.Swing ? -7f : -1.5f)) continue;
                var flat = new Vector3(to.x, 0f, to.z);
                float side = flat.magnitude < 0.8f ? 0.6f : Vector3.Dot(flat.normalized, want);
                if (side < 0.15f) continue;
                float ideal = State == ApeState.Swing ? 8f : State == ApeState.Cart ? 5f : 2.5f;
                float score = Mathf.Abs(d - ideal) * 0.55f - side * 7f - Mathf.Clamp(to.y, -3f, 4f) * 0.45f + (g.Ledge ? 4f : 0f);
                if (score >= best || !Clear(from, g.Position)) continue;
                best = score;
                Target = g;
            }

            if (State != ApeState.Cart)
            {
                var toCart = cart.SeatPosition - Centre;
                var flat = new Vector3(toCart.x, 0f, toCart.z);
                bool above = toCart.y < -0.6f;
                if ((State == ApeState.Swing || State == ApeState.Air) && above && flat.magnitude < 7.5f && toCart.magnitude < 12.5f && StateTime > 0.12f
                    && !Blocked(Centre, cart.SeatPosition + Vector3.up * 1.6f))
                {
                    // over the street the cart wins, unless the player is clearly heading for another hold
                    CartTargeted = Target == null || game.HoldsThisStunt >= 2 && flat.magnitude < 6f || Vector3.Dot(flat.normalized, want) > 0.55f && toCart.y > -5f;
                }
                NearCart = State == ApeState.Ground && toCart.magnitude < 2.4f;
            }
            if (State == ApeState.Ground || State == ApeState.Swing || State == ApeState.Cart) FindProp();
        }

        void FindProp()
        {
            if (Carried != null) return;
            float best = State == ApeState.Ground ? 1.9f : 2.2f;
            foreach (var p in game.Level.Props)
            {
                if (p == null || p.Held) continue;
                float d = (p.Centre - Centre).magnitude - (p.IsBlower ? 0.5f : 0f);
                if (d < best) { best = d; NearProp = p; }
            }
        }

        /// <summary>A free path for the body, or one that first climbs over the hold being held (such as a balcony rail).</summary>
        bool Clear(Vector3 from, Vector3 to) => !Blocked(from, to) || State == ApeState.Swing && !Blocked(Hold.Position + Vector3.up * 0.6f, to);

        static bool Blocked(Vector3 a, Vector3 b)
        {
            var d = b - a;
            float len = d.magnitude - 0.6f;      // the bar itself is solid
            return len > 0.1f && Physics.SphereCast(a, 0.16f, d.normalized, out _, len, Layers.World, QueryTriggerInteraction.Ignore);
        }

        // ------------------------------------------------------------------ cart
        void EnterCart()
        {
            bool stunt = State != ApeState.Ground;
            Body.linearVelocity = Vector3.zero;
            Body.isKinematic = true;
            Body.interpolation = RigidbodyInterpolation.None;
            capsule.enabled = false;
            capsule.height = 1.16f;
            Hold = null;
            lastHold = null;
            reachCart = false;
            transform.SetParent(cart.transform, true);
            Enter(ApeState.Cart);
            cart.SetOccupied(true, false);
            if (stunt)
            {
                cart.Body.AddForceAtPosition(Vector3.down * 700f, cart.SeatPosition, ForceMode.Impulse);
                game.Fx.Puff(cart.transform.position + Vector3.up * 0.2f, 6, 0.26f);
            }
            game.Audio.PlayAt("cart_sit", cart.transform.position, 0.8f);
            game.OnEnterCart(stunt);
        }

        public void LeaveCart(Vector3 velocity, bool keepRolling)
        {
            if (State != ApeState.Cart) return;
            transform.SetParent(game.transform, true);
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
            if (State == ApeState.Cart && NearProp == null) { if (Mathf.Abs(cart.Speed) < 30f) LeaveCart(cart.Body.linearVelocity * 0.6f, false); return; }
            if (Carried != null && !NearCart) { DropCarried(Velocity + Quaternion.Euler(0f, Facing, 0f) * Vector3.forward * 1.2f); return; }
            if (NearCart && (NearProp == null || (cart.SeatPosition - Centre).magnitude < (NearProp.Centre - Centre).magnitude + 0.4f)) { EnterCart(); return; }
            if (NearProp == null) return;
            Carried = NearProp;
            Carried.PickUp(pose.CarryHand);
            game.Audio.Play("pickup", 0.6f, 0.1f);
        }

        public void Throw()
        {
            var aim = (game.Cam.Forward + Vector3.up * 0.16f).normalized;
            float power = Mathf.Lerp(16f, 10f, Mathf.Clamp01(Carried.Body.mass / 9f));
            game.Audio.Play("throw", 0.6f, 0.1f);
            pose.PlayThrow();
            DropCarried(aim * power + Velocity * 0.7f);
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
            foreach (var c in Physics.OverlapSphere(origin + dir * 3.6f, 3.8f, (1 << Layers.Prop) | (1 << Layers.Person)))
            {
                var rb = c.attachedRigidbody;
                if (rb == null) continue;
                var to = rb.worldCenterOfMass - origin;
                if (Vector3.Angle(to, dir) > 32f) continue;
                float k = 1f - Mathf.Clamp01(to.magnitude / 8f);
                var person = rb.GetComponent<Townsperson>();
                if (person != null) { person.Blow(dir, k); continue; }
                if (rb.isKinematic) continue;
                rb.AddForce((dir + Vector3.up * 0.22f) * (Mathf.Min(rb.mass, 4f) * 26f * k * Time.deltaTime), ForceMode.Impulse);
            }
            // it pushes back: a wobble on foot, real thrust in the air, a tailwind in the cart
            if (State == ApeState.Air) Body.linearVelocity -= dir * (13f * Time.deltaTime);
            else if (State == ApeState.Ground) Body.linearVelocity -= Vector3.ProjectOnPlane(dir, groundNormal) * (9f * Time.deltaTime);
            else if (State == ApeState.Cart) cart.Body.AddForce(-dir * (420f * Time.deltaTime), ForceMode.Impulse);
        }

        void FallInBay()
        {
            game.Fx.Splash(transform.position);
            game.Audio.PlayAt("splash", transform.position, 1f);
            game.Audio.Play("hoot_low", 0.7f);
            game.OnApeLanded(0f);
            Hold = null;
            reachCart = false;
            var p = new Vector3(Mathf.Clamp(transform.position.x, -66f, 82f), 1.2f, -6.6f);
            if (transform.position.x > 100f) p = new Vector3(108f, 1.2f, 30f);
            transform.position = p;
            Body.position = p;
            Body.linearVelocity = Vector3.up * 3f;
            Enter(ApeState.Air);
        }

        public void Teleport(Vector3 p)
        {
            if (State == ApeState.Cart) LeaveCart(Vector3.zero, false);
            if (State == ApeState.Swing) Detach();
            transform.position = p;
            Body.position = p;
            Body.linearVelocity = Vector3.zero;
            Enter(ApeState.Air);
        }
    }
}
