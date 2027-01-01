using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Something small that keeps drifting in one place, like dust in the light of a window.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Drift", fileName = "DriftConfig")]
    public sealed class DriftConfig : ScriptableObject
    {
        [SerializeField] private ParticlePuff puff;
        [SerializeField] private Color tint = Color.white;
        [SerializeField, Min(0f)] private float perSecond = 1f;
        [SerializeField, Min(0f), Tooltip("They start somewhere in this circle, metres.")]
        private float radius = 1f;

        public ParticlePuff Puff => puff;
        public Color Tint => tint;
        public float PerSecond => perSecond;
        public float Radius => radius;
    }
}
