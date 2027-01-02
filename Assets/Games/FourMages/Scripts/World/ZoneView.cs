using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>What a spell left on the floor, with the light it gives.</summary>
    public sealed class ZoneView : MonoBehaviour
    {
        private const float FadeSeconds = 0.5f;
        private const float FramesPerSecond = 6f;
        private const float CircleLight = 0.5f;
        private const float StrengthPerSecond = 4f;

        [SerializeField] private SpriteRenderer picture;
        [SerializeField] private Light2D glow;

        private float shownStrength;

        /// <param name="strength">1 is plain, less is fainter.</param>
        /// <param name="lightShare">Less where its light would fall on the boss.</param>
        public void Show(in SpellZone zone, LookConfig look, EffectsConfig effects, float strength, float lightShare)
        {
            picture.enabled = zone.IsActive;
            if (!zone.IsActive)
            {
                glow.enabled = false;
                shownStrength = 0f;
                return;
            }
            shownStrength = Mathf.MoveTowards(shownStrength, strength, StrengthPerSecond * Time.deltaTime);
            transform.localPosition = zone.Position;
            float left = Mathf.Clamp01(zone.RemainingSeconds / FadeSeconds) * shownStrength;
            if (zone.Kind >= ZoneKind.StoneRing)
            {
                ShowCircle(zone, look, left);
                return;
            }
            picture.sprite = look.PictureOf(zone.Kind).Pick(zone.Radius * 2f).Loop(Time.time, FramesPerSecond);
            Color shown = look.OfZone(zone.Kind);
            shown.a *= left;
            picture.color = shown;
            ZoneEffects zoneEffects = effects.Of(zone.Kind);
            glow.enabled = zoneEffects.LightStrength > 0f;
            glow.color = zoneEffects.LightColour;
            glow.pointLightOuterRadius = zone.Radius * 1.8f;
            glow.intensity = zoneEffects.LightStrength * lightShare * left * (0.85f + 0.15f * Mathf.Sin(Time.time * 5f));
        }

        /// <summary>A circle of runes: what a talent leaves on the floor.</summary>
        private void ShowCircle(in SpellZone zone, LookConfig look, float left)
        {
            Color colour = zone.Kind == ZoneKind.StoneRing ? look.StoneRing : look.LightColour;
            picture.sprite = look.SealOf(zone.Radius).Loop(Time.time, FramesPerSecond);
            glow.enabled = true;
            glow.color = colour;
            glow.pointLightOuterRadius = zone.Radius * 1.5f;
            glow.intensity = CircleLight * left;
            colour.a *= left;
            picture.color = colour;
        }
    }
}
