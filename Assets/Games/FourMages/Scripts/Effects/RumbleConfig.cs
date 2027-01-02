using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How strong the controller shakes in your hands. 0 turns a part off.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Rumble", fileName = "RumbleConfig")]
    public sealed class RumbleConfig : ScriptableObject
    {
        [SerializeField, Range(0f, 1f), Tooltip("When something hits you.")]
        private float hurt = 0.55f;
        [SerializeField, Range(0f, 1f), Tooltip("When you fall.")]
        private float fallen = 0.9f;
        [SerializeField, Range(0f, 1f), Tooltip("When the boss slams the floor.")]
        private float slam = 0.5f;
        [SerializeField, Range(0f, 1f), Tooltip("When you and a friend make a spell together.")]
        private float combo = 0.3f;
        [SerializeField, Min(0.05f), Tooltip("How long the strongest shake takes to stop, seconds.")]
        private float fadeSeconds = 0.35f;

        public float Hurt => hurt;
        public float Fallen => fallen;
        public float Slam => slam;
        public float Combo => combo;
        public float FadeSeconds => fadeSeconds;
    }
}
