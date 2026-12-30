using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A pedestrian who strolls, stares at the orangutan, runs from trouble, and tumbles when something hits them.</summary>
    public class Townsperson : MonoBehaviour
    {
        enum Mood { Stroll, Stare, Flee, Tumble, GetUp }

        static readonly string[] Stares = { "Is that... an orangutan?", "Morning!", "Nice sunglasses.", "Honey, get the camera.", "Is that thing licensed?", "He seems relaxed." };
        static readonly string[] Yelps = { "HEY!", "Not again!", "Watch it!", "My lunch!", "Who gave him that?!", "Every. Single. Day." };
        static float lastLine;

        SandboxGame game;
        Rigidbody body;
        Mood mood;
        Transform torso, head;
        readonly Transform[] arms = new Transform[2], legs = new Transform[2];
        readonly Quaternion[] rest = new Quaternion[6];
        Vector3 home, goal, fleeFrom;
        float moodAt, stride, yaw, wait;
        Quaternion upFrom;

        public bool Tumbling => mood == Mood.Tumble;

        public void Init(SandboxGame g)
        {
            game = g;
            SandboxLevel.Rig(transform);
            home = goal = transform.position;
            yaw = Random.value < 0.5f ? 90f : -90f;
            wait = Random.Range(0f, 3f);
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                t.gameObject.layer = Layers.Person;
                string part = SandboxLevel.BaseName(t);
                if (part == "Torso") torso = t;
                else if (part == "Head") head = t;
                else if (part == "ArmL") arms[0] = t;
                else if (part == "ArmR") arms[1] = t;
                else if (part == "LegL") legs[0] = t;
                else if (part == "LegR") legs[1] = t;
            }
            rest[0] = torso.localRotation; rest[1] = head.localRotation;
            for (int i = 0; i < 2; i++) { rest[2 + i] = arms[i].localRotation; rest[4 + i] = legs[i].localRotation; }
            var c = gameObject.AddComponent<CapsuleCollider>();
            c.center = new Vector3(0f, 0.82f, 0f); c.height = 1.62f; c.radius = 0.24f;
            body = gameObject.AddComponent<Rigidbody>();
            body.mass = 35f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.angularDamping = 0.8f;
        }

        void SetMood(Mood m) { mood = m; moodAt = Time.time; }

        void Say(string[] lines, bool force = false)
        {
            if (!force && Time.time - lastLine < 4f) return;
            if (Time.time - lastLine < 0.7f) return;
            lastLine = Time.time;
            game.Hud.Speech(this, lines[Random.Range(0, lines.Length)]);
            game.Audio.PlayAt(lines == Yelps ? "voice_yelp" : "voice_hm", transform.position + Vector3.up * 1.4f, 0.7f, 0.15f);
        }

        public void Scare(Vector3 from, float strength = 1f)
        {
            if (mood == Mood.Tumble || mood == Mood.GetUp) return;
            if (mood != Mood.Flee) Say(Yelps);
            fleeFrom = from;
            SetMood(Mood.Flee);
        }

        public void Blow(Vector3 dir, float k)
        {
            if (mood == Mood.Tumble) return;
            body.linearVelocity += Vector3.ProjectOnPlane(dir, Vector3.up) * (k * 22f * Time.deltaTime);
            if (mood != Mood.Flee) Scare(transform.position - dir * 3f);
            if (k > 0.75f && Random.value < Time.deltaTime * 0.8f) KnockOver(dir * 4f + Vector3.up * 2f);
        }

        public void KnockOver(Vector3 v)
        {
            if (mood == Mood.Tumble) return;
            Say(Yelps, true);
            SetMood(Mood.Tumble);
            body.constraints = RigidbodyConstraints.None;
            body.linearVelocity = Vector3.ClampMagnitude(v, 9f);
            body.angularVelocity = Vector3.Cross(Vector3.up, v.normalized) * Random.Range(4f, 7f) + Random.insideUnitSphere * 2f;
            game.Fx.Puff(transform.position + Vector3.up * 0.5f, 5, 0.25f);
            game.OnPersonKnocked();
        }

        void OnCollisionEnter(Collision c)
        {
            if (game == null || c.rigidbody == null) return;
            var v = c.relativeVelocity;
            int layer = c.gameObject.layer;
            if (layer == Layers.Cart && v.magnitude > 2.5f) KnockOver(c.rigidbody.linearVelocity * 0.8f + Vector3.up * 3.5f);
            else if (layer == Layers.Ape && v.magnitude > 7.5f) KnockOver(c.rigidbody.linearVelocity * 0.5f + Vector3.up * 2f);
            else if (layer == Layers.Prop && v.magnitude > 5f)
            {
                if (c.rigidbody.mass > 2f) KnockOver(-v * 0f + c.rigidbody.linearVelocity * 0.5f + Vector3.up * 2.5f);
                else Scare(c.GetContact(0).point);
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime, age = Time.time - moodAt;
            if (transform.position.y < -1.6f)
            {
                game.Fx.Splash(transform.position);
                game.Audio.PlayAt("splash", transform.position, 0.8f);
                Stand(home + Vector3.up * 0.1f);
                return;
            }
            var ape = game.Ape;
            var to = ape.Centre - transform.position;
            to.y = 0f;
            float near = to.magnitude;
            float speed = 0f;
            switch (mood)
            {
                case Mood.Stroll:
                    if (near < 5.5f && ape.StateTime > 0f && Mathf.Abs(ape.Centre.y - transform.position.y) < 6f)
                    {
                        SetMood(Mood.Stare);
                        Say(Stares);
                        break;
                    }
                    if (wait > 0f) { wait -= dt; break; }
                    var step = goal - transform.position;
                    step.y = 0f;
                    if (step.magnitude < 0.4f || age > 14f)
                    {
                        goal = home + new Vector3(Random.Range(-7f, 7f), 0f, Random.Range(-0.4f, 0.4f));
                        wait = Random.Range(0.5f, 3f);
                        moodAt = Time.time;
                        break;
                    }
                    yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg, 240f * dt);
                    speed = 1.3f;
                    break;
                case Mood.Stare:
                    yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 200f * dt);
                    bool charging = near < 2.6f && Vector3.Dot(ape.Velocity, -to.normalized) > 4.5f;
                    var cartTo = game.Cart.transform.position - transform.position;
                    bool cart = cartTo.magnitude < 6f && Vector3.Dot(game.Cart.Body.linearVelocity, -cartTo.normalized) > 5f;
                    if (charging || cart) Scare(cart ? game.Cart.transform.position : ape.Centre);
                    else if (near > 8.5f) SetMood(Mood.Stroll);
                    break;
                case Mood.Flee:
                    var away = transform.position - fleeFrom;
                    away.y = 0f;
                    // run along the pavement rather than into the bay or a shop window
                    var dir = new Vector3(Mathf.Abs(away.x) < 0.3f ? 1f : Mathf.Sign(away.x), 0f, Mathf.Clamp(away.z * 0.15f, -0.25f, 0.25f)).normalized;
                    yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 720f * dt);
                    speed = 4.6f;
                    if (age > 2.4f) { goal = home; SetMood(Mood.Stroll); }
                    break;
                case Mood.Tumble:
                    if (age > 2.6f && body.linearVelocity.magnitude < 1.2f || age > 6f) { upFrom = body.rotation; SetMood(Mood.GetUp); }
                    break;
                case Mood.GetUp:
                    float t = Mathf.SmoothStep(0f, 1f, age / 0.7f);
                    body.angularVelocity = Vector3.zero;
                    body.MoveRotation(Quaternion.Slerp(upFrom, Quaternion.Euler(0f, yaw, 0f), t));
                    if (age > 0.7f) { Stand(new Vector3(transform.position.x, transform.position.y + 0.02f, transform.position.z)); fleeFrom = ape.Centre; SetMood(Mood.Flee); }
                    break;
            }
            if (mood != Mood.Tumble && mood != Mood.GetUp)
            {
                var v = body.linearVelocity;
                var want = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * speed;
                var flat = Vector3.MoveTowards(new Vector3(v.x, 0f, v.z), want, 14f * dt);
                body.linearVelocity = new Vector3(flat.x, v.y, flat.z);
                body.MoveRotation(Quaternion.Euler(0f, yaw, 0f));
            }
            stride += new Vector2(body.linearVelocity.x, body.linearVelocity.z).magnitude * dt * 3.4f;
        }

        void Stand(Vector3 p)
        {
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = p;
            body.rotation = Quaternion.Euler(0f, yaw, 0f);
            SetMood(Mood.Stroll);
        }

        void Update()
        {
            float v = new Vector2(body.linearVelocity.x, body.linearVelocity.z).magnitude;
            float walk = Mathf.Clamp01(v / 1.3f), s = Mathf.Sin(stride), k = 1f - Mathf.Exp(-12f * Time.deltaTime);
            bool panic = mood == Mood.Flee || mood == Mood.Tumble;
            float wave = Mathf.Sin(Time.time * 18f);
            torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(panic ? 12f : 2f, s * 5f * walk, 0f) * rest[0], k);
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(mood == Mood.Stare ? -4f : 0f, Mathf.Sin(Time.time * 0.8f + home.x) * 10f, 0f) * rest[1], k);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var arm = panic ? new Vector3(-168f + wave * side * 16f, 0f, side * 18f) : new Vector3(side * s * 30f * walk, 0f, side * 3f);
                arms[i].localRotation = Quaternion.Slerp(arms[i].localRotation, Quaternion.Euler(arm) * rest[2 + i], k);
                float swing = (panic ? 48f : 28f) * walk;
                legs[i].localRotation = Quaternion.Slerp(legs[i].localRotation, Quaternion.Euler(-side * s * swing, 0f, mood == Mood.Tumble ? side * 20f : 0f) * rest[4 + i], k);
            }
        }
    }
}
