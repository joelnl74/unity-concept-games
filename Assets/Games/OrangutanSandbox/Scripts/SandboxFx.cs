using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Chunky mesh particles in the style of the concept art: round dust puffs, splashes and blower gusts.</summary>
    public class SandboxFx : MonoBehaviour
    {
        ParticleSystem puffs, drops, gusts, leaves;

        public void Init(Material white)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var mesh = sphere.GetComponent<MeshFilter>().sharedMesh;
            Destroy(sphere);
            puffs = Make("Puffs", mesh, Tint(white, new Color(0.93f, 0.88f, 0.80f)), 0.6f, -0.05f);
            drops = Make("Drops", mesh, Tint(white, new Color(0.62f, 0.88f, 0.97f)), 0.9f, 1.4f);
            gusts = Make("Gusts", mesh, Tint(white, new Color(0.95f, 0.97f, 1f)), 0.35f, 0f);
            leaves = Make("Leaves", mesh, Tint(white, new Color(0.38f, 0.66f, 0.17f)), 1.1f, 0.35f);
        }

        static Material Tint(Material src, Color c)
        {
            var m = new Material(src) { color = c };
            return m;
        }

        ParticleSystem Make(string n, Mesh mesh, Material mat, float life, float gravity)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = life;
            main.gravityModifier = gravity;
            main.maxParticles = 250;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
            var drag = ps.limitVelocityOverLifetime;
            drag.enabled = gravity <= 0.4f;
            drag.limit = 0.6f;
            drag.dampen = 0.08f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = mesh;
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        static void Burst(ParticleSystem ps, Vector3 p, int n, float size, float spread, Vector3 push)
        {
            for (int i = 0; i < n; i++)
            {
                var d = Random.insideUnitSphere;
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = p + d * size * 0.6f,
                    velocity = d * spread + push,
                    startSize = size * Random.Range(0.6f, 1.3f),
                    startLifetime = ps.main.startLifetime.constant * Random.Range(0.7f, 1.2f)
                }, 1);
            }
        }

        public void Puff(Vector3 p, int n, float size) => Burst(puffs, p, n, size, 1.6f, Vector3.up * 0.7f);
        public void Leaves(Vector3 p) => Burst(leaves, p, 5, 0.07f, 1.4f, Vector3.up * 0.3f);
        public void Gust(Vector3 p, Vector3 dir) => Burst(gusts, p, 1, 0.12f, 0.8f, dir * 11f);
        public void Splash(Vector3 p)
        {
            p.y = -1.2f;
            Burst(drops, p, 34, 0.2f, 3f, Vector3.up * 5.5f);
        }
    }
}
