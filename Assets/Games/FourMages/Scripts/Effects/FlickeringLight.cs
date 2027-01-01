using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>Makes the light of a flame restless.</summary>
    [RequireComponent(typeof(Light2D))]
    public sealed class FlickeringLight : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f), Tooltip("How much of the light comes and goes.")]
        private float depth = 0.25f;
        [SerializeField, Min(0.1f)] private float speed = 3f;

        private Light2D glow;
        private float fullStrength;
        private float offset;

        private void Awake()
        {
            glow = GetComponent<Light2D>();
            fullStrength = glow.intensity;
            offset = transform.position.x * 7.3f;
        }

        private void Update()
        {
            glow.intensity = fullStrength * (1f - depth * Mathf.PerlinNoise(Time.time * speed, offset));
        }
    }
}
