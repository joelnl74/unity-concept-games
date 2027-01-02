using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>Cold light that pours out of a gate while enemies come through it.</summary>
    public sealed class GateLight : MonoBehaviour
    {
        private const float FlickerSpeed = 5f;
        private const float FlickerDepth = 0.25f;

        [SerializeField, Tooltip("The beam over the floor.")]
        private Light2D beam;
        [SerializeField, Tooltip("The glow in the opening.")]
        private Light2D glow;
        [SerializeField, Range(0f, 1f), Tooltip("The glow beside the beam.")]
        private float glowShare = 0.7f;

        private float left;

        public Vector2 Place => transform.position;
        /// <summary>0 when it is dark, 1 when it is fully lit.</summary>
        public float Share => left;

        public void Open() => left = 1f;

        /// <param name="isAnnounced">The next wave comes through here: a weaker light that swells and sinks.</param>
        public void Tick(LightingConfig config, bool isAnnounced, float deltaSeconds)
        {
            float swelling = 0.5f - 0.5f * Mathf.Cos(Time.time * config.AnnouncePulse * 2f * Mathf.PI);
            float least = isAnnounced ? config.AnnounceShare * Mathf.Lerp(0.4f, 1f, swelling) : 0f;
            left = Mathf.MoveTowards(left, least, deltaSeconds / config.GateSeconds);
            bool isLit = left > 0f;
            beam.enabled = isLit;
            glow.enabled = isLit;
            if (isLit)
            {
                float calm = 1f - FlickerDepth * Mathf.PerlinNoise(Time.time * FlickerSpeed, Place.x);
                beam.intensity = config.GateStrength * left * calm;
                glow.intensity = beam.intensity * glowShare;
            }
        }
    }
}
