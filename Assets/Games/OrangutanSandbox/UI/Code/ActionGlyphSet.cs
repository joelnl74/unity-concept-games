using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The keys or buttons of one kind of device, as the prompts show them before anything is rebound.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Action Glyphs", fileName = "ActionGlyphs")]
    public sealed class ActionGlyphSet : ScriptableObject
    {
        [SerializeField] private PromptDevice device;
        [SerializeField] private ActionGlyph[] glyphs = new ActionGlyph[0];

        public PromptDevice Device => device;
        public IReadOnlyList<ActionGlyph> Glyphs => glyphs;

        public bool TryGet(HudAction action, out ActionGlyph glyph)
        {
            for (int i = 0; i < glyphs.Length; i++)
            {
                if (glyphs[i].Action == action)
                {
                    glyph = glyphs[i];
                    return true;
                }
            }
            glyph = default;
            return false;
        }
    }
}
