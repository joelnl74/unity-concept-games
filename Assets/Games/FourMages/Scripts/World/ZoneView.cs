using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>What a spell left on the floor, with the light it gives.</summary>
    public sealed class ZoneView : MonoBehaviour
    {
        private const float FadeSeconds = 0.5f;
        private const float FramesPerSecond = 6f;

        [SerializeField] private SpriteRenderer picture;
        [SerializeField] private Light2D glow;

        public void Show(in SpellZone zone, LookConfig look, EffectsConfig effects)
        {
            picture.enabled = zone.IsActive;
            if (!zone.IsActive)
            {
                glow.enabled = false;
                return;
            }
            picture.sprite = look.PictureOf(zone.Kind).Pick(zone.Radius * 2f).Loop(Time.time, FramesPerSecond);
            transform.localPosition = zone.Position;
            float left = Mathf.Clamp01(zone.RemainingSeconds / FadeSeconds);
            Color shown = look.OfZone(zone.Kind);
            shown.a *= left;
            picture.color = shown;
            ZoneEffects zoneEffects = effects.Of(zone.Kind);
            glow.enabled = zoneEffects.LightStrength > 0f;
            glow.color = zoneEffects.LightColour;
            glow.pointLightOuterRadius = zone.Radius * 1.8f;
            glow.intensity = zoneEffects.LightStrength * left * (0.85f + 0.15f * Mathf.Sin(Time.time * 5f));
        }
    }
}
