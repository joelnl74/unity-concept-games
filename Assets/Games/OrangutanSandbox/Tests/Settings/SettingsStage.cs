using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ConceptGames;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The real town with made-up devices that both the game and UI Toolkit hear, so a menu is used here the way a player
    /// does: a key goes down, the menu moves. Uses the real Input System, because UI Toolkit has looked up its actions long
    /// before a test starts; the devices of this computer are switched off meanwhile.
    /// </summary>
    public sealed class SettingsStage
    {
        private readonly List<InputDevice> silenced = new();
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode inEditor;
        private object updateMode;
        private Vector2 pointer;

        public SandboxGame Game { get; private set; }
        public VisualElement Menus { get; private set; }
        public VisualElement Hud { get; private set; }
        public Keyboard Keys { get; private set; }
        public Mouse Mouse { get; private set; }
        public UnityEngine.InputSystem.Gamepad Pad { get; private set; }
        public PlayerInputReader Reader => Game.LocalPlayer.Player;
        public ControlsPage Page => Game.Menus.Settings.Controls;
        public VisualElement Focused => UiPress.Focused(Menus);

        // UI Toolkit reads nothing without focus, and an Editor without a window never has it. There is no public switch.
        private static PropertyInfo UpdateMode => typeof(UIDocument).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility")
            .GetProperty("eventSystemUpdateMode", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        /// <summary>Only the devices asked for exist, so nothing can lean on another one. A test scene is given by its path.</summary>
        public IEnumerator Open(bool keyboard, bool mouse, bool pad, string testScene = null)
        {
            background = InputSystem.settings.backgroundBehavior;
            inEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            updateMode = UpdateMode.GetValue(null);
            UpdateMode.SetValue(null, Enum.Parse(UpdateMode.PropertyType, "Always"));
            foreach (var device in InputSystem.devices.ToArray())
            {
                if (device.enabled)
                {
                    InputSystem.DisableDevice(device);
                    silenced.Add(device);
                }
            }
            Keys = keyboard ? InputSystem.AddDevice<Keyboard>() : null;
            Mouse = mouse ? InputSystem.AddDevice<Mouse>() : null;
            if (pad)
            {
                InputSystem.RegisterLayout<RumblePad>();
                Pad = InputSystem.AddDevice<RumblePad>();
            }
            yield return testScene == null ? SceneManager.LoadSceneAsync("OrangutanSandbox")
                : EditorSceneManager.LoadSceneAsyncInPlayMode(testScene, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Game = SandboxGame.Instance;
            Reader.Options.StopSaving();        // the player's own settings stay as they are
            Reader.Rebinds.StopSaving();
            Reader.Options.Reset();
            Reader.Rebinds.ResetAll();
            Game.Options.StopSaving();
            Game.Options.Reset();
            Menus = Game.Menus.GetComponent<UIDocument>().rootVisualElement;
            Hud = Game.Hud.GetComponent<UIDocument>().rootVisualElement;
            PanelShot.Release();                // the pointer only finds panels that are on the screen
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
        }

        public IEnumerator Close()
        {
            PanelShot.Release();
            Time.captureFramerate = 0;
            if (Game != null)
            {
                Game.Menus.Resume();
            }
            ConceptRuntime.SetPaused(false);
            var old = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty" + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(old);
            foreach (var device in new InputDevice[] { Keys, Mouse, Pad })
            {
                if (device != null && device.added)
                {
                    InputSystem.RemoveDevice(device);
                }
            }
            foreach (var device in silenced)
            {
                InputSystem.EnableDevice(device);
            }
            UpdateMode.SetValue(null, updateMode);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = inEditor;
        }

        /// <summary>What the network code gives a player who gets another orangutan: a reader of their own with the same assets.</summary>
        public PlayerInputReader AddReader()
        {
            var holder = new GameObject("OtherOrangutan");
            holder.SetActive(false);
            var reader = holder.AddComponent<PlayerInputReader>();
            foreach (string field in new[] { "actions", "config" })
            {
                var info = typeof(PlayerInputReader).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
                info.SetValue(reader, info.GetValue(Reader));
            }
            reader.Prepare();
            reader.Options.StopSaving();
            reader.Rebinds.StopSaving();
            holder.SetActive(true);
            return reader;
        }

        // ------------------------------------------------------------------ keyboard and controller
        public IEnumerator Key(params Key[] keys)
        {
            foreach (var key in keys)
            {
                InputSystem.QueueStateEvent(Keys, new KeyboardState(key));
                yield return Frames(2);
                InputSystem.QueueStateEvent(Keys, new KeyboardState());
                yield return Frames(2);
            }
        }

        public IEnumerator Press(params GamepadButton[] buttons)
        {
            foreach (var button in buttons)
            {
                InputSystem.QueueStateEvent(Pad, new GamepadState(button));
                yield return Frames(2);
                InputSystem.QueueStateEvent(Pad, new GamepadState());
                yield return Frames(2);
            }
        }

        // ------------------------------------------------------------------ mouse
        /// <summary>The pointer goes to the middle of this, in two steps like a real one.</summary>
        public IEnumerator PointAt(VisualElement e)
        {
            yield return PointAt(e.worldBound.center);
        }

        public IEnumerator PointAt(Vector2 panel)
        {
            var size = Menus.panel.visualTree.worldBound.size;
            var to = new Vector2(panel.x / size.x * Screen.width, (1f - panel.y / size.y) * Screen.height);
            for (int i = 0; i < 2; i++)
            {
                var at = i == 0 ? to + new Vector2(3f, 2f) : to;
                Send(at, false);
                yield return Frames(2);
            }
        }

        public IEnumerator Click(VisualElement e)
        {
            Assert.IsNotNull(e, "Nothing to click");
            yield return PointAt(e);
            yield return Click();
        }

        public IEnumerator Click(MouseButton button = MouseButton.Left)
        {
            Send(pointer, true, button);
            yield return Frames(2);
            Send(pointer, false);
            yield return Frames(2);
        }

        private void Send(Vector2 at, bool isDown, MouseButton button = MouseButton.Left)
        {
            var state = new MouseState { position = at, delta = at - pointer };
            pointer = at;
            InputSystem.QueueStateEvent(Mouse, isDown ? state.WithButton(button) : state);
        }

        // ------------------------------------------------------------------ looking
        public static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++)
            {
                yield return null;
            }
        }

        public static IEnumerator Until(Func<bool> done, float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; !done() && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }
        }

        /// <summary>The page has taken the press and hears again.</summary>
        public IEnumerator Heard() => Until(() => !Page.IsListening && !Page.IsDeaf, 2f);

        public BindingRow Row(string name) => Menus.Q<BindingRow>(name) ?? throw new AssertionException("No row " + name);

        public string KeyOf(string row, int slot = 0) => Row(row).TextAt(slot);
    }
}
