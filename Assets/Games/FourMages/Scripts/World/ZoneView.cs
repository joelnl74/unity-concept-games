using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>What a spell left on the floor, with the light it gives.</summary>
    public sealed class ZoneView : MonoBehaviour
    {
        private const float FadeSeconds = 0.5f;
        /// <summary>It gets smaller in this many steps at its end. A pool that turns to glass looks like a fault.</summary>
        private const int ShrinkSteps = 4;
        private const float FramesPerSecond = 6f;
        private const float CircleLight = 0.5f;
        private const float StrengthPerSecond = 4f;
        /// <summary>Over the pools, under the figures.</summary>
        private const int UprightOrder = -20;

        [SerializeField] private SpriteRenderer picture;
        [SerializeField] private Light2D glow;

        private float shownStrength;
        private int floorOrder;

        private void Awake() => floorOrder = picture.sortingOrder;

        /// <param name="strength">1 is plain, less is fainter.</param>
        /// <param name="lightShare">Less where its light would fall on the boss.</param>
        /// <param name="blend">How far between the last two steps of the fight, 0 to 1.</param>
        public void Show(in SpellZone zone, LookConfig look, EffectsConfig effects, float strength, float lightShare, float blend)
        {
            picture.enabled = zone.IsActive;
            if (!zone.IsActive)
            {
                glow.enabled = false;
                shownStrength = 0f;
                return;
            }
            shownStrength = Mathf.MoveTowards(shownStrength, strength, StrengthPerSecond * Time.deltaTime);
            transform.localPosition = Vector2.Lerp(zone.PreviousPosition, zone.Position, blend);
            float share = Mathf.Clamp01(zone.RemainingSeconds / FadeSeconds);
            float left = share * shownStrength;
            picture.transform.localScale = Vector3.one;
            bool isUpright = look.IsUpright(zone.Kind);
            picture.maskInteraction = isUpright ? SpriteMaskInteraction.None : SpriteMaskInteraction.VisibleInsideMask;
            picture.sortingOrder = isUpright ? UprightOrder : floorOrder;
            if (zone.IsCircle)
            {
                ShowCircle(zone, look, left);
                return;
            }
            picture.sprite = look.PictureOf(zone).Pick(zone.Radius * 2f).Loop(Time.time, FramesPerSecond);
            Color shown = look.OfZone(zone.Kind);
            // What stands up hides figures, so it also gets fainter while it goes out
            shown.a *= isUpright ? left : shownStrength;
            picture.color = shown;
            picture.transform.localScale = Vector3.one * (Mathf.Ceil(share * ShrinkSteps) / ShrinkSteps);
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
