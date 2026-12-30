using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ConceptGames;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The real scene with made-up devices. Unity's fixture cuts the Input System off from the machine, so nobody's own mouse
    /// or controller gets into a test, and events arrive with the next frame just like real ones.
    /// </summary>
    public sealed class InputStage
    {
        private readonly InputTestFixture fixture = new();
        private InputActionAsset projectWide;
        // neighbouring keys and buttons share a byte, so two changes in one frame have to be sent as one whole state
        private readonly Dictionary<Keyboard, HashSet<Key>> keysDown = new();
        private readonly Dictionary<UnityEngine.InputSystem.Gamepad, GamepadState> pads = new();

        public SandboxGame Game { get; private set; }
        public OrangutanController Ape => Game.Ape;
        public PlayerInputReader Reader => Game.Ape.Input;
        public LocalPlayerInput Local { get; private set; }

        public IEnumerator Open()
        {
            projectWide = InputSystem.actions;
            fixture.Setup();
            // the Input System drops events from while the Editor was entering Play Mode, and the clock of a test starts at zero
            fixture.currentTime = 100000.0;
            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            yield return null;
            Game = SandboxGame.Instance;
            Local = Object.FindAnyObjectByType<LocalPlayerInput>();
            Reader.Options.StopSaving();
            Reader.Rebinds.StopSaving();
            Reader.Options.Reset();
            Reader.Rebinds.ResetAll();
            CloseMenus();
        }

        public IEnumerator Close()
        {
            Time.captureFramerate = 0;
            CloseMenus();
            ConceptRuntime.SetPaused(false);
            var old = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty" + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(old);
            fixture.TearDown();
            GiveBack(projectWide);
        }

        /// <summary>
        /// Unity's fixture forgets the project-wide actions, and menus in the tests after this one would no longer hear a
        /// thing. The public property cannot be set in Play Mode.
        /// </summary>
        private static void GiveBack(InputActionAsset actions)
        {
            if (InputSystem.actions == null && actions != null)
            {
                var manager = typeof(InputSystem).GetField("s_Manager", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                manager.GetType().GetProperty("actions", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(manager, actions);
            }
        }

        // the menus outlive the scene
        private static void CloseMenus()
        {
            if (ConceptServices.Debug.IsOpen)
            {
                ConceptServices.Debug.Toggle();
            }
            if (ConceptServices.Pause.IsOpen)
            {
                ConceptServices.Pause.Resume();
            }
        }

        /// <summary>The clock of the Input System stands still in a test, so what waits for time to pass needs this.</summary>
        public void PassTime(double seconds) => fixture.currentTime += seconds;

        public void Down(ButtonControl button) => Change(button, 1f);

        public void Up(ButtonControl button) => Change(button, 0f);

        public void Pull(ButtonControl trigger, float to) => Change(trigger, to);

        public void Tilt(StickControl stick, Vector2 to)
        {
            var pad = (UnityEngine.InputSystem.Gamepad)stick.device;
            pads.TryGetValue(pad, out var state);
            if (stick == pad.leftStick)
            {
                state.leftStick = to;
            }
            else
            {
                state.rightStick = to;
            }
            Send(pad, state);
        }

        private void Change(ButtonControl button, float to)
        {
            switch (button.device)
            {
                case Keyboard keyboard:
                    if (!keysDown.TryGetValue(keyboard, out var keys))
                    {
                        keysDown[keyboard] = keys = new HashSet<Key>();
                    }
                    var key = ((KeyControl)button).keyCode;
                    if (to > 0f)
                    {
                        keys.Add(key);
                    }
                    else
                    {
                        keys.Remove(key);
                    }
                    var all = new Key[keys.Count];
                    keys.CopyTo(all);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(all));
                    break;
                case UnityEngine.InputSystem.Gamepad pad:
                    pads.TryGetValue(pad, out var state);
                    if (button == pad.leftTrigger)
                    {
                        state.leftTrigger = to;
                    }
                    else if (button == pad.rightTrigger)
                    {
                        state.rightTrigger = to;
                    }
                    else
                    {
                        state = state.WithButton(NameOf(pad, button), to > 0f);
                    }
                    Send(pad, state);
                    break;
                default:
                    fixture.Set(button, to, queueEventOnly: true);
                    break;
            }
        }

        private void Send(UnityEngine.InputSystem.Gamepad pad, GamepadState state)
        {
            pads[pad] = state;
            InputSystem.QueueStateEvent(pad, state);
        }

        private static GamepadButton NameOf(UnityEngine.InputSystem.Gamepad pad, ButtonControl button)
        {
            foreach (GamepadButton name in System.Enum.GetValues(typeof(GamepadButton)))
            {
                if (pad[name] == button)
                {
                    return name;
                }
            }
            throw new System.ArgumentException(button.path + " is no button of a controller");
        }

        public void Slide(Mouse mouse, Vector2 counts) => fixture.Set(mouse.delta, counts, queueEventOnly: true);

        /// <summary>Down for one frame. Afterwards Current still holds that frame.</summary>
        public IEnumerator Tap(ButtonControl button)
        {
            Down(button);
            yield return null;
            Up(button);
        }

        public static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end)
            {
                yield return null;
            }
        }

        /// <summary>A second player on this machine, as the network code will make one: same assets, own component.</summary>
        public PlayerInputReader AddReader(params InputDevice[] devices)
        {
            var holder = new GameObject("SecondPlayer");
            holder.SetActive(false);
            var reader = holder.AddComponent<PlayerInputReader>();
            foreach (string field in new[] { "actions", "config" })
            {
                var info = typeof(PlayerInputReader).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
                info.SetValue(reader, info.GetValue(Reader));
            }
            reader.AssignDevices(devices);
            reader.Options.StopSaving();
            reader.Rebinds.StopSaving();
            holder.SetActive(true);
            return reader;
        }
    }
}
