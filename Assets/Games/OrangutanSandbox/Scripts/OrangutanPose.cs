using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Procedural animation for the orangutan's separate body parts: reaching and hanging with two-bone arms, driving,
    /// throwing and tumbling. Everything on the ground is in OrangutanPose.Gait.cs. Hands and feet on a surface are in
    /// OrangutanPose.Contacts.cs, the two parts of the torso in OrangutanPose.Spine.cs.
    /// </summary>
    public partial class OrangutanPose : MonoBehaviour
    {
        class Part
        {
            public Transform T;
            public Quaternion Rest;      // rotation relative to the model root in the rest pose
            public Quaternion Now = Quaternion.identity;
            public Vector3 Scale;        // size in the rest pose
            public int Axis;             // which of its own axes runs along the limb
        }

        const float Upper = 0.30f, Fore = 0.42f;     // shoulder to elbow, elbow to the middle of the palm
        public const float Pivot = 0.55f;       // height of the Visual pivot in the prefab
        const float MaxStretch = 1.83f;         // how far a cartoon arm goes
        const float Tumble = 0.4f, Slap = 0.2f, MissTime = 0.5f, CartFling = 0.24f, ThrowTime = 0.32f;     // seconds, only for the eye

        public int LastHand = 1;
        public Transform CarryHand => carryHand;
        public Transform Visual => visual;
        public Transform HeadSocket => headSocket;
        public Renderer HeadCrown => headCrown;

        [Header("Parts of the model")]
        [Tooltip("Pivot of everything visible, in the middle of the body.")]
        [SerializeField] Transform visual;
        [SerializeField] Transform model;
        [Tooltip("Carried things hang on this.")]
        [SerializeField] Transform carryHand;
        [Tooltip("Seat and belly. Pivot at the hips.")]
        [SerializeField] Transform pelvisPart;
        [Tooltip("Shoulders and upper back, carries head and arms. Pivot at the waist.")]
        [SerializeField] Transform chestPart;
        [SerializeField] Transform headPart;
        [Tooltip("The hair on top of the head. A hat takes its place.")]
        [SerializeField] Renderer headCrown;
        [Tooltip("Where a hat goes: in the middle of the skull, y out of the crown, z to the face.")]
        [SerializeField] Transform headSocket;
        [Tooltip("In all of these: left, then right.")]
        [SerializeField] Transform[] upperArmParts = new Transform[2];
        [SerializeField] Transform[] forearmParts = new Transform[2];
        [SerializeField] Transform[] thighParts = new Transform[2];
        [SerializeField] Transform[] shinParts = new Transform[2];
        [Tooltip("Carries hands and feet beside the arms and legs, so stretching and squashing never deform them.")]
        [SerializeField] Transform ends;
        [Tooltip("Curled hands, for walking and holding on. Pivot at the wrist.")]
        [SerializeField] Transform[] handParts = new Transform[2];
        [Tooltip("Open hands, for reaching, slapping and flat surfaces. Only one of both is shown.")]
        [SerializeField] Transform[] handOpenParts = new Transform[2];
        [Tooltip("Pivot at the ankle.")]
        [SerializeField] Transform[] footParts = new Transform[2];

        [Header("Settings")]
        [SerializeField] MotionConfig motion;

        IOrangutan ape;
        SandboxGame game;
        Part pelvis, chest, head;
        readonly Part[] upperArm = new Part[2], foreArm = new Part[2], thigh = new Part[2], shin = new Part[2];   // 0 left, 1 right
        float throwAt = -10f, squash, squashVel;
        Vector3 smoothVel;
        ApeState lastState;
        // reactions: short springs and timers drawn on top of whatever the orangutan is doing
        float slapAt = -10f, tumbleAt = -10f, missAt = -10f, flingAt = -10f;
        Vector3 trail, trailVel, lean, leanVel;             // body offset in metres; lean direction times degrees
        readonly float[] stretch = { 1f, 1f };

        // how it hangs: picked for every hold when the leap towards it starts, never the same twice in a row
        const int OneArm = 0, BothHands = 1, Tucked = 2, Splayed = 3;
        readonly System.Random dice = new System.Random(11);        // its own, so that looks never change what the game rolls
        Grip styledFor;
        float resting;              // 1 when it has come to lie against a wall or railing instead of swinging
        Vector3 holdAlong, swingAxis = Vector3.right, shift;        // direction of the bar; axis of the swing; drawn body closer to the hold

        /// <summary>The variant in use on the current hold: 0 one arm, 1 both hands, 2 knees tucked, 3 legs splayed.</summary>
        public int GrabStyle { get; private set; }
        /// <summary>Test hook: always hang this way.</summary>
        public int ExternalStyle = -1;
        /// <summary>Which way the top of the drawn body points.</summary>
        public Vector3 BodyUp => visual.up;
        public Quaternion BodyRotation => visual.rotation;
        /// <summary>Where the hand that holds on is drawn.</summary>
        public Vector3 HoldingHand { get; private set; }

        /// <summary>How far the most stretched arm is pulled, 1 when neither is.</summary>
        public float Stretch => Mathf.Max(stretch[0], stretch[1]);
        /// <summary>How far the arm that carries the weight on a hold is pulled, 1 when it is not.</summary>
        public float HoldingStretch { get; private set; } = 1f;
        /// <summary>How far the second hand may stretch to lie on the bar beside the first one, whatever the grab effect does.</summary>
        public const float SecondHandStretch = 1.25f;
        /// <summary>How far the drawn body is from where the physics has it.</summary>
        public Vector3 Trail => trail;

        public void Init(IOrangutan a, SandboxGame g)
        {
            ape = a;
            game = g;
            InitSpine();
            head = Rest(headPart);
            for (int i = 0; i < 2; i++)
            {
                upperArm[i] = Rest(upperArmParts[i]);
                foreArm[i] = Rest(forearmParts[i]);
                thigh[i] = Rest(thighParts[i]);
                shin[i] = Rest(shinParts[i]);
            }
            foreach (var arm in upperArm)
            {
                arm.Scale = arm.T.localScale;
                arm.Axis = AxisAlong(arm);
            }
            InitEnds();
        }

        Part Rest(Transform t) => new Part { T = t, Rest = Quaternion.Inverse(model.rotation) * t.rotation };

        /// <summary>Which of its own axes runs up through a part in the rest pose.</summary>
        static int AxisAlong(Part p)
        {
            var along = Quaternion.Inverse(p.Rest) * Vector3.up;
            return Mathf.Abs(along.x) > 0.7f ? 0 : Mathf.Abs(along.y) > 0.7f ? 1 : 2;
        }

        public void PlayThrow() => throwAt = Time.time;

        // ------------------------------------------------------------------ reactions
        static bool Within(float at, float seconds) => Time.time - at < seconds;

        /// <summary>The hand stops dead, the body keeps hanging back for a moment and is then pulled along.</summary>
        public void ReactGrab(Vector3 v)
        {
            missAt = tumbleAt = -10f;
            trailVel = Vector3.ClampMagnitude(-v * 1.3f + Vector3.down * 3f, 14f);
            squashVel += 2.6f;
        }

        /// <summary>Long and thin, chest first.</summary>
        public void ReactRelease(Vector3 v)
        {
            trailVel += Vector3.ClampMagnitude(v * 0.6f, 5f);
            squashVel += 4f;
        }

        /// <summary>Deep into the seat with both arms in the air, then hands on the wheel.</summary>
        public void ReactCartLanding() { flingAt = Time.time; squashVel -= 7f; }

        /// <summary>Slaps the ground with both hands; after a really big fall rolls over it.</summary>
        public void ReactHardLanding(bool tumble)
        {
            if (tumble) tumbleAt = Time.time;
            else slapAt = Time.time;
            Wish(IdleAct.Shake);
            squashVel -= 7f;
        }

        /// <summary>Paws at thin air and gives the camera a look.</summary>
        public void ReactMiss() { missAt = Time.time; squashVel += 3f; }

        /// <summary>Keeps going the way the cart was going.</summary>
        public void ReactCartImpact(Vector3 towards, float hard)
        {
            leanVel += Vector3.ProjectOnPlane(towards, Vector3.up).normalized * Mathf.Lerp(700f, 1700f, hard);
            squashVel -= 2f * hard;
        }

        Vector3 Root => Vector3.up * Pivot + trail + shift;

        void Springs(float dt)
        {
            // small steps keep the springs steady at low frame rates
            for (int n = Mathf.CeilToInt(dt / 0.008f), i = 0; i < n; i++)
            {
                float h = dt / n;
                squashVel += (-squash * 260f - squashVel * 18f) * h;
                squash += squashVel * h;
                trailVel += (-trail * 196f - trailVel * 28f) * h;
                trail += trailVel * h;
                leanVel += (-lean * 170f - leanVel * 15f) * h;
                lean += leanVel * h;
            }
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>Rotates a part in model space: x = pitch forward, y = yaw, z = roll.</summary>
        void Set(Part p, Vector3 euler, float k) => SetQ(p, Quaternion.Euler(euler), k);

        void SetQ(Part p, Quaternion q, float k)
        {
            p.Now = Quaternion.Slerp(p.Now, q, k);
            p.T.rotation = model.rotation * p.Now * p.Rest;
        }

        static Quaternion Along(Vector3 dir, Vector3 bend)
        {
            var f = Vector3.ProjectOnPlane(bend, dir);
            if (f.sqrMagnitude < 1e-4f) f = Vector3.ProjectOnPlane(Vector3.forward, dir);
            return Quaternion.LookRotation(f.normalized, -dir);
        }

        void ScaleArm(int i)
        {
            // only ever stretched while straight, so the forearm can simply inherit it
            var scale = Vector3.one / Mathf.Sqrt(stretch[i]);
            scale[upperArm[i].Axis] = stretch[i];
            upperArm[i].T.localScale = Vector3.Scale(upperArm[i].Scale, scale);
        }

        /// <summary>Puts a hand on a world position by bending the elbow, or beyond that by stretching the arm.</summary>
        void ArmTo(int i, Vector3 world, float k, Vector3 bendLocal, float maxStretch = 1f)
        {
            var a = upperArm[i].T.position;
            var inv = Quaternion.Inverse(model.rotation);
            var to = inv * (world - a);
            float want = Mathf.Clamp((to.magnitude - PalmOut) / (Upper + ForeBone), 1f, maxStretch);      // the hand itself never stretches
            stretch[i] = Mathf.Lerp(stretch[i], want, k);
            ScaleArm(i);
            float d = Mathf.Clamp(to.magnitude, 0.18f, want > 1f ? Upper + Fore : Upper + Fore - 0.004f);
            var dir = to.normalized;
            float cos = Mathf.Clamp((Upper * Upper + d * d - Fore * Fore) / (2f * Upper * d), -1f, 1f);
            var bend = Vector3.ProjectOnPlane(bendLocal, dir).normalized;
            var elbow = dir * (Upper * cos) + bend * (Upper * Mathf.Sqrt(1f - cos * cos));
            SetQ(upperArm[i], Along(elbow.normalized, bendLocal * -1f), k);
            SetQ(foreArm[i], Along((dir * d - elbow).normalized, bendLocal * -1f), k);
        }

        Vector3 Local(float x, float y, float z) => model.TransformPoint(new Vector3(x, y, z));

        // ------------------------------------------------------------------ every frame
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var state = ape.State;
            if (state != lastState) { OnState(lastState, state); lastState = state; }
            BeginEnds();
            UpdateDrink(dt);
            if (DrawExternalPose(dt)) { isOnGround = false; return; }
            if (DrawLounge(dt)) return;       // in OrangutanPose.Lounge.cs
            float k = 1f - Mathf.Exp(-14f * dt), kFast = 1f - Mathf.Exp(-26f * dt);
            smoothVel = Vector3.Lerp(smoothVel, ape.Velocity, k);
            var facing = Quaternion.Euler(0f, ape.Facing, 0f);
            var fwd = facing * Vector3.forward;
            var v = smoothVel;

            // squash and stretch spring
            Springs(dt);
            float sq = Mathf.Clamp(squash, -0.28f, 0.28f);
            visual.localScale = new Vector3(1f - sq * 0.5f, 1f + sq, 1f - sq * 0.5f);

            float t = Time.time;
            bool wasOnGround = isOnGround;
            isOnGround = BelongsOnGround(state);
            if (wasOnGround && !isOnGround) LeaveGround();
            if (!wasOnGround && isOnGround) EnterGround(facing);
            if (ape.Hold != null && ape.Hold != styledFor) ChooseStyle(ape.Hold);
            if (state != ApeState.Swing) shift = Vector3.Lerp(shift, Vector3.zero, k);
            if (isOnGround) PoseGait(facing, k, t, dt);
            else switch (state)
            {
                case ApeState.Ground: if (Within(tumbleAt, Tumble)) PoseFlop(facing, k, t); else PoseAir(facing, fwd, v, k, t); break;     // already running, still rolling
                case ApeState.Air: PoseAir(facing, fwd, v, k, t); break;
                case ApeState.Reach: PoseReach(facing, fwd, v, k, kFast, t); break;
                case ApeState.Swing: PoseSwing(facing, fwd, v, k, kFast); break;
                case ApeState.Cart: PoseCart(k, t); break;
                case ApeState.Flop: PoseFlop(facing, k, t); break;
                case ApeState.Climb: PoseClimb(k, t, dt); break;       // these three are in OrangutanPose.Climb.cs
                case ApeState.Mantle: PoseMantle(facing, k, dt); break;
                case ApeState.Vault: PoseVault(facing, k, dt); break;
            }
            Carry(k);
            DrawContacts(dt);
            KeepHeadClear(dt);
            DrawEnds(dt);
        }

        void OnState(ApeState from, ApeState to)
        {
            // moments with feedback of their own are left to it, so switching that off really shows the difference
            if (to == ApeState.Ground && from != ApeState.Flop && !ape.LandedHard) squashVel -= Mathf.Clamp(Mathf.Abs(smoothVel.y) * 0.45f, 0.4f, 5f);
            if (HasLimbEnds && !isOnGround) ReleaseAll(motion.StateChangeBlendSeconds);     // the gait lets go by itself
            if (IsOffGround(to)) EnterClimbing(from, to);
            else if (isClimbing) LeaveClimbing();
            if (HasLimbEnds && to == ApeState.Ground) dip = Mathf.Max(dip, Mathf.Clamp(-smoothVel.y * motion.LandDip, 0f, 0.14f));
            if (to == ApeState.Air && from == ApeState.Ground) squashVel += 2.2f;
            if (to == ApeState.Air) ChooseLeap(from);
            if (to == ApeState.Reach && from != ApeState.Swing) squashVel += 2.4f;
            if (to == ApeState.Cart && from == ApeState.Ground) squashVel -= 3f;
            if (from == ApeState.Swing || from == ApeState.Reach) if (to != ApeState.Swing && to != ApeState.Reach) styledFor = null;
        }

        /// <summary>
        /// Picks a way to hang that suits the hold and the speed: ledges and rails are taken with both hands, thin things
        /// with one, and the show-off poses need some speed.
        /// </summary>
        void ChooseStyle(Grip g)
        {
            styledFor = g;
            holdAlong = Vector3.zero;
            var spot = ape.HoldPoint;
            foreach (var dir in new[] { Vector3.right, Vector3.forward })
                if (Physics.CheckSphere(spot + dir * 0.3f, 0.12f, Layers.World, QueryTriggerInteraction.Ignore) && Physics.CheckSphere(spot - dir * 0.3f, 0.12f, Layers.World, QueryTriggerInteraction.Ignore)) { holdAlong = dir; break; }
            bool Is(string n) => g.Name.StartsWith(n);
            bool edge = g.Ledge || (g.Actions & GripActions.Mantle) != 0 || Is("awning") || Is("balcony");      // there is something to pull up onto
            bool thin = Is("lamp") || Is("tree") || Is("cedar") || Is("crane");
            bool fast = ape.Velocity.magnitude > 5.5f;
            int[] fits = thin ? new[] { OneArm, Splayed, Tucked }
                : edge ? new[] { BothHands, OneArm, Tucked }
                : fast ? new[] { OneArm, BothHands, Tucked, Splayed } : new[] { OneArm, BothHands, Tucked };
            if (ExternalStyle >= 0) { GrabStyle = ExternalStyle; return; }
            int n = dice.Next(fits.Length);
            for (int i = 0; i < fits.Length; i++, n++)
            {
                int s = fits[n % fits.Length];
                if (s == GrabStyle || s == BothHands && ape.Carried != null) continue;
                GrabStyle = s;
                return;
            }
            GrabStyle = OneArm;
        }

        float Extra(bool isReaching) => motion == null ? 0f : isReaching ? motion.SpineReachExtra : motion.SpineAirExtra;

        static float Ease(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        void Body(Quaternion worldRot, float k) => visual.rotation = Quaternion.Slerp(visual.rotation, worldRot, k);

        Vector3 LookAt(float run)
        {
            var f = Quaternion.Inverse(Quaternion.Euler(0f, ape.Facing, 0f)) * ape.AimForward;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(yaw) > 110f) yaw = 0f;
            return new Vector3(Mathf.Clamp(-f.y * 40f, -25f, 25f), Mathf.Clamp(yaw, -55f, 55f) * (1f - run * 0.5f), 0f);
        }

        void PoseAir(Quaternion facing, Vector3 fwd, Vector3 v, float k, float t)
        {
            visual.localPosition = Root;
            UpdateLeap(Time.deltaTime);
            bool flips = flipFor >= 0f;
            Body(facing * Quaternion.Euler((motion == null ? 0f : Mathf.Clamp(Vector3.Dot(v, fwd) * motion.JumpLean.x, -10f, motion.JumpLean.y)) + FlipAngle, 0f, 0f), flips ? Mathf.Clamp01(flipFor * 8f) : k * 0.6f);
            Torso(new Vector3(4f, 0f, 0f), k, Extra(false));
            // it looks where it is going, not at the ground
            if (flips) Set(head, new Vector3(22f, 0f, 0f), k);
            else SetQ(head, Quaternion.Inverse(model.rotation) * facing * Quaternion.Euler(Mathf.Clamp(-v.y * 2f, -20f, 20f), 0f, 0f), k);
            if (Within(missAt, MissTime)) { PoseMiss(facing, k, t); return; }
            float flail = v.y < -6f ? 1f : 0.25f;
            // a leap with some speed is long: one hand and the other knee lead, the rest trails. Falling, both arms go up
            float leap = Ease(-6.5f, -3f, v.y) * Ease(1.5f, 4f, Vector3.Dot(v, fwd));
            int lead = LastHand == 1 || ape.Carried != null ? 0 : 1;       // the hand that takes the next hold
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, w = Mathf.Sin(t * 15f + i * 2.4f) * flail;
                bool leads = i == lead;
                var place = Vector3.Lerp(Local(side * 0.62f, 1.12f + w * 0.26f, 0.15f + w * 0.1f), OnShoulder(i, leads ? new Vector3(0.12f, 0.36f, 0.50f) : new Vector3(0.26f, -0.10f, -0.54f)), leap);
                var upper = Vector3.Lerp(new Vector3(-48f + side * 16f + w * 18f, 0f, side * 14f), new Vector3(leads ? 34f : -88f, 0f, side * 10f), leap);
                var lower = Vector3.Lerp(new Vector3(18f + side * 18f + w * 14f, 0f, side * 8f), new Vector3(leads ? 58f : 4f, 0f, side * 6f), leap);
                ShapeLeap(i, side, ref place, ref upper, ref lower);
                ArmTo(i, place, k * 0.7f, Vector3.Lerp(new Vector3(side * 0.2f, -1f, -0.4f), new Vector3(side, -0.5f, leads ? -0.3f : 0.3f), leap));
                isOpen[i] = true;
                Set(thigh[i], upper, k);
                Set(shin[i], lower, k);
            }
        }

        /// <summary>Replaces the limbs of the falling pose: a frantic doggy paddle, looking back at the player as if they did it.</summary>
        void PoseMiss(Quaternion facing, float k, float t)
        {
            var eye = Quaternion.Inverse(facing) * (game.Cam.transform.position - head.T.position);
            float yaw = Mathf.Clamp(Mathf.Atan2(eye.x, eye.z) * Mathf.Rad2Deg, -105f, 105f);
            Set(head, new Vector3(-8f, yaw, 12f), k * 2f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, a = t * 26f + i * Mathf.PI;
                if (i == 1 && ape.Carried != null) continue;
                ArmTo(i, Local(side * 0.24f, 1.12f + Mathf.Sin(a) * 0.32f, 0.5f + Mathf.Cos(a) * 0.2f), k * 3.5f, new Vector3(side, -0.6f, -0.3f));
                isOpen[i] = true;
                Set(thigh[i], new Vector3(-40f + Mathf.Sin(a) * 46f, 0f, side * 12f), k * 2f);
                Set(shin[i], new Vector3(10f + Mathf.Sin(a) * 40f, 0f, side * 6f), k * 2f);
            }
        }

        void PoseReach(Quaternion facing, Vector3 fwd, Vector3 v, float k, float kFast, float t)
        {
            visual.localPosition = Root;
            if (ape.ReachingCart) { PoseDrop(facing, k, t); return; }
            int h = ape.HandSide > 0 ? 1 : 0, o = 1 - h;
            float side = h == 0 ? -1f : 1f;
            // the variants only show on the way; for the last bit of every flight the hands are out in front
            float left = (OrangutanController.HangPoint(ape.Hold) - ape.Centre).magnitude / Mathf.Max(ape.Velocity.magnitude, 3f);
            float way = Ease(0.16f, 0.36f, left);
            float ball = GrabStyle == Tucked ? way : 0f, split = GrabStyle == Splayed ? 1f : 0f;
            bool both = GrabStyle == BothHands && ape.Carried == null;
            Body(facing * Quaternion.Euler(Mathf.Clamp(-v.y * 3f + 12f, -20f, 50f) + ball * 14f, 0f, 0f), k * 0.7f);
            Torso(new Vector3(ball * 16f, both ? 0f : -side * 22f * (1f - ball), 0f), k, Extra(true) * (1f - ball));
            Set(head, new Vector3(-14f + ball * 26f, both ? 0f : side * 14f, 0f), k);
            // the hand gets there before the body does
            bool near = (ape.ReachPoint - upperArm[h].T.position).magnitude < (Upper + Fore) * MaxStretch * 1.15f;
            var hug = Local(side * 0.26f, 0.42f, 0.42f);
            var towards = upperArm[h].T.position + Vector3.ClampMagnitude(ape.ReachPoint - upperArm[h].T.position, near ? 9f : Upper + Fore);
            ArmTo(h, Vector3.Lerp(towards, hug, ball), kFast, new Vector3(side, -0.4f, -0.3f), near && ball < 0.05f ? GrabStretch : 1f);
            isOpen[h] = ball < 0.5f && (ape.ReachPoint - upperArm[h].T.position).magnitude > Upper + Fore + 0.2f;      // spread for the reach, closed at the hold
            isOpen[o] = !both && ball < 0.5f;
            if (both) ArmTo(o, ape.ReachPoint + SecondHand(facing, o), kFast, new Vector3(-side, -0.4f, -0.3f));
            else
            {
                var free = Vector3.Lerp(Local(-side * 0.42f, 0.45f, -0.45f), Local(-side * 0.72f, 0.95f, -0.2f), split);
                ArmTo(o, Vector3.Lerp(free, Local(-side * 0.26f, 0.42f, 0.42f), ball), k * 0.6f, new Vector3(-side, 0f, -0.5f));
            }
            float back = both ? 34f : 28f, front = both ? 22f : Mathf.Lerp(-66f, -72f, split), wide = 8f + 12f * split;
            Set(thigh[h], Vector3.Lerp(new Vector3(back + 14f * split, 0f, side * wide), new Vector3(-104f, 0f, side * 10f), ball), k);
            Set(shin[h], Vector3.Lerp(new Vector3(both ? 58f : 62f, 0f, side * wide * 0.5f), new Vector3(24f, 0f, side * 6f), ball), k);
            Set(thigh[o], Vector3.Lerp(new Vector3(front, 0f, -side * wide), new Vector3(-98f, 0f, -side * 10f), ball), k);
            Set(shin[o], Vector3.Lerp(new Vector3(both ? 46f : 14f - 32f * split, 0f, -side * wide * 0.5f), new Vector3(30f, 0f, -side * 6f), ball), k);
        }

        /// <summary>Falling towards the driver's seat: arms up, already sitting.</summary>
        void PoseDrop(Quaternion facing, float k, float t)
        {
            Body(facing * Quaternion.Euler(-8f, 0f, 0f), k * 0.7f);
            Torso(new Vector3(-4f, 0f, 0f), k);
            Set(head, new Vector3(24f, 0f, 0f), k);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, w = Mathf.Sin(t * 17f + i * 2.4f);
                ArmTo(i, Local(s * 0.52f, 1.26f + w * 0.07f, 0.06f), k * 0.8f, new Vector3(s, -0.5f, -0.4f));
                Set(thigh[i], new Vector3(-64f + w * 5f, 0f, s * 14f), k);
                Set(shin[i], new Vector3(-6f + w * 7f, 0f, s * 8f), k);
            }
        }

        float GrabStretch => game.Feedback.IsOn(Moment.Grab, Feel.Body) ? MaxStretch : 1f;

        /// <summary>From the hold to where the other hand goes: along the bar or edge, on that hand's own side of the body.</summary>
        Vector3 SecondHand(Quaternion facing, int hand)
        {
            var out1 = facing * (hand == 0 ? Vector3.left : Vector3.right);
            if (holdAlong == Vector3.zero) return out1 * 0.10f;
            float d = Vector3.Dot(holdAlong, out1);
            if (Mathf.Abs(d) < 0.35f) d = Vector3.Dot(holdAlong, facing * Vector3.forward);     // it runs the way the orangutan faces
            return holdAlong * (Mathf.Sign(d) * 0.32f);
        }

        void PoseSwing(Quaternion facing, Vector3 fwd, Vector3 v, float k, float kFast)
        {
            var up = ape.SwingUp;
            int h = ape.HandSide > 0 ? 1 : 0, o = 1 - h;
            float side = h == 0 ? -1f : 1f;

            // The body leans with the arm up to about level. A bigger swing brings it over the hold: there it rolls upright
            // and crouches on top, because following the arm any further would stand it on its head.
            float angle = Vector3.Angle(Vector3.up, up);
            var axis = Vector3.Cross(Vector3.up, up);
            if (axis.magnitude > 0.15f) swingAxis = axis.normalized;       // straight above or below there is none
            resting = Mathf.MoveTowards(resting, angle > 50f && v.magnitude < 1.2f ? 1f : 0f, Time.deltaTime * 3f);
            float lean = angle * (1f - Ease(60f, 150f, angle)) * (1f - 0.75f * resting), top = Mathf.Max(Ease(92f, 140f, angle), 0.7f * resting);
            bool free = ape.Carried == null, both = free && GrabStyle == BothHands;
            shift = Vector3.Lerp(shift, up * (0.50f * top), kFast);
            visual.localPosition = Root;
            // on one arm the holding shoulder comes under the hand
            var pose = Quaternion.AngleAxis(lean, swingAxis) * facing;
            Body(pose * Quaternion.Euler(14f * top, 0f, both ? 0f : side * 17f * (1f - top)), kFast);

            float along = Mathf.Clamp(Vector3.Dot(v, pose * Vector3.forward) / 7f, -1f, 1f) * (1f - top);
            float show = (1f - Ease(0.9f, 1.6f, ape.StateTime)) * (1f - top);       // the show ends when it just hangs there
            float ball = GrabStyle == Tucked ? show : 0f, split = GrabStyle == Splayed ? show : 0f, pike = both ? 1f - top : 0f;
            Torso(new Vector3(-along * 10f - 8f * (1f - top) * (1f - ball) + ball * 16f + top * 18f, both ? 0f : -side * 14f * (1f - top), 0f), k, Extra(false) * (1f - Mathf.Max(top, ball)));
            float dangle = Dangle(v.magnitude, top, Time.deltaTime), now = Time.time;
            Set(head, new Vector3(-10f + ball * 12f - top * 8f + 14f * dangle, (both ? 0f : side * 10f * (1f - top)) + 38f * dangle * Mathf.Sin(now * 0.9f), both ? 0f : -side * 10f * (1f - top)), k);
            ArmTo(h, ape.HoldPoint, 1f, new Vector3(side, 0f, -0.3f), GrabStretch);
            HoldingStretch = stretch[h];
            HoldingHand = HandAt(h);
            if (free)
            {
                // the free arm stretches towards the next hold, as in the concept art
                var next = ape.Target != null && !ape.CartTargeted ? ape.TargetPoint : OnShoulder(o, new Vector3(0.36f, -0.24f + 0.2f * along, -0.44f));     // nothing to reach for: it trails behind
                next = Vector3.MoveTowards(upperArm[o].T.position, next, 0.66f);
                next = Vector3.Lerp(next, Local(-side * 0.24f, 0.44f, 0.44f), ball);
                next = Vector3.Lerp(next, Local(-side * 0.74f, 0.98f, -0.24f), split);
                if (dangle > 0f && ScratchesHanging(now)) next = Vector3.Lerp(next, Local(-side * 0.10f, 0.58f + 0.05f * Mathf.Sin(now * 20f), 0.27f), dangle);
                bool on = both || top > 0.3f;
                ArmTo(o, on ? ape.HoldPoint + SecondHand(facing, o) : next, on ? kFast : k * 0.55f, new Vector3(-side, on ? 0f : -0.6f, on ? -0.3f : 0f), on ? SecondHandStretch : 1f);
                isOpen[o] = !on && ball < 0.5f && dangle < 0.5f;
            }
            // the legs trail while it goes fast, and come up in front as it slows down at the end of the arc
            float legs = along * 46f, kick = Mathf.Max(show, Ease(8f, 40f, angle)) * (1f - top);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, lag = i == h ? 10f : -12f;
                var up1 = new Vector3(legs + lag - Mathf.Lerp(14f, 52f, kick), 0f, s * (10f + 5f * kick));
                var low = new Vector3(legs * 1.35f + 2f * lag + Mathf.Lerp(18f, -8f, kick), 0f, s * 6f);
                up1.x += dangle * DangleLeg(i, now);
                low.x += dangle * DangleLeg(i, now - 0.25f);
                up1 = Vector3.Lerp(up1, new Vector3(legs - 24f, 0f, s * 5f), pike);
                low = Vector3.Lerp(low, new Vector3(legs * 1.2f - 6f, 0f, s * 3f), pike);
                up1 = Vector3.Lerp(up1, new Vector3(-104f + legs * 0.3f, 0f, s * 10f), ball);
                low = Vector3.Lerp(low, new Vector3(20f + legs * 0.4f, 0f, s * 6f), ball);
                up1 = Vector3.Lerp(up1, new Vector3(legs * 0.6f + (i == h ? 40f : -46f), 0f, s * 20f), split);
                low = Vector3.Lerp(low, new Vector3(legs * 0.6f + (i == h ? 74f : -24f), 0f, s * 12f), split);
                up1 = Vector3.Lerp(up1, new Vector3(-98f, 0f, s * 16f), top);
                low = Vector3.Lerp(low, new Vector3(44f, 0f, s * 8f), top);
                Set(thigh[i], up1, Mathf.Lerp(k * 0.6f, k, Mathf.Max(top, ball)));
                Set(shin[i], low, Mathf.Lerp(k * 0.45f, k, Mathf.Max(top, ball)));
            }
        }

        Vector3 HandAt(int i)
        {
            var along = model.rotation * foreArm[i].Now * Vector3.down;
            return upperArm[i].T.position + (model.rotation * upperArm[i].Now * Vector3.down * Upper + along * ForeBone) * stretch[i] + along * PalmOut;
        }

        void PoseCart(float k, float t)
        {
            var cart = game.Cart;
            visual.localPosition = Vector3.up * (Pivot - 0.10f + Mathf.Sin(t * 23f) * 0.004f * Mathf.Clamp(cart.Speed, 0f, 8f) / 8f)
                + Quaternion.Inverse(transform.rotation) * Vector3.ClampMagnitude(lean * 0.004f, 0.16f);
            var side = Vector3.Dot(cart.Body.linearVelocity, cart.transform.right);
            var thrown = Quaternion.AngleAxis(Mathf.Min(lean.magnitude, 48f), Vector3.Cross(Vector3.up, lean));
            Body(thrown * cart.transform.rotation * Quaternion.Euler(-6f, 0f, Mathf.Clamp(side * 5f, -14f, 14f)), Mathf.Lerp(k, 1f, lean.magnitude / 12f));
            Torso(new Vector3(-4f, 0f, 0f), k);
            Set(head, LookAt(0f) * 0.8f + Vector3.right * Mathf.Clamp(Vector3.Dot(lean, cart.transform.forward), -30f, 30f), k * 1.5f);     // nods along
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Set(thigh[i], new Vector3(-82f, 0f, s * 10f), k);
                Set(shin[i], new Vector3(-28f, 0f, s * 6f), k);
                if (i == 1 && ape.Carried != null) continue;
                if (Within(flingAt, CartFling)) ArmTo(i, Local(s * 0.45f, 1.35f, 0.1f), k * 1.8f, new Vector3(s, -0.5f, -0.4f));
                else if (ape.RidesAlong) ArmTo(i, cart.transform.TransformPoint(i == 1 ? new Vector3(0.53f, 1.05f, 0.62f) : new Vector3(0.14f, 0.62f, 0.16f)), k, new Vector3(s, -0.5f, -0.4f));      // one hand on the roof post, one on the knee
                else ArmTo(i, cart.WheelRim(s), k, new Vector3(s, -0.5f, -0.4f));
            }
        }

        void PoseFlop(Quaternion facing, float k, float t)
        {
            visual.localPosition = Vector3.Lerp(visual.localPosition, Vector3.up * 0.24f, k);
            float age = t - tumbleAt;
            Body(facing * Quaternion.Euler(age < 0.35f ? age * 900f % 360f : 84f, 0f, Mathf.Sin(t * 3f) * 8f), k * 1.4f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                ArmTo(i, Local(s * 0.7f, 1.1f, 0.05f), k, new Vector3(s, -1f, 0f));
                isOpen[i] = true;
                Set(thigh[i], new Vector3(8f, 0f, s * 34f), k);
                Set(shin[i], new Vector3(14f, 0f, s * 24f), k);
            }
        }

        /// <summary>A place beside a shoulder: outward, up and ahead, whatever the back is doing.</summary>
        Vector3 OnShoulder(int i, Vector3 place) => upperArm[i].T.position + Quaternion.Euler(0f, ape.Facing, 0f) * new Vector3(SideOf(i) * place.x, place.y, place.z);

        void Carry(float k)
        {
            var p = ape.Carried;
            float th = (Time.time - throwAt) / ThrowTime;
            if (inHand != null) { CarryInHand(k); return; }
            if (p == null && th > 1f) return;
            // the free hand carries; when hanging that is whichever hand is not holding on
            int h = ape.State == ApeState.Swing || ape.State == ApeState.Reach ? (ape.HandSide > 0 ? 0 : 1) : 1;
            float s = h == 0 ? -1f : 1f;
            isOpen[h] = false;
            if (th < 1f)
            {
                if (isOnGround) ArmTo(h, OnShoulder(h, new Vector3(0.05f, Mathf.Lerp(0.5f, 0.05f, th), Mathf.Lerp(-0.2f, 0.65f, th))), k * 1.6f, new Vector3(s, 0f, -0.5f));
                else ArmTo(h, Local(s * 0.2f, Mathf.Lerp(1.45f, 0.75f, th), Mathf.Lerp(-0.2f, 0.75f, th)), k * 1.6f, new Vector3(s, 0f, -0.5f));
                return;
            }
            bool heavy = p.Body.mass > 5f && ape.State != ApeState.Swing;
            Vector3 at;
            Quaternion rot = visual.rotation;
            if (p.IsBlower)
            {
                at = isOnGround ? OnShoulder(h, motion.CarryPlace) : Local(s * 0.30f, 0.70f, 0.34f);
                var aim = ape.AimForward;
                rot = Quaternion.Slerp(CarryHand.rotation, Quaternion.LookRotation(aim), k);
                if (ape.Blowing) at += Random.insideUnitSphere * 0.012f;
            }
            else if (heavy)      // big things go overhead, held with both hands
            {
                at = Local(0f, 1.52f, 0.05f);
                if (ape.State != ApeState.Cart) ArmTo(1 - h, at + model.rotation * new Vector3(-s * 0.2f, -0.12f, 0f), k, new Vector3(-s, 0f, -0.4f));
            }
            else if (isOnGround)
            {
                at = Vector3.Lerp(OnShoulder(h, motion.CarryPlace), OnHead(0.03f, -0.03f, 0.27f), Mathf.SmoothStep(0f, 1f, nibble));
                rot = Quaternion.Slerp(CarryHand.rotation, Quaternion.Euler(0f, ape.Facing, 0f), k);       // not head down along the back
            }
            else at = Local(s * 0.36f, 0.86f, 0.36f);
            if (ape.State == ApeState.Climb) at = CarryOnWall(h);
            if (p.Drink != null) BringToLips(ref at, ref rot);
            ArmTo(h, p.Drink != null ? PalmAt(p.Drink, h, at, rot) : heavy ? at + model.rotation * new Vector3(s * 0.2f, -0.12f, 0f) : at, Mathf.Max(k * 1.5f, GripAtLips), new Vector3(s, -0.6f, -0.3f));
            CarryHand.SetPositionAndRotation(at, rot);
        }
    }
}
