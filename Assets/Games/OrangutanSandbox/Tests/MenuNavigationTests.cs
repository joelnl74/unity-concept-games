using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// UI Toolkit listens to the UI map of our own actions, because they are the project-wide ones. Two plain buttons on a
    /// panel of their own: the menus themselves are tested where they are made. Works with the real Input System and not the
    /// fixture, because UI Toolkit has looked up its actions long before a test starts.
    /// </summary>
    public class MenuNavigationTests
    {
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode inEditor;
        InputDevice device;
        EventSystem old;
        GameObject holder;
        PanelSettings panel;
        Button first, second;
        int submits, cancels;
        object updateMode;

        // UI Toolkit reads nothing without focus, and an Editor without a window never has it. There is no public switch.
        static PropertyInfo UpdateMode => typeof(UIDocument).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility")
            .GetProperty("eventSystemUpdateMode", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        [UnitySetUp]
        public IEnumerator Open()
        {
            Assert.IsNotNull(InputSystem.actions, "The game has no project-wide actions");
            Assert.AreEqual("OrangutanActions", InputSystem.actions.name);
            background = InputSystem.settings.backgroundBehavior;
            inEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;     // an Editor without a window has none
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            updateMode = UpdateMode.GetValue(null);
            UpdateMode.SetValue(null, Enum.Parse(UpdateMode.PropertyType, "Always"));
            SceneManager.SetActiveScene(SceneManager.CreateScene("Menu" + Time.frameCount));
            yield return LeaveTheTown();
            old = EventSystem.current;
            if (old != null) old.gameObject.SetActive(false);    // it would keep UI Toolkit from reading devices itself
            LogAssert.ignoreFailingMessages = true;     // a panel without a theme says so
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            holder = new GameObject("Panel");
            holder.SetActive(false);
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = panel;
            holder.SetActive(true);
            first = new Button { text = "Resume" };
            second = new Button { text = "Settings" };
            foreach (var b in new[] { first, second })
            {
                b.style.width = 200f;
                b.style.height = 40f;
                b.RegisterCallback<NavigationSubmitEvent>(_ => submits++);
                document.rootVisualElement.Add(b);
            }
            document.rootVisualElement.RegisterCallback<NavigationCancelEvent>(_ => cancels++, TrickleDown.TrickleDown);
            submits = cancels = 0;
            yield return null;
            // after a long run the panel of the test before can still be closing, and takes the focus along with it
            float until = Time.realtimeSinceStartup + 5f;       // sixty empty frames can be over in a hundredth of a second
            while (Time.realtimeSinceStartup < until && first.focusController.focusedElement != first)
            {
                first.Focus();
                yield return null;
            }
            yield return null;
            Assert.AreSame(first, first.focusController.focusedElement, "focus before the first key");
        }

        /// <summary>
        /// An earlier test may have left a town running. It is a whole game with a menu of its own: when a controller is
        /// removed it pauses, opens that menu and takes the focus back from the buttons here.
        /// </summary>
        static IEnumerator LeaveTheTown()
        {
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.name.StartsWith("InitTestScene")) continue;     // the test runner lives in it: without it a run never ends
                if (scene.buildIndex >= 0) yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (device != null) InputSystem.RemoveDevice(device);
            UnityEngine.Object.Destroy(holder);
            UnityEngine.Object.Destroy(panel);
            if (old != null) old.gameObject.SetActive(true);
            UpdateMode.SetValue(null, updateMode);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = inEditor;
            yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        IEnumerator Press<T>(T down, T up) where T : struct, IInputStateTypeInfo
        {
            InputSystem.QueueStateEvent(device, down);
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(device, up);
            yield return null;
            yield return null;
        }

        IEnumerator Pad(GamepadButton button) => Press(new GamepadState(button), new GamepadState());

        IEnumerator Key(Key key) => Press(new KeyboardState(key), new KeyboardState());

        void Check(VisualElement focused, int submitted, int cancelled, string what)
        {
            Assert.AreSame(focused, first.focusController.focusedElement, "focus after " + what);
            Assert.AreEqual(submitted, submits, "confirmed after " + what);
            Assert.AreEqual(cancelled, cancels, "cancelled after " + what);
        }

        [UnityTest]
        public IEnumerator WithAController()
        {
            device = InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            yield return null;
            Check(first, 0, 0, "opening");
            yield return Pad(GamepadButton.DpadDown);
            Check(second, 0, 0, "down");
            yield return Pad(GamepadButton.DpadUp);
            Check(first, 0, 0, "up");
            yield return Press(new GamepadState { leftStick = Vector2.down }, new GamepadState());
            Check(second, 0, 0, "stick down");
            yield return Pad(GamepadButton.South);
            Check(second, 1, 0, "A");
            yield return Pad(GamepadButton.East);
            Check(second, 1, 1, "B");
        }

        [UnityTest]
        public IEnumerator WithTheKeyboard()
        {
            device = InputSystem.AddDevice<Keyboard>();
            yield return null;
            yield return Key(UnityEngine.InputSystem.Key.DownArrow);
            Check(second, 0, 0, "down");
            yield return Key(UnityEngine.InputSystem.Key.W);
            Check(first, 0, 0, "W");
            yield return Key(UnityEngine.InputSystem.Key.Enter);
            Check(first, 1, 0, "Enter");
            yield return Key(UnityEngine.InputSystem.Key.Space);     // not in Unity's standard set: shows that ours is used
            Check(first, 2, 0, "Space");
            yield return Key(UnityEngine.InputSystem.Key.Escape);
            Check(first, 2, 1, "Escape");
            yield return Key(UnityEngine.InputSystem.Key.Tab);
            Check(second, 2, 1, "Tab");
        }
    }
}
