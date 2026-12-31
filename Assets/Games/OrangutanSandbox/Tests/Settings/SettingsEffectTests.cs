using System.Collections;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>What the settings do to the game: the camera, the hints, holding and pressing.</summary>
    public class SettingsEffectTests
    {
        const string Store = "osb.test.options.";
        static readonly string[] Keys = { "mouseX", "mouseY", "stickX", "stickY", "invertMouseX", "invertMouseY", "invertStickX", "invertStickY", "toggleUse", "toggleHandbrake", "rumble", "keepMoving" };

        InputStage stage;
        Keyboard keys;
        Mouse mouse;
        UnityEngine.InputSystem.Gamepad pad;
        VisualElement menus, hud;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new InputStage();
            yield return stage.Open();
            keys = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            pad = InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            menus = stage.Game.Menus.GetComponent<UIDocument>().rootVisualElement;
            hud = stage.Game.Hud.GetComponent<UIDocument>().rootVisualElement;
            Time.captureFramerate = 60;
            yield return InputStage.Until(() => stage.Ape.State == ApeState.Ground, 3f);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Forget();
            return stage.Close();
        }

        static void Forget()
        {
            foreach (string key in Keys) PlayerPrefs.DeleteKey(Store + key);
        }

        IEnumerator InSettings(int page, System.Action change)
        {
            stage.Game.ToggleMenu();
            yield return null;
            yield return null;
            UiPress.Submit(menus.Q("openSettings"));
            stage.Game.Menus.Settings.Open(page);
            change();
            stage.Game.Menus.Resume();
            yield return null;
            yield return null;
        }

        void Step(string row, int by)
        {
            for (int i = 0; i < Mathf.Abs(by); i++) menus.Q<OptionRow>(row).Step(by > 0 ? 1 : -1);
        }

        IEnumerator Turned(System.Action look, System.Action<Vector2> say)
        {
            stage.Game.Cam.Pitch = 5f;
            yield return null;
            float yaw = stage.Game.Cam.Yaw, pitch = stage.Game.Cam.Pitch;
            for (int i = 0; i < 10; i++)
            {
                look();
                yield return null;
            }
            stage.Tilt(pad.rightStick, Vector2.zero);
            yield return null;
            say(new Vector2(Mathf.DeltaAngle(yaw, stage.Game.Cam.Yaw), stage.Game.Cam.Pitch - pitch));
        }

        [UnityTest]
        public IEnumerator HoldToKeepSwingingIsOnAndIsRemembered()
        {
            InputOptions options = stage.Reader.Options;
            Assert.AreEqual(KeepMovingMode.Hold, options.KeepMoving, "On from the start");
            yield return InSettings(3, () =>
            {
                Assert.AreEqual("On", menus.Q<OptionRow>("keepMoving").Value);
                Step("keepMoving", 1);
                Assert.AreEqual("Press on, press off", menus.Q<OptionRow>("keepMoving").Value);
                Step("keepMoving", 1);
                Assert.AreEqual("Off", menus.Q<OptionRow>("keepMoving").Value);
            });
            Assert.IsFalse(stage.Ape.CanKeepMoving);
            new InputOptions(Store).KeepMoving = KeepMovingMode.Toggle;
            InputOptions later = new InputOptions(Store);
            Assert.AreEqual(KeepMovingMode.Toggle, later.KeepMoving, "Remembered");
            later.Reset();
            Assert.AreEqual(KeepMovingMode.Hold, new InputOptions(Store).KeepMoving);
        }

        /// <summary>A real key and a real button, down from the first hold to the last. The menu takes it out of the hand.</summary>
        [UnityTest]
        public IEnumerator AHeldKeySwingsOnUntilTheMenuOpens([Values(true, false)] bool isKey)
        {
            OrangutanController ape = stage.Ape;
            ape.ExternalInput = false;
            Grip[] line = new Grip[6];
            for (int i = 0; i < line.Length; i++)
            {
                GameObject bar = new GameObject("Line " + i);
                bar.transform.SetParent(stage.Game.Level.transform, false);
                bar.transform.position = ClimbStage.Far + new Vector3(0f, 7f, i * 7f);
                line[i] = bar.AddComponent<Grip>();
            }
            stage.Game.Level.Area.enabled = false;      // it would fetch the orangutan back
            stage.Game.Level.Collect();
            stage.Game.Cam.Yaw = 0f;
            ape.HangFrom(line[0]);
            yield return ClimbStage.Wait(0.4f);
            UnityEngine.InputSystem.Controls.ButtonControl button = isKey ? keys.spaceKey : pad.buttonSouth;
            if (isKey) stage.Down(keys.wKey);
            else stage.Tilt(pad.leftStick, Vector2.up);
            stage.Down(button);
            yield return ClimbStage.Until(() => ape.Hold == line[2] && ape.State == ApeState.Swing, 6f);
            Assert.AreEqual(line[2], ape.Hold, ape.State.ToString());
            Assert.IsTrue(ape.SwingsOn);
            stage.Game.ToggleMenu();
            yield return null;
            yield return null;
            stage.Game.Menus.Resume();
            yield return null;
            yield return null;
            Assert.IsFalse(ape.SwingsOn, "It takes a new press after the menu");
            stage.Up(button);
            yield return null;
            for (int i = 0; i < line.Length; i++) Object.Destroy(line[i].gameObject);
        }

        [UnityTest]
        public IEnumerator SpeedAndInvertTurnTheCamera()
        {
            Vector2 mouseBefore = default, mouseAfter = default, stickBefore = default, stickAfter = default;
            System.Action slide = () => stage.Slide(mouse, new Vector2(6f, 3f)), push = () => stage.Tilt(pad.rightStick, new Vector2(0.6f, 0.4f));
            yield return Turned(slide, v => mouseBefore = v);
            yield return Turned(push, v => stickBefore = v);
            yield return InSettings(3, () =>
            {
                Step("mouseSpeedX", 10);
                Assert.AreEqual("200 %", menus.Q<OptionRow>("mouseSpeedX").Value);
                Step("mouseInvert", 1);
            });
            yield return Turned(slide, v => mouseAfter = v);
            Assert.AreEqual(mouseBefore.x * 2f, mouseAfter.x, 0.05f);
            Assert.AreEqual(-mouseBefore.y, mouseAfter.y, 0.05f);
            yield return Turned(push, v => stickAfter = v);
            Assert.AreEqual(stickBefore.x, stickAfter.x, 0.1f, "The mouse setting changes the stick");
            Assert.AreEqual(stickBefore.y, stickAfter.y, 0.1f);
            yield return InSettings(3, () =>
            {
                Step("stickSpeedY", -5);
                Step("stickInvert", 1);
            });
            yield return Turned(push, v => stickAfter = v);
            Assert.AreEqual(stickBefore.y * -0.5f, stickAfter.y, 0.1f);
            yield return Turned(slide, v => mouseAfter = v);
            Assert.AreEqual(-mouseBefore.y, mouseAfter.y, 0.05f, "The stick setting changes the mouse");

            yield return InSettings(3, () => UiPress.Submit(menus.Q("cameraReset")));
            yield return Turned(slide, v => mouseAfter = v);
            Assert.AreEqual(mouseBefore.x, mouseAfter.x, 0.05f);
            Assert.AreEqual(mouseBefore.y, mouseAfter.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator SpeedsHaveSensibleEnds()
        {
            yield return InSettings(3, () =>
            {
                Step("stickSpeedX", -40);
                Assert.AreEqual("20 %", menus.Q<OptionRow>("stickSpeedX").Value);
                Step("stickSpeedX", 60);
                Assert.AreEqual("300 %", menus.Q<OptionRow>("stickSpeedX").Value);
                Step("stickSpeedX", -20);
                Assert.AreEqual("100 %", menus.Q<OptionRow>("stickSpeedX").Value, "100 % cannot be found again");
            });
        }

        [UnityTest]
        public IEnumerator EverythingIsThereAtTheNextStart()
        {
            Forget();
            var options = new InputOptions(Store) { MouseSpeed = new Vector2(1.7f, 0.6f), StickSpeed = new Vector2(2f, 0.4f), InvertMouseY = true, ToggleUse = true, Rumble = 0.45f };
            var next = new InputOptions(Store);
            Assert.AreEqual(new Vector2(1.7f, 0.6f), next.MouseSpeed);
            Assert.AreEqual(new Vector2(2f, 0.4f), next.StickSpeed);
            Assert.IsTrue(next.InvertMouseY && next.ToggleUse && !next.InvertStickY && !next.ToggleHandbrake);
            Assert.AreEqual(0.45f, next.Rumble);
            options.Reset();
            var last = new InputOptions(Store);
            Assert.AreEqual(Vector2.one, last.MouseSpeed);
            Assert.IsFalse(last.InvertMouseY || last.ToggleUse);
            Assert.AreEqual(1f, last.Rumble);
            yield break;
        }

        [UnityTest]
        public IEnumerator HoldingCanBecomePressing()
        {
            yield return InSettings(2, () =>
            {
                Assert.AreEqual("Hold", menus.Q<OptionRow>("holdBrake").Value);
                Step("holdBrake", 1);
                Step("holdUse", 1);
            });
            Assert.IsTrue(stage.Reader.Options.ToggleHandbrake && stage.Reader.Options.ToggleUse);
        }

        // ------------------------------------------------------------------ prompts
        string HintKey => hud.Q<KeyChip>("hintKey").Text;

        [UnityTest]
        public IEnumerator AHintOnTheScreenChangesWithTheKeyAndTheDevice()
        {
            yield return InputStage.Until(() => UiScreen.IsShown(hud.Q("hint")), 2f);
            Assert.AreEqual("WASD", HintKey);
            var move = stage.Reader.Actions.FindAction(InputNames.Move);
            var conflicts = new System.Collections.Generic.List<InputRebindConflict>();
            Assert.IsTrue(stage.Reader.Rebinds.TrySet(move, InputRebinds.FindBinding(move, InputNames.KeyboardMouse, "up"), "<Keyboard>/i", false, conflicts));
            Assert.AreEqual("IASD", HintKey, "Not at once");
            yield return stage.Tap(pad.dpad.up);
            Assert.AreEqual("L stick", HintKey);
            stage.Reader.Rebinds.AreSticksSwapped = true;
            Assert.AreEqual("R stick", HintKey);
            yield return stage.Tap(keys.tKey);
            Assert.AreEqual("IASD", HintKey);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheCartSaysHowToDrive()
        {
            var text = hud.Q<Label>("hintText");
            stage.Ape.ExternalInput = true;
            // the first steps are about walking; done with them
            typeof(SandboxHud).GetField("teaching", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(stage.Game.Hud, null);
            stage.Ape.SitInCart();
            yield return InputStage.Until(() => text.text == "Accelerate", 1f);
            Assert.AreEqual("Accelerate", text.text);
            Assert.AreEqual("W", HintKey);
            yield return stage.Tap(pad.buttonEast);
            Assert.AreEqual("R2", HintKey);
            var throttle = stage.Reader.Actions.FindAction(InputNames.Throttle);
            stage.Reader.Rebinds.TrySet(throttle, InputRebinds.FindBinding(throttle, InputNames.Gamepad), "<Gamepad>/dpad/up", false, new System.Collections.Generic.List<InputRebindConflict>());
            Assert.AreEqual("D-pad up", HintKey);
            for (float end = Time.time + 4f; text.text == "Accelerate" && Time.time < end;)
            {
                stage.Game.Cart.Drive(1f, 0f, false);
                yield return null;
            }
            Assert.AreEqual("Steer", text.text);
            Assert.AreEqual("L stick", HintKey);
            for (float end = Time.time + 5f; text.text == "Steer" && Time.time < end;)
            {
                stage.Game.Cart.Drive(0.6f, 1f, false);
                yield return null;
            }
            Assert.AreEqual("Brake, drive backwards", text.text);
            Assert.AreEqual("L2", HintKey);
            for (float end = Time.time + 5f; stage.Game.Hud.HintShown != null && Time.time < end;)
            {
                stage.Game.Cart.Drive(-1f, 0f, false);
                yield return null;
            }
            Assert.IsNull(stage.Game.Hud.HintShown);
        }

        [UnityTest]
        public IEnumerator EveryPromptHasItsKeyOnEveryDevice()
        {
            foreach (PromptDevice device in System.Enum.GetValues(typeof(PromptDevice)))
            {
                var labels = stage.Local.Labels;
                string W(HudAction a) => labels.NameOf(a, device).Text;
                bool isKeyboard = device == PromptDevice.KeyboardMouse;
                Assert.AreEqual(isKeyboard ? "W" : device == PromptDevice.Xbox ? "RT" : "R2", W(HudAction.Throttle));
                Assert.AreEqual(isKeyboard ? "S" : device == PromptDevice.Xbox ? "LT" : "L2", W(HudAction.Brake));
                Assert.AreEqual(isKeyboard ? "AD" : W(HudAction.Move), W(HudAction.Steer));
            }
            yield break;
        }
    }
}
