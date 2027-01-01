using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>The light over everything. It steps back for a moment, so that a big spell lights the courtyard.</summary>
    [RequireComponent(typeof(Light2D))]
    public sealed class Moonlight : MonoBehaviour
    {
        private LightingConfig config;
        private Light2D moon;
        private float calmStrength;
        private float depth;
        private float wantedDepth;
        private float holdSeconds;
        private float restSeconds;
        private float openingSeconds;

        public void Init(LightingConfig lightingConfig)
        {
            config = lightingConfig;
            moon = GetComponent<Light2D>();
            calmStrength = moon.intensity;
        }

        /// <summary>False, and nothing happens, when the last time was too short ago.</summary>
        public bool TryStepBack(float share)
        {
            if (restSeconds > 0f)
            {
                return false;
            }
            restSeconds = config.RestSeconds;
            holdSeconds = config.FallSeconds + config.HoldSeconds;
            wantedDepth = config.Darkness * share;
            return true;
        }

        public void Tick(float deltaSeconds)
        {
            restSeconds -= deltaSeconds;
            holdSeconds -= deltaSeconds;
            openingSeconds += deltaSeconds;
            bool isFalling = holdSeconds > 0f;
            float perSecond = config.Darkness / (isFalling ? config.FallSeconds : config.RiseSeconds);
            depth = Mathf.MoveTowards(depth, isFalling ? wantedDepth : 0f, perSecond * deltaSeconds);
            float risen = Mathf.SmoothStep(0f, 1f, openingSeconds / config.OpeningSeconds);
            moon.intensity = calmStrength * (1f - depth) * risen;
        }
    }
}
