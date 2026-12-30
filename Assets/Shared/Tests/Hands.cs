using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace ConceptGames.Tests
{
    /// <summary>
    /// A made-up keyboard, mouse and controller that go through the real Input System and the real UI Toolkit input, so a test
    /// presses what a player presses. The devices of this machine are switched off meanwhile.
    /// </summary>
    public sealed class Hands : IDisposable
    {
        private readonly List<InputDevice> real = new();
        private readonly InputSettings.BackgroundBehavior background;
        private readonly InputSettings.EditorInputBehaviorInPlayMode inEditor;
        private readonly object updateMode;
        private readonly Keyboard keyboard;
        private readonly Mouse mouse;
        private Vector2 at;
        private MouseState mouseState;

        // UI Toolkit reads nothing without focus, and an Editor without a window never has it. There is no public switch.
        private static PropertyInfo UpdateMode => typeof(UIDocument).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility")
            .GetProperty("eventSystemUpdateMode", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        public Hands()
        {
            background = InputSystem.settings.backgroundBehavior;
            inEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            updateMode = UpdateMode.GetValue(null);
            UpdateMode.SetValue(null, Enum.Parse(UpdateMode.PropertyType, "Always"));
            foreach (var device in InputSystem.devices)
            {
                if (device.enabled)
                {
                    real.Add(device);
                }
            }
            real.ForEach(device => InputSystem.DisableDevice(device));
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        public Gamepad Pad { get; private set; }

        public void Dispose()
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            Unplug();
            real.ForEach(device => InputSystem.EnableDevice(device));
            UpdateMode.SetValue(null, updateMode);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = inEditor;
        }

        public void PlugIn() => Pad = InputSystem.AddDevice<XInputController>();

        public void PlugInPlayStation() => Pad = InputSystem.AddDevice<DualShockGamepad>();

        public void Unplug()
        {
            if (Pad != null)
            {
                InputSystem.RemoveDevice(Pad);
                Pad = null;
            }
        }

        public static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        public IEnumerator Hold(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return Frames(2);
        }

        public IEnumerator Tap(Key key)
        {
            yield return Hold(key);
            yield return Hold();
        }

        public IEnumerator Hold(GamepadState state)
        {
            InputSystem.QueueStateEvent(Pad, state);
            yield return Frames(2);
        }

        public IEnumerator Tap(GamepadButton button)
        {
            yield return Hold(new GamepadState(button));
            yield return Hold(new GamepadState());
        }

        /// <summary>Moves the mouse without counts, as when the pointer is set.</summary>
        public IEnumerator PointAt(Vector2 screen)
        {
            var delta = screen - at;
            at = screen;
            mouseState.position = at;
            mouseState.delta = delta;
            InputSystem.QueueStateEvent(mouse, mouseState);
            mouseState.delta = Vector2.zero;
            yield return Frames(2);
        }

        /// <summary>One report of a mouse with these counts.</summary>
        public void Counts(Vector2 counts)
        {
            mouseState.delta = counts;
            InputSystem.QueueStateEvent(mouse, mouseState);
            mouseState.delta = Vector2.zero;
        }

        public IEnumerator Wheel(float notches)
        {
            mouseState.scroll = new Vector2(0f, notches);
            InputSystem.QueueStateEvent(mouse, mouseState);
            mouseState.scroll = Vector2.zero;
            yield return Frames(2);
        }

        public IEnumerator Press(MouseButton button, bool isDown = true)
        {
            mouseState = mouseState.WithButton(button, isDown);
            InputSystem.QueueStateEvent(mouse, mouseState);
            yield return Frames(2);
        }

        public IEnumerator Click(MouseButton button = MouseButton.Left)
        {
            yield return Press(button);
            yield return Press(button, false);
        }

        public IEnumerator Click(VisualElement element)
        {
            yield return PointAt(ScreenOf(element));
            yield return Click();
        }

        /// <summary>
        /// Where the pointer has to be for the middle of this element. Asks the panel for its scale: without a window, the view
        /// the panel fills can have another size than Screen says.
        /// </summary>
        public static Vector2 ScreenOf(VisualElement element)
        {
            Vector2 origin = RuntimePanelUtils.ScreenToPanel(element.panel, Vector2.zero);
            Vector2 pixel = RuntimePanelUtils.ScreenToPanel(element.panel, Vector2.one) - origin;
            Vector2 at = (element.worldBound.center - origin) / pixel;
            return new Vector2(at.x, Screen.height - at.y);
        }
    }
}
