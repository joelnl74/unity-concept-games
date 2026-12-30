using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// A small shape drawn as vectors, so it stays sharp at every screen size and when it turns. It fills its box. Colours
    /// come from USS: --shape-fill, --shape-line and --shape-line-width (pixels).
    /// </summary>
    [UxmlElement]
    public partial class VectorShape : VisualElement
    {
        private static readonly CustomStyleProperty<Color> FillStyle = new("--shape-fill");
        private static readonly CustomStyleProperty<Color> LineStyle = new("--shape-line");
        private static readonly CustomStyleProperty<float> WidthStyle = new("--shape-line-width");

        private VectorShapeKind kind = VectorShapeKind.Diamond;
        private Color fill = Color.clear;
        private Color line = Color.clear;
        private float width;

        public VectorShape()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(ReadStyle);
        }

        [UxmlAttribute]
        public VectorShapeKind Kind
        {
            get => kind;
            set
            {
                if (kind == value)
                {
                    return;
                }
                kind = value;
                MarkDirtyRepaint();
            }
        }

        private void ReadStyle(CustomStyleResolvedEvent e)
        {
            fill = e.customStyle.TryGetValue(FillStyle, out var f) ? f : Color.clear;
            line = e.customStyle.TryGetValue(LineStyle, out var l) ? l : Color.clear;
            width = e.customStyle.TryGetValue(WidthStyle, out float w) ? w : 0f;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            var box = contentRect;
            if (kind == VectorShapeKind.None || box.width <= 0f || box.height <= 0f)
            {
                return;
            }
            var pen = context.painter2D;
            pen.fillColor = fill;
            pen.strokeColor = line;
            pen.lineWidth = width;
            pen.lineJoin = LineJoin.Round;
            pen.lineCap = LineCap.Round;
            float inset = width * 0.5f;
            var a = new Vector2(box.xMin + inset, box.yMin + inset);
            var b = new Vector2(box.xMax - inset, box.yMax - inset);
            var mid = (a + b) * 0.5f;
            bool closed = true;
            pen.BeginPath();
            switch (kind)
            {
                case VectorShapeKind.Diamond:
                    pen.MoveTo(new Vector2(mid.x, a.y));
                    pen.LineTo(new Vector2(b.x, mid.y));
                    pen.LineTo(new Vector2(mid.x, b.y));
                    pen.LineTo(new Vector2(a.x, mid.y));
                    break;
                case VectorShapeKind.Arrow:
                    pen.MoveTo(new Vector2(mid.x, a.y));
                    pen.LineTo(b);
                    pen.LineTo(new Vector2(mid.x, Mathf.Lerp(a.y, b.y, 0.74f)));
                    pen.LineTo(new Vector2(a.x, b.y));
                    break;
                case VectorShapeKind.Triangle:
                    pen.MoveTo(new Vector2(mid.x, a.y));
                    pen.LineTo(b);
                    pen.LineTo(new Vector2(a.x, b.y));
                    break;
                case VectorShapeKind.Tail:
                    pen.MoveTo(a);
                    pen.LineTo(new Vector2(b.x, a.y));
                    pen.LineTo(new Vector2(mid.x, b.y));
                    break;
                case VectorShapeKind.Square:
                    pen.MoveTo(a);
                    pen.LineTo(new Vector2(b.x, a.y));
                    pen.LineTo(b);
                    pen.LineTo(new Vector2(a.x, b.y));
                    break;
                case VectorShapeKind.Ring:
                    pen.Arc(mid, Mathf.Min(b.x - a.x, b.y - a.y) * 0.5f, 0f, 360f);
                    break;
                case VectorShapeKind.Slash:
                    closed = false;
                    pen.MoveTo(new Vector2(a.x, b.y));
                    pen.LineTo(new Vector2(b.x, a.y));
                    break;
                case VectorShapeKind.Cross:
                    closed = false;
                    pen.MoveTo(a);
                    pen.LineTo(b);
                    pen.MoveTo(new Vector2(b.x, a.y));
                    pen.LineTo(new Vector2(a.x, b.y));
                    break;
            }
            if (closed)
            {
                pen.ClosePath();
                if (fill.a > 0f)
                {
                    pen.Fill();
                }
            }
            if (width > 0f && line.a > 0f)
            {
                pen.Stroke();
            }
        }
    }
}
