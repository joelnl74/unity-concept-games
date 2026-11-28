using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    /// <summary>Particles emitted by hand: soot flakes and puffs when cubes break, sparkles on finds, coin bursts.</summary>
    public class RoofFX : MonoBehaviour
    {
        ParticleSystem flakes, puffs, sparkle;

        public void Init()
        {
            flakes = Make.Particles("SootFlakes", transform, Vector3.zero, GameAssets.Transparent("particle_flake", new Color(0.08f, 0.07f, 0.07f, 1f)));
            var m = flakes.main; m.loop = true; m.gravityModifier = 0.5f;
            var em = flakes.emission; em.rateOverTime = 0f;
            var rot = flakes.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);

            puffs = Make.Particles("SootPuffs", transform, Vector3.zero, GameAssets.Transparent("particle_soft", new Color(0.18f, 0.17f, 0.17f, 0.55f)));
            m = puffs.main; m.loop = true; m.gravityModifier = -0.02f;
            em = puffs.emission; em.rateOverTime = 0f;
            var sol = puffs.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 1.8f));
            Fade(puffs);

            sparkle = Make.Particles("Sparkle", transform, Vector3.zero, GameAssets.Additive("particle_soft", new Color(1f, 0.85f, 0.4f)));
            m = sparkle.main; m.loop = true; m.gravityModifier = -0.1f;
            em = sparkle.emission; em.rateOverTime = 0f;
            Fade(sparkle);

            foreach (var ps in new[] { flakes, puffs, sparkle }) ps.gameObject.SetActive(true);
        }

        public static void Fade(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
        }

        public void Soot(Vector3 pos, int count, Color tint)
        {
            for (int i = 0; i < count; i++)
            {
                flakes.Emit(new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.05f,
                    velocity = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.2f, 1.1f), Random.Range(-0.4f, 0.4f)),
                    startSize = Random.Range(0.03f, 0.08f),
                    startLifetime = Random.Range(0.6f, 1.2f),
                    startColor = tint,
                    rotation = Random.Range(0f, 360f)
                }, 1);
            }
        }

        public void Puff(Vector3 pos, float size = 0.3f, float alpha = 0.5f)
        {
            puffs.Emit(new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = Random.insideUnitSphere * 0.2f + Vector3.up * 0.25f,
                startSize = size * Random.Range(0.8f, 1.2f),
                startLifetime = Random.Range(0.8f, 1.4f),
                startColor = new Color(0.2f, 0.19f, 0.18f, alpha)
            }, 1);
        }

        public void Sparkle(Vector3 pos, int count)
        {
            for (int i = 0; i < count; i++)
                sparkle.Emit(new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.1f,
                    velocity = Random.insideUnitSphere * 0.35f,
                    startSize = Random.Range(0.04f, 0.1f),
                    startLifetime = Random.Range(0.4f, 0.9f),
                    startColor = new Color(1f, 0.85f, 0.4f, 1f)
                }, 1);
        }

        /// <summary>A bigger burst of soot (a bag hitting the pavement).</summary>
        public void Burst(Vector3 pos)
        {
            for (int i = 0; i < 6; i++) Puff(pos + Random.insideUnitSphere * 0.3f, 0.9f, 0.6f);
            Soot(pos, 30, new Color(0.1f, 0.09f, 0.09f));
        }
    }
}
