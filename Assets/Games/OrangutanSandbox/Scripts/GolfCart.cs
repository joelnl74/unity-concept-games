using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Arcade golf cart on four sprung wheels. When the orangutan leaps out of a rolling cart it keeps going round
    /// the loop by itself and paces the rooftops, so it is under the last hold when they want to drop back in.
    /// </summary>
    public class GolfCart : MonoBehaviour
    {
        const float WheelRadius = 0.235f, RayTop = 0.55f, Slack = 0.10f;
        const float TopSpeed = 13.5f, ReverseSpeed = 4.5f;

        public Rigidbody Body { get; private set; }
        public bool Occupied { get; private set; }
        public bool Cruising { get; private set; }
        public float Speed => Vector3.Dot(Body.linearVelocity, transform.forward);
        public Vector3 SeatPosition => transform.TransformPoint(new Vector3(-0.24f, 0.40f, -0.24f));
        public Vector3 WheelRim(float side) => steering.TransformPoint(Quaternion.Euler(-41f, 0f, 0f) * new Vector3(side * 0.135f, 0f, 0f));

        readonly Transform[] wheels = new Transform[4];
        readonly Vector3[] anchors = new Vector3[4];
        readonly float[] spin = new float[4];
        readonly bool[] grounded = new bool[4];
        Transform steering;
        Quaternion steeringRest;
        SandboxGame game;
        AudioSource motor;
        float throttle, steer, steerInput, cruiseTime, lastCrash;
        bool handbrake;

        public int WheelsDown { get { int n = 0; foreach (var g in grounded) if (g) n++; return n; } }

        public void Init(SandboxGame g)
        {
            game = g;
            Body = gameObject.AddComponent<Rigidbody>();
            Body.mass = 300f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.linearDamping = 0.05f;
            Body.angularDamping = 1.2f;

            var low = new PhysicsMaterial("CartShell") { dynamicFriction = 0.15f, staticFriction = 0.15f, frictionCombine = PhysicsMaterialCombine.Minimum };
            void Box(Vector3 c, Vector3 s)
            {
                var b = gameObject.AddComponent<BoxCollider>();
                b.center = c; b.size = s; b.sharedMaterial = low;
            }
            Box(new Vector3(0f, 0.50f, 0f), new Vector3(1.04f, 0.36f, 2.36f));
            Box(new Vector3(0f, 1.60f, 0f), new Vector3(1.08f, 0.08f, 1.55f));
            Body.centerOfMass = new Vector3(0f, 0.12f, 0f);
            Body.inertiaTensor = new Vector3(190f, 210f, 90f);

            string[] tags = { "FL", "FR", "RL", "RR" };
            for (int i = 0; i < 4; i++)
            {
                wheels[i] = Find("Wheel" + tags[i]);
                anchors[i] = transform.InverseTransformPoint(wheels[i].position);
            }
            steering = Find("SteeringWheel");
            steeringRest = steering.localRotation;
            foreach (var t in GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Cart;
            motor = game.Audio.Loop("cart_loop", transform, 0f, 18f);
        }

        Transform Find(string n)
        {
            foreach (var t in GetComponentsInChildren<Transform>()) if (SandboxLevel.BaseName(t) == n) return t;
            Debug.LogError("[OrangutanSandbox] GolfCart.fbx has no part called " + n);
            return transform;
        }

        public void SetOccupied(bool on, bool keepRolling)
        {
            Occupied = on;
            Cruising = false;
            handbrake = false;
            throttle = steerInput = 0f;
            if (!on && keepRolling && Speed > 2f)
            {
                game.Level.Loop.Closest(transform.position, out float off);
                Cruising = off < 6f && AlongLoop() > 0.3f;
                cruiseTime = 0f;
            }
        }

        float AlongLoop()
        {
            var loop = game.Level.Loop;
            float s = loop.Closest(transform.position, out _);
            return Vector3.Dot((loop.At(s + 2f) - loop.At(s)).normalized, transform.forward);
        }

        public void Drive(float gas, float turn, bool brake)
        {
            throttle = gas;
            steerInput = turn;
            handbrake = brake;
        }

        public void StopCruise() => Cruising = false;

        /// <summary>Puts the cart back on its wheels on the loop, close to a point.</summary>
        public void ResetNear(Vector3 p, float back = 0f)
        {
            var loop = game.Level.Loop;
            float s = loop.Closest(p, out _) - back;
            Vector3 a = loop.At(s), b = loop.At(s + 1f);
            Place(a + Vector3.up * 0.35f, Quaternion.LookRotation(b - a));
        }

        public void Place(Vector3 p, Quaternion r)
        {
            Cruising = false;
            Body.linearVelocity = Body.angularVelocity = Vector3.zero;
            Body.position = p;
            Body.rotation = r;
            transform.SetPositionAndRotation(p, r);
        }

        void FixedUpdate()
        {
            if (Cruising) Cruise();
            else if (!Occupied) { throttle = 0f; steerInput = 0f; }

            float speed = Speed;
            float maxSteer = Mathf.Lerp(34f, 11f, Mathf.Clamp01(Mathf.Abs(speed) / TopSpeed));
            steer = Mathf.MoveTowards(steer, steerInput * maxSteer, 130f * Time.fixedDeltaTime);

            int down = 0;
            for (int i = 0; i < 4; i++) if (Wheel(i, speed)) down++;

            // stay the right way up unless something really wants the cart on its side
            var tilt = Vector3.Cross(transform.up, Vector3.up);
            Body.AddTorque(tilt * (down > 1 ? 4f : 9f), ForceMode.Acceleration);
            if (transform.position.y < -1.2f) SplashReset();
        }

        bool Wheel(int i, float speed)
        {
            var a = anchors[i];
            var top = transform.TransformPoint(new Vector3(a.x, a.y - WheelRadius + RayTop, a.z));
            float reach = RayTop + Slack;
            bool hit = Physics.Raycast(top, -transform.up, out var h, reach, Layers.World | (1 << Layers.Prop), QueryTriggerInteraction.Ignore)
                       && h.normal.y > 0.3f;
            grounded[i] = hit;
            float drop = hit ? h.distance - RayTop : Slack;
            wheels[i].position = Vector3.Lerp(wheels[i].position, transform.TransformPoint(a - Vector3.up * Mathf.Clamp(drop, -0.12f, Slack)), 0.5f);
            spin[i] += speed / WheelRadius * Mathf.Rad2Deg * Time.fixedDeltaTime;
            wheels[i].localRotation = Quaternion.Euler(0f, i < 2 ? steer : 0f, 0f) * Quaternion.Euler(spin[i] % 360f, 0f, 0f);
            if (!hit) return false;

            float dt = Time.fixedDeltaTime, share = Body.mass / 4f;
            var v = Body.GetPointVelocity(top);
            float spring = share * (9.81f / 0.05f) * Mathf.Clamp(Slack - 0.05f - drop, 0f, 0.3f);
            float load = Mathf.Clamp(spring - Vector3.Dot(v, transform.up) * share * 9f, 0f, share * 60f);
            Body.AddForceAtPosition(transform.up * load, top);

            var fwd = Quaternion.AngleAxis(i < 2 ? steer : 0f, transform.up) * transform.forward;
            fwd = Vector3.ProjectOnPlane(fwd, h.normal).normalized;
            var side = Vector3.Cross(h.normal, fwd);
            // contact forces act low on the body so hard turns lean the cart without tipping it
            var at = transform.TransformPoint(new Vector3(a.x, 0.10f, a.z));
            float grip = share * 9.81f * (handbrake && i >= 2 ? 0.45f : 1.5f);
            float lat = Mathf.Clamp(-Vector3.Dot(v, side) * share / dt * 0.35f, -grip, grip);
            Body.AddForceAtPosition(side * lat, at);

            float along = Vector3.Dot(v, fwd), force;
            if (handbrake) force = -Mathf.Clamp(along * share * 6f, -share * 9f, share * 9f);
            else if (Mathf.Abs(throttle) > 0.05f)
            {
                bool braking = throttle * speed < -0.5f;
                float top2 = throttle > 0f ? TopSpeed : ReverseSpeed;
                force = braking ? throttle * share * 14f : throttle * share * 8.5f * Mathf.Clamp01(1.15f - Mathf.Abs(speed) / top2);
            }
            else force = -Mathf.Clamp(along * share * (Occupied || Cruising ? 0.5f : 3f), -share * 6f, share * 6f);
            Body.AddForceAtPosition(fwd * force, at);
            return true;
        }

        void Cruise()
        {
            cruiseTime += Time.fixedDeltaTime;
            var loop = game.Level.Loop;
            float s = loop.Closest(transform.position, out _);
            float speed = Speed;
            var ahead = loop.At(s + 4f + speed * 0.45f);
            var local = transform.InverseTransformPoint(ahead);
            steerInput = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg / 20f, -1f, 1f);

            // pace the orangutan: wait when ahead of them, hurry when behind
            var ape = game.Ape;
            float gap = loop.Gap(s, loop.Closest(ape.transform.position, out float off) + 1.5f);
            float want = off < 30f ? Mathf.Clamp(4.5f + gap * 0.7f, 1.2f, 11f) : 5f;
            throttle = Mathf.Clamp((want - speed) * 0.6f, -1f, 1f);
            if (speed < 0.5f && throttle < 0f) throttle = 0f;
            if (cruiseTime > 75f || ape.GroundedTime > 5f || Vector3.Dot(transform.up, Vector3.up) < 0.5f) Cruising = false;
        }

        void SplashReset()
        {
            game.Fx.Splash(transform.position);
            game.Audio.PlayAt("splash", transform.position, 1f);
            if (Occupied) game.Ape.LeaveCart(Vector3.up * 6f, false);
            ResetNear(transform.position);
            game.Toast("The harbour crew fished the cart out. Again.");
        }

        void Update()
        {
            steering.localRotation = steeringRest * Quaternion.AngleAxis(-steer * 4f, Quaternion.Euler(-41f, 0f, 0f) * Vector3.up);
            float s = Mathf.Abs(Speed);
            motor.volume = Mathf.Lerp(motor.volume, Occupied || Cruising ? 0.10f + 0.22f * Mathf.Clamp01(s / TopSpeed) : 0f, Time.deltaTime * 4f);
            motor.pitch = 0.7f + s / TopSpeed * 1.1f;
            var side = Mathf.Abs(Vector3.Dot(Body.linearVelocity, transform.right));
            if ((side > 2.2f || (Occupied && throttle > 0.5f && s < 5f && s > 0.5f)) && WheelsDown > 1 && Random.value < Time.deltaTime * 14f)
                game.Fx.Puff(wheels[Random.Range(2, 4)].position - Vector3.up * 0.15f, 1, 0.2f);
        }

        void OnCollisionEnter(Collision c)
        {
            float hit = c.relativeVelocity.magnitude;
            if (hit < 3.5f || Time.time - lastCrash < 0.3f || c.gameObject.layer == Layers.Ape) return;
            lastCrash = Time.time;
            game.Audio.PlayAt("crash", c.GetContact(0).point, Mathf.Clamp01(hit / 12f));
            game.Fx.Puff(c.GetContact(0).point, 4, 0.25f);
            if (Occupied) game.Cam.Shake(Mathf.Clamp01(hit / 14f) * 0.35f);
        }
    }
}
