using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A small star that lights up over something worth finding every few seconds, and always faces the camera. It stays dark when nobody is near.</summary>
    public sealed class Glint : MonoBehaviour
    {
        [SerializeField, Tooltip("The star. Its size in the prefab is its largest size.")]
        private Renderer star;
        [SerializeField, Range(1f, 20f), Tooltip("From one glint to the next, seconds.")]
        private float every = 3.6f;
        [SerializeField, Range(0.2f, 5f), Tooltip("How long one lasts, seconds.")]
        private float lasts = 1.3f;
        [SerializeField, Range(0f, 180f), Tooltip("How far it turns meanwhile, degrees. Not with Reduce motion.")]
        private float turn = 45f;
        [SerializeField, Range(5f, 200f), Tooltip("Farther away than this it stays dark, metres.")]
        private float seenFrom = 45f;

        private Vector3 fullSize;

        private void Awake() => fullSize = star.transform.localScale;

        private void LateUpdate()
        {
            SandboxGame game = SandboxGame.Instance;
            if (game == null)
            {
                return;
            }
            float share = Mathf.Repeat(Time.time, every) / lasts;
            Transform view = game.Cam.Cam.transform;
            star.enabled = share < 1f && (view.position - transform.position).sqrMagnitude < seenFrom * seenFrom;
            if (!star.enabled)
            {
                return;
            }
            float size = Mathf.Sin(share * Mathf.PI);
            star.transform.localScale = fullSize * size;
            float angle = game.Options.ReduceMotion ? 0f : (share - 0.5f) * turn;
            star.transform.rotation = view.rotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
