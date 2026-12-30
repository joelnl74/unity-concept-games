using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Chunky mesh particles in the style of the concept art: round dust puffs, splashes and blower gusts. Lifetime, gravity,
    /// colour and size over time are on the particle systems below this object.
    /// </summary>
    public class SandboxFx : MonoBehaviour
    {
        [SerializeField] ParticleSystem puffs;
        [SerializeField] ParticleSystem drops;
        [SerializeField] ParticleSystem gusts;
        [SerializeField] ParticleSystem leaves;
        [SerializeField] ParticleSystem smoke;
        [Tooltip("Splashes appear at this height, m.")]
        [SerializeField] float waterHeight = -1.2f;

        static void Burst(ParticleSystem ps, Vector3 p, int n, float size, float spread, Vector3 push)
        {
            float life = ps.main.startLifetime.constant;
            for (int i = 0; i < n; i++)
            {
                var d = Random.insideUnitSphere;
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = p + d * size * 0.6f,
                    velocity = d * spread + push,
                    startSize = size * Random.Range(0.6f, 1.3f),
                    startLifetime = life * Random.Range(0.7f, 1.2f)
                }, 1);
            }
        }

        public void Puff(Vector3 p, int n, float size) => Burst(puffs, p, n, size, 1.6f, Vector3.up * 0.7f);

        /// <summary>Dust pushed outwards along the ground, away from something heavy.</summary>
        public void Ring(Vector3 p, int n, float size, float radius)
        {
            float turn = Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                var d = Quaternion.Euler(0f, turn + i * 360f / n, 0f) * Vector3.forward;
                Burst(puffs, p + d * radius, 1, size, 0.5f, d * 3.2f + Vector3.up * 0.5f);
            }
        }

        /// <summary>A few flecks thrown off a hold in the direction of travel.</summary>
        public void Fling(Vector3 p, Vector3 v, int n, float size) => Burst(puffs, p, n, size, 0.8f, Vector3.ClampMagnitude(v * 0.35f, 3f));
        public void Leaves(Vector3 p) => Burst(leaves, p, 5, 0.07f, 1.4f, Vector3.up * 0.3f);
        public void Gust(Vector3 p, Vector3 dir) => Burst(gusts, p, 1, 0.12f, 0.8f, dir * 11f);

        public void Splash(Vector3 p)
        {
            p.y = waterHeight;
            Burst(drops, p, 34, 0.2f, 3f, Vector3.up * 5.5f);
            SandboxGame.Instance.Level.Water.Ring(p, 1.5f);
        }

        /// <summary>Something small goes in or out of the water.</summary>
        public void Plop(Vector3 p, int n) => Burst(drops, p, n, 0.10f, 1.3f, Vector3.up * 2.6f);
        public void Drop(Vector3 p, Vector3 v) => Burst(drops, p, 1, 0.07f, 0.15f, v);
        public void Smoke(Vector3 p) => Burst(smoke, p, 1, 0.55f, 0.12f, new Vector3(0.45f, 0.75f, 0.15f));
    }
}
