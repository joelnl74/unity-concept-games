using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Arcade golf cart on four sprung wheels. When the orangutan leaps out of a rolling cart it keeps going round
    /// the loop it was driving along by itself and paces the rooftops, so it is under the last hold when they want to drop back in.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public partial class GolfCart : MonoBehaviour
    {
        const float ContactHeight = 0.10f;      // contact forces act this low on the body, so hard turns lean the cart without tipping it
        const float ColumnAngle = -41f, RimRadius = 0.135f;     // steering column of the model

        [SerializeField] GolfCartConfig config;
        [Tooltip("Front left, front right, rear left, rear right.")]
        [SerializeField] Transform[] wheels = new Transform[4];
        [SerializeField] Transform steering;
        [Tooltip("Where the driver sits, and what the orangutan aims for when dropping in.")]
        [SerializeField] Transform seat;
        [SerializeField] AudioSource motor;

        /// <summary>Handling values. Tests may swap in a copy.</summary>
        public GolfCartConfig Config { get => config; set => config = value; }
        public Rigidbody Body { get; private set; }
        public bool Occupied { get; private set; }
        public bool Cruising { get; private set; }
        public float Speed => Vector3.Dot(Body.linearVelocity, transform.forward);
        public Vector3 WheelRim(float side) => steering.TransformPoint(Quaternion.Euler(ColumnAngle, 0f, 0f) * new Vector3(side * RimRadius, 0f, 0f));

        readonly Vector3[] anchors = new Vector3[4];
        readonly float[] spin = new float[4];
        readonly bool[] grounded = new bool[4];
        readonly float[] lastDrop = new float[4];
        readonly LoopFollower route = new LoopFollower();
        Quaternion steeringRest;
        BoxCollider[] shape;
        SandboxGame game;
        float wheelbase;
        float throttle, steer, steerInput, cruiseTime, cruiseWant, apeTrail, overFor, rightingFor, lastCrash;
        bool handbrake, righting;
        Vector3 rightingForward, beforeHit, startPosition;
        Quaternion startRotation;

        public int WheelsDown { get { int n = 0; foreach (var g in grounded) if (g) n++; return n; } }

        public void Init(SandboxGame g)
        {
            game = g;
            Body = GetComponent<Rigidbody>();
            shape = GetComponents<BoxCollider>();
            startPosition = transform.position;
            startRotation = transform.rotation;
            for (int i = 0; i < wheels.Length; i++) anchors[i] = transform.InverseTransformPoint(wheels[i].position);
            wheelbase = anchors[0].z - anchors[2].z;
            steeringRest = steering.localRotation;
            motor.volume = 0f;
        }

        void TakeWheel(bool on, bool keepRolling)
        {
            Occupied = on;
            Cruising = false;
            handbrake = false;
            throttle = steerInput = 0f;
            if (!on && keepRolling && Speed > config.CruiseMinStart)
            {
                route.Track(game.Level.Loops, transform.position, transform.forward, config);
                Cruising = route.Loop != null;
                cruiseTime = 0f;
                cruiseWant = Speed;
                apeTrail = Cruising ? route.Loop.Closest(transform.position, out _) - route.Way * Speed * config.PaceMemory : 0f;
            }
        }

        public void Drive(float gas, float turn, bool brake)
        {
            if (OwnSeat == CartSeat.Passenger) return;
            throttle = gas;
            steerInput = turn;
            handbrake = brake;
        }

        public void StopCruise() => Cruising = false;

        /// <summary>The loop it goes round by itself, or null.</summary>
        public LoopPath CruiseLoop => Cruising ? route.Loop : null;

        /// <summary>Puts the cart back on its wheels on the nearest loop, close to a point.</summary>
        public void ResetNear(Vector3 p, float back = 0f)
        {
            var loop = game.Level.NearestLoop(p);
            float s = loop.Closest(p, out _) - back;
            Vector3 a = loop.At(s), b = loop.At(s + 1f);
            Place(a + Vector3.up * 0.35f, Quaternion.LookRotation(b - a));
        }

        /// <summary>Back to where it stands in the scene.</summary>
        public void ReturnToStart() => Place(startPosition, startRotation);

        public void Place(Vector3 p, Quaternion r)
        {
            Cruising = righting = false;
            overFor = 0f;
            Body.linearVelocity = Body.angularVelocity = Vector3.zero;
            Body.position = p;
            Body.rotation = r;
            transform.SetPositionAndRotation(p, r);
        }

        void FixedUpdate()
        {
            beforeHit = Body.linearVelocity;
            if (IsMirror) { FollowReal(); return; }
            if (Cruising) Cruise();
            else if (Occupied) route.Track(game.Level.Loops, transform.position, transform.forward, config);
            else { throttle = 0f; steerInput = 0f; }

            float speed = Speed;
            float maxSteer = Mathf.Lerp(config.SteerSlow, config.SteerFast, Mathf.Clamp01(Mathf.Abs(speed) / config.TopSpeed));
            steer = Mathf.MoveTowards(steer, steerInput * maxSteer, config.SteerRate * Time.fixedDeltaTime);

            int down = 0;
            for (int i = 0; i < 4; i++) if (Wheel(i, speed)) down++;

            KeepUpright(down);
            if (down > 1) CatchSlide(speed);
            if (transform.position.y < config.SinkHeight) SplashReset();
        }

        /// <summary>Kerbs and bumps may throw the cart about but not over. If it does end up on its side or roof it hops back.</summary>
        void KeepUpright(int down)
        {
            float dt = Time.fixedDeltaTime;
            var up = transform.up;
            if (!righting)
            {
                overFor = up.y < 0.4f && down < 2 ? overFor + dt : 0f;
                if (overFor < config.RightingDelay)
                {
                    // in the air there is nothing to lean on, so the cart levels itself harder and stops tumbling
                    var spin = Body.angularVelocity;
                    var tumble = spin - Vector3.up * spin.y;
                    Body.AddTorque(Vector3.Cross(up, Vector3.up) * (down > 1 ? 6f : 16f) - tumble * (down > 1 ? 0.5f : 2.5f), ForceMode.Acceleration);
                    return;
                }
                righting = true;
                rightingFor = overFor = 0f;
                rightingForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                if (rightingForward.sqrMagnitude < 0.05f) rightingForward = Vector3.ProjectOnPlane(up.y < 0f ? transform.up : -transform.up, Vector3.up);
                Body.linearVelocity = Body.linearVelocity * 0.5f + Vector3.up * config.RightingHop;
                game.Fx.Puff(transform.position, 5, 0.25f);
            }

            rightingFor += dt;
            (Quaternion.LookRotation(rightingForward, Vector3.up) * Quaternion.Inverse(Body.rotation)).ToAngleAxis(out float angle, out var axis);
            if (angle > 180f) angle -= 360f;
            if (float.IsInfinity(axis.x)) axis = Vector3.forward;
            Body.angularVelocity = Vector3.MoveTowards(Body.angularVelocity, axis.normalized * Mathf.Clamp(angle * Mathf.Deg2Rad * 9f, -8.5f, 8.5f), 80f * dt);
            if (up.y > 0.95f && (down > 1 || rightingFor > config.RightingTime)) righting = false;
            else if (rightingFor > config.RightingTime)
            {
                // wedged under something: put it back on the road, facing the way it was going
                righting = false;
                bool back = Vector3.Dot(rightingForward, LoopForward()) < 0f;
                ResetNear(transform.position);
                if (back) Body.rotation = transform.rotation = Quaternion.AngleAxis(180f, Vector3.up) * transform.rotation;
            }
        }

        /// <summary>Lets the tail step out a little, then gently turns the nose into the slide so it never becomes a spin.</summary>
        void CatchSlide(float speed)
        {
            if (speed < 4f || handbrake) return;
            var v = Body.linearVelocity;
            float slide = Mathf.Atan2(Vector3.Dot(v, transform.right), speed) * Mathf.Rad2Deg;
            float over = Mathf.Sign(slide) * Mathf.Max(0f, Mathf.Abs(slide) - config.SlideCatch);
            Body.AddTorque(transform.up * Mathf.Clamp(over * 0.9f, -12f, 12f), ForceMode.Acceleration);
        }

        Vector3 LoopForward()
        {
            var loop = game.Level.NearestLoop(transform.position);
            return loop.Direction(loop.Closest(transform.position, out _));
        }

        bool Wheel(int i, float speed)
        {
            var a = anchors[i];
            var top = transform.TransformPoint(new Vector3(a.x, a.y - config.WheelRadius + config.RayTop, a.z));
            float reach = config.RayTop + config.Slack;
            bool hit = Physics.Raycast(top, -transform.up, out var h, reach, Layers.World | (1 << Layers.Prop), QueryTriggerInteraction.Ignore)
                       && h.normal.y > 0.3f;
            float drop = hit ? h.distance - config.RayTop : config.Slack;
            // a kerb is a sudden step under one wheel: kick that corner up so the cart hops over it
            if (hit && grounded[i] && lastDrop[i] - drop > 0.07f && speed > 3f)
                Body.AddForceAtPosition(Vector3.up * (Body.mass / 4f * config.KerbHop * Mathf.Clamp01(speed / config.TopSpeed)), transform.TransformPoint(new Vector3(a.x, ContactHeight, a.z)), ForceMode.Impulse);
            grounded[i] = hit;
            lastDrop[i] = drop;
            wheels[i].position = Vector3.Lerp(wheels[i].position, transform.TransformPoint(a - Vector3.up * Mathf.Clamp(drop, -0.12f, config.Slack)), 0.5f);
            spin[i] += speed / config.WheelRadius * Mathf.Rad2Deg * Time.fixedDeltaTime;
            wheels[i].localRotation = Quaternion.Euler(0f, i < 2 ? steer : 0f, 0f) * Quaternion.Euler(spin[i] % 360f, 0f, 0f);
            if (!hit) return false;

            float dt = Time.fixedDeltaTime, share = Body.mass / 4f;
            var v = Body.GetPointVelocity(top);
            float spring = share * (9.81f / 0.05f) * Mathf.Clamp(config.Slack - 0.05f - drop, 0f, 0.3f);
            float load = Mathf.Clamp(spring - Vector3.Dot(v, transform.up) * share * 9f, 0f, share * 60f);
            Body.AddForceAtPosition(transform.up * load, top);

            var fwd = Quaternion.AngleAxis(i < 2 ? steer : 0f, transform.up) * transform.forward;
            fwd = Vector3.ProjectOnPlane(fwd, h.normal).normalized;
            var side = Vector3.Cross(h.normal, fwd);
            var at = transform.TransformPoint(new Vector3(a.x, ContactHeight, a.z));
            float grip = share * 9.81f * (i < 2 ? config.FrontGrip : handbrake ? config.HandbrakeGrip : config.RearGrip);
            float lat = Mathf.Clamp(-Vector3.Dot(v, side) * share / dt * 0.35f, -grip, grip);
            Body.AddForceAtPosition(side * lat, at);

            float along = Vector3.Dot(v, fwd), force;
            if (handbrake) force = -Mathf.Clamp(along * share * 6f, -share * 9f, share * 9f);
            else if (Mathf.Abs(throttle) > 0.05f)
            {
                bool braking = throttle * speed < -0.5f;
                float top2 = throttle > 0f ? config.TopSpeed : config.ReverseSpeed;
                // full pull almost to the top, so the cart always gets to full speed in the same short distance
                force = throttle * share * (braking ? config.BrakePull : config.Pull * Mathf.Clamp01((top2 + 0.06f - Mathf.Abs(speed)) / 1.1f));
            }
            else force = -Mathf.Clamp(along * share * (Occupied || Cruising ? 0.5f : 3f), -share * 6f, share * 6f);
            Body.AddForceAtPosition(fwd * force, at);
            return true;
        }

        void Cruise()
        {
            cruiseTime += Time.fixedDeltaTime;
            var loop = route.Loop;
            float s = loop.Closest(transform.position, out _), way = route.Way;
            float speed = Speed;
            float dt = Time.fixedDeltaTime;

            // nobody holds the wheel: it drifts across the lane and corrects late, but it does stay on the road
            float limit = BendLimit(loop, s, way), room = Mathf.Clamp01(limit / config.CruiseTopSpeed);
            float drift = (Mathf.PerlinNoise(cruiseTime * 0.35f, 7.3f) - 0.5f) * config.CruiseDrift * room;
            float s2 = s + way * (4f + speed * 0.45f) * Mathf.Lerp(0.6f, 1f, room);
            var along = (loop.At(s2 + way) - loop.At(s2)).normalized;
            var local = transform.InverseTransformPoint(loop.At(s2) + Vector3.Cross(Vector3.up, along) * drift);
            float aim = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg / 20f, -1f, 1f);
            steerInput = Mathf.MoveTowards(steerInput, aim, 3f * dt);

            // Go by the orangutan's progress over the last few seconds, not by each swing, and close gaps gently. So the
            // cart runs ahead, is overtaken and catches up again, but it is never far away when it is time to drop in.
            var ape = game.Ape;
            float apeAt = loop.Closest(ape.transform.position, out float off);
            apeTrail += loop.Gap(apeTrail, apeAt) * dt / config.PaceMemory;
            float pace = way * loop.Gap(apeTrail, apeAt) / config.PaceMemory;
            float gap = way * loop.Gap(s, apeAt);
            float slowest = Mathf.Lerp(1.8f, 1.3f, (-gap - 6f) / 8f);
            // where the stunt ends it takes its time, unless the orangutan is still well ahead of it. It brakes in time for that
            bool finish = gap < config.FinishGap && game.AtFinish(transform.position + transform.forward * (speed * speed / (2f * config.CruiseBrake)), game.HoldsThisStunt);
            float want = off < 30f ? pace + gap * 0.3f : 5f;
            want *= 0.85f + 0.3f * Mathf.PerlinNoise(3.1f, cruiseTime * 0.4f);
            want = Mathf.Min(Mathf.Clamp(want, slowest, finish ? config.FinishSpeed : config.CruiseTopSpeed), limit);
            // it is heavy: speed changes gradually, slowing down is mostly rolling out
            cruiseWant = Mathf.MoveTowards(cruiseWant, want, (want < cruiseWant ? config.CruiseBrake : gap < config.FinishGap ? config.CruisePull : config.CatchUpPull) * dt);
            throttle = Mathf.Clamp((cruiseWant - speed) * 1.5f, -0.35f, 0.5f);
            if (speed < 0.5f && throttle < 0f) throttle = 0f;
            if (cruiseTime > config.CruiseTimeout || ape.GroundedTime > config.CruiseGiveUp || Vector3.Dot(transform.up, Vector3.up) < 0.5f) Cruising = false;
        }

        /// <summary>How fast it may go here to get round the bends ahead, and out of the last one. The street has none that are tight enough to matter.</summary>
        float BendLimit(LoopPath loop, float s, float way)
        {
            float limit = config.CruiseTopSpeed, least = config.TightBendSpeed, brake = config.CruiseBrake * 1.2f;     // 0.6 of its braking, twice
            for (float ahead = -4f; least * least + brake * ahead < config.CruiseTopSpeed * config.CruiseTopSpeed; ahead += 2f)
            {
                float angle = Mathf.Atan(wheelbase / loop.Bend(s + way * ahead)) * Mathf.Rad2Deg * 1.35f;      // the tyres slip a little
                float there = Mathf.Max(least, config.TopSpeed * Mathf.InverseLerp(config.SteerSlow, config.SteerFast, angle));
                limit = Mathf.Min(limit, Mathf.Sqrt(there * there + brake * Mathf.Max(0f, ahead)));
            }
            return limit;
        }

        void SplashReset()
        {
            game.Fx.Splash(transform.position);
            game.Audio.PlayAt("splash", transform.position, 1f);
            if (Occupied) game.Ape.LeaveCart(Vector3.up * 6f, false);
            ResetNear(transform.position);
            game.Toast(game.Rules.CartSunkText);
            Sank?.Invoke();
        }

        void Update()
        {
            steering.localRotation = steeringRest * Quaternion.AngleAxis(-steer * 4f, Quaternion.Euler(ColumnAngle, 0f, 0f) * Vector3.up);
            float s = Mathf.Abs(Speed);
            motor.volume = Mathf.Lerp(motor.volume, Occupied || Cruising ? config.MotorIdleVolume + config.MotorSpeedVolume * Mathf.Clamp01(s / config.TopSpeed) : 0f, Time.deltaTime * 4f);
            motor.pitch = config.MotorIdlePitch + s / config.TopSpeed * config.MotorSpeedPitch;
            var side = Mathf.Abs(Vector3.Dot(Body.linearVelocity, transform.right));
            if ((side > 2.2f || (Occupied && throttle > 0.5f && s < 5f && s > 0.5f)) && WheelsDown > 1 && Random.value < Time.deltaTime * 14f)
                game.Fx.Puff(wheels[Random.Range(2, 4)].position - Vector3.up * 0.15f, 1, 0.2f);
        }

        void OnCollisionEnter(Collision c)
        {
            float hit = c.relativeVelocity.magnitude;
            if (game == null || IsMirror || hit < config.CrashSpeed || Time.time - lastCrash < 0.3f || c.gameObject.layer == Layers.Ape) return;
            lastCrash = Time.time;
            game.Noise(c.GetContact(0).point, Mathf.Min(config.NoiseMax, hit * config.NoisePerSpeed));
            // whoever is inside keeps going the way the cart was going
            game.Feedback.CartImpact(c.GetContact(0).point, beforeHit - Body.linearVelocity, hit, game.Ape.State == ApeState.Cart);
        }
    }
}
