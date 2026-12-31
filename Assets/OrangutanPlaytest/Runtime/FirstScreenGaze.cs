using UnityEngine;
using UnityEngine.UIElements;

namespace Orangutan.Playtest
{
    // Where the orangutans beside the first screen look: at the button that was just chosen, and after a moment back at the player.
    // They look at this object, so it only has to be in the right place.
    public sealed class FirstScreenGaze : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private Camera view;
        [SerializeField, Range(0.5f, 6f), Tooltip("How far in front of the camera the card seems to be, metres.")]
        private float cardDistance = 2.8f;
        [SerializeField, Range(0f, 10f), Tooltip("How long a newly chosen button is looked at, seconds.")]
        private float glance = 2.2f;
        [SerializeField, Range(0.05f, 1f), Tooltip("How long the eyes take to get there, seconds.")]
        private float turn = 0.25f;

        private Focusable chosen;
        private float chosenAt = float.NegativeInfinity;
        private Vector3 speed;

        private void Start()
        {
            transform.position = view.transform.position;
        }

        private void Update()
        {
            VisualElement root = document.rootVisualElement;
            Focusable focused = root?.panel?.focusController.focusedElement;
            if (focused != chosen)
            {
                chosen = focused;
                chosenAt = Time.unscaledTime;
            }
            Vector3 wanted = view.transform.position;
            if (Time.unscaledTime - chosenAt < glance && chosen is VisualElement button)
            {
                wanted = InTheScene(button.worldBound.center, root.worldBound);
            }
            transform.position = Vector3.SmoothDamp(transform.position, wanted, ref speed, turn, Mathf.Infinity, Time.unscaledDeltaTime);
        }

        private Vector3 InTheScene(Vector2 onPanel, Rect panel)
        {
            // before the first layout there are no sizes yet
            if (!(panel.width > 0f && panel.height > 0f) || float.IsNaN(onPanel.x) || float.IsNaN(onPanel.y))
            {
                return view.transform.position;
            }
            return view.ViewportToWorldPoint(new Vector3(onPanel.x / panel.width, 1f - onPanel.y / panel.height, cardDistance));
        }
    }
}
