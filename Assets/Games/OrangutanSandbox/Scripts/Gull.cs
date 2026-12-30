using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A gull that circles over the bay. One that perches sits where it stands in the scene until the orangutan or the cart
    /// comes close, flies a round and lands on the same spot again.
    /// </summary>
    public class Gull : MonoBehaviour
    {
        const float CartScare = 5f, TakeOff = 0.6f, Landing = 0.22f;

        [Tooltip("Sits where it stands in the scene. Otherwise it is always in the air.")]
        [SerializeField] bool perches = true;
        [Tooltip("Takes off when the orangutan is this near, m.")]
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
        [SerializeField] Transform[] wings = new Transform[0];
        [SerializeField] Transform[] tips = new Transform[0];

        SandboxGame game;
        Vector3 perch, centre;
        float angle, beat, air, flyUntil, seed;

        public void Init(SandboxGame g)
        {
            game = g;
            perch = transform.position;
            centre = perch + middle;
            seed = start + transform.eulerAngles.y;
            angle = start * Mathf.Deg2Rad;
            air = perches ? 0f : 1f;
        }

        void Update()
        {
            if (game == null) return;
            float t = Time.time, dt = Time.deltaTime;
            if (perches) Watch(t, dt);
            angle += speed / radius * dt;
            var round = centre + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle * 1.7f) * 1.6f, Mathf.Sin(angle) * radius);
            var was = transform.position;
            transform.position = Vector3.Lerp(perch, round, Mathf.SmoothStep(0f, 1f, air));
            bool sits = perches && air <= 0.001f;
            if (sits) transform.rotation = Quaternion.Euler(0f, seed + Mathf.Round(Mathf.PerlinNoise(t * 0.22f, seed) * 4f) * 35f, 0f);      // looks about now and then
            else Face(transform.position - was, dt);
            Flap(sits, t, dt);
        }

        void Watch(float t, float dt)
        {
            bool fright = (game.Ape.transform.position - perch).sqrMagnitude < shyness * shyness || (game.Cart.transform.position - perch).sqrMagnitude < CartScare * CartScare;
            if (fright)
            {
                if (air <= 0f) game.Fx.Fling(perch, Vector3.up * 3f, 3, 0.1f);
                flyUntil = t + timeAway;
            }
            bool away = t < flyUntil;
            air = Mathf.MoveTowards(air, away ? 1f : 0f, dt * (away ? TakeOff : Landing));
        }

        void Face(Vector3 v, float dt)
        {
            if (v.sqrMagnitude < 1e-7f) return;
            float bank = -Mathf.Sign(speed) * 16f * Mathf.Clamp01(Mathf.Abs(air - 0.5f) * 2f);
            var face = Quaternion.LookRotation(new Vector3(v.x, v.y * 0.5f, v.z)) * Quaternion.Euler(0f, 0f, bank);
            transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-6f * dt));
        }

        /// <summary>A few strong beats, then a long glide; busy beating on the way up and down.</summary>
        void Flap(bool sits, float t, float dt)
        {
            float effort = perches && air < 0.98f ? 1f : Mathf.Clamp01(Mathf.PerlinNoise(t * 0.35f, seed) * 3f - 1.5f);
            beat += dt * Mathf.Lerp(3f, 15f, effort);
            float lift = Mathf.Sin(beat) * Mathf.Lerp(4f, 42f, effort) + 10f, bend = Mathf.Sin(beat - 0.9f) * Mathf.Lerp(3f, 30f, effort) - 12f;
            foreach (var w in wings)
            {
                w.localRotation = sits ? Quaternion.Euler(0f, 86f, 0f) * Quaternion.Euler(58f, 0f, 0f) : Quaternion.Euler(0f, 0f, lift);
                w.localScale = sits ? new Vector3(0.72f, 1f, 0.72f) : Vector3.one;
            }
            foreach (var w in tips) w.localRotation = Quaternion.Euler(0f, 0f, sits ? 0f : bend);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.white;
            var c = Application.isPlaying ? centre : transform.position + middle;
            Vector3 On(int i) => c + new Vector3(Mathf.Cos(i * Mathf.PI / 16f), 0f, Mathf.Sin(i * Mathf.PI / 16f)) * radius;
            for (int i = 0; i < 32; i++) Gizmos.DrawLine(On(i), On(i + 1));
        }
    }
}
