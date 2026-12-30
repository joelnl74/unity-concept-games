using System;
using System.Text;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;

namespace ConceptGames
{
    /// <summary>
    /// Names of keys and buttons as they are printed on the device the player holds. Makes strings, so ask when the device
    /// changes and not every frame.
    /// </summary>
    public static class ControlLabels
    {
        public const string KeyboardScheme = "KeyboardMouse", GamepadScheme = "Gamepad";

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
            { "dpad/up", "D-pad up", "D-pad up", "D-pad up" },
            { "dpad/down", "D-pad down", "D-pad down", "D-pad down" },
        };

        private static readonly string[,] Keys =
        {
            { "leftShift", "Shift" }, { "escape", "Esc" }, { "enter", "Enter" }, { "tab", "Tab" }, { "space", "Space" },
            { "backquote", "`" }, { "delta", "Mouse" }, { "position", "Mouse" }, { "scroll/y", "Wheel" },
            { "leftButton", "LMB" }, { "rightButton", "RMB" }, { "middleButton", "MMB" },
        };

        private static readonly string[] PartOrder = { "up", "left", "down", "right", "negative", "positive" };

        public static PromptDevice FamilyOf(InputDevice device) => device switch
        {
            Keyboard or Pointer => PromptDevice.KeyboardMouse,
            DualShockGamepad => PromptDevice.PlayStation,
            XInputController => PromptDevice.Xbox,
            _ => PromptDevice.Generic
        };

        /// <summary>The first binding of an action on this kind of device: "E", "WASD", "LB/RB". Empty when it has none there.</summary>
        public static string Of(InputAction action, PromptDevice device)
        {
            string scheme = device == PromptDevice.KeyboardMouse ? KeyboardScheme : GamepadScheme;
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings[i].isComposite)
                {
                    if (i + 1 < bindings.Count && IsFor(bindings[i + 1], scheme))
                    {
                        return OfParts(action, i + 1, device);
                    }
                }
                else if (!bindings[i].isPartOfComposite && IsFor(bindings[i], scheme))
                {
                    return OfBinding(action, i, device);
                }
            }
            return "";
        }

        private static bool IsFor(InputBinding binding, string scheme) =>
            binding.groups != null && Array.IndexOf(binding.groups.Split(';'), scheme) >= 0;

        private static string OfBinding(InputAction action, int index, PromptDevice device)
        {
            string path = action.bindings[index].effectivePath;
            bool isKeyboard = device == PromptDevice.KeyboardMouse;
            string control = path.Substring(path.IndexOf('/') + 1);
            // menus are bound to what a button is for, because "confirm" is not the same button on every controller
            control = control switch
            {
                "{Submit}" => isKeyboard ? "enter" : "buttonSouth",
                "{Cancel}" => isKeyboard ? "escape" : "buttonEast",
                _ => control
            };
            string known = isKeyboard ? Find(Keys, control, 1) : Find(Buttons, control, (int)device);
            // the display string knows the player's keyboard: the key called w here says Z on a French one
            return known ?? action.GetBindingDisplayString(index, out _, out _);
        }

        private static string Find(string[,] table, string control, int column)
        {
            for (int i = 0; i < table.GetLength(0); i++)
            {
                if (table[i, 0] == control)
                {
                    return table[i, column];
                }
            }
            return null;
        }

        /// <summary>The parts in one: "WASD", "LB/RB". A direction with two keys shows the first, a whole stick its own name.</summary>
        private static string OfParts(InputAction action, int first, PromptDevice device)
        {
            string stick = Find(Buttons, ParentOf(action.bindings[first].effectivePath), (int)device);
            if (device != PromptDevice.KeyboardMouse && stick != null)
            {
                return stick;
            }
            // people say WASD and not WSAD, whatever the order in the asset
            var text = new StringBuilder();
            bool isShort = device == PromptDevice.KeyboardMouse;
            var bindings = action.bindings;
            int end = first;
            while (end < bindings.Count && bindings[end].isPartOfComposite)
            {
                end++;
            }
            foreach (string part in PartOrder)
            {
                for (int i = first; i < end; i++)
                {
                    if (!string.Equals(bindings[i].name, part, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string name = OfBinding(action, i, device);
                    isShort &= name.Length == 1;
                    text.Append(text.Length > 0 ? "/" : "").Append(name);
                    break;
                }
            }
            return isShort ? text.Replace("/", "").ToString() : text.ToString();
        }

        /// <summary>"leftStick" of "&lt;Gamepad&gt;/leftStick/up".</summary>
        private static string ParentOf(string path)
        {
            int from = path.IndexOf('/') + 1, to = path.LastIndexOf('/');
            return to > from ? path.Substring(from, to - from) : "";
        }
    }
}
