using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A gull. One that perches sits where it stands in the scene until something frightens it, bursts into the air, flies
    /// rounds and lands on the same spot again. Any gull steals food that is left lying about and drops it when it is hit or
    /// frightened. At night most of them sleep on a GullRoost. GullFlock, which SandboxLife runs, decides who is frightened,
    /// who steals and who sleeps where.
    /// </summary>
    public partial class Gull : MonoBehaviour
    {
        public enum Mode { Sit, Burst, Round, Land, Swoop, Eat, Sleep }

        const float Landed = 0.12f, GiveUp = 9f, Lead = 0.55f, GrabDistance = 0.4f;

        [Tooltip("Shared by all gulls: what scares them, how they fly and what they steal.")]
        [SerializeField] GullConfig config;
        [Tooltip("Sits where it stands in the scene. Otherwise it is always in the air.")]
        [SerializeField] bool perches = true;
        [Tooltip("Takes off when a walking orangutan is this near, m.")]
        [SerializeField, Min(0f)] float shyness = 5.5f;
        [Tooltip("Shortest time in the air after a fright, s.")]
        [SerializeField, Min(0f)] float timeAway = 13f;

        [Header("Round")]
        [Tooltip("Middle of its round, seen from where it stands in the scene, m.")]
        [SerializeField] Vector3 middle = new Vector3(0f, 9f, -8f);
        [SerializeField, Min(1f)] float radius = 15f;
        [Tooltip("Metres per second. Below 0 it flies the other way round.")]
        [SerializeField] float speed = 7f;
        [Tooltip("Where on its round it starts, degrees.")]
        [SerializeField] float start;

        [Header("Parts")]
        [Tooltip("Left, then right.")]
        [SerializeField] Transform[] wings = new Transform[0];
        [Tooltip("Left, then right.")]
        [SerializeField] Transform[] tips = new Transform[0];
        [Tooltip("Shown instead of the wings while it sits.")]
        [SerializeField] GameObject[] folded = new GameObject[0];
        [SerializeField] Transform[] legs = new Transform[0];
        [SerializeField] Transform head;
        [SerializeField] Transform jaw;
        [Tooltip("Height of this object above the soles of its feet, m at full size. A roost is where the feet go.")]
        [SerializeField, Min(0f)] float standing = 0.24f;
        [Tooltip("What it steals hangs here.")]
        [SerializeField] Transform beak;
        [Tooltip("Turn of the head while it sleeps with its beak in its back, degrees.")]
        [SerializeField] Vector3 tucked = new Vector3(20f, 165f, 0f);

        public GullConfig Config => config;
        public Mode Now { get; private set; }
        public PropItem Loot { get; private set; }
        public PropItem Prey { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool Perches => perches;
        public bool Free => Roost == null && Loot == null && Prey == null && (Now == Mode.Sit || Now == Mode.Round);
        public float Shyness => shyness;

        SandboxGame game;
        GullFlock flock;
        Vector3 perch, away;
        float beat, seed, modeAt, frightAt = -1f, stayUntil, tumble, stoleAt, cryAt;
        float Age => Time.time - modeAt;

        public void Init(SandboxGame g, GullFlock f)
        {
            game = g;
            flock = f;
            perch = transform.position;
            seed = start + transform.eulerAngles.y;
            cryAt = Time.time + Random.Range(5f, 40f);
            if (perches) { Enter(Mode.Sit); return; }
            float a = start * Mathf.Deg2Rad;
            transform.position = Centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            Velocity = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * speed;
            Enter(Mode.Round);
        }

        void Enter(Mode m)
        {
            Now = m;
            modeAt = Time.time;
            bool sits = m == Mode.Sit || m == Mode.Sleep || m == Mode.Eat && perches;
            foreach (var f in folded) f.SetActive(sits);
            foreach (var w in wings) w.gameObject.SetActive(!sits);
            Changed?.Invoke(this);
        }

        // ------------------------------------------------------------------ what happens to it
        /// <summary>Off it goes, away from there. What it stole falls down.</summary>
        public void Fright(Vector3 from, float delay = 0f)
        {
            if (frightAt >= 0f || Now == Mode.Burst && Age < 0.4f) return;
            away = transform.position - from;
            frightAt = Time.time + delay;
        }

        /// <summary>Struck by something that was thrown: feathers, a somersault, and on it flies.</summary>
        public void Hit(Vector3 v)
        {
            tumble = 1f;
            game.Fx.Feathers(transform.position + Vector3.up * 0.2f, Vector3.ClampMagnitude(v * 0.2f, 2.5f), 9);
            frightAt = -1f;
            away = v;
            TakeOff();
        }

        void TakeOff()
        {
            frightAt = -1f;
            DropLoot();
            Prey = null;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
            if (Now == Mode.Sit || Now == Mode.Sleep || Now == Mode.Eat) game.Fx.Feathers(transform.position + Vector3.up * 0.15f, Vector3.zero, 2);
            away = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * new Vector3(away.x, 0f, away.z).normalized;
            Velocity = (away + Vector3.up * 1.1f).normalized * config.BurstSpeed * 0.7f;
            stayUntil = Time.time + (Roost != null ? config.SleepAway : timeAway) + Random.Range(0f, 4f);
            game.Audio.PlayAt("gull_flap", transform.position, 0.6f, 0.2f);
            game.Audio.PlayAt("gull_cry", transform.position, 0.7f, 0.2f);
            Enter(Mode.Burst);
        }

        void DropLoot()
        {
            if (Loot == null) return;
            var p = Loot;
            Loot = null;
            p.Release(beak.position, Velocity * 0.4f);
        }

        /// <summary>Goes for something. The flock picks what and when.</summary>
        public void Steal(PropItem p)
        {
            Prey = p;
            if (Now == Mode.Sit) { game.Audio.PlayAt("gull_flap", transform.position, 0.5f, 0.2f); Velocity = Vector3.up * 3f; }
            game.Audio.PlayAt("gull_cry", transform.position, 0.8f, 0.1f);
            Enter(Mode.Swoop);
        }

        // ------------------------------------------------------------------ flying
        void Update()
        {
            if (game == null) return;
            float dt = Time.deltaTime, t = Time.time;
            if (dt <= 0f) return;
            if (IsMirror) { FollowReal(dt); Pose(t, dt); return; }
            MoveWhenDue();
            if (frightAt >= 0f && t >= frightAt) TakeOff();
            switch (Now)
            {
                case Mode.Sit:
                case Mode.Sleep: Rest(); break;
                case Mode.Burst:
                    Fly((away * 0.8f + Vector3.up).normalized * config.BurstSpeed, 1f, dt);
                    if (Age > config.BurstTime) Enter(Mode.Round);
                    break;
                case Mode.Round: Round(dt); break;
                case Mode.Land: Land(dt); break;
                case Mode.Swoop: Swoop(dt); break;
                case Mode.Eat: if (Age > config.EatTime) Swallow(); if (Now == Mode.Eat && !perches) Round(dt); break;
            }
            if (t > cryAt) { cryAt = t + Random.Range(18f, 60f); if (Now != Mode.Sleep) game.Audio.PlayAt("gull_cry", transform.position, 0.35f, 0.2f); }
            Pose(t, dt);
        }

        void Fly(Vector3 want, float grip, float dt)
        {
            Velocity = Vector3.MoveTowards(Velocity, want, config.Agility * grip * dt);
            transform.position += Velocity * dt;
        }

        void Round(float dt)
        {
            var centre = Centre;
            var from = transform.position - centre;
            float turn = Mathf.Sign(speed), a = Mathf.Atan2(from.z, from.x) + turn * Lead;
            var to = centre + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a * 1.7f + seed) * 1.6f, Mathf.Sin(a) * radius) - transform.position;
            Fly(to.normalized * Mathf.Abs(speed), 0.8f, dt);
            if (Now != Mode.Round) return;
            if (Loot != null) { if (Time.time - stoleAt > config.CarryTime) Enter(perches ? Mode.Land : Mode.Eat); }
            else if (Lands && Time.time > stayUntil && !flock.Danger(Place, this) && !flock.IsTaken(Place, this)) Enter(Mode.Land);
        }

        void Land(float dt)
        {
            if (!Lands) { Enter(Mode.Round); return; }      // morning came first
            var place = Place;
            if (flock.Danger(place, this) || flock.IsTaken(place, this)) { stayUntil = Time.time + 3f; Enter(Mode.Round); return; }
            var to = place - transform.position;
            float flat = new Vector2(to.x, to.z).magnitude;
            // first to a spot above it, then straight down on slow wings
            if (flat > 0.8f) to += Vector3.up * Mathf.Min(config.Approach, flat * 0.7f);
            float d = to.magnitude;
            Fly(to.normalized * Mathf.Clamp(d * 1.6f, 0.9f, Mathf.Abs(speed)), 1.6f, dt);
            if ((transform.position - place).magnitude > Landed && Age < 25f) return;
            transform.position = place;
            Velocity = Vector3.zero;
            Enter(Loot != null ? Mode.Eat : Mode.Sit);
        }

        void Swoop(float dt)
        {
            if (!flock.StillFood(Prey) || Age > GiveUp) { Prey = null; stayUntil = Time.time + 2f; Enter(Mode.Round); return; }
            var at = Prey.Belonging != null && Prey.Belonging.Worn ? Prey.transform.position : Prey.Centre;
            var to = at - (beak.position - transform.position) - transform.position;
            float flat = new Vector2(to.x, to.z).magnitude;
            if ((beak.position - at).magnitude < GrabDistance) { Grab(); return; }
            var way = to + Vector3.up * Mathf.Clamp(flat - 1.2f, 0f, 6f) * 0.75f;
            Fly(way.normalized * Mathf.Lerp(4f, config.DiveSpeed, flat / 5f), 2.2f, dt);
        }

        void Grab()
        {
            var p = Prey;
            Prey = null;
            if (p.Belonging != null && p.Belonging.Worn) p.Belonging.Owner.Snatch(p.Belonging, transform);
            p.PickUp(beak);
            Loot = p;
            stoleAt = Time.time;
            stayUntil = Time.time + config.CarryTime;
            away = Centre - transform.position;
            away.y = 0f;
            away.Normalize();
            game.Audio.PlayAt("gull_flap", transform.position, 0.7f, 0.2f);
            game.Fx.Feathers(transform.position + Vector3.up * 0.15f, Vector3.zero, 2);
            Enter(Mode.Burst);
        }

        void Swallow()
        {
            var p = Loot;
            Loot = null;
            stayUntil = Time.time;
            Enter(perches ? Mode.Sit : Mode.Round);
            if (p == null) return;
            if (p.Belonging != null) p.Belonging.Owner.Consumed(p.Belonging);
            else { p.Release(beak.position, Vector3.zero); p.SendHome(); }
        }

        // ------------------------------------------------------------------ looks
        void Pose(float t, float dt)
        {
            bool sits = Now == Mode.Sit || Now == Mode.Eat && perches;
            float open = 0f;
            if (Now == Mode.Sleep) PoseAsleep(t, dt);
            else if (sits)
            {
                // looks about now and then, and never quite trusts you
                var near = game.NearestOrangutan(transform.position);
                var ape = near != null ? near.transform.position - transform.position : Vector3.one * 100f;
                float yaw = seed + Mathf.Round(Mathf.PerlinNoise(t * 0.22f, seed) * 4f) * 35f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), 1f - Mathf.Exp(-9f * dt));
                float look = ape.sqrMagnitude < 140f ? Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(ape.x, ape.z) * Mathf.Rad2Deg), -75f, 75f) : 0f;
                float peck = Now == Mode.Eat ? 34f * Mathf.Max(0f, Mathf.Sin(t * 13f)) : 0f;
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(peck, look, Mathf.Round(Mathf.PerlinNoise(seed, t * 0.5f) * 2f - 1f) * 12f), 1f - Mathf.Exp(-14f * dt));
                foreach (var l in legs) l.localRotation = Quaternion.identity;
            }
            else
            {
                Face(dt);
                float effort = Now == Mode.Round && Loot == null ? Mathf.Clamp01(Mathf.PerlinNoise(t * 0.35f, seed) * 3f - 1.5f) : Now == Mode.Swoop && Velocity.y < -2f ? 0.1f : 1f;
                beat += dt * Mathf.Lerp(3f, 17f, effort);
                // a few strong beats, then a long glide; busy beating on the way up and down
                float lift = Mathf.Sin(beat) * Mathf.Lerp(4f, 44f, effort) + 10f, bend = Mathf.Sin(beat - 0.9f) * Mathf.Lerp(3f, 32f, effort) - 12f;
                for (int i = 0; i < wings.Length; i++) wings[i].localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -lift : lift);
                for (int i = 0; i < tips.Length; i++) tips[i].localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -bend : bend);
                bool down = Now == Mode.Land && (transform.position - Place).sqrMagnitude < 9f || Now == Mode.Swoop && Age > 0.5f;
                foreach (var l in legs) l.localRotation = Quaternion.Slerp(l.localRotation, Quaternion.Euler(down ? 0f : 78f, 0f, 0f), 1f - Mathf.Exp(-8f * dt));
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(Now == Mode.Swoop ? 20f : 0f, 0f, 0f), 1f - Mathf.Exp(-8f * dt));
                if (Now == Mode.Burst && Loot == null) open = 1f;
            }
            if (Loot != null) open = 0.6f;
            jaw.localRotation = Quaternion.Euler(24f * open, 0f, 0f);
        }

        void Face(float dt)
        {
            var v = Velocity;
            if (v.sqrMagnitude < 0.05f) return;
            var flat = new Vector3(v.x, 0f, v.z);
            if (flat.sqrMagnitude < 0.3f) flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            float bank = Now == Mode.Round ? -Mathf.Sign(speed) * -16f : 0f;
            var face = Quaternion.LookRotation(new Vector3(flat.x, Mathf.Clamp(v.y * 0.5f, -flat.magnitude, flat.magnitude), flat.z)) * Quaternion.Euler(0f, 0f, bank);
            transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-6f * dt));
            if (tumble <= 0f) return;
            tumble -= dt * 1.6f;
            transform.rotation *= Quaternion.Euler(-620f * dt, 0f, 0f);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.white;
            var c = Application.isPlaying ? Centre : transform.position + middle;
            Vector3 On(int i) => c + new Vector3(Mathf.Cos(i * Mathf.PI / 16f), 0f, Mathf.Sin(i * Mathf.PI / 16f)) * radius;
            for (int i = 0; i < 32; i++) Gizmos.DrawLine(On(i), On(i + 1));
        }
    }
}
