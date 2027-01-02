using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Something in the courtyard that keeps moving, like the flame of a torch.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class LoopingSprite : MonoBehaviour
    {
        [SerializeField] private SpriteStrip strip;
        [SerializeField, Min(0.1f)] private float framesPerSecond = 8f;
        [SerializeField, Min(0f), Tooltip("Gives neighbours their own rhythm, seconds.")]
        private float startSeconds;

        private SpriteRenderer picture;

        private void Awake() => picture = GetComponent<SpriteRenderer>();

        private void Update() => picture.sprite = strip.Loop(Time.time + startSeconds, framesPerSecond);
    }
}
