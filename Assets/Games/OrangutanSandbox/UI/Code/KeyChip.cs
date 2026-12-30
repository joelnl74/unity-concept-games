using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>One key or button in a prompt. Takes its look from <see cref="IActionLabels"/> for the device in use.</summary>
    [UxmlElement]
    public partial class KeyChip : VisualElement
    {
        private const string Base = "osb-chip";

        private static readonly string[] DeviceClass =
        {
            Base + "--keyboard", Base + "--xbox", Base + "--playstation", Base + "--generic"
        };

        private readonly Label label = new();
        private readonly VectorShape shape = new();
        private readonly VisualElement picture = new();
        private int deviceShown = -1;

        public KeyChip()
        {
            AddToClassList(Base);
            label.AddToClassList(Base + "__text");
            shape.AddToClassList(Base + "__shape");
            picture.AddToClassList(Base + "__picture");
            Add(label);
            Add(shape);
            Add(picture);
            Fill(new ActionGlyph(HudAction.None, "?"));
        }

        [UxmlAttribute]
        public HudAction Action { get; set; }

        /// <summary>What the chip says in words, also when it shows a shape or picture.</summary>
        public string Text { get; private set; }

        public void Refresh(IActionLabels labels)
        {
            int device = (int)labels.Device;
            if (device != deviceShown)
            {
                if (deviceShown >= 0)
                {
                    RemoveFromClassList(DeviceClass[deviceShown]);
                }
                AddToClassList(DeviceClass[device]);
                deviceShown = device;
            }
            Fill(labels.GlyphOf(Action));
        }

        private void Fill(ActionGlyph glyph)
        {
            Text = glyph.Text;
            bool hasPicture = glyph.Picture != null;
            bool hasShape = !hasPicture && glyph.Shape != VectorShapeKind.None;
            label.text = glyph.Text;
            shape.Kind = glyph.Shape;
            picture.style.backgroundImage = hasPicture ? Background.FromTexture2D(glyph.Picture) : new StyleBackground(StyleKeyword.None);
            label.style.display = hasPicture || hasShape ? DisplayStyle.None : DisplayStyle.Flex;
            shape.style.display = hasShape ? DisplayStyle.Flex : DisplayStyle.None;
            picture.style.display = hasPicture ? DisplayStyle.Flex : DisplayStyle.None;
            // a single letter sits in a round or square key, a longer name makes it wider
            EnableInClassList(Base + "--wide", !hasPicture && !hasShape && glyph.Text != null && glyph.Text.Length > 1);
        }
    }
}
