using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>
    /// Visual feedback tied to how clean the flue is: a choked fire that smokes back into the room
    /// turns into a roaring fire with smoke rising out of the chimney. Also owns the falling-soot particles.
    /// </summary>
    public class FireplaceFX : MonoBehaviour
    {
        ParticleSystem fire, embers, roomSmoke, chimneySmoke, sootFall, sootPuff, sparkle;
        Light fireLight;
        AudioSource fireAudio;
        Transform pile;
        float hearthY;
        float clean;

        public void Init(HouseLayout layout)
        {
            fireLight = layout.FireLight;
            hearthY = 0.15f;

            var flame = GameAssets.Additive("particle_soft", new Color(1f, 0.5f, 0.15f, 1f));
            var smokeMat = GameAssets.Transparent("particle_soft", new Color(0.35f, 0.35f, 0.38f, 0.5f));
            var flakeMat = GameAssets.Transparent("particle_flake", new Color(0.08f, 0.07f, 0.07f, 1f));
            var puffMat = GameAssets.Transparent("particle_soft", new Color(0.18f, 0.17f, 0.17f, 0.55f));

            // fire
            fire = Make.Particles("Fire", transform, layout.FirePos, flame);
            var m = fire.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.15f), new Color(1f, 0.3f, 0.05f));
            m.gravityModifier = -0.15f;
            var sh = fire.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.9f, 0.05f, 0.3f);
            var sol = fire.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
            Fade(fire);

            embers = Make.Particles("Embers", transform, layout.FirePos + Vector3.up * 0.2f, flame);
            m = embers.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            m.startColor = new Color(1f, 0.7f, 0.3f);
            m.gravityModifier = -0.05f;
            sh = embers.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.8f, 0.05f, 0.2f);
            Fade(embers);

            // smoke that can't get up a blocked flue spills into the room
            roomSmoke = Make.Particles("RoomSmoke", transform, layout.RoomSmokePos, smokeMat);
            m = roomSmoke.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            m.startColor = new Color(0.3f, 0.3f, 0.32f, 0.4f);
            m.gravityModifier = -0.02f;
            sh = roomSmoke.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.3f;
            roomSmoke.transform.localRotation = Quaternion.Euler(-60f, 180f, 0f);
            var sol2 = roomSmoke.sizeOverLifetime; sol2.enabled = true; sol2.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.2f));
            Fade(roomSmoke);

            // healthy draught: smoke rises out of the chimney pots
            chimneySmoke = Make.Particles("ChimneySmoke", transform, layout.ChimneyTop, smokeMat);
            m = chimneySmoke.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startColor = new Color(0.55f, 0.55f, 0.6f, 0.45f);
            sh = chimneySmoke.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.3f;
            chimneySmoke.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var vel = chimneySmoke.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var sol3 = chimneySmoke.sizeOverLifetime; sol3.enabled = true; sol3.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 3f));
            Fade(chimneySmoke);

            // soot flakes and dust puffs, emitted by hand when a cube breaks
            sootFall = Make.Particles("SootFall", transform, Vector3.zero, flakeMat);
            m = sootFall.main;
            m.playOnAwake = true; m.loop = true;
            m.gravityModifier = 0.55f;
            var em = sootFall.emission; em.rateOverTime = 0f;
            var rot = sootFall.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);

            sootPuff = Make.Particles("SootPuff", transform, Vector3.zero, puffMat);
            m = sootPuff.main; m.loop = true; m.gravityModifier = 0.05f;
            em = sootPuff.emission; em.rateOverTime = 0f;
            var sol4 = sootPuff.sizeOverLifetime; sol4.enabled = true; sol4.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 1.6f));
            Fade(sootPuff);

            sparkle = Make.Particles("Sparkle", transform, Vector3.zero, GameAssets.Additive("particle_soft", new Color(1f, 0.85f, 0.4f)));
            m = sparkle.main; m.loop = true; m.gravityModifier = -0.1f;
            em = sparkle.emission; em.rateOverTime = 0f;
            Fade(sparkle);

            // soot piling up in the firebox while the sack is full of it
            pile = Make.Prim(PrimitiveType.Sphere, "HearthPile", transform, layout.HearthPilePos, Vector3.zero,
                GameAssets.Lit(new Color(0.12f, 0.11f, 0.1f), "soot", 1, 1, 0.02f)).transform;

            foreach (var ps in new[] { fire, embers, roomSmoke, chimneySmoke, sootFall, sootPuff, sparkle })
                ps.gameObject.SetActive(true);

            fireAudio = gameObject.AddComponent<AudioSource>();
            fireAudio.clip = GameAssets.Clip("fire_loop");
            fireAudio.loop = true;
            fireAudio.spatialBlend = 0.6f;
            fireAudio.volume = 0.2f;
            if (fireAudio.clip != null) fireAudio.Play();
            transform.position = Vector3.zero;
            SetClean(0f);
        }

        static void Fade(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
        }

        public void SetClean(float fraction)
        {
            clean = fraction;
            var e = fire.emission; e.rateOverTime = Mathf.Lerp(10f, 70f, fraction);
            var m = fire.main; m.startSizeMultiplier = Mathf.Lerp(0.6f, 1.4f, fraction);
            e = embers.emission; e.rateOverTime = Mathf.Lerp(1f, 14f, fraction);
            e = roomSmoke.emission; e.rateOverTime = Mathf.Lerp(7f, 0f, Mathf.Clamp01(fraction * 1.4f));
            e = chimneySmoke.emission; e.rateOverTime = Mathf.Lerp(0f, 9f, Mathf.Clamp01((fraction - 0.15f) * 1.5f));
            if (fireAudio != null) fireAudio.volume = Mathf.Lerp(0.12f, 0.55f, fraction) * ConceptGames.ConceptSettings.Sfx;
        }

        public void SetPile(float sackFill)
        {
            float s = Mathf.Lerp(0f, 1f, Mathf.Sqrt(Mathf.Clamp01(sackFill)));
            pile.localScale = new Vector3(1.3f * s, 0.4f * s, 0.6f * s);
        }

        /// <summary>Flakes fall from a broken cube down the open flue face toward the hearth.</summary>
        public void EmitSoot(Vector3 pos, int flakes, Color tint)
        {
            float fall = Mathf.Max(0.2f, pos.y - hearthY);
            // time to fall under gravityModifier 0.55 (~5.4 m/s^2)
            float life = Mathf.Sqrt(2f * fall / (9.81f * 0.55f)) + 0.05f;
            for (int i = 0; i < flakes; i++)
            {
                var p = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.06f + Vector3.back * 0.12f,
                    velocity = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.1f, 0.5f), Random.Range(-0.35f, -0.05f)),
                    startSize = Random.Range(0.035f, 0.09f),
                    startLifetime = life * Random.Range(0.85f, 1.05f),
                    startColor = tint,
                    rotation = Random.Range(0f, 360f)
                };
                sootFall.Emit(p, 1);
            }
            var puff = new ParticleSystem.EmitParams
            {
                position = pos + Vector3.back * 0.1f,
                velocity = Random.insideUnitSphere * 0.15f,
                startSize = Random.Range(0.18f, 0.3f),
                startLifetime = Random.Range(0.6f, 1.0f),
                startColor = new Color(0.2f, 0.19f, 0.18f, 0.5f)
            };
            sootPuff.Emit(puff, 1);
        }

        public void EmitSparkle(Vector3 pos, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.12f,
                    velocity = Random.insideUnitSphere * 0.4f,
                    startSize = Random.Range(0.04f, 0.1f),
                    startLifetime = Random.Range(0.4f, 0.9f),
                    startColor = new Color(1f, 0.85f, 0.4f, 1f)
                };
                sparkle.Emit(p, 1);
            }
        }

        void Update()
        {
            if (fireLight == null) return;
            float flicker = Mathf.PerlinNoise(Time.time * 7f, 0.3f) * 0.35f + Mathf.PerlinNoise(Time.time * 19f, 2.1f) * 0.15f;
            fireLight.intensity = Mathf.Lerp(0.45f, 2.6f, clean) * (0.8f + flicker) * Make.LightScale;
            fireLight.range = Mathf.Lerp(3.5f, 7.5f, clean);
        }
    }
}
