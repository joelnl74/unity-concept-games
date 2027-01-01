using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The weight on its chain: it swings a little, drops, lies there and is pulled up.</summary>
    public sealed class WeightView : MonoBehaviour
    {
        [SerializeField, Tooltip("The weight with its chain. Its place in the scene is where it hangs.")]
        private Transform weight;
        [SerializeField, Min(0f), Tooltip("How far it falls, metres.")]
        private float fallMetres = 3f;
        [SerializeField, Min(0.1f), Tooltip("How fast it is pulled up, metres per second.")]
        private float liftSpeed = 1.5f;
        [SerializeField, Min(0f), Tooltip("How far it swings, degrees.")]
        private float swingDegrees = 2f;
        [SerializeField, Min(0f)] private float swingsPerSecond = 0.3f;

        private Vector3 hangingPlace;
        private float fallen;

        private void Awake() => hangingPlace = weight.localPosition;

        public void Show(HangingWeight shown, float deltaSeconds)
        {
            // Slow at first, then fast
            fallen = shown.IsUp
                ? Mathf.MoveTowards(fallen, 0f, liftSpeed * deltaSeconds)
                : shown.FallShare * shown.FallShare * fallMetres;
            weight.localPosition = hangingPlace + Vector3.down * fallen;
            float swing = fallen > 0f ? 0f : Mathf.Sin(Time.time * swingsPerSecond * 2f * Mathf.PI) * swingDegrees;
            weight.localRotation = Quaternion.Euler(0f, 0f, swing);
        }
    }
}
