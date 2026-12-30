using System;

namespace OrangutanSandbox
{
    /// <summary>
    /// The one place prompts get their keys and buttons from. The input code implements this, or drives
    /// <see cref="ActionLabels"/>, with what is bound and which device this player touched last.
    /// </summary>
    public interface IActionLabels
    {
        PromptDevice Device { get; }

        ActionGlyph GlyphOf(HudAction action);

        /// <summary>The device or a binding changed. Every prompt on screen asks again at once.</summary>
        event Action Changed;
    }
}
