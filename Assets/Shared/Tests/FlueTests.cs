using System.Collections;
using System.Linq;
using CleanTheFlue;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace ConceptGames.Tests
{
    public class FlueTests : Stage
    {
        private GameBootstrap game;

        private IEnumerator Load()
        {
            yield return Open("CleanTheFlue");
            game = Object.FindAnyObjectByType<GameBootstrap>();
        }

        /// <summary>A place on the screen with soot behind it.</summary>
        private Vector2 OnSoot() => game.Rig.Cam.WorldToScreenPoint(new Vector3(0f, game.Column.TopSootHeight() - 0.5f, game.Column.WorkPlaneZ));

        private Vector2 FocusTarget => Private<Vector2>(game.Rig, "focusTarget");
        private float DistanceTarget => Private<float>(game.Rig, "distanceTarget");

        [UnityTest]
        public IEnumerator KeyboardAndMouse()
        {
            yield return Load();
            yield return Hands.Tap(Key.E);
            Assert.AreEqual(GamePhase.Title, game.Phase);
            yield return Hands.Tap(Key.Space);
            Assert.AreEqual(GamePhase.Playing, game.Phase);
            yield return Frames(150);

            yield return Hands.PointAt(OnSoot());
            Assert.IsTrue(game.Brush.OverWork, "the brush follows the mouse");
            yield return Hands.Press(MouseButton.Left);
            yield return Frames(90);
            yield return Hands.Press(MouseButton.Left, false);
            Assert.Greater(game.Economy.SackAmount, 0f, "scrubbed");
            float amount = game.Economy.SackAmount;
            yield return Frames(20);
            Assert.AreEqual(amount, game.Economy.SackAmount, "stops with the button");
            yield return Hands.Tap(Key.E);
            Assert.AreEqual(0f, game.Economy.SackAmount);
            Assert.Greater(game.Economy.Coins, 0);

            Run("+100 coins");
            yield return Hands.Tap(Key.Digit2);
            Assert.AreEqual(1, game.Upgrades.Level(UpgradeId.Bristles));
            yield return Hands.Tap(Key.Numpad1);
            Assert.AreEqual(1, game.Upgrades.Level(UpgradeId.Brush));

            var help = Ui().Q("help");
            yield return Hands.Tap(Key.F1);
            Assert.IsTrue(IsShown(help));
            yield return Hands.Tap(Key.F1);
            Assert.IsFalse(IsShown(help));

            float distance = DistanceTarget;
            yield return Hands.Wheel(1f);
            Assert.AreEqual(distance * 0.9f, DistanceTarget, 0.001f, "one notch");
            float height = FocusTarget.y;
            yield return Hands.Hold(Key.S);
            yield return Frames(20);
            Assert.Less(FocusTarget.y, height - 0.2f);
            yield return Hands.Hold();
        }

        /// <summary>The old rule was 12 x 0.0022 x distance for one unit of the axis, and a count of the mouse was 0.05 units.</summary>
        [UnityTest]
        public IEnumerator DraggingMovesTheViewAsBefore([Values(MouseButton.Right, MouseButton.Middle)] MouseButton button)
        {
            yield return Load();
            yield return Hands.Tap(Key.Enter);
            yield return Frames(200);
            yield return Hands.Press(button);
            var from = FocusTarget;
            float distance = Private<float>(game.Rig, "distance");
            Hands.Counts(new Vector2(40f, 0f));
            yield return Frames(2);
            float moved = from.x - FocusTarget.x;
            TestContext.WriteLine("metres for one count and one metre of distance: " + moved / 40f / distance);
            Assert.AreEqual(12f * 0.0022f * 0.05f, moved / 40f / distance, 0.00003f);
            yield return Hands.Press(button, false);
        }

        [UnityTest]
        public IEnumerator ControllerAlone()
        {
            Hands.PlugIn();
            yield return Load();
            yield return Hands.Tap(GamepadButton.South);
            Assert.AreEqual(GamePhase.Playing, game.Phase);
            yield return Frames(150);
            Assert.IsTrue(IsShown(Ui().Q("pointer")));
            Assert.IsTrue(game.Brush.OverWork, "starts in the middle of the screen, on the soot");
            var input = Object.FindAnyObjectByType<FlueInput>();
            var from = input.BrushPoint;
            yield return Hands.Hold(new GamepadState { leftStick = new Vector2(0f, 1f) });
            yield return Frames(8);
            yield return Hands.Hold(new GamepadState());
            Assert.Greater(input.BrushPoint.y, from.y + 10f);
            yield return Hands.Hold(new GamepadState { rightTrigger = 1f });
            yield return Frames(90);
            yield return Hands.Hold(new GamepadState());
            Assert.Greater(game.Economy.SackAmount, 0f);
            yield return Hands.Tap(GamepadButton.West);
            Assert.Greater(game.Economy.Coins, 0);
            Run("+100 coins");

            yield return Hands.Tap(GamepadButton.North);
            Assert.IsTrue(game.Talents.IsOpen);
            yield return CheckNoDeadEnds(Ui().Q("talents"));
            game.Talents.Close();
            game.Talents.Open();
            yield return Frames(3);
            int coins = game.Economy.Coins;
            yield return Hands.Tap(GamepadButton.DpadUp);
            yield return Hands.Tap(GamepadButton.DpadDown);
            yield return Hands.Tap(GamepadButton.South);
            Assert.AreEqual(1, game.Upgrades.TotalBought, "the row in focus is bought");
            Assert.Less(game.Economy.Coins, coins);
            yield return Hands.Tap(GamepadButton.East);
            Assert.IsFalse(game.Talents.IsOpen);
            Assert.IsFalse(ConceptServices.Pause.IsOpen);

            float distance = DistanceTarget;
            yield return Hands.Hold(new GamepadState(GamepadButton.RightShoulder));
            yield return Frames(10);
            yield return Hands.Hold(new GamepadState());
            Assert.Less(DistanceTarget, distance);
            yield return Hands.Tap(GamepadButton.Start);
            Assert.IsTrue(ConceptServices.Pause.IsOpen);
            yield return Hands.Hold(new GamepadState(GamepadButton.South));
            Assert.IsFalse(ConceptServices.Pause.IsOpen);
            yield return Frames(20);
            Assert.IsFalse(input.BrushHeld, "the press that closed the menu does not scrub");
            yield return Hands.Hold(new GamepadState());
        }

        [UnityTest]
        public IEnumerator APanelTakesTheClickAndTheSootDoesNot()
        {
            yield return Load();
            yield return Hands.Tap(Key.Enter);
            yield return Frames(150);
            yield return Hands.PointAt(OnSoot());
            Assert.IsFalse(game.UI.IsOnPanel(OnSoot()));
            Run("Fill sack");
            yield return Frames(10);
            yield return Hands.Click(Ui().Q("sell"));
            Assert.AreEqual(0f, game.Economy.SackAmount);
            Assert.AreEqual(40, game.Economy.Coins);
            yield return Hands.Click(Ui().Q("card2").Q("buy"));
            Assert.AreEqual(1, game.Upgrades.Level(UpgradeId.Sack));
            Assert.IsFalse(game.Brush.OverWork);
            yield return Hands.Click(Ui().Q("openTalents"));
            Assert.IsTrue(game.Talents.IsOpen);
            yield return Hands.Click(Ui().Q("talent3"));
            StringAssert.StartsWith("Soot merchant", Ui().Q<Label>("detailName").text);
            yield return Hands.Click(Ui().Q("talents").Q("buy"));
            Assert.AreEqual(1, game.Upgrades.Level(UpgradeId.Merchant));
            yield return Hands.Click(Ui().Q("closeTalents"));
            Assert.IsFalse(game.Talents.IsOpen);
        }

        [UnityTest]
        public IEnumerator SackAndRingAreClickedInTheHouse()
        {
            yield return Load();
            yield return Hands.Tap(Key.Enter);
            yield return Frames(150);
            Run("Reveal ring");
            game.Rig.FollowHeight = () => game.Ring.WorldPos.y;
            yield return Frames(200);
            yield return Hands.PointAt(game.Rig.Cam.WorldToScreenPoint(game.Ring.WorldPos));
            Assert.IsTrue(game.Brush.HoveringRing);
            yield return Hands.Click();
            Assert.IsTrue(game.Ring.Collected);
        }

        [UnityTest]
        public IEnumerator TheEndHasAWayOn()
        {
            Hands.PlugIn();
            yield return Load();
            yield return Hands.Tap(GamepadButton.South);
            Run("Win now");
            yield return Frames(10);
            game.CollectRing();
            yield return Frames(10);
            Assert.AreEqual(GamePhase.Won, game.Phase);
            yield return CheckNoDeadEnds(Ui().Q("win"));
            Ui().Q("keep").Focus();
            yield return Hands.Tap(GamepadButton.South);
            Assert.IsFalse(game.UI.WinOpen);
            yield return Hands.Tap(GamepadButton.Start);
            Assert.IsTrue(ConceptServices.Pause.IsOpen);
        }
    }
}
