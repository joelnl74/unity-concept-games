using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A short animation at its own size: it plays once and then waits to be used again.</summary>
    public sealed class ImpactView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer picture;
        [SerializeField, Range(0f, 1f), Tooltip("How much of the picture shows at its start.")]
        private float strength = 1f;
        [SerializeField, Tooltip("For a picture that does not end by itself, such as a magic circle.")]
        private bool fadesOut;

        private SpriteStrip strip;
        private Color colour;
        private float totalSeconds;
        private float passedSeconds;

        public bool IsShown => strip != null;

        /// <summary>A newer spell landed on this one: it makes room for it.</summary>
        public void Weaken(Vector2 place, float radius, float share)
        {
            if (((Vector2)transform.localPosition - place).magnitude < radius + strip.Width * 0.5f)
            {
                colour.a = Mathf.Min(colour.a, strength * share);
                picture.color = colour;
            }
        }

        public void Play(SpriteStrip shown, Vector2 place, Color tint, float seconds)
        {
            strip = shown;
            totalSeconds = seconds;
            passedSeconds = 0f;
            picture.sprite = shown.At(0f);
            colour = tint;
            colour.a *= strength;
            picture.color = colour;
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
            float share = passedSeconds / totalSeconds;
            picture.sprite = strip.At(share);
            if (fadesOut)
            {
                Color faded = colour;
                faded.a *= 1f - share * share;
                picture.color = faded;
            }
        }
    }
}
