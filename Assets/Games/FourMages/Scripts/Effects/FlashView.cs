using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>One light that flares up, dies out and then waits to be used again.</summary>
    public sealed class FlashView : MonoBehaviour
    {
        [SerializeField] private Light2D glow;

        private float strength;
        private float fullShare;
        private float totalSeconds;
        private float remainingSeconds;

        public Vector2 Place => transform.localPosition;
        public float Reach => glow.pointLightOuterRadius;
        /// <summary>1 when it starts at full size, 0 when it is dark.</summary>
        public float Share => glow.enabled ? fullShare * remainingSeconds / totalSeconds : 0f;

        public void Play(in LightFlash flash, Vector2 place, float size, float share) =>
            Play(flash, flash.Colour, place, size, share);

        public void Play(in LightFlash flash, Color colour, Vector2 place, float size, float share)
        {
            transform.localPosition = place;
            glow.color = colour;
            glow.pointLightOuterRadius = size * flash.Reach;
            fullShare = share;
            strength = flash.Strength * share;
            totalSeconds = flash.Seconds;
            remainingSeconds = flash.Seconds;
            glow.intensity = strength;
            glow.enabled = true;
        }

        public void Tick(float deltaSeconds)
        {
            if (!glow.enabled)
            {
                return;
            }
            remainingSeconds -= deltaSeconds;
            float left = Mathf.Max(0f, remainingSeconds / totalSeconds);
            glow.intensity = strength * left * left;
            glow.enabled = left > 0f;
        }
    }
}
