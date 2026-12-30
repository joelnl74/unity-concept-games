using System.Collections;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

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
            ConceptServices.Pause.Resume();
            InputSystem.AddDevice(pad);
            yield return null;
            yield return stage.Tap(pad.buttonEast);
            Land(20f);
            Assert.IsFalse(pad.IsStill);
            yield return SceneManager.LoadSceneAsync("Hub");
            Assert.IsTrue(pad.IsStill, "Left the scene");
        }
    }
}
