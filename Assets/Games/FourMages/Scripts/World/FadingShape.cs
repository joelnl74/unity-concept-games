using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A disc, ring or line that fades out and then waits to be used again.</summary>
    public sealed class FadingShape : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer shape;
        [SerializeField, Tooltip("Degrees per second.")]
        private float turning;

        private Color colour;
        private float totalSeconds;
        private float remainingSeconds;
        private Vector3 endScale;

        public bool IsShown => remainingSeconds > 0f;

        /// <summary>Grows a little to its full size while it fades.</summary>
        public void ShowDisc(Vector2 centre, float radius, Color tint, float seconds)
        {
            transform.localPosition = centre;
            transform.localRotation = Quaternion.identity;
            Begin(Vector3.one * (radius * 2f), tint, seconds);
        }

        public void ShowLine(Vector2 from, Vector2 to, float width, Color tint, float seconds)
        {
            Vector2 along = to - from;
            transform.localPosition = (from + to) * 0.5f;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            Begin(new Vector3(along.magnitude, width, 1f), tint, seconds);
        }

        public void Tick(float deltaSeconds)
        {
            remainingSeconds -= deltaSeconds;
            if (turning != 0f)
            {
                transform.Rotate(0f, 0f, turning * deltaSeconds);
            }
            if (remainingSeconds <= 0f)
            {
                gameObject.SetActive(false);
                return;
            }
            Apply();
        }

        private void Begin(Vector3 scale, Color tint, float seconds)
        {
            endScale = scale;
            colour = tint;
            totalSeconds = seconds;
            remainingSeconds = seconds;
            gameObject.SetActive(true);
            Apply();
        }

        private void Apply()
        {
            float left = remainingSeconds / totalSeconds;
            bool isLine = !Mathf.Approximately(endScale.x, endScale.y);
            transform.localScale = isLine ? endScale : endScale * Mathf.Lerp(1f, 0.8f, left);
            Color shown = colour;
            shown.a *= left;
            shape.color = shown;
        }
    }
}
