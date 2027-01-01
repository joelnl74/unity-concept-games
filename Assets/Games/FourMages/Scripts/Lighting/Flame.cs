using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How high one fire burns at this moment, and where its light hangs.</summary>
    public sealed class Flame
    {
        private const float GaspBegins = 0.6f;
        private const float GaspIsFull = 0.8f;
        private const float GaspRow = 31.7f;
        private const float SwayRow = 57.3f;
        private const float GlowRow = 83.9f;
        private const float SlowShare = 0.45f;

        private readonly FlameConfig config;
        private readonly float row;
        private float seconds;
        private float duck;

        /// <param name="seed">Gives every fire its own rhythm.</param>
        public Flame(FlameConfig config, float seed)
        {
            this.config = config;
            row = seed;
        }

        /// <summary>The fire itself: 1 at its brightest, never below 0.</summary>
        public float Strength { get; private set; } = 1f;

        /// <summary>Its light on the walls around it, which follows more slowly.</summary>
        public float Glow { get; private set; } = 1f;

        /// <summary>Metres from the middle of the fire.</summary>
        public Vector2 Sway { get; private set; }

        /// <summary>A spell lands near it.</summary>
        /// <param name="share">1 beside the spell, 0 where it is not felt any more.</param>
        public void Duck(float share) => duck = Mathf.Max(duck, Mathf.Clamp01(share));

        public void Tick(float deltaSeconds)
        {
            seconds += deltaSeconds;
            duck = Mathf.MoveTowards(duck, 0f, deltaSeconds / config.DuckSeconds);
            float gasp = Mathf.InverseLerp(GaspBegins, GaspIsFull, Noise(config.GaspSpeed, row + GaspRow));
            float height = (1f - config.GaspDepth * gasp) * (1f - config.DuckDepth * duck);
            Strength = height * (1f - config.FlickerDepth * Noise(config.FlickerSpeed, row));
            Glow = height * (1f - config.FlickerDepth * Noise(config.FlickerSpeed * SlowShare, row + GlowRow));
            Sway = config.Sway * new Vector2(
                2f * Noise(config.SwaySpeed, row + SwayRow) - 1f,
                2f * Noise(config.SwaySpeed, row + 2f * SwayRow) - 1f);
        }

        private float Noise(float speed, float ownRow) => Mathf.Clamp01(Mathf.PerlinNoise(seconds * speed, ownRow));
    }
}
