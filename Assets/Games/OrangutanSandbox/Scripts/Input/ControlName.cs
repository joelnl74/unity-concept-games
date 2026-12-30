namespace OrangutanSandbox
{
    /// <summary>How a prompt can show one key or button.</summary>
    public readonly struct ControlName
    {
        public ControlName(string text, string glyphKey)
        {
            Text = text;
            GlyphKey = glyphKey;
        }

        /// <summary>Short, as printed on the device: "Space", "RT", "Cross".</summary>
        public string Text { get; }

        /// <summary>Family and control, for looking up a picture: "xbox/rightTrigger", "keyboard/space".</summary>
        public string GlyphKey { get; }
    }
}
