using System;
using System.Text;
using UnityEngine.InputSystem;

namespace OrangutanSandbox
{
    /// <summary>
    /// Names of keys and buttons as they are printed on the device the player holds. Makes strings, so ask when a device or
    /// binding changes and not every frame.
    /// </summary>
    public static class ControlNames
    {
        private const string Unbound = "none";

        // control, Xbox, PlayStation, any other controller
        private static readonly string[,] Buttons =
        {
            { "buttonSouth", "A", "Cross", "A" },
            { "buttonEast", "B", "Circle", "B" },
            { "buttonWest", "X", "Square", "X" },
            { "buttonNorth", "Y", "Triangle", "Y" },
            { "leftShoulder", "LB", "L1", "L1" },
            { "rightShoulder", "RB", "R1", "R1" },
            { "leftTrigger", "LT", "L2", "L2" },
            { "rightTrigger", "RT", "R2", "R2" },
            { "leftStick", "LS", "L", "L stick" },
            { "rightStick", "RS", "R", "R stick" },
            { "leftStickPress", "LS press", "L3", "L3" },
            { "rightStickPress", "RS press", "R3", "R3" },
            { "start", "Menu", "Options", "Start" },
            { "select", "View", "Create", "Select" },
            { "dpad", "D-pad", "D-pad", "D-pad" },
            { "dpad/up", "D-pad up", "D-pad up", "D-pad up" },
            { "dpad/down", "D-pad down", "D-pad down", "D-pad down" },
            { "dpad/left", "D-pad left", "D-pad left", "D-pad left" },
            { "dpad/right", "D-pad right", "D-pad right", "D-pad right" },
        };

        // the package's own names for these are long
        private static readonly string[,] Keys =
        {
            { "leftCtrl", "Ctrl" }, { "rightCtrl", "Right Ctrl" }, { "leftShift", "Shift" }, { "rightShift", "Right Shift" },
            { "leftAlt", "Alt" }, { "rightAlt", "Right Alt" }, { "escape", "Esc" }, { "enter", "Enter" }, { "pageUp", "Page up" }, { "pageDown", "Page down" },
            { "upArrow", "Up" }, { "downArrow", "Down" }, { "leftArrow", "Left" }, { "rightArrow", "Right" },
            { "delta", "Mouse" }, { "leftButton", "LMB" }, { "rightButton", "RMB" }, { "middleButton", "MMB" },
        };

        private static readonly string[] DirectionOrder = { "up", "left", "down", "right" };
        private static readonly string[] Families = { "keyboard", "xbox", "playstation", "generic" };

        public static string FamilyOf(PromptDevice device) => Families[(int)device];

        /// <summary>The first binding of an action on this kind of device. Four keys that make a direction come as one: "WASD".</summary>
        public static ControlName Of(InputAction action, PromptDevice device)
        {
            string scheme = PromptDevices.SchemeOf(device);
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings[i].isComposite)
                {
                    if (i + 1 < bindings.Count && InputRebinds.IsFor(bindings[i + 1], scheme))
                    {
                        return OfParts(action, i + 1, device);
                    }
                }
                else if (!bindings[i].isPartOfComposite && InputRebinds.IsFor(bindings[i], scheme))
                {
                    return OfBinding(action, i, device);
                }
            }
            return new ControlName(Unbound, Families[(int)device] + "/none");
        }

        public static ControlName OfBinding(InputAction action, int index, PromptDevice device)
        {
            string path = action.bindings[index].effectivePath;
            if (string.IsNullOrEmpty(path))
            {
                return new ControlName(Unbound, Families[(int)device] + "/none");
            }
            string control = ControlPart(path);
            if (control.StartsWith("{", StringComparison.Ordinal))
            {
                control = OfUsage(control, device);
            }
            string key = (path.StartsWith("<Mouse>", StringComparison.Ordinal) ? "mouse" : Families[(int)device]) + "/" + control;
            if (device == PromptDevice.KeyboardMouse)
            {
                for (int i = 0; i < Keys.GetLength(0); i++)
                {
                    if (Keys[i, 0] == control)
                    {
                        return new ControlName(Keys[i, 1], key);
                    }
                }
                // knows the player's keyboard: the key called w here says Z on a French one
                return new ControlName(action.GetBindingDisplayString(index, out _, out _), key);
            }
            for (int i = 0; i < Buttons.GetLength(0); i++)
            {
                if (Buttons[i, 0] == control)
                {
                    return new ControlName(Buttons[i, (int)device], key);
                }
            }
            return new ControlName(InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice), key);
        }

        private static ControlName OfParts(InputAction action, int first, PromptDevice device)
        {
            var text = new StringBuilder();
            var key = new StringBuilder(Families[(int)device]).Append('/');
            bool isShort = true;
            var bindings = action.bindings;
            for (int n = 0; first + n < bindings.Count && bindings[first + n].isPartOfComposite; n++)
            {
                var part = OfBinding(action, PartAt(action, first, n), device);
                isShort &= part.Text.Length == 1;
                text.Append(n > 0 ? "/" : "").Append(part.Text);
                key.Append(n > 0 ? "+" : "").Append(part.GlyphKey, part.GlyphKey.IndexOf('/') + 1, part.GlyphKey.Length - part.GlyphKey.IndexOf('/') - 1);
            }
            string name = text.ToString();
            return new ControlName(isShort ? name.Replace("/", "") : name, key.ToString());
        }

        /// <summary>The n-th part to name. People say WASD and not WSAD, whatever the order in the asset.</summary>
        private static int PartAt(InputAction action, int first, int n)
        {
            if (n < DirectionOrder.Length)
            {
                var bindings = action.bindings;
                for (int i = first; i < bindings.Count && bindings[i].isPartOfComposite; i++)
                {
                    if (string.Equals(bindings[i].name, DirectionOrder[n], StringComparison.OrdinalIgnoreCase))
                    {
                        return i;
                    }
                }
            }
            return first + n;
        }

        private static string ControlPart(string path)
        {
            int slash = path.IndexOf('/');
            return slash < 0 ? path : path.Substring(slash + 1);
        }

        /// <summary>Menus are bound to what a button is for, because "confirm" is not the same button on every controller.</summary>
        private static string OfUsage(string usage, PromptDevice device)
        {
            bool isKeyboard = device == PromptDevice.KeyboardMouse;
            return usage switch
            {
                "{Submit}" => isKeyboard ? "enter" : "buttonSouth",
                "{Cancel}" => isKeyboard ? "escape" : "buttonEast",
                _ => usage
            };
        }
    }
}
