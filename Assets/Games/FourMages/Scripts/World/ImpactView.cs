using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A spell that lands: plays its animation once and then waits to be used again.</summary>
    public sealed class ImpactView : MonoBehaviour
    {
        private const int LargestScale = 2;

        [SerializeField] private SpriteRenderer picture;

        private SpriteStrip strip;
        private float totalSeconds;
        private float passedSeconds;

        public bool IsShown => strip != null;

        /// <summary>Only whole scales, so that the pixels stay square and even.</summary>
        public void Play(SpriteStrip shown, Vector2 place, float radius, float strength, float seconds)
        {
            strip = shown;
            totalSeconds = seconds;
            passedSeconds = 0f;
            picture.sprite = shown.At(0f);
            picture.color = new Color(1f, 1f, 1f, strength);
            float fit = radius * 2f / picture.sprite.bounds.size.x;
            transform.localScale = Vector3.one * Mathf.Clamp(Mathf.Round(fit), 1f, LargestScale);
            transform.localPosition = place;
            gameObject.SetActive(true);
        }

        public void Tick(float deltaSeconds)
        {
            passedSeconds += deltaSeconds;
            if (passedSeconds >= totalSeconds)
            {
                strip = null;
                gameObject.SetActive(false);
                return;
            }
            picture.sprite = strip.At(passedSeconds / totalSeconds);
        }
    }
}
