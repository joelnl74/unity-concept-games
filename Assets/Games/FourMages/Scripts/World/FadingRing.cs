using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A circle that shows exactly how large a hit was and then fades.</summary>
    [RequireComponent(typeof(CircleLine))]
    public sealed class FadingRing : MonoBehaviour
    {
        [SerializeField] private CircleLine circle;
        [SerializeField, Range(0f, 1f)] private float strength = 0.6f;
        [SerializeField, Range(0f, 1f), Tooltip("What is left after the first moment, so that it does not compete with a red warning.")]
        private float laterShare = 0.4f;
        [SerializeField, Min(0.01f), Tooltip("That first moment, seconds.")] private float firstSeconds = 0.15f;

        private Vector2 centre;
        private float radius;
        private Color colour;
        private float totalSeconds;
        private float passedSeconds;

        public void Play(Vector2 place, float shownRadius, Color tint, float seconds)
        {
            centre = place;
            radius = shownRadius;
            colour = tint;
            totalSeconds = seconds;
            passedSeconds = 0f;
            gameObject.SetActive(true);
            Tick(0f);
        }

        public void Tick(float deltaSeconds)
        {
            if (!gameObject.activeSelf)
            {
                return;
            }
            passedSeconds += deltaSeconds;
            if (passedSeconds >= totalSeconds)
            {
                gameObject.SetActive(false);
                return;
            }
            Color shown = colour;
            shown.a = strength * (passedSeconds < firstSeconds ? 1f : laterShare) * (1f - passedSeconds / totalSeconds);
            circle.Show(centre, radius, shown);
        }
    }
}
