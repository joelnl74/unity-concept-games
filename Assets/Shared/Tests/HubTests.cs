using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ConceptGames.Tests
{
    public class HubTests : Stage
    {
        private static string Shown => Ui().Q<Label>("detailTitle").text;

        [UnityTest]
        public IEnumerator KeyboardAloneIsEnough()
        {
            yield return Open("Hub");
            Assert.AreEqual("Card_clean-the-flue", Focused(Ui()).name);
            yield return Hands.Tap(Key.DownArrow);
            Assert.AreEqual("Clean The Flue: Rooftops", Shown);
            yield return Hands.Tap(Key.D);
            Assert.AreEqual("play", Focused(Ui()).name);
            yield return Hands.Tap(Key.A);
            Assert.AreEqual("Card_rooftops", Focused(Ui()).name);
            yield return Hands.Tap(Key.DownArrow);
            yield return Hands.Tap(Key.DownArrow);
            Assert.AreEqual("openSettings", Focused(Ui()).name);
            yield return Hands.Tap(Key.Enter);
            Assert.IsTrue(ConceptServices.Settings.IsOpen);
            yield return Hands.Tap(Key.Escape);
            Assert.IsFalse(ConceptServices.Settings.IsOpen);
            Assert.AreEqual("openSettings", Focused(Ui()).name, "the focus comes back");
            yield return Hands.Tap(Key.UpArrow);
            yield return Hands.Tap(Key.UpArrow);
            yield return Hands.Tap(Key.Enter);
            yield return Frames(10);
            Assert.AreEqual("Rooftops", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator ControllerAloneIsEnough()
        {
            Hands.PlugIn();
            yield return Open("Hub");
            yield return CheckNoDeadEnds(Ui().Q("hub"));
            ItemsOf(Ui().Q("hub"))[0].Focus();
            yield return Hands.Tap(GamepadButton.DpadUp);
            Assert.AreEqual("openSettings", Focused(Ui()).name);
            yield return Hands.Tap(GamepadButton.DpadDown);
            Assert.AreEqual("Clean The Flue", Shown);
            StringAssert.Contains("Left stick", Ui().Q<Label>("detailControls").text);
            yield return Hands.Tap(GamepadButton.South);
            yield return Frames(10);
            Assert.AreEqual("CleanTheFlue", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator AClickChoosesAndPlayStarts()
        {
            yield return Open("Hub");
            yield return Hands.Click(Ui().Q("Card_rooftops"));
            Assert.AreEqual("Clean The Flue: Rooftops", Shown);
            Assert.AreEqual("Hub", SceneManager.GetActiveScene().name);
            yield return Hands.PointAt(Hands.ScreenOf(Ui().Q("Card_orangutan-sandbox")));
            Assert.AreEqual("Clean The Flue: Rooftops", Shown, "passing over a card must not choose it");
            yield return Hands.Click(Ui().Q("play"));
            yield return Frames(10);
            Assert.AreEqual("Rooftops", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator SettingsChangeAndStay()
        {
            Hands.PlugIn();
            yield return Open("Hub");
            ConceptSettings.Master = 0.5f;
            ConceptServices.Settings.Open(null);
            yield return Frames(3);
            var screen = SharedUi().Q("settings");
            Assert.AreEqual("master", Focused(screen).name);
            yield return Hands.Tap(GamepadButton.DpadRight);
            Assert.AreEqual(0.55f, ConceptSettings.Master, 0.001f);
            Assert.AreEqual(0.55f, PlayerPrefs.GetFloat("concept.master"), 0.001f, "the old key");
            yield return Hands.Tap(Key.LeftArrow);
            yield return Hands.Tap(Key.LeftArrow);
            Assert.AreEqual(0.45f, ConceptSettings.Master, 0.001f);
            Assert.AreEqual("45 %", screen.Q<SettingRow>("master").Value);
            bool shake = ConceptSettings.ScreenShake;
            yield return Hands.Click(screen.Q("shake"));
            Assert.AreNotEqual(shake, ConceptSettings.ScreenShake);
            yield return Hands.Tap(GamepadButton.East);
            Assert.IsFalse(ConceptServices.Settings.IsOpen);
        }
    }
}
