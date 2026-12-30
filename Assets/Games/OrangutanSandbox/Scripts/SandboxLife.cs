using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What moves by itself: moored boats and buoys on the swell, boats under way, gulls, leaping salmon, chimney smoke, the
    /// fountain and the clouds. None of it touches the game; it only makes the town look awake. Boat routes and gulls are
    /// the objects below this one: move, copy or delete them. The roosts the gulls sleep on are below World > Night.
    /// </summary>
    public class SandboxLife : MonoBehaviour
    {
        const float LeapTime = 0.95f, LeapLength = 2.6f, LeapHeight = 1.4f, SalmonDepth = 0.3f, SalmonSplash = 0.75f;
        const float BowlToPool = 1f;     // from the rim of the upper bowl down to the water below, m
        /// <summary>Meshes in the scenery whose name starts with one of these bob where they lie.</summary>
        static readonly string[] Floating = { "NC_Boat_", "NC_Float_" };

        class Moored { public Transform T; public Vector3 At, Way; public Quaternion Rest; public float Half, Phase; }

        [Tooltip("The Level model. Its meshes named NC_Boat_... and NC_Float_... bob on the waves.")]
        [SerializeField] Transform scenery;

        [Header("Clouds")]
        [SerializeField] Transform clouds;
        [Tooltip("Degrees per second they drift round the town.")]
        [SerializeField] float cloudDrift = 0.10f;

        [Header("Salmon")]
        [SerializeField] Transform salmon;
        [Tooltip("Shortest and longest wait between leaps, s.")]
        [SerializeField] Vector2 salmonEvery = new Vector2(5f, 13f);
        [Tooltip("Where they leap, west to east, m. They stay near the orangutan.")]
        [SerializeField] Vector2 salmonX = new Vector2(-70f, 110f);
        [Tooltip("Where they leap, south to north, m.")]
        [SerializeField] Vector2 salmonZ = new Vector2(-32f, -15f);

        [Header("Chimneys")]
        [SerializeField] Transform[] chimneys = new Transform[0];
        [Tooltip("Seconds between puffs.")]
        [SerializeField, Min(0.05f)] float smokeEvery = 0.5f;

        [Header("Fountain")]
        [Tooltip("Where the water jumps up.")]
        [SerializeField] Transform fountainTop;
        [Tooltip("Middle of the upper bowl, where it runs over.")]
        [SerializeField] Transform fountainBowl;
        [Tooltip("Runs only while the orangutan is this near, m.")]
        [SerializeField, Min(0f)] float fountainRange = 60f;

        readonly List<Moored> moored = new List<Moored>();
        BoatRoute[] routes;
        Gull[] gulls;
        public GullFlock Flock { get; private set; }
        /// <summary>All gulls, in the air or not.</summary>
        public IReadOnlyList<Gull> Gulls => gulls;
        SandboxGame game;
        WaterSurface water;
        float puffAt, dropAt, ringAt, leapAt = 4f, leaping = -1f, cloudsAt;
        Vector3 leapFrom, leapTo;

        public void Init(SandboxGame g)
        {
            game = g;
            water = g.Level.Water;
            foreach (var r in scenery.GetComponentsInChildren<Renderer>())
            {
                if (!System.Array.Exists(Floating, f => r.name.StartsWith(f))) continue;
                var size = r.localBounds.size;
                var way = r.transform.rotation * Vector3.forward;
                way.y = 0f;
                moored.Add(new Moored { T = r.transform, At = r.transform.position, Way = way.normalized, Rest = r.transform.rotation, Half = Mathf.Max(size.x, size.z) * 0.38f, Phase = moored.Count * 1.7f });
            }
            routes = GetComponentsInChildren<BoatRoute>();
            for (int i = 0; i < routes.Length; i++) routes[i].Init(water, i);
            gulls = GetComponentsInChildren<Gull>();
            Flock = new GullFlock(g, gulls, g.Level.GetComponentsInChildren<GullRoost>());
            foreach (var b in gulls) b.Init(g, Flock);
            salmon.gameObject.SetActive(false);
        }

        /// <summary>Hides what travels about, for the one picture the map uses.</summary>
        public void ShowTravellers(bool on)
        {
            foreach (var r in routes) r.Boat.gameObject.SetActive(on);
            foreach (var b in gulls) b.gameObject.SetActive(on);
        }

        void Update()
        {
            if (game == null) return;
            float t = Time.time, shared = WorldClock.Now;       // what both players see at once goes by the shared clock
            Flock.Tick();
            foreach (var m in moored) water.Carry(m.T, m.At, m.Way, m.Half, m.At.y - water.Level, 0.4f + Mathf.Sin(shared * 0.6f + m.Phase) * 1.4f, m.Rest);
            clouds.RotateAround(Vector3.zero, Vector3.up, cloudDrift * (shared - cloudsAt));
            cloudsAt = shared;
            Leap(t);
            Smoke(t);
            Fountain(t);
        }

        void Smoke(float t)
        {
            if (t < puffAt) return;
            puffAt = t + smokeEvery;
            foreach (var c in chimneys) game.Fx.Smoke(c.position);
        }

        void Fountain(float t)
        {
            var bowl = fountainBowl.position;
            if (t < dropAt || (game.Ape.transform.position - bowl).sqrMagnitude > fountainRange * fountainRange) return;
            dropAt = t + 0.05f;
            var d = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
            game.Fx.Drop(bowl + d * 1.15f, d * Random.Range(0.5f, 0.9f) + Vector3.up * 0.4f, bowl.y - BowlToPool);
            game.Fx.Drop(fountainTop.position, d * Random.Range(0.4f, 0.8f) + Vector3.up * 2.4f, bowl.y - BowlToPool);
            if (t < ringAt) return;
            ringAt = t + 0.9f;
            water.Ring(bowl + d * 1.8f, 0.4f);
        }

        /// <summary>Now and then a salmon jumps somewhere off the docks.</summary>
        void Leap(float t)
        {
            if (leaping < 0f)
            {
                if (t < leapAt) return;
                leapFrom = new Vector3(Mathf.Clamp(game.Ape.transform.position.x + Random.Range(-16f, 24f), salmonX.x, salmonX.y), 0f, Random.Range(salmonZ.x, salmonZ.y));
                leapTo = leapFrom + Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward * LeapLength;
                leaping = 0f;
                salmon.gameObject.SetActive(true);
                Splash(leapFrom);
            }
            leaping += Time.deltaTime / LeapTime;
            float k = Mathf.Clamp01(leaping);
            var p = Vector3.Lerp(leapFrom, leapTo, k);
            salmon.position = new Vector3(p.x, water.Height(p.x, p.z) - SalmonDepth + 4f * LeapHeight * k * (1f - k), p.z);
            salmon.rotation = Quaternion.LookRotation(leapTo - leapFrom + Vector3.up * (4f * LeapHeight * (1f - 2f * k))) * Quaternion.Euler(0f, Mathf.Sin(t * 26f) * 12f, 25f);
            if (leaping < 1f) return;
            Splash(leapTo);
            salmon.gameObject.SetActive(false);
            leaping = -1f;
            leapAt = t + Random.Range(salmonEvery.x, salmonEvery.y);
        }

        void Splash(Vector3 at)
        {
            at.y = water.Height(at.x, at.z);
            game.Fx.Plop(at, 9);
            water.Ring(at, SalmonSplash);
        }
    }
}
