using System;
using UnityEngine.InputSystem;

namespace OrangutanSandbox
{
    /// <summary>
    /// What the prompts of one player say: follows the device they touched last, what they rebound, and whether they sit in
    /// the cart, where a controller uses another button to blow or throw. Give it to SandboxHud.Labels.
    /// </summary>
    public sealed class PlayerActionLabels : IActionLabels, IDisposable
    {
        private PlayerInputReader reader;
        private bool isDriving;

        public PlayerActionLabels(PlayerInputReader reader)
        {
            Listen(reader);
        }

        public event Action Changed;

        public PromptDevice Device => reader.Device;

        public bool IsDriving
        {
            get => isDriving;
            set
            {
                if (isDriving != value)
                {
                    isDriving = value;
                    Tell();
                }
            }
        }

        public ActionGlyph GlyphOf(HudAction action) => GlyphOf(reader.Actions, action, Device, isDriving);

        /// <summary>Text and picture key for any kind of device, for a page that lists them all.</summary>
        public ControlName NameOf(HudAction action, PromptDevice device) => NameOf(reader.Actions, action, device, isDriving);

        /// <summary>What a prompt shows with these actions, for a menu without a player as well.</summary>
        public static ActionGlyph GlyphOf(InputActionAsset actions, HudAction action, PromptDevice device, bool isDriving = false)
        {
            if (action == HudAction.None)
            {
                return new ActionGlyph(action, "?");      // a key that has not been told yet what it is for
            }
            var name = NameOf(actions, action, device, isDriving);
            return new ActionGlyph(action, name.Text, ShapeOf(name.GlyphKey));
        }

        private static ControlName NameOf(InputActionAsset actions, HudAction action, PromptDevice device, bool isDriving)
        {
            bool isKeyboard = device == PromptDevice.KeyboardMouse;
            if (action == HudAction.Change)
            {
                return new ControlName("\u2190 \u2192", isKeyboard ? "keyboard/leftArrow+rightArrow" : ControlNames.FamilyOf(device) + "/dpad/x");
            }
            if (action == HudAction.NextPage && isKeyboard)
            {
                return new ControlName("Tab", "keyboard/tab");      // UI Toolkit listens to this key by itself
            }
            return ControlNames.Of(actions.FindAction(PathOf(action, isDriving), true), device);
        }

        /// <summary>The first key or button of an action that no prompt of the HUD asks for.</summary>
        public static ActionGlyph GlyphOf(InputAction action, PromptDevice device)
        {
            var name = ControlNames.Of(action, device);
            return new ActionGlyph(HudAction.None, name.Text, ShapeOf(name.GlyphKey));
        }

        /// <summary>One key or button of one action, for the list where the player changes them.</summary>
        public static ActionGlyph GlyphOf(InputAction action, int binding, PromptDevice device)
        {
            var name = ControlNames.OfBinding(action, binding, device);
            return new ActionGlyph(HudAction.None, name.Text, ShapeOf(name.GlyphKey));
        }

        public void Dispose()
        {
            reader.DeviceChanged -= Tell;
            reader.Rebinds.Changed -= Tell;
        }

        /// <summary>The same prompts for another reader: this person plays another orangutan now.</summary>
        public void Follow(PlayerInputReader next)
        {
            Dispose();
            Listen(next);
            Tell();
        }

        private void Listen(PlayerInputReader next)
        {
            reader = next;
            reader.Prepare();
            reader.DeviceChanged += Tell;
            reader.Rebinds.Changed += Tell;
        }

        private void Tell() => Changed?.Invoke();

        private static string PathOf(HudAction action, bool isDriving) => action switch
        {
            HudAction.Move => InputNames.Move,
            HudAction.Look => InputNames.Look,
            HudAction.Traverse => InputNames.Traverse,
            HudAction.Interact => InputNames.Interact,
            HudAction.Use => isDriving ? InputNames.CartUse : InputNames.Use,
            HudAction.Handbrake => InputNames.Handbrake,
            HudAction.CallCart => InputNames.CallCart,
            HudAction.Pause => InputNames.Pause,
            HudAction.Submit => InputNames.Submit,
            HudAction.Back => InputNames.Cancel,
            HudAction.Change => InputNames.Navigate,
            HudAction.NextPage => InputNames.NextPage,
            HudAction.Drop => InputNames.Drop,
            HudAction.Throttle => InputNames.Throttle,
            HudAction.Brake => InputNames.Brake,
            HudAction.Steer => InputNames.Steer,
            HudAction.Aim => InputNames.Aim,
            HudAction.TurnCamera => InputNames.TurnCamera,
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, "No input action belongs to this prompt.")
        };

        /// <summary>PlayStation prints shapes and not letters on these four.</summary>
        private static VectorShapeKind ShapeOf(string glyphKey) => glyphKey switch
        {
            "playstation/buttonSouth" => VectorShapeKind.Cross,
            "playstation/buttonEast" => VectorShapeKind.Ring,
            "playstation/buttonWest" => VectorShapeKind.Square,
            "playstation/buttonNorth" => VectorShapeKind.Triangle,
            _ => VectorShapeKind.None
        };
    }
}
