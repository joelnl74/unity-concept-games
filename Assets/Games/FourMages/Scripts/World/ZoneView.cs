using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>Steam, magma or mud on the floor, with the light it gives.</summary>
    public sealed class ZoneView : MonoBehaviour
    {
        private const float GrowSeconds = 0.15f;
        private const float FadeSeconds = 0.5f;

        [SerializeField] private SpriteRenderer picture;
        [SerializeField] private Light2D glow;

        private float shownSeconds;

        public void Show(in SpellZone zone, LookConfig look, EffectsConfig effects, float deltaSeconds)
        {
            picture.enabled = zone.IsActive;
            if (!zone.IsActive)
            {
                glow.enabled = false;
                shownSeconds = 0f;
                return;
            }
            shownSeconds += deltaSeconds;
            picture.sprite = look.PictureOf(zone.Kind);
            transform.localPosition = zone.Position;
            float grown = Mathf.Clamp01(0.4f + 0.6f * shownSeconds / GrowSeconds);
            picture.transform.localScale = Vector3.one * (zone.Radius * 2f * grown / picture.sprite.bounds.size.x);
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
