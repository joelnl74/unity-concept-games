using UnityEngine;
using UnityEngine.VFX;

namespace OrangutanSandbox
{
    /// <summary>
    /// Everything that puffs, splashes, sparks or flutters. The particles live in four VFX graphs below this object: clouds,
    /// debris, water and light. This script says when, where and how much; amounts and colours are in the FxConfig.
    /// </summary>
    public class SandboxFx : MonoBehaviour
    {
        [SerializeField] FxConfig config;
        [Tooltip("Dust, smoke and foam.")]
        [SerializeField] VisualEffect clouds;
        [Tooltip("Stones, wood chips, crumbs, leaves, twigs and feathers.")]
        [SerializeField] VisualEffect debris;
        [Tooltip("Splashes and drops.")]
        [SerializeField] VisualEffect water;
        [Tooltip("Sparks, the star in front of a lens and streaks of air.")]
        [SerializeField] VisualEffect lights;
        [Tooltip("Lights up what is in front of the lens. There is one: two flashes at once share it.")]
        [SerializeField] Light flash;
        [SerializeField, Min(0f)] float flashBrightness = 2.6f;
        [Tooltip("s")]
        [SerializeField, Min(0.02f)] float flashTime = 0.16f;

        // the names of the events and attributes in the graphs
        static readonly int Dust = Shader.PropertyToID("Dust"), SmokeId = Shader.PropertyToID("Smoke"), Foam = Shader.PropertyToID("Foam"), Mist = Shader.PropertyToID("Mist");
        static readonly int Grit = Shader.PropertyToID("Grit"), Chip = Shader.PropertyToID("Chip"), Crumb = Shader.PropertyToID("Crumb");
        static readonly int Leaf = Shader.PropertyToID("Leaf"), Sprig = Shader.PropertyToID("Sprig"), Feather = Shader.PropertyToID("Feather");
        static readonly int Crown = Shader.PropertyToID("Splash"), DropId = Shader.PropertyToID("Drop");
        static readonly int Spark = Shader.PropertyToID("Spark"), Glint = Shader.PropertyToID("Glint"), Air = Shader.PropertyToID("Gust");
        static readonly int PositionId = Shader.PropertyToID("position"), VelocityId = Shader.PropertyToID("velocity"), SizeId = Shader.PropertyToID("size");
        static readonly int ColorId = Shader.PropertyToID("color"), AlphaId = Shader.PropertyToID("alpha"), CountId = Shader.PropertyToID("spawnCount"), SpreadId = Shader.PropertyToID("spread"), FloorId = Shader.PropertyToID("floorY");

        VFXEventAttribute cloud, bit, drop, light1;
        float flashLeft, flashSize;

        void Awake()
        {
            cloud = clouds.CreateVFXEventAttribute();
            bit = debris.CreateVFXEventAttribute();
            drop = water.CreateVFXEventAttribute();
            light1 = lights.CreateVFXEventAttribute();
        }

        void OnDestroy()
        {
            cloud?.Dispose();
            bit?.Dispose();
            drop?.Dispose();
            light1?.Dispose();
        }

        void Update()
        {
            if (!flash.enabled) return;
            flashLeft -= Time.deltaTime / flashTime;
            flash.intensity = flashBrightness * flashSize * Mathf.Max(0f, flashLeft);
            flash.enabled = flashLeft > 0f;
        }

        // ------------------------------------------------------------------ dust
        public void Puff(Vector3 p, int n, float size)
        {
            Clouds(Dust, p, Vector3.up * config.Dust.Rise, n, size, config.Dust.Spread, config.Dust.Color);
            Stones(p, Vector3.zero, n, size);
        }

        /// <summary>Dust pushed outwards along the ground, away from something heavy.</summary>
        public void Ring(Vector3 p, int n, float size, float radius)
        {
            float turn = Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                var d = Quaternion.Euler(0f, turn + i * 360f / n, 0f) * Vector3.forward;
                var v = d * config.RingSpeed;
                Clouds(Dust, p + d * radius, v + Vector3.up * 0.5f, 1, size, 0.5f, config.Dust.Color);
                Stones(p + d * radius, v * 0.6f, 1, size);
            }
        }

        /// <summary>A few flecks thrown off a hold in the direction of travel.</summary>
        public void Fling(Vector3 p, Vector3 v, int n, float size) => Clouds(Dust, p, Vector3.ClampMagnitude(v * 0.35f, 3f), n, size, 0.8f, config.Dust.Color);

        void Stones(Vector3 p, Vector3 v, int puffs, float size)
        {
            if (size >= config.GritFrom) Bits(Grit, config.Grit, p, v, config.Grit.Color, config.Grit.Count * puffs);
        }

        // ------------------------------------------------------------------ bits and pieces
        public void Leaves(Vector3 p)
        {
            Bits(Leaf, config.Leaves, p, Vector3.zero, config.Leaves.Color, config.Leaves.Count);
            Bits(Sprig, config.Sprigs, p, Vector3.zero, config.Sprigs.Color, config.Sprigs.Count);
        }

        /// <summary>Off a gull that is startled or struck.</summary>
        public void Feathers(Vector3 p, Vector3 v, int n) => Bits(Feather, config.Feathers, p, v, config.Feathers.Color, n);

        /// <summary>What flies off a prop that hits something hard. v is where it was going.</summary>
        public void Break(PropBits kind, Vector3 p, Vector3 v, Color color)
        {
            v = Vector3.ClampMagnitude(v * 0.2f, 2.5f);
            if (kind == PropBits.Crumbs) Bits(Crumb, config.Crumbs, p, v, color, config.Crumbs.Count);
            else if (kind == PropBits.WoodChips) Bits(Chip, config.Chips, p, v, color, config.Chips.Count);
            else if (kind == PropBits.Drops) Drops(p, v + Vector3.up * config.Plop.Rise * 0.6f, 12, config.Plop.Size, config.Plop.Spread, color, p.y - 3f);
        }

        // ------------------------------------------------------------------ water
        /// <summary>Something heavy falls into the bay.</summary>
        public void Splash(Vector3 p)
        {
            var bay = SandboxGame.Instance.Level.Water;
            p.y = bay.Height(p.x, p.z);
            Sheet(p + Vector3.up * 0.15f, config.Crown.Size);        // clear of the next wave, which would cut it off in a straight line
            var d = config.SplashDrops;
            Drops(p, Vector3.up * d.Rise, d.Count, d.Size, d.Spread, d.Color, p.y);
            var m = config.Mist;
            cloud.SetFloat(FloorId, p.y);
            Clouds(Mist, p + Vector3.up * 0.55f, Vector3.up * 0.3f, m.Count, m.Size * 0.75f, m.Spread * 0.7f, m.Color);     // foam round its foot
            Clouds(Mist, p + Vector3.up * 0.5f, Vector3.up * m.Rise, m.Count, m.Size, m.Spread, m.Color);
            bay.Ring(p, 1.5f);
        }

        /// <summary>Something small goes in or out of the water.</summary>
        public void Plop(Vector3 p, int n)
        {
            var d = config.Plop;
            Sheet(p, config.PlopCrown * n);
            Drops(p, Vector3.up * d.Rise, n, d.Size, d.Spread, d.Color, p.y);
        }

        /// <summary>A little water from a spout. Drops vanish at the height 'floor'.</summary>
        public void Drop(Vector3 p, Vector3 v, float floor)
        {
            var d = config.Trickle;
            Drops(p, v, d.Count, d.Size, d.Spread, d.Color, floor);
        }

        void Sheet(Vector3 p, float size) => Emit(water, drop, Crown, p, Vector3.zero, config.Crown.Count, size, 0f, config.Crown.Color);

        void Drops(Vector3 p, Vector3 v, int n, float size, float spread, Color c, float floor)
        {
            drop.SetFloat(FloorId, floor);
            Emit(water, drop, DropId, p, v, n, size, spread, c);
        }

        // ------------------------------------------------------------------ air
        /// <summary>One puff out of a chimney.</summary>
        public void Smoke(Vector3 p)
        {
            var s = config.Smoke;
            Clouds(SmokeId, p, config.SmokeWind + Vector3.up * s.Rise, s.Count, s.Size, s.Spread, s.Color);
        }

        /// <summary>Air out of the leaf blower. Where it hits something it stirs up dust and now and then a leaf.</summary>
        public void Gust(Vector3 p, Vector3 dir)
        {
            var g = config.Gust;
            Emit(lights, light1, Air, p, dir * config.GustSpeed, g.Count, g.Size, g.Spread, g.Color);
            if (!Physics.Raycast(p, dir, out var hit, config.GustReach, Layers.World, QueryTriggerInteraction.Ignore)) return;
            float strength = 1f - hit.distance / config.GustReach;
            var along = Vector3.ProjectOnPlane(dir, hit.normal).normalized * (1.5f + 4f * strength) + hit.normal * 0.6f;
            if (Random.value < config.GustDust) Clouds(Dust, hit.point, along, 1, 0.08f + 0.08f * strength, 0.7f, config.Dust.Color);
            if (Random.value < config.GustLeaves) Bits(Leaf, config.Leaves, hit.point, along * 1.3f, config.Leaves.Color, 1);
        }

        // ------------------------------------------------------------------ light
        /// <summary>A camera flash. Size 1 is a good one, less is a broken one. None for players who asked for no flashes.</summary>
        public void Flash(Vector3 p, float size)
        {
            if (SandboxGame.Instance.Options.ReduceFlashes) return;
            flash.transform.position = p;
            flash.enabled = true;
            flashLeft = 1f;
            flashSize = size;
            var g = config.Glint;
            Emit(lights, light1, Glint, p, Vector3.zero, g.Count, g.Size * size, 0f, g.Color);
        }

        /// <summary>A coin or something else that pays is taken: a star and a few golden sparks, without the light of a flash.</summary>
        public void Coin(Vector3 p, float size)
        {
            var c = config.CoinSparks;
            Emit(lights, light1, Glint, p, Vector3.zero, 1, config.CoinStar * size, 0f, c.Color);
            Emit(lights, light1, Spark, p, Vector3.up * c.Rise, Mathf.RoundToInt(c.Count * size), c.Size, c.Spread * size, c.Color);
        }

        /// <summary>Something electric breaks.</summary>
        public void Sparks(Vector3 p)
        {
            var s = config.Sparks;
            Emit(lights, light1, Spark, p, Vector3.up * s.Rise, s.Count, s.Size, s.Spread, s.Color);
            Clouds(Dust, p, Vector3.up * 0.8f, 2, 0.07f, 0.4f, config.Smoke.Color);
        }

        // ------------------------------------------------------------------ tools: call these a few dozen times a second while the tool is on
        /// <summary>A fire extinguisher.</summary>
        public void Extinguish(Vector3 nozzle, Vector3 dir)
        {
            var f = config.Foam;
            Clouds(Foam, nozzle, dir * config.FoamSpeed, f.Count, f.Size, f.Spread, f.Color);
        }

        /// <summary>A garden hose. Drops vanish at the height 'floor'.</summary>
        public void Hose(Vector3 nozzle, Vector3 dir, float floor) => Drop(nozzle, dir * config.HoseSpeed, floor);

        /// <summary>A saw at work. dir is where the teeth throw it.</summary>
        public void Saw(Vector3 cut, Vector3 dir)
        {
            var s = config.Sawdust;
            Bits(Chip, s, cut, dir * 1.6f, s.Color, s.Count);
            Clouds(Dust, cut, dir * 0.8f, 1, 0.06f, 0.4f, s.Color);
        }

        // ------------------------------------------------------------------ sending
        void Clouds(int kind, Vector3 p, Vector3 v, int n, float size, float spread, Color c) => Emit(clouds, cloud, kind, p, v, n, size * config.CloudScale, spread, c);

        void Bits(int kind, FxBurst b, Vector3 p, Vector3 v, Color c, int n) => Emit(debris, bit, kind, p, v + Vector3.up * b.Rise, n, b.Size, b.Spread, c);

        // the attribute object is filled again for every event, so nothing is allocated while playing
        static void Emit(VisualEffect fx, VFXEventAttribute a, int kind, Vector3 p, Vector3 v, int n, float size, float spread, Color c)
        {
            if (n <= 0 || size <= 0f) return;
            a.SetVector3(PositionId, p);
            a.SetVector3(VelocityId, v);
            a.SetFloat(SizeId, size);
            a.SetFloat(SpreadId, spread);
            a.SetVector3(ColorId, new Vector3(c.r, c.g, c.b));
            a.SetFloat(AlphaId, c.a);
            a.SetFloat(CountId, n);
            fx.SendEvent(kind, a);
        }
    }
}
