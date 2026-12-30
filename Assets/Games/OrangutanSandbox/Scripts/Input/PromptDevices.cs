using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;

namespace OrangutanSandbox
{
    /// <summary>Finds out whose button names a device uses.</summary>
    public static class PromptDevices
    {
        public static PromptDevice Of(InputDevice device) => device switch
        {
            Keyboard or Pointer => PromptDevice.KeyboardMouse,
            DualShockGamepad => PromptDevice.PlayStation,
            XInputController => PromptDevice.Xbox,
            _ => PromptDevice.Generic
        };

        /// <summary>The control scheme whose bindings count on this kind of device.</summary>
        public static string SchemeOf(PromptDevice device) => device == PromptDevice.KeyboardMouse ? InputNames.KeyboardMouse : InputNames.Gamepad;
    }
}
