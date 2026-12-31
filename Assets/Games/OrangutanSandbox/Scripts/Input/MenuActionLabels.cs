using System;
using ConceptGames;
using UnityEngine.InputSystem;

namespace OrangutanSandbox
{
    /// <summary>
    /// What the prompts say in a menu without a player, such as the first screen: the standard buttons of the project-wide
    /// actions, for the device that was touched last.
    /// </summary>
    public sealed class MenuActionLabels : IActionLabels, IDisposable
    {
        private readonly ConceptInput input;

        public MenuActionLabels(ConceptInput input)
        {
            this.input = input;
            input.DeviceChanged += Tell;
        }

        public event Action Changed;

        public PromptDevice Device => input.LastDevice != null ? PromptDevices.Of(input.LastDevice) : PromptDevice.KeyboardMouse;

        public ActionGlyph GlyphOf(HudAction action) => PlayerActionLabels.GlyphOf(InputSystem.actions, action, Device);

        public void Dispose() => input.DeviceChanged -= Tell;

        private void Tell() => Changed?.Invoke();
    }
}
