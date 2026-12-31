using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// How a townsperson looks while doing something: one big pose, one turn of the head and one face at a time. It only
    /// shows what the brain decided and never changes it. Arms are set by angle, or by where the hand should be.
    /// </summary>
    public class TownspersonPose : MonoBehaviour
    {
        enum Mood { Calm, Oh, Cross, Happy }

        struct Limb
        {
            public Vector3 Upper;       // x swings forward (negative), y turns in, z spreads out
            public float Bend;
            public float Sway;          // of the forearm, to the side
            public bool Reaches;
            public Vector3 Hand;        // in the world, when it reaches
            public Limb(float x, float y, float z, float bend) { Upper = new Vector3(x, y, z); Bend = bend; Sway = 0f; Reaches = false; Hand = default; }
        }

        [Header("Parts of the model")]
        [Tooltip("Everything visible hangs under this, so a hop or a dive never moves the collider.")]
        [SerializeField] Transform visual;
        [SerializeField] Transform torso;
        [SerializeField] Transform head;
        [Tooltip("Left, then right.")]
        [SerializeField] Transform[] arms = new Transform[2];
        [Tooltip("Left, then right.")]
        [SerializeField] Transform[] forearms = new Transform[2];
        [Tooltip("Left, then right. In the palm.")]
        [SerializeField] Transform[] palms = new Transform[2];
        [Tooltip("Left, then right.")]
        [SerializeField] Transform[] legs = new Transform[2];
        [Tooltip("Left, then right.")]
        [SerializeField] Transform[] shins = new Transform[2];
        [Tooltip("Calm, oh, cross, happy.")]
        [SerializeField] GameObject[] faces = new GameObject[4];

        [Header("How they move")]
        [Tooltip("How far the camera moves out for a selfie, m.")]
        [SerializeField] Vector3 selfieReach = new Vector3(0.10f, 0.12f, 0.14f);
        [Tooltip("They bite or sip about this often, s.")]
        [SerializeField, Min(1f)] float sipEvery = 7f;

        /// <summary>Where they look, from straight ahead, degrees.</summary>
        public float HeadYaw { get; private set; }
        /// <summary>Where they look while nothing is going on. In a shared town the host decides it.</summary>
        internal float Glance { get => goalScan; set => goalScan = value; }

        Townsperson who;
        TownspersonThings things;
        readonly Quaternion[] rest = new Quaternion[4];
        Vector3 raisedAt, closeAt;
        float pop = 9f, headPitch, scanAt, goalScan, seed, hipHeight;
        int mood = -1;

        public void Init(Townsperson owner)
        {
            who = owner;
            things = who.Things;
            seed = Random.value * 20f;
            rest[0] = torso.localRotation;
            rest[1] = head.localRotation;
            for (int i = 0; i < 2; i++) rest[2 + i] = legs[i].localRotation;
            raisedAt = things.Raised.localPosition;
            closeAt = things.Close.localPosition;
            hipHeight = legs[0].localPosition.y;
            Show(Mood.Calm);
        }

        /// <summary>The squash at the start of every pose is what catches the eye.</summary>
        public void Pop() => pop = 0f;

        void Show(Mood m)
        {
            if (mood == (int)m) return;
            mood = (int)m;
            for (int i = 0; i < faces.Length; i++) faces[i].SetActive(i == mood);
        }

        Vector3 At(float x, float y, float z) => visual.TransformPoint(x, y, z);
        static Limb Reach(Vector3 p) => new Limb { Reaches = true, Hand = p };

        /// <summary>Everyone has their own.</summary>
        void Strike(ref Limb left, ref Limb right, float t)
        {
            int kind = (int)seed % (HandFull(-1) ? 2 : 3);      // the film star needs both
            Limb arm = kind == 0 ? new Limb(0f, 0f, 146f + 4f * Mathf.Sin(t * 9f), 8f) : kind == 1 ? new Limb(0f, 0f, 92f, 118f + 6f * Mathf.Sin(t * 7f)) : new Limb(-20f, 0f, 118f, 105f);
            right = arm;
            if (HandFull(-1)) return;
            left = kind == 2 ? new Limb(18f, 0f, 52f, 96f) : arm;
        }

        void Update()
        {
            if (who == null) return;
            float dt = Time.deltaTime, t = Time.time, age = who.StateTime, k = 1f - Mathf.Exp(-20f * dt);
            float walk = Mathf.Clamp01(who.WalkVelocity.magnitude / who.Config.StrollSpeed), s = Mathf.Sin(who.Stride), c = Mathf.Cos(who.Stride), w = Mathf.Sin(t * 18f);
            pop += dt;

            // left and right are both given for the right side and mirrored
            Limb left = new Limb(-s * 30f * walk, 0f, 6f, 14f + 26f * walk), right = new Limb(s * 30f * walk, 0f, 6f, 14f + 26f * walk);
            float spread = 0f, lean = 2f + Mathf.Sin(t * 1.7f + seed), hop = 0f, roll = 0f, tilt = 0f, swing = 28f, shake = 0f;
            var lift = Quaternion.identity;
            var face = Mood.Calm;
            bool react = who.State == TownState.React, big = false;
            Hold(ref left, ref right, t);

            if (who.State == TownState.Notice) { lean = who.AboutToTidy ? 10f : -3f; if (!who.AboutToTidy && age < 0.7f) face = Mood.Oh; }
            else if (react)
                switch (who.Reaction)
                {
                    case Reaction.Startled:     // a star jump
                        left = right = new Limb(0f, 0f, 135f + w * 5f, 12f);
                        spread = 26f; lean = -14f; big = true; face = Mood.Oh;
                        hop = 0.42f * Mathf.Sin(Mathf.Clamp01(age / 0.4f) * Mathf.PI);
                        break;
                    case Reaction.Dodge:        // a flat dive to the side, then up again
                        float d = Mathf.Sin(Mathf.Clamp01(age / 0.6f) * Mathf.PI);
                        left = right = new Limb(0f, 0f, 168f, 4f);
                        spread = 14f; lean = 0f; hop = 0.30f * d; big = true; face = Mood.Oh;
                        lift = Quaternion.AngleAxis(68f * d, Quaternion.Euler(0f, -who.Yaw, 0f) * Vector3.Cross(Vector3.up, who.DodgeDirection));
                        break;
                    case Reaction.Complain: Fist(ref left, ref right, w, ref spread, ref lean, ref tilt, ref hop); big = true; face = Mood.Cross; break;
                    case Reaction.Film:         // braced wide, camera up
                        spread = 22f; lean = 6f; tilt = 8f;
                        HoldUp(ref left, ref right);
                        break;
                    case Reaction.Selfie:       // back to the orangutan, the camera at arm's length, best smile
                        spread = 12f; lean = -5f; tilt = 14f; face = Mood.Happy;
                        right = Reach(things.Raised.position - visual.up * 0.05f + visual.right * 0.03f);
                        if (!HandFull(-1)) left = new Limb(-20f, 0f, 118f, 105f);
                        break;
                    case Reaction.Tumble:
                        left = right = new Limb(-50f, 0f, 95f + w * 12f, 30f);
                        spread = 34f; lean = 0f; big = true; face = Mood.Oh;
                        break;
                    case Reaction.Look:         // hand on the chin
                        right = Reach(head.position + visual.forward * 0.17f + visual.up * 0.045f + visual.right * 0.03f);
                        if (!HandFull(-1)) left = Reach(At(0.10f, 1.02f, 0.20f));
                        lean = -5f; tilt = 9f; spread = 4f;
                        break;
                    case Reaction.Wave:
                        right = new Limb(-12f, 0f, 118f, 46f) { Sway = 26f * Mathf.Sin(t * 11f) };
                        lean = -2f; tilt = 6f; face = Mood.Happy;
                        hop = 0.03f * Mathf.Abs(Mathf.Sin(t * 5.5f));
                        break;
                    case Reaction.StepAside:    // after you
                        right = new Limb(-34f, 0f, 58f, 14f);
                        lean = 13f; face = Mood.Happy;
                        break;
                    case Reaction.Nudge:        // an elbow, then a finger
                        if (age < 0.8f) { right = new Limb(-8f, 0f, 52f + 18f * Mathf.Sin(t * 16f), 112f); roll = -4f; }
                        else right = Reach(arms[1].position + (who.Look - arms[1].position).normalized * 0.55f);
                        face = age < 0.8f ? Mood.Calm : Mood.Happy;
                        break;
                    case Reaction.Clutch:       // mine
                        left = Reach(At(0.03f, 1.10f, 0.23f));
                        right = Reach(At(-0.02f, 1.16f, 0.25f));
                        lean = -9f; face = age < 1.2f ? Mood.Oh : Mood.Cross;
                        break;
                    case Reaction.Applaud:
                        float gap = 0.035f + 0.11f * Mathf.Abs(Mathf.Sin(t * 13f));
                        left = Reach(At(-gap, 1.22f, 0.34f));
                        right = Reach(At(gap, 1.24f, 0.34f));
                        hop = 0.05f * Mathf.Abs(Mathf.Sin(t * 6.5f)); lean = -3f; face = Mood.Happy;
                        break;
                    case Reaction.Gasp:         // hands on the head
                        left = Reach(head.position + visual.up * 0.17f - visual.right * 0.19f);
                        right = Reach(head.position + visual.up * 0.17f + visual.right * 0.19f);
                        lean = -5f; spread = 6f; big = true; face = Mood.Oh;
                        break;
                    case Reaction.Retrieve:
                        face = Mood.Oh; swing = 40f; lean = 10f;
                        if (things.Fetching) break;
                        lean = 34f;
                        BothHands(ref left, ref right);
                        break;
                    case Reaction.Inspect:      // shake it, listen, stare
                        shake = age < things.Config.InspectTime * 0.42f ? 1f : 0f;
                        BothHands(ref left, ref right);
                        lean = 7f; face = shake > 0f ? Mood.Oh : Mood.Cross; tilt = shake > 0f ? 0f : 10f;
                        break;
                    case Reaction.Protest:
                        if (things.GaveUp) { Fist(ref left, ref right, w, ref spread, ref lean, ref tilt, ref hop); face = Mood.Cross; }
                        else if (!things.Chasing) { left = right = new Limb(-24f, 0f, 118f + w * 8f, 34f); lean = -8f; spread = 10f; big = true; face = Mood.Oh; }
                        else { left = right = new Limb(-88f + w * 10f, 8f, 4f, 18f); lean = 14f; swing = 46f; face = Mood.Cross; }
                        break;
                    case Reaction.Pose:         // for a picture: a champion, a strong man or a film star
                        Strike(ref left, ref right, t);
                        lean = -6f; spread = 14f; tilt = 7f * Mathf.Sin(seed); face = Mood.Happy; big = true;
                        hop = 0.12f * Mathf.Sin(Mathf.Clamp01(age / 0.3f) * Mathf.PI);
                        break;
                    case Reaction.HideFace:     // no pictures, please
                        right = Reach(head.position + visual.forward * 0.25f + visual.up * 0.19f - visual.right * 0.05f);
                        if (!HandFull(-1)) left = Reach(head.position + visual.forward * 0.44f + visual.up * 0.06f - visual.right * 0.06f);
                        lean = -9f; tilt = 12f; spread = 8f; face = Mood.Oh;
                        break;
                    case Reaction.Thank:        // a small bow
                        lean = 4f + 22f * Mathf.Sin(Mathf.Clamp01((age - 0.35f) / 0.9f) * Mathf.PI);
                        face = Mood.Happy;
                        if (things.Current != null && things.Current.Item.transform.parent == things.Close) BothHands(ref left, ref right);
                        else right = Reach(head.position + visual.up * 0.20f + visual.right * 0.14f + visual.forward * 0.06f);
                        break;
                }
            else if (who.Breathing)             // brush the dust off
            {
                left = new Limb(-38f + w * 14f, 18f, 0f, 40f); right = new Limb(-38f - w * 14f, 18f, 0f, 40f);
                lean = 12f;
            }
            else if (who.Lifting || who.Hauling || who.Placing)     // hugging it, leaning back, waddling
            {
                left = right = new Limb(-64f, 6f, 2f, 26f);
                lean = who.Placing ? 16f : who.Lifting ? 8f : -13f;
                roll = s * 6f * walk; tilt = who.Hauling ? 12f : 0f; spread = 8f;
            }
            else if (who.Admiring)              // hands on hips
            {
                left = right = new Limb(18f, 0f, 44f, 96f) { Sway = 60f };
                lean = -8f; spread = 10f; tilt = 10f; face = Mood.Happy;
            }
            else if (who.GoingToFetch) { lean = 9f; swing = 40f; }

            Show(face);
            Arm(0, left, k);
            Arm(1, right, k);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                legs[i].localRotation = Quaternion.Slerp(legs[i].localRotation, Quaternion.Euler(-side * s * swing * walk, 0f, side * spread) * rest[2 + i], k);
                shins[i].localRotation = Quaternion.Slerp(shins[i].localRotation, Quaternion.Euler(walk * swing * 1.5f * Mathf.Max(0f, side * c), 0f, 0f), k);
            }
            torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(lean, s * 5f * walk, 0f) * rest[0], k);
            // legs that spread also shorten
            visual.localPosition = Vector3.up * (hop - hipHeight * (1f - Mathf.Cos(spread * Mathf.Deg2Rad)));
            visual.localRotation = Quaternion.Slerp(visual.localRotation, lift * Quaternion.Euler(0f, 0f, roll), 1f - Mathf.Exp(-30f * dt));
            float squash = react ? 0.16f * Mathf.Exp(-pop * 7f) * Mathf.Cos(pop * 22f) : 0f;
            visual.localScale = new Vector3(1f - squash * 0.5f, 1f + squash, 1f - squash * 0.5f);
            Spots(shake, dt);
            TurnHead(who.Stares && !who.Tumbling, tilt, big, dt);
        }

        // ------------------------------------------------------------------ arms
        /// <summary>A fist in the air, the other hand on the hip.</summary>
        static void Fist(ref Limb left, ref Limb right, float w, ref float spread, ref float lean, ref float tilt, ref float hop)
        {
            right = new Limb(-140f + w * 20f, 0f, 16f, 34f - w * 14f);
            left = new Limb(18f, 0f, 44f, 96f) { Sway = 60f };
            spread = 12f; lean = 12f; tilt = w * 4f;
            hop = 0.04f * Mathf.Abs(Mathf.Sin(Time.time * 9f));
        }

        TownspersonThings.Slot InHand(int side)
        {
            foreach (var s in things.Slots) if (s.Hand == side && !s.Pocket && s.Item.Worn && s.Item.Visible && s.Item.transform.parent == s.Spot) return s;
            return null;
        }

        bool HandFull(int side) => InHand(side) != null;

        /// <summary>A cup is held up and now and then sipped from, a bag hangs from the arm.</summary>
        void Hold(ref Limb left, ref Limb right, float t)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var slot = InHand(side);
                if (slot == null) continue;
                var arm = new Limb(slot.Item.Kind == BelongingKind.Bag ? -4f : -16f, 0f, 5f, slot.Item.Kind == BelongingKind.Bag ? 82f : 92f);
                if (slot.Item.Kind != BelongingKind.Bag && who.State == TownState.Idle && Mathf.Repeat(t + seed, sipEvery) < 1.1f)
                    arm = Reach(head.position + visual.forward * 0.21f + visual.up * 0.0f + visual.right * (0.05f * side));
                if (side < 0) left = arm; else right = arm;
            }
        }

        void HoldUp(ref Limb left, ref Limb right)
        {
            var r = things.Raised;
            right = Reach(r.position + r.right * 0.10f - r.up * 0.02f - r.forward * 0.02f);
            if (!HandFull(-1)) left = Reach(r.position - r.right * 0.10f - r.up * 0.02f - r.forward * 0.02f);
        }

        void BothHands(ref Limb left, ref Limb right)
        {
            var r = things.Close;
            right = Reach(r.position + r.right * 0.09f);
            if (!HandFull(-1)) left = Reach(r.position - r.right * 0.09f);
        }

        void Arm(int i, Limb limb, float k)
        {
            float side = i == 0 ? -1f : 1f;
            Quaternion upper, lower;
            if (limb.Reaches) Bend(i, limb.Hand, side, out upper, out lower);
            else
            {
                upper = Quaternion.Euler(limb.Upper.x, -side * limb.Upper.y, side * limb.Upper.z);
                lower = Quaternion.Euler(-limb.Bend, 0f, side * -limb.Sway);
            }
            arms[i].localRotation = Quaternion.Slerp(arms[i].localRotation, upper, k);
            forearms[i].localRotation = Quaternion.Slerp(forearms[i].localRotation, lower, k);
        }

        /// <summary>Shoulder and elbow angles that bring the palm to a spot, with the elbow down and a little outwards.</summary>
        void Bend(int i, Vector3 hand, float side, out Quaternion upper, out Quaternion lower)
        {
            var body = arms[i].parent;
            Vector3 elbowRest = forearms[i].localPosition, palmRest = palms[i].localPosition;
            float a = elbowRest.magnitude, b = palmRest.magnitude;
            var to = body.InverseTransformPoint(hand) - arms[i].localPosition;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f);
            to = to.normalized;
            var pole = Vector3.ProjectOnPlane(new Vector3(side * 0.55f, -1f, -0.25f), to).normalized;
            float along = (a * a - b * b + d * d) / (2f * d), off = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            var elbow = to * along + pole * off;
            var fore = (to * d - elbow).normalized;
            var hinge = Vector3.Cross(fore, elbow).normalized;
            if (hinge.sqrMagnitude < 0.5f) hinge = Vector3.right;
            upper = Quaternion.LookRotation(elbow, hinge) * Quaternion.Inverse(Quaternion.LookRotation(elbowRest, Vector3.right));
            lower = Quaternion.Inverse(upper) * (Quaternion.LookRotation(fore, hinge) * Quaternion.Inverse(Quaternion.LookRotation(palmRest, Vector3.right)));
        }

        // ------------------------------------------------------------------ what they hold, and the head
        void Spots(float shake, float dt)
        {
            var up = things.Up;
            if (up != null)
            {
                bool selfie = who.Reaction == Reaction.Selfie;
                things.Raised.localPosition = raisedAt + (selfie ? selfieReach : Vector3.zero);
                things.Raised.localRotation = Quaternion.Euler(selfie ? 8f : -Mathf.Clamp(PitchTo(who.Look), -20f, 35f), 0f, 0f) * (selfie && up.IsOnChest ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);
            }
            things.Close.localPosition = closeAt + new Vector3(0f, shake * 0.05f * Mathf.Sin(Time.time * 30f), 0f);
            foreach (var s in things.Slots) if (s.Upright) s.Spot.rotation = visual.rotation;
        }

        float PitchTo(Vector3 p)
        {
            var to = p - who.Eye;
            return Mathf.Atan2(to.y, Mathf.Max(0.3f, new Vector2(to.x, to.z).magnitude)) * Mathf.Rad2Deg;
        }

        void TurnHead(bool stare, float tilt, bool big, float dt)
        {
            float wantYaw, wantPitch = 0f, rate = 540f;
            if (stare)
            {
                var to = who.Look - who.transform.position;
                wantYaw = Mathf.Clamp(Mathf.DeltaAngle(who.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -80f, 80f);
                wantPitch = Mathf.Clamp(-PitchTo(who.Look), -35f, 40f);
            }
            else
            {
                // idle: a slow look around. Where the head points is where they can see
                if (Time.time > scanAt && !who.IsMirror) { scanAt = Time.time + Random.Range(1.2f, 2.6f); goalScan = Random.Range(-45f, 45f); }
                wantYaw = who.Posted.HasValue || who.Tumbling ? 0f : goalScan;
                rate = 90f;
            }
            HeadYaw = Mathf.MoveTowards(HeadYaw, wantYaw, rate * dt);
            headPitch = Mathf.MoveTowards(headPitch, wantPitch, 300f * dt);
            head.localRotation = Quaternion.Euler(headPitch - (big ? 6f : 0f), HeadYaw, tilt) * rest[1];
        }
    }
}
