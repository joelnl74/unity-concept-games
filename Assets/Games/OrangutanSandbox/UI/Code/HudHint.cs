using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One thing a new player is told, with its key. It goes away once they have done it.</summary>
    [Serializable]
    public struct HudHint
    {
        [SerializeField] private HudAction action;
        [SerializeField] private string text;

        public HudHint(HudAction action, string text)
        {
            this.action = action;
            this.text = text;
        }

        public HudAction Action => action;
        public string Text => text;
    }
}
