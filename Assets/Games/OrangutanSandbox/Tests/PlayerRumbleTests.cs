using System.Collections;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    public class PlayerRumbleTests
    {
        InputStage stage;
        PlayerRumble rumble;
        RumblePad pad;
        Keyboard keys;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new InputStage();
            yield return stage.Open();
            stage.Ape.ExternalInput = true;
            InputSystem.RegisterLayout<RumblePad>();
            keys = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<RumblePad>();
            rumble = Object.FindAnyObjectByType<PlayerRumble>();
            yield return InputStage.Until(() => stage.Ape.State == ApeState.Ground, 3f);
            yield return stage.Tap(pad.buttonEast);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Close() => stage.Close();

        void Grab() => stage.Game.Feedback.Grab(stage.Ape.Centre, Vector3.right * 12f, false);

        void Land(float speed) => stage.Game.Feedback.HardLanding(stage.Ape.transform.position, speed, false);

        [UnityTest]
        public IEnumerator GrabbingLandingAndBumpingAreFelt()
        {
            Assert.IsTrue(pad.IsStill);
            Grab();
            Assert.AreEqual(0.35f, pad.High, 0.001f);
            Assert.AreEqual(0.1f, pad.Low, 0.001f);
            Land(20f);
            Assert.AreEqual(0.75f, pad.Low, 0.001f, "The stronger one wins");
            yield return InputStage.Until(() => !rumble.IsRunning, 1f);
            Assert.IsTrue(pad.IsStill, "It never stops");
            Land(8f);
            Assert.Less(pad.Low, 0.4f, "A small landing is as strong as a big one");
            yield return InputStage.Until(() => !rumble.IsRunning, 1f);
            stage.Reader.Options.Rumble = 0.5f;
            Land(20f);
            Assert.AreEqual(0.375f, pad.Low, 0.001f);
            yield return InputStage.Until(() => !rumble.IsRunning, 1f);
            stage.Reader.Options.Rumble = 0f;
            int calls = pad.Calls;
            Land(20f);
            Assert.AreEqual(calls, pad.Calls, "Off is off");
        }

        [UnityTest]
        public IEnumerator ComingDownOnTheFeetIsFelt()
        {
            stage.Game.OnApeLanded(2f);
            Assert.IsTrue(pad.IsStill, "A step off a kerb");
            stage.Game.OnApeLanded(7f);
            Assert.IsFalse(pad.IsStill);
            Assert.Less(pad.Low, 0.25f, "Stronger than a hard landing");
            yield return InputStage.Until(() => !rumble.IsRunning, 1f);

            // and in the game: a fall of two metres
            stage.Ape.Teleport(stage.Ape.transform.position + Vector3.up * 2f);
            int calls = pad.Calls;
            yield return InputStage.Until(() => pad.Calls > calls, 3f);
            Assert.Greater(pad.Calls, calls, "Falling onto the street is not felt");
        }

        [UnityTest]
        public IEnumerator TheStuntIsFeltMoreThanGettingIn()
        {
            stage.Game.Feedback.CartLanding(false);
            float plain = pad.Low;
            Assert.Greater(plain, 0f);
            yield return InputStage.Until(() => !rumble.IsRunning, 1f);
            stage.Game.Feedback.CartLanding(true);
            Assert.Greater(pad.Low, plain + 0.1f);
            yield return InputStage.Until(() => !rumble.IsRunning, 1f);
            stage.Game.Feedback.CartImpact(stage.Game.Cart.transform.position, Vector3.zero, 12f, false);
            Assert.IsTrue(pad.IsStill, "An empty cart bumped into something");
            stage.Game.Feedback.CartImpact(stage.Game.Cart.transform.position, Vector3.zero, 12f, true);
            Assert.AreEqual(0.7f, pad.Low, 0.001f);
        }

        [UnityTest]
        public IEnumerator WithTwoPlayersTheMenuStopsItToo()
        {
            stage.Game.Menus.StopsTime = false;
            Land(20f);
            Assert.IsFalse(pad.IsStill);
            stage.Game.ToggleMenu();
            yield return null;
            yield return null;
            Assert.IsFalse(ConceptRuntime.Paused);
            Assert.IsTrue(pad.IsStill, "It goes on under the menu");
            Land(20f);
            Assert.IsTrue(pad.IsStill, "Starts under the menu");
            stage.Game.Menus.Resume();
            yield return null;
            yield return null;
            Land(20f);
            Assert.IsFalse(pad.IsStill);
            rumble.SendMessage("OnApplicationQuit");
            Assert.IsTrue(pad.IsStill, "The window is closed");
        }

        [UnityTest]
        public IEnumerator OffLowAndFullInTheSettings()
        {
            var options = stage.Reader.Options;
            stage.Game.ToggleMenu();
            yield return null;
            yield return null;
            stage.Game.Menus.Settings.Open(4);
            var row = stage.Game.Menus.GetComponent<UIDocument>().rootVisualElement.Q<OptionRow>("vibration");
            Assert.AreEqual("Full", row.Value);
            row.Step(1);
            Assert.AreEqual("Off", row.Value);
            Assert.AreEqual(0f, options.Rumble);
            Assert.IsTrue(pad.IsStill);
            row.Step(1);
            Assert.AreEqual("Low", row.Value);
            Assert.AreEqual(rumble.Config.LowStrength, options.Rumble);
            float low = pad.Low;
            Assert.Greater(low, 0f, "No sample of the new strength");
            row.Step(1);
            Assert.AreEqual("Full", row.Value);
            Assert.Greater(pad.Low, low);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(pad.IsStill, "The sample never stops, because the game is paused");
        }

        [UnityTest]
        public IEnumerator NothingWhileTheKeyboardIsInUse()
        {
            yield return stage.Tap(keys.wKey);
            Land(20f);
            Assert.IsTrue(pad.IsStill);
        }

        [UnityTest]
        public IEnumerator ItStopsAtOnceWhenItHasTo()
        {
            Land(20f);
            Assert.IsFalse(pad.IsStill);
            ConceptServices.Pause.Toggle();
            Assert.IsTrue(pad.IsStill, "Paused");
            Land(20f);
            Assert.IsTrue(pad.IsStill, "Starts during a pause");
            ConceptServices.Pause.Resume();
            yield return null;

            Land(20f);
            Assert.IsFalse(pad.IsStill);
            rumble.SendMessage("OnApplicationFocus", false);
            Assert.IsTrue(pad.IsStill, "Out of focus");

            Land(20f);
            Assert.IsFalse(pad.IsStill);
            yield return stage.Tap(keys.wKey);
            Assert.IsTrue(pad.IsStill, "Changed to the keyboard");

            yield return stage.Tap(pad.buttonEast);
            Land(20f);
            Assert.IsFalse(pad.IsStill);
            InputSystem.RemoveDevice(pad);
            yield return null;
            Assert.IsFalse(rumble.IsRunning, "Unplugged");
            stage.Game.Menus.Resume();      // losing the controller opened the menu of the game
            InputSystem.AddDevice(pad);
            yield return null;
            yield return stage.Tap(pad.buttonEast);
            Land(20f);
            Assert.IsTrue(rumble.IsRunning && !pad.IsStill);
            yield return SceneManager.LoadSceneAsync("Hub");
            Assert.IsTrue(pad.IsStill, "Left the scene");
        }
    }
}
