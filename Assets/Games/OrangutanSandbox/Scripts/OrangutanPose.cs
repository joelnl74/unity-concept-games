using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Procedural animation for the orangutan's separate body parts: a loose arms-up run, reaching and hanging with
    /// two-bone arms, driving, throwing, tumbling and an idle head scratch.
    /// </summary>
    public class OrangutanPose : MonoBehaviour
    {
        class Part
        {
            public Transform T;
            public Quaternion Rest;      // rotation relative to the model root in the rest pose
            public Quaternion Now = Quaternion.identity;
        }

        const float Upper = 0.30f, Fore = 0.42f, Pivot = 0.55f;

        public int LastHand = 1;
        public Transform CarryHand { get; private set; }

        OrangutanController ape;
        SandboxGame game;
        Transform visual, model;
        Part torso, head;
        readonly Part[] upperArm = new Part[2], foreArm = new Part[2], thigh = new Part[2], shin = new Part[2];   // 0 left, 1 right
        float stride, throwAt = -10f, blend, squash, squashVel, lastY, scratch;
        Vector3 smoothVel;
        ApeState lastState;

        public void Init(OrangutanController a, SandboxGame g)
        {
            ape = a;
            game = g;
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            visual.localPosition = Vector3.up * Pivot;
            model = Instantiate(SandboxLevel.LoadModel("Orangutan"), visual).transform;
            model.name = "Orangutan";
            model.localPosition = Vector3.down * Pivot;
            model.localRotation = Quaternion.identity;
            SandboxLevel.Rig(model);
            torso = Get("Torso");
            head = Get("Head");
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "L" : "R";
                upperArm[i] = Get("UpperArm" + s);
                foreArm[i] = Get("Forearm" + s);
                thigh[i] = Get("Thigh" + s);
                shin[i] = Get("Shin" + s);
            }
            CarryHand = new GameObject("CarryHand").transform;
            CarryHand.SetParent(visual, false);
        }

        Part Get(string n)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>())
                if (SandboxLevel.BaseName(t) == n) return new Part { T = t, Rest = Quaternion.Inverse(model.rotation) * t.rotation };
            Debug.LogError("[OrangutanSandbox] Orangutan.fbx has no part called " + n);
            return new Part { T = new GameObject(n).transform, Rest = Quaternion.identity };
        }

        public void PlayThrow() => throwAt = Time.time;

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

        /// <summary>Puts a hand on a world position by bending the elbow.</summary>
        void ArmTo(int i, Vector3 world, float k, Vector3 bendLocal)
        {
            var a = upperArm[i].T.position;
            var inv = Quaternion.Inverse(model.rotation);
            var to = inv * (world - a);
            float d = Mathf.Clamp(to.magnitude, 0.18f, Upper + Fore - 0.004f);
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
            float k = 1f - Mathf.Exp(-14f * dt), kFast = 1f - Mathf.Exp(-26f * dt);
            smoothVel = Vector3.Lerp(smoothVel, ape.Velocity, k);
            var facing = Quaternion.Euler(0f, ape.Facing, 0f);
            var fwd = facing * Vector3.forward;
            var v = smoothVel;
            float speed = new Vector2(v.x, v.z).magnitude;

            // squash and stretch spring
            squashVel += (-squash * 260f - squashVel * 18f) * dt;
            squash += squashVel * dt;
            float sq = Mathf.Clamp(squash, -0.28f, 0.28f);
            visual.localScale = new Vector3(1f - sq * 0.5f, 1f + sq, 1f - sq * 0.5f);

            float t = Time.time;
            switch (state)
            {
                case ApeState.Ground: PoseGround(facing, v, speed, k, t, dt); break;
                case ApeState.Air: PoseAir(facing, fwd, v, k, t); break;
                case ApeState.Reach: PoseReach(facing, fwd, v, k, kFast, t); break;
                case ApeState.Swing: PoseSwing(facing, fwd, v, k, kFast); break;
                case ApeState.Cart: PoseCart(k, t); break;
                case ApeState.Flop: PoseFlop(facing, k, t); break;
            }
            Carry(k);
        }

        void OnState(ApeState from, ApeState to)
        {
            if (to == ApeState.Ground) squashVel -= Mathf.Clamp(Mathf.Abs(smoothVel.y) * 0.45f, 0.4f, 5f);
            if (to == ApeState.Air && from == ApeState.Ground) squashVel += 2.2f;
            if (to == ApeState.Reach) squashVel += 2.4f;
            if (to == ApeState.Swing) squashVel += 1.2f;
            if (to == ApeState.Cart) squashVel -= 3f;
            scratch = 0f;
        }

        void Body(Quaternion worldRot, float k) => visual.rotation = Quaternion.Slerp(visual.rotation, worldRot, k);

        void PoseGround(Quaternion facing, Vector3 v, float speed, float k, float t, float dt)
        {
            float run = Mathf.Clamp01(speed / 6.6f);
            stride += speed * dt * 2.7f;
            float s = Mathf.Sin(stride), c = Mathf.Cos(stride);
            float bob = Mathf.Abs(c) * 0.06f * run;
            visual.localPosition = Vector3.up * (Pivot + bob - 0.02f * run);
            Body(facing * Quaternion.Euler(16f * run, 0f, s * 9f * run), k);
            float breath = Mathf.Sin(t * 1.9f);
            Set(torso, new Vector3(2f + breath * 1.2f + 6f * run, s * 12f * run, -s * 5f * run), k);
            var look = LookAt(run);
            Set(head, new Vector3(-6f * run + breath, 0f, s * 4f * run) + look, k);

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, ph = side * s;
                Set(thigh[i], new Vector3(-ph * 52f * run - 10f * run, 0f, side * (4f + 6f * run)), k);
                Set(shin[i], new Vector3(-ph * 52f * run - 10f * run + (18f + Mathf.Max(0f, -side * c) * 65f) * run, 0f, side * 3f), k);
            }

            scratch += dt * (run < 0.05f ? 1f : -8f);
            if (scratch < 0f) scratch = 0f;
            float cycle = scratch % 7f;
            bool scratching = cycle > 4.6f && ape.Carried == null;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                if (i == 1 && scratching)
                {
                    ArmTo(1, head.T.position + model.rotation * new Vector3(0.12f, 0.19f + Mathf.Sin(t * 22f) * 0.025f, 0.0f), k * 0.7f, new Vector3(1f, -0.2f, 0.1f));
                    continue;
                }
                // arms hang when idle and flail overhead at a full run
                float up = Mathf.SmoothStep(0f, 1f, (run - 0.55f) / 0.4f);
                var low = Local(side * (0.31f + 0.03f * breath), 0.12f, 0.06f + side * s * 0.34f * run);
                var high = Local(side * (0.46f + 0.08f * c), 1.36f + 0.10f * s * side, 0.08f + 0.12f * side * s);
                ArmTo(i, Vector3.Lerp(low, high, up), k * 0.8f, new Vector3(side, -0.1f, -0.5f));
            }
        }

        Vector3 LookAt(float run)
        {
            var f = Quaternion.Inverse(Quaternion.Euler(0f, ape.Facing, 0f)) * game.Cam.Forward;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(yaw) > 110f) yaw = 0f;
            return new Vector3(Mathf.Clamp(-f.y * 40f, -25f, 25f), Mathf.Clamp(yaw, -55f, 55f) * (1f - run * 0.5f), 0f);
        }

        void PoseAir(Quaternion facing, Vector3 fwd, Vector3 v, float k, float t)
        {
            visual.localPosition = Vector3.up * Pivot;
            Body(facing * Quaternion.Euler(Mathf.Clamp(Vector3.Dot(v, fwd) * 2.2f, -10f, 28f), 0f, 0f), k * 0.6f);
            Set(torso, new Vector3(4f, 0f, 0f), k);
            Set(head, new Vector3(Mathf.Clamp(-v.y * 2f, -20f, 20f), 0f, 0f), k);
            float flail = v.y < -6f ? 1f : 0.25f;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, w = Mathf.Sin(t * 15f + i * 2.4f) * flail;
                ArmTo(i, Local(side * 0.62f, 1.12f + w * 0.26f, 0.15f + w * 0.1f), k * 0.7f, new Vector3(side * 0.2f, -1f, -0.4f));
                Set(thigh[i], new Vector3(-48f + side * 16f + w * 18f, 0f, side * 14f), k);
                Set(shin[i], new Vector3(18f + side * 18f + w * 14f, 0f, side * 8f), k);
            }
        }

        void PoseReach(Quaternion facing, Vector3 fwd, Vector3 v, float k, float kFast, float t)
        {
            visual.localPosition = Vector3.up * Pivot;
            Body(facing * Quaternion.Euler(Mathf.Clamp(-v.y * 3f + 12f, -20f, 50f), 0f, 0f), k * 0.7f);
            int h = ape.HandSide > 0 ? 1 : 0, o = 1 - h;
            float side = h == 0 ? -1f : 1f;
            Set(torso, new Vector3(0f, -side * 22f, 0f), k);
            Set(head, new Vector3(-14f, side * 14f, 0f), k);
            ArmTo(h, ape.ReachPoint, kFast, new Vector3(side, -0.4f, -0.3f));
            ArmTo(o, Local(-side * 0.42f, 0.45f, -0.45f), k * 0.6f, new Vector3(-side, 0f, -0.5f));
            Set(thigh[h], new Vector3(28f, 0f, side * 8f), k);
            Set(shin[h], new Vector3(62f, 0f, side * 4f), k);
            Set(thigh[o], new Vector3(-42f, 0f, -side * 10f), k);
            Set(shin[o], new Vector3(22f, 0f, -side * 6f), k);
        }

        void PoseSwing(Quaternion facing, Vector3 fwd, Vector3 v, float k, float kFast)
        {
            visual.localPosition = Vector3.up * Pivot;
            var up = ape.SwingUp;
            int h = ape.HandSide > 0 ? 1 : 0, o = 1 - h;
            float side = h == 0 ? -1f : 1f;
            var f = Vector3.ProjectOnPlane(fwd, up);
            if (f.sqrMagnitude < 0.02f) f = Vector3.ProjectOnPlane(visual.forward, up);
            // lean so the holding shoulder is under the hand
            Body(Quaternion.LookRotation(f.normalized, up) * Quaternion.Euler(0f, 0f, side * 17f), kFast);
            float along = Mathf.Clamp(Vector3.Dot(v, f.normalized) / 7f, -1f, 1f);
            Set(torso, new Vector3(-along * 10f, -side * 14f, 0f), k);
            Set(head, new Vector3(-10f, side * 10f, -side * 10f), k);
            ArmTo(h, ape.Hold.Position, 1f, new Vector3(side, 0f, -0.3f));
            // the free arm stretches towards the next hold, as in the concept art
            var next = ape.Target != null && !ape.CartTargeted ? ape.Target.Position : Local(-side * 0.5f, 0.7f, 0.5f);
            if (ape.Carried == null) ArmTo(o, Vector3.MoveTowards(upperArm[o].T.position, next, 0.66f), k * 0.55f, new Vector3(-side, -0.6f, 0f));
            float trail = along * 46f;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, lag = i == h ? 10f : -12f;
                Set(thigh[i], new Vector3(trail + lag, 0f, s * 10f), k * 0.6f);
                Set(shin[i], new Vector3(trail * 1.35f + lag + 26f, 0f, s * 6f), k * 0.45f);
            }
        }

        void PoseCart(float k, float t)
        {
            var cart = game.Cart;
            visual.localPosition = Vector3.up * (Pivot - 0.10f + Mathf.Sin(t * 23f) * 0.004f * Mathf.Clamp(cart.Speed, 0f, 8f) / 8f);
            var side = Vector3.Dot(cart.Body.linearVelocity, cart.transform.right);
            Body(cart.transform.rotation * Quaternion.Euler(-6f, 0f, Mathf.Clamp(side * 5f, -14f, 14f)), k);
            Set(torso, new Vector3(-4f, 0f, 0f), k);
            Set(head, LookAt(0f) * 0.8f, k);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Set(thigh[i], new Vector3(-82f, 0f, s * 10f), k);
                Set(shin[i], new Vector3(-28f, 0f, s * 6f), k);
                if (i == 1 && ape.Carried != null) continue;
                ArmTo(i, cart.WheelRim(s), k, new Vector3(s, -0.5f, -0.4f));
            }
        }

        void PoseFlop(Quaternion facing, float k, float t)
        {
            visual.localPosition = Vector3.Lerp(visual.localPosition, Vector3.up * 0.24f, k);
            Body(facing * Quaternion.Euler(ape.StateTime < 0.35f ? ape.StateTime * 900f % 360f : 84f, 0f, Mathf.Sin(t * 3f) * 8f), k * 1.4f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                ArmTo(i, Local(s * 0.7f, 1.1f, 0.05f), k, new Vector3(s, -1f, 0f));
                Set(thigh[i], new Vector3(8f, 0f, s * 34f), k);
                Set(shin[i], new Vector3(14f, 0f, s * 24f), k);
            }
        }

        void Carry(float k)
        {
            var p = ape.Carried;
            float th = (Time.time - throwAt) / 0.32f;
            if (p == null && th > 1f) return;
            // the free hand carries; when hanging that is whichever hand is not holding on
            int h = ape.State == ApeState.Swing || ape.State == ApeState.Reach ? (ape.HandSide > 0 ? 0 : 1) : 1;
            float s = h == 0 ? -1f : 1f;
            if (th < 1f)
            {
                ArmTo(h, Local(s * 0.2f, Mathf.Lerp(1.45f, 0.75f, th), Mathf.Lerp(-0.2f, 0.75f, th)), k * 1.6f, new Vector3(s, 0f, -0.5f));
                return;
            }
            bool heavy = p.Body.mass > 5f && ape.State != ApeState.Swing;
            Vector3 at;
            Quaternion rot = visual.rotation;
            if (p.IsBlower)
            {
                at = Local(s * 0.30f, 0.70f, 0.34f);
                var aim = game.Cam.Forward;
                rot = Quaternion.Slerp(CarryHand.rotation, Quaternion.LookRotation(aim), k);
                if (ape.Blowing) at += Random.insideUnitSphere * 0.012f;
            }
            else if (heavy)      // big things go overhead, held with both hands
            {
                at = Local(0f, 1.52f, 0.05f);
                if (ape.State != ApeState.Cart) ArmTo(1 - h, at + model.rotation * new Vector3(-s * 0.2f, -0.12f, 0f), k, new Vector3(-s, 0f, -0.4f));
            }
            else at = Local(s * 0.36f, 0.86f, 0.36f);
            ArmTo(h, heavy ? at + model.rotation * new Vector3(s * 0.2f, -0.12f, 0f) : at, k * 1.5f, new Vector3(s, -0.6f, -0.3f));
            CarryHand.SetPositionAndRotation(at, rot);
        }
    }
}
