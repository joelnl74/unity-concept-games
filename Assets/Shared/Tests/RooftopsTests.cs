using System.Collections;
using CleanTheFlue.Rooftops;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace ConceptGames.Tests
{
    public class RooftopsTests : Stage
    {
        private RooftopsGame game;

        private float Yaw => Private<float>(game.Player, "yaw");
        private float Pitch => Private<float>(game.Player, "pitch");

        private IEnumerator Load()
        {
            yield return Open("Rooftops");
            game = RooftopsGame.Instance;
        }

        private IEnumerator Start(Key key = Key.Enter)
        {
            yield return Load();
            yield return Hands.Tap(key);
            Assert.AreEqual(RoofPhase.Playing, game.Phase);
            yield return Frames(30);
        }

        /// <summary>Turns the player so that the crosshair is on a point.</summary>
        private IEnumerator LookAt(Vector3 point)
        {
            var to = point - game.Player.Cam.transform.position;
            Set("yaw", Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            Set("pitch", -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg);
            yield return Frames(3);
        }

        private void Set(string field, float value) => typeof(FirstPersonController)
            .GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(game.Player, value);

        /// <summary>
        /// Before: 2.2 degrees for one unit of the axis. The input manager makes 0.1 of a pixel (ProjectSettings/InputManager)
        /// and Unity's own Input System sample gives another 0.5 for Windows, so a count was 0.11 degrees.
        /// </summary>
        [UnityTest]
        public IEnumerator AMouseCountTurnsAsFarAsBefore()
        {
            yield return Start();
            float yaw = Yaw, pitch = Pitch;
            for (int i = 0; i < 10; i++)
            {
                Hands.Counts(new Vector2(20f, -5f));
                yield return null;
            }
            yield return Frames(2);
            TestContext.WriteLine("degrees for one count: " + (Yaw - yaw) / 200f + " to the side, " + (Pitch - pitch) / 50f + " down");
            Assert.AreEqual(2.2f * 0.1f * 0.5f, (Yaw - yaw) / 200f, 0.0001f);
            Assert.AreEqual(2.2f * 0.1f * 0.5f, (Pitch - pitch) / 50f, 0.0001f);
        }

        [UnityTest]
        public IEnumerator WalkRunAndJump()
        {
            yield return Start(Key.Space);
            Assert.IsTrue(game.Player.Grounded, "the space that started the game does not jump");
            var from = game.Player.transform.position;
            yield return Hands.Hold(Key.S);
            yield return Frames(20);
            yield return Hands.Hold();
            float walked = Vector3.Distance(from, game.Player.transform.position);
            Assert.Greater(walked, 0.3f);
            yield return Hands.Hold(Key.W);
            yield return Frames(20);
            yield return Hands.Hold();
            from = game.Player.transform.position;
            yield return Hands.Hold(Key.S, Key.LeftShift);
            yield return Frames(20);
            yield return Hands.Hold();
            Assert.Greater(Vector3.Distance(from, game.Player.transform.position), walked * 1.3f, "shift runs");
            yield return Frames(20);
            float height = game.Player.transform.position.y;
            yield return Hands.Tap(Key.Space);
            yield return Frames(8);
            Assert.Greater(game.Player.transform.position.y, height + 0.3f);
        }

        [UnityTest]
        public IEnumerator SweepSellAndBuyWithKeyboardAndMouse()
        {
            yield return Start();
            var chimney = game.World.Chimneys[0];
            game.Player.Teleport(new Vector3(chimney.Centre.x, RoofGeo.StackTop + 0.1f, 0f) + Vector3.left * 0.6f, 90f);
            yield return Frames(20);
            yield return LookAt(chimney.Centre + Vector3.down * 1.2f);
            Assert.AreEqual("Gameplay/Use", game.Tool.PromptAction, game.Tool.Prompt);
            Assert.AreEqual("LMB", Ui().Q<KeyHint>("prompt").Key);
            yield return Hands.Press(MouseButton.Left);
            Assert.IsTrue(game.Tool.Scrubbing);
            for (int i = 0; i < 400 && game.Economy.Sack <= 0f; i++)
            {
                Hands.Counts(new Vector2(Mathf.Cos(i * 0.2f), Mathf.Sin(i * 0.2f)) * 8f);     // the soot shrinks: go over it, as a hand does
                yield return null;
            }
            yield return Hands.Press(MouseButton.Left, false);
            Assert.IsFalse(game.Tool.Scrubbing);
            Assert.Greater(game.Economy.Sack, 0f);

            Run("Fill sack");
            game.Player.Teleport(game.World.SpawnPoint, game.World.SpawnYaw);
            yield return Frames(20);
            var hopper = game.World.Hopper.position + Vector3.up * 0.4f;
            game.Player.Teleport(new Vector3(hopper.x + 1.3f, game.World.SpawnPoint.y, hopper.z), 0f);
            yield return Frames(10);
            yield return LookAt(hopper);
            Assert.AreEqual("Gameplay/Interact", game.Tool.PromptAction, game.Tool.Prompt);
            yield return Hands.Tap(Key.E);
            Assert.AreEqual(0f, game.Economy.Sack);
            Assert.Greater(game.Economy.Coins, 0);

            Run("+100 coins");
            yield return Hands.Tap(Key.Tab);
            Assert.IsTrue(game.UI.ShopOpen);
            yield return Hands.Tap(Key.Enter);
            Assert.AreEqual(1, game.Upgrades.Level(RoofUpgrade.Brush));
            yield return Hands.Click(Ui().Q("buy3"));
            Assert.AreEqual(1, game.Upgrades.Level(RoofUpgrade.Sack));
            float yaw = Yaw;
            Hands.Counts(new Vector2(50f, 0f));
            yield return Frames(2);
            Assert.AreEqual(yaw, Yaw, "the view stands still in the shop");
            yield return Hands.Tap(Key.Escape);
            Assert.IsFalse(game.UI.ShopOpen);
            Assert.IsFalse(ConceptServices.Pause.IsOpen);
            bool lamp = game.Player.Headlamp.enabled;
            yield return Hands.Tap(Key.F);
            Assert.AreNotEqual(lamp, game.Player.Headlamp.enabled);
        }

        private IEnumerator OnTheRoofWithALicence()
        {
            Run("+5000 coins");
            Run("Max all upgrades");
            Run("Teleport to roof");
            yield return Frames(30);
            yield return LookAt(SootLine.CellPos(Mathf.RoundToInt((RoofGeo.HouseCentre(0) - 1f) / SootLine.Cell), 7));
        }

        [UnityTest]
        public IEnumerator BuildWithKeyboardAndMouse()
        {
            yield return Start();
            yield return OnTheRoofWithALicence();
            yield return Hands.Tap(Key.B);
            Assert.IsTrue(game.Tool.BuildMode);
            yield return Hands.Tap(Key.Digit2);
            Assert.AreEqual(PieceKind.Downpipe, game.Tool.Selected);
            yield return Hands.Tap(Key.Digit1);
            Assert.AreEqual(PieceKind.Chute, game.Tool.Selected);
            yield return Hands.Wheel(-1f);
            Assert.AreEqual(PieceKind.Downpipe, game.Tool.Selected);
            yield return Hands.Wheel(1f);
            yield return Hands.Tap(Key.R);
            Assert.AreEqual(Flow.Right, game.Tool.Dir);
            int chutes = game.Line.Chutes;
            yield return Hands.Click(MouseButton.Left);
            Assert.AreEqual(chutes + 1, game.Line.Chutes, game.Tool.Prompt + " / " + game.Tool.SubPrompt);
            yield return Frames(5);
            StringAssert.Contains("RMB", game.Tool.SubPrompt);
            yield return Hands.Click(MouseButton.Right);
            Assert.AreEqual(chutes, game.Line.Chutes);
            yield return Hands.Tap(Key.Escape);
            Assert.IsFalse(game.Tool.BuildMode);
            Assert.IsFalse(ConceptServices.Pause.IsOpen);
        }

        [UnityTest]
        public IEnumerator ControllerAlone()
        {
            Hands.PlugIn();
            yield return Load();
            yield return CheckNoDeadEnds(Ui().Q("title"));
            Ui().Q("start").Focus();
            yield return Hands.Tap(GamepadButton.South);
            Assert.AreEqual(RoofPhase.Playing, game.Phase);
            yield return Frames(20);
            Assert.IsTrue(game.Player.Grounded);

            float yaw = Yaw;
            float time = Time.time;
            yield return Hands.Hold(new GamepadState { rightStick = Vector2.right });
            yield return Frames(28);
            yield return Hands.Hold(new GamepadState());
            Assert.AreEqual(210f, (Yaw - yaw) / (Time.time - time), 15f, "degrees per second");

            Set("yaw", game.World.SpawnYaw);
            var from = game.Player.transform.position;
            yield return Hands.Hold(new GamepadState { leftStick = Vector2.down });
            yield return Frames(20);
            yield return Hands.Hold(new GamepadState());
            Assert.Greater(Vector3.Distance(from, game.Player.transform.position), 0.3f);
            yield return Hands.Hold(new GamepadState { leftStick = Vector2.up }.WithButton(GamepadButton.LeftStick));
            yield return Hands.Hold(new GamepadState { leftStick = Vector2.up });
            var input = Object.FindAnyObjectByType<RooftopsInput>();
            Assert.IsTrue(input.Running, "goes on after the press");
            yield return Hands.Hold(new GamepadState());
            Assert.IsFalse(input.Running);

            Run("+100 coins");
            yield return Hands.Tap(GamepadButton.North);
            Assert.IsTrue(game.UI.ShopOpen);
            yield return CheckNoDeadEnds(Ui().Q("shop"));
            Ui().Q("buy3").Focus();
            yield return Hands.Tap(GamepadButton.South);
            Assert.AreEqual(1, game.Upgrades.Level(RoofUpgrade.Sack));
            yield return Hands.Tap(GamepadButton.East);
            Assert.IsFalse(game.UI.ShopOpen);

            yield return OnTheRoofWithALicence();
            yield return Hands.Tap(GamepadButton.DpadUp);
            Assert.IsTrue(game.Tool.BuildMode);
            yield return Hands.Tap(GamepadButton.RightShoulder);
            Assert.AreEqual(PieceKind.Downpipe, game.Tool.Selected);
            yield return Hands.Tap(GamepadButton.RightShoulder);
            yield return Hands.Tap(GamepadButton.LeftShoulder);
            Assert.AreEqual(Flow.Right, game.Tool.Dir);
            int chutes = game.Line.Chutes;
            yield return Hands.Hold(new GamepadState { rightTrigger = 1f });
            yield return Hands.Hold(new GamepadState());
            Assert.AreEqual(chutes + 1, game.Line.Chutes, game.Tool.Prompt);
            yield return Hands.Hold(new GamepadState { leftTrigger = 1f });
            yield return Hands.Hold(new GamepadState());
            Assert.AreEqual(chutes, game.Line.Chutes);
            yield return Hands.Tap(GamepadButton.East);
            Assert.IsFalse(game.Tool.BuildMode);
            yield return Hands.Tap(GamepadButton.Start);
            Assert.IsTrue(ConceptServices.Pause.IsOpen);
        }

        [UnityTest]
        public IEnumerator TheEndHasAWayOn()
        {
            Hands.PlugIn();
            yield return Load();
            yield return Hands.Tap(GamepadButton.South);
            Run("Win now");
            yield return Frames(10);
            Assert.IsTrue(game.UI.WinOpen);
            yield return CheckNoDeadEnds(Ui().Q("win"));
            Ui().Q("keep").Focus();
            yield return Hands.Tap(GamepadButton.South);
            Assert.IsFalse(game.UI.WinOpen);
        }
    }
}
