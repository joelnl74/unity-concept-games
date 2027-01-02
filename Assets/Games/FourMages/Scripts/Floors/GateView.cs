using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One gate that drops into its opening and is pulled up again. Its place in the prefab is where it is shut.</summary>
    public sealed class GateView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer picture;
        [SerializeField, Tooltip("On the floor beside it. Empty: none.")]
        private SpriteRenderer shadow;
        [SerializeField, Tooltip("From where it is shut to where it hangs, metres.")]
        private Vector2 openShift = new Vector2(0f, 4f);
        [SerializeField, Min(0.01f), Tooltip("How long it falls, seconds.")]
        private float shutSeconds = 0.25f;
        [SerializeField, Min(0.01f), Tooltip("How long it is pulled up, seconds.")]
        private float openSeconds = 1.2f;

        private Vector3 shutPlace;
        private float shutShare;

        private void Awake()
        {
            shutPlace = transform.localPosition;
            Draw();
        }

        public void Show(bool isShut, float deltaSeconds)
        {
            float wanted = isShut ? 1f : 0f;
            if (Mathf.Approximately(shutShare, wanted))
            {
                return;
            }
            shutShare = Mathf.MoveTowards(shutShare, wanted, deltaSeconds / (isShut ? shutSeconds : openSeconds));
            Draw();
        }

        private void Draw()
        {
            // Slow at first, then fast
            float fallen = shutShare * shutShare;
            transform.localPosition = shutPlace + (Vector3)openShift * (1f - fallen);
            picture.color = new Color(1f, 1f, 1f, shutShare);
            picture.enabled = shutShare > 0f;
            if (shadow != null)
            {
                shadow.color = new Color(1f, 1f, 1f, fallen);
                shadow.enabled = picture.enabled;
            }
        }
    }
}
