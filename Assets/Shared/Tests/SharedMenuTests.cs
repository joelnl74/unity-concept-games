using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ConceptGames.Tests
{
    public class SharedMenuTests : Stage
    {
        [UnityTest]
        public IEnumerator EscapeIsOneStepBack()
        {
            yield return Open("CleanTheFlue");
            yield return Hands.Tap(Key.Enter);
            yield return Hands.Tap(Key.Escape);
            Assert.IsTrue(ConceptServices.Pause.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual("resume", Focused(SharedUi()).name);
            yield return Hands.Tap(Key.DownArrow);
            yield return Hands.Tap(Key.Space);
            Assert.IsTrue(ConceptServices.Settings.IsOpen);
            yield return Hands.Tap(Key.Escape);
            Assert.IsFalse(ConceptServices.Settings.IsOpen);
            Assert.IsTrue(ConceptServices.Pause.IsOpen, "one press, one step");
            Assert.AreEqual("openSettings", Focused(SharedUi()).name);
            yield return Hands.Tap(Key.DownArrow);
            yield return Hands.Tap(Key.Enter);
            Assert.IsTrue(ConceptServices.Pause.IsLogOpen);
            Assert.Greater(SharedUi().Q("logLines").Query(className: "log-line").ToList().Count, 0);
            yield return Hands.Tap(Key.Escape);
            Assert.IsFalse(ConceptServices.Pause.IsLogOpen);
            yield return Hands.Tap(Key.Escape);
            Assert.IsFalse(ConceptServices.Pause.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator EveryMenuWorksWithAController()
        {
            Hands.PlugIn();
            yield return Open("CleanTheFlue");
            yield return Hands.Tap(GamepadButton.South);
            yield return Hands.Tap(GamepadButton.Start);
            Assert.IsTrue(ConceptServices.Pause.IsOpen);
            yield return CheckNoDeadEnds(SharedUi().Q("pause"));
            SharedUi().Q("openSettings").Focus();
            yield return Hands.Tap(GamepadButton.South);
            var settings = SharedUi().Q("settings");
            int at = 0;
            foreach (var item in ItemsOf(settings))        // left and right change the values here
            {
                Assert.AreSame(item, Focused(settings), "row " + at++);
                yield return Hands.Tap(GamepadButton.DpadDown);
            }
            Assert.AreEqual("master", Focused(settings).name);
            yield return Hands.Tap(GamepadButton.East);
            yield return Hands.Tap(GamepadButton.East);
            Assert.IsFalse(ConceptServices.Pause.IsOpen);
            Assert.IsFalse(ConceptRuntime.Paused);
        }

        [UnityTest]
        public IEnumerator PromptsFollowTheDevice()
        {
            Hands.PlugIn();
            yield return Open("CleanTheFlue");
            var input = ConceptServices.Input;
            var hint = Ui().Query<KeyHint>().ToList().First(k => k.Action == "Shortcuts/Talents");
            yield return Hands.Tap(Key.Enter);
            Assert.AreEqual(PromptDevice.KeyboardMouse, input.Device);
            Assert.AreEqual("Tab", hint.Key);
            Assert.AreEqual("LMB", input.LabelOf("Gameplay/Brush"));
            Assert.AreEqual("WASD", input.LabelOf("Gameplay/Pan"));
            Assert.AreEqual("WASD", input.LabelOf("UI/Navigate"));
            Assert.AreEqual("Enter", input.LabelOf("UI/Submit"));
            Assert.AreEqual("Esc", input.LabelOf("UI/Cancel"));
            Assert.AreEqual("", input.LabelOf("Gameplay/ZoomHold"));

            yield return Hands.Hold(new GamepadState { leftStick = new Vector2(0.2f, 0f) });
            Assert.AreEqual(PromptDevice.KeyboardMouse, input.Device, "a stick that drifts is nobody");
            yield return Hands.Hold(new GamepadState { leftStick = Vector2.right });
            Assert.AreEqual(PromptDevice.Xbox, input.Device);
            Assert.AreEqual("Y", hint.Key);
            Assert.AreEqual("LB/RB", input.LabelOf("Gameplay/ZoomHold"));
            Assert.AreEqual("LS", input.LabelOf("UI/Navigate"));
            Assert.AreEqual("A", input.LabelOf("UI/Submit"));
            yield return Hands.Hold(new GamepadState());

            Hands.Counts(new Vector2(5f, 0f));
            yield return Frames(2);
            Assert.AreEqual(PromptDevice.Xbox, input.Device, "a knock against the table is nobody");
            Hands.Counts(new Vector2(60f, 0f));
            yield return Frames(2);
            Assert.AreEqual(PromptDevice.KeyboardMouse, input.Device);

            Hands.Unplug();
            Hands.PlugInPlayStation();
            yield return Hands.Tap(GamepadButton.North);
            Assert.AreEqual(PromptDevice.PlayStation, input.Device);
            Assert.AreEqual("Triangle", hint.Key);
        }

        [UnityTest]
        public IEnumerator AnUnpluggedControllerPausesTheGame()
        {
            Hands.PlugIn();
            yield return Open("CleanTheFlue");
            yield return Hands.Tap(GamepadButton.South);
            Assert.AreEqual(PromptDevice.Xbox, ConceptServices.Input.Device);
            Hands.Unplug();
            yield return Frames(3);
            Assert.IsTrue(ConceptServices.Pause.IsOpen);
            Assert.AreEqual(PromptDevice.KeyboardMouse, ConceptServices.Input.Device);
            StringAssert.Contains("Controller", ConceptServices.Toasts.History[^1].Text);
        }

        [UnityTest]
        public IEnumerator FourToastsAtOnceAndNoneTwice()
        {
            yield return Open("CleanTheFlue");
            yield return Hands.Tap(Key.Enter);
            for (int i = 0; i < 6; i++)
            {
                ConceptServices.Toasts.Show("Toast " + i, ToastKind.Good, 2f);
            }
            ConceptServices.Toasts.Show("Toast 5", ToastKind.Good, 2f);
            Assert.AreEqual(4, ConceptServices.Toasts.Count);
            yield return new WaitForSecondsRealtime(1f);
            var slots = SharedUi().Q("toasts").Children().Where(IsShown).OrderBy(e => e.worldBound.y).Select(e => e.Q<Label>(className: "toast__text").text);
            CollectionAssert.AreEqual(new[] { "Toast 5", "Toast 4", "Toast 3", "Toast 2" }, slots);
            yield return new WaitForSecondsRealtime(2f);
            Assert.AreEqual(0, ConceptServices.Toasts.Count);
        }

        [UnityTest]
        public IEnumerator TheDebugPanelRunsCommands()
        {
            yield return Open("CleanTheFlue");
            yield return Hands.Tap(Key.Enter);
            yield return Hands.Tap(Key.F3);
            Assert.IsTrue(ConceptServices.Debug.IsOpen);
            yield return Frames(10);
            StringAssert.Contains("CLEAN THE FLUE", SharedUi().Q<Label>("debugStatus").text);
            var buttons = SharedUi().Q("debugCommands").Query<Button>().ToList();
            Assert.AreEqual(ConceptRuntime.Current.DebugCommands.Count, buttons.Count);
            yield return Hands.Click(buttons.First(b => b.text == "+100 coins"));
            Assert.AreEqual(100, Object.FindAnyObjectByType<CleanTheFlue.GameBootstrap>().Economy.Coins);
            yield return Hands.Click(SharedUi().Q("speed2"));
            Assert.AreEqual(2f, Time.timeScale);
            yield return Hands.Click(SharedUi().Q("speed1"));
            yield return Hands.Tap(Key.Backquote);
            Assert.IsFalse(ConceptServices.Debug.IsOpen);
        }

        /// <summary>The old event system would switch the input of UI Toolkit off.</summary>
        [UnityTest]
        public IEnumerator NothingOfTheOldUiIsLeft([Values("Hub", "CleanTheFlue", "Rooftops")] string scene)
        {
            yield return Open(scene);
            foreach (var behaviour in Object.FindObjectsByType<Behaviour>(FindObjectsInactive.Include))
            {
                string type = behaviour.GetType().FullName;
                Assert.IsFalse(type.StartsWith("UnityEngine.UI.") || type.StartsWith("UnityEngine.EventSystems.") || type == "UnityEngine.Canvas"
                    || type == "UnityEngine.GUILayer", type + " on " + behaviour.name);
            }
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
        }
    }
}
