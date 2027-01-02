using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A picture far outside the room. It moves along with the camera a little, which makes it look far away.</summary>
    [DefaultExecutionOrder(AfterTheCamera)]
    public sealed class FarLayer : MonoBehaviour
    {
        private const int AfterTheCamera = 100;
        private const float PixelsPerMetre = 16f;

        [SerializeField] private Transform view;
        [SerializeField, Range(0f, 1f), Tooltip("0: stands still like the room. 1: moves along completely, as if endlessly far.")]
        private float share = 0.15f;
        [SerializeField, Tooltip("With the camera here it lies exactly where it is in the scene, metres.")]
        private Vector2 drawnFrom;

        private Vector3 start;

        private void Awake() => start = transform.position;

        private void LateUpdate()
        {
            Vector2 shift = ((Vector2)view.position - drawnFrom) * share;
            // Whole pixels, or the lines in it would flicker
            shift.x = Mathf.Round(shift.x * PixelsPerMetre) / PixelsPerMetre;
            shift.y = Mathf.Round(shift.y * PixelsPerMetre) / PixelsPerMetre;
            transform.position = start + (Vector3)shift;
        }
    }
}
