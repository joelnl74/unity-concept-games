using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// One moving or fading piece of the HUD. Remembers what it last told UI Toolkit and says nothing when nothing changed,
    /// so a still picture costs no layout, no redraw and no garbage.
    /// </summary>
    internal sealed class HudPart
    {
        private readonly VisualElement element;
        private Vector2 at = new(float.NaN, float.NaN);
        private float angle = float.NaN;
        private float size = 1f;
        private float shown;

        public HudPart(VisualElement element)
        {
            this.element = element;
            element.usageHints = UsageHints.DynamicTransform;
            element.style.opacity = 0f;
            element.style.display = DisplayStyle.None;
        }

        public VisualElement Element => element;
        public bool Visible => shown > 0f;
        public float Opacity => shown;
        public Vector2 Position => at;

        public void Move(Vector2 to)
        {
            if ((to - at).sqrMagnitude < 0.0025f)
            {
                return;
            }
            at = to;
            element.style.translate = new Translate(to.x, to.y);
        }

        public void Turn(float degrees)
        {
            if (Mathf.Abs(degrees - angle) < 0.05f)
            {
                return;
            }
            angle = degrees;
            element.style.rotate = new Rotate(degrees);
        }

        public void Size(float to)
        {
            if (Mathf.Abs(to - size) < 0.002f)
            {
                return;
            }
            size = to;
            element.style.scale = new Scale(new Vector2(to, to));
        }

        public void Show(float opacity)
        {
            opacity = Mathf.Clamp01(opacity);
            if (Mathf.Approximately(opacity, shown))
            {
                return;
            }
            if (shown <= 0f || opacity <= 0f)
            {
                element.style.display = opacity > 0f ? DisplayStyle.Flex : DisplayStyle.None;
            }
            shown = opacity;
            element.style.opacity = opacity;
        }

        public void Show(bool visible) => Show(visible ? 1f : 0f);

        public void Fade(bool visible, float perSecond, float seconds) => Show(Mathf.MoveTowards(shown, visible ? 1f : 0f, perSecond * seconds));
    }
}
