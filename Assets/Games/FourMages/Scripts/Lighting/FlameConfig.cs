using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How one kind of fire burns: its two lights, how restless it is, and what comes off it.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Flame", fileName = "FlameConfig")]
    public sealed class FlameConfig : ScriptableObject
    {
        [Header("The small bright light")]
        [SerializeField] private Color coreColour = new Color(1f, 0.75f, 0.4f);
        [SerializeField, Min(0.1f), Tooltip("Metres.")] private float coreReach = 2.2f;
        [SerializeField, Min(0f)] private float coreStrength = 0.9f;

        [Header("The wide weak light")]
        [SerializeField] private Color wideColour = new Color(1f, 0.5f, 0.2f);
        [SerializeField, Min(0.1f), Tooltip("Metres.")] private float wideReach = 7f;
        [SerializeField, Min(0f)] private float wideStrength = 0.6f;

        [Header("Restless")]
        [SerializeField, Range(0f, 1f), Tooltip("How much of the light comes and goes all the time.")]
        private float flickerDepth = 0.3f;
        [SerializeField, Min(0f)] private float flickerSpeed = 5f;
        [SerializeField, Range(0f, 1f), Tooltip("How deep it sinks now and then, as if the flame gasps.")]
        private float gaspDepth = 0.35f;
        [SerializeField, Min(0f)] private float gaspSpeed = 0.7f;
        [SerializeField, Min(0f), Tooltip("How far the light moves about, metres. The thrown shadows move with it.")]
        private float sway = 0.16f;
        [SerializeField, Min(0f)] private float swaySpeed = 2.2f;
        [SerializeField, Range(0f, 1f), Tooltip("How much smaller the lit circle gets when the flame is low.")]
        private float shrink = 0.25f;

        [Header("The blast of a spell")]
        [SerializeField, Range(0f, 1f), Tooltip("How much of the light goes away. 0 turns it off.")]
        private float duckDepth = 0.75f;
        [SerializeField, Min(0.05f), Tooltip("Seconds until it stands up again.")]
        private float duckSeconds = 0.7f;

        [Header("Shadows of figures")]
        [SerializeField, Min(0f), Tooltip("Metres.")] private float shadowReach = 5f;
        [SerializeField, Range(0f, 1f), Tooltip("0 turns them off.")] private float shadowStrength = 0.5f;

        [Header("What comes off it")]
        [SerializeField] private ParticlePuff embers;
        [SerializeField, Min(0f)] private float embersPerSecond = 3f;
        [SerializeField, Tooltip("Above the light, metres.")] private float emberHeight = 0.2f;
        [SerializeField] private ParticlePuff smoke;
        [SerializeField] private Color smokeTint = new Color(0.45f, 0.42f, 0.5f, 0.55f);
        [SerializeField, Min(0f)] private float smokePerSecond = 0.6f;
        [SerializeField, Min(0f), Tooltip("Above the light, metres.")] private float smokeHeight = 0.5f;
        [SerializeField, Min(0f), Tooltip("How wide the fire is, metres.")] private float width = 0.2f;
        [SerializeField, Min(0f), Tooltip("Extra embers when a spell blows through it.")] private float gustEmbers = 6f;

        public Color CoreColour => coreColour;
        public float CoreReach => coreReach;
        public float CoreStrength => coreStrength;
        public Color WideColour => wideColour;
        public float WideReach => wideReach;
        public float WideStrength => wideStrength;
        public float FlickerDepth => flickerDepth;
        public float FlickerSpeed => flickerSpeed;
        public float GaspDepth => gaspDepth;
        public float GaspSpeed => gaspSpeed;
        public float Sway => sway;
        public float SwaySpeed => swaySpeed;
        public float Shrink => shrink;
        public float DuckDepth => duckDepth;
        public float DuckSeconds => duckSeconds;
        public float ShadowReach => shadowReach;
        public float ShadowStrength => shadowStrength;
        public ParticlePuff Embers => embers;
        public float EmbersPerSecond => embersPerSecond;
        public float EmberHeight => emberHeight;
        public ParticlePuff Smoke => smoke;
        public Color SmokeTint => smokeTint;
        public float SmokePerSecond => smokePerSecond;
        public float SmokeHeight => smokeHeight;
        public float Width => width;
        public float GustEmbers => gustEmbers;
    }
}
