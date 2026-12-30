using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Prompt labels of one player, from the authored glyph sets. Starts with keyboard and mouse. The input code calls
    /// <see cref="Use"/> when the player touches another device and <see cref="Rebind"/> when a binding changes.
    /// </summary>
    public sealed class ActionLabels : MonoBehaviour, IActionLabels
    {
        [SerializeField, Tooltip("One set for each kind of device. The first one is used at the start.")]
        private ActionGlyphSet[] sets = new ActionGlyphSet[0];

        private readonly Dictionary<(PromptDevice, HudAction), ActionGlyph> rebound = new();
        private ActionGlyphSet current;

        public event Action Changed;

        public PromptDevice Device => Current.Device;

        private ActionGlyphSet Current => current != null ? current : current = sets[0];

        public ActionGlyph GlyphOf(HudAction action)
        {
            if (rebound.TryGetValue((Device, action), out var own))
            {
                return own;
            }
            return Current.TryGet(action, out var glyph) ? glyph : new ActionGlyph(action, "?");
        }

        public void Use(PromptDevice device)
        {
            if (Device == device)
            {
                return;
            }
            foreach (var set in sets)
            {
                if (set.Device == device)
                {
                    current = set;
                    Changed?.Invoke();
                    return;
                }
            }
            Debug.LogError("ActionLabels on " + name + " has no glyph set for " + device + ". Add one to its Sets field.", this);
        }

        public void Rebind(PromptDevice device, ActionGlyph glyph)
        {
            rebound[(device, glyph.Action)] = glyph;
            Changed?.Invoke();
        }

        public void ClearRebinds()
        {
            rebound.Clear();
            Changed?.Invoke();
        }
    }
}
