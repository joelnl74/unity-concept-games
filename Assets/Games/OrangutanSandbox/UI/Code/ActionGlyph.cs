using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How one key or button looks in a prompt: a picture if there is one, else a drawn shape, else its name.</summary>
    [Serializable]
    public struct ActionGlyph
    {
        [SerializeField] private HudAction action;
        [SerializeField, Tooltip("Short name of the key or button. Also read aloud and used when there is no picture or shape.")]
        private string text;
        [SerializeField, Tooltip("Drawn instead of the name, for example the PlayStation face buttons.")]
        private VectorShapeKind shape;
        [SerializeField, Tooltip("Optional picture. Wins over shape and name.")]
        [OptionalReference("Without a picture the prompt shows the text or the drawn shape.")]
        private Texture2D picture;

        public ActionGlyph(HudAction action, string text, VectorShapeKind shape = VectorShapeKind.None, Texture2D picture = null)
        {
            this.action = action;
            this.text = text;
            this.shape = shape;
            this.picture = picture;
        }

        public HudAction Action => action;
        public string Text => text;
        public VectorShapeKind Shape => shape;
        public Texture2D Picture => picture;
    }
}
