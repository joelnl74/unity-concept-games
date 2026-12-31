using System.Collections;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>The menus of the town with nothing but a controller in the hands, pressed as a player does.</summary>
    public sealed class MenuNavigationInTownTests
    {
        private SettingsStage stage;

        private SandboxGame Game => stage.Game;
        private VisualElement Menus => stage.Menus;
        private string Focused => stage.Focused?.name;
        private Label Text(string name) => Menus.Q("leaveAsk").Q<Label>(name);

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new SettingsStage();
            yield return stage.Open(true, false, true);
        }

        [UnityTearDown]
        public IEnumerator Close() => stage.Close();

        private IEnumerator OpenControls()
        {
            yield return stage.Press(GamepadButton.Start, GamepadButton.DpadDown, GamepadButton.South, GamepadButton.LeftShoulder);
            Assert.AreEqual("controlsTab", Focused);
            Assert.AreEqual(1, stage.Page.List);
        }

        [UnityTest]
        public IEnumerator WhileAButtonIsPickedNothingElseIsOffered()
        {
            yield return OpenControls();
            stage.Row("padTraverse").Focus();
            Assert.IsTrue(UiScreen.IsShown(Menus.Q("help")));
            yield return stage.Press(GamepadButton.South);
            Assert.IsTrue(stage.Page.IsListening);
            Assert.IsFalse(UiScreen.IsShown(Menus.Q("help")), "The help line offers buttons that would be picked now");
            yield return stage.Press(GamepadButton.West);
            yield return stage.Heard();
            Assert.IsTrue(stage.Page.IsAsking && !stage.Page.IsListening);
            Assert.IsTrue(UiScreen.IsShown(Menus.Q("help")), "The help line stays away");
            Assert.AreEqual("Cancel", ((Button)stage.Focused).text, "The question starts on the answer that changes something");
            yield return stage.Press(GamepadButton.South);
            Assert.IsFalse(stage.Page.IsAsking);
            Assert.AreEqual("A", stage.KeyOf("padTraverse"));
            Assert.AreEqual("X", stage.KeyOf("padInteract"));
            Assert.AreEqual("padTraverse", Focused);
        }

        [UnityTest]
        public IEnumerator EveryWayOutAsksFirst()
        {
            yield return stage.Press(GamepadButton.Start, GamepadButton.DpadUp);
            Assert.AreEqual("quit", Focused);
            foreach (string way in new[] { "quit", "hub", "restart" })
            {
                Assert.AreEqual(way, Focused);
                yield return stage.Press(GamepadButton.South);
                Assert.AreEqual("askFirst", Focused, way + " does not ask");
                Assert.AreEqual("Cancel", ((Button)stage.Focused).text);
                StringAssert.DoesNotContain("both", Text("askText").text);
                Assert.AreEqual("Back", Menus.Q<Label>("backHelp").text);
                yield return stage.Press(GamepadButton.East);
                Assert.AreEqual(way, Focused, "B does not go back to where it was");
                Assert.AreEqual(MenuScreen.Pause, Game.Menus.Screen);
                yield return stage.Press(GamepadButton.South, GamepadButton.South);
                Assert.AreEqual(way, Focused, "The first answer is not the harmless one");
                Assert.IsTrue(ConceptRuntime.Paused);
                yield return stage.Press(GamepadButton.DpadUp);
            }
            Assert.AreSame(Game, SandboxGame.Instance);
            Menus.Q("restart").Focus();
            yield return stage.Press(GamepadButton.South, GamepadButton.DpadDown, GamepadButton.South);
            yield return SettingsStage.Until(() => SandboxGame.Instance != null && SandboxGame.Instance != Game, 60f);
            Assert.AreNotSame(Game, SandboxGame.Instance, "It does not start again after a yes");
            Assert.IsFalse(ConceptRuntime.Paused);
        }

        [UnityTest]
        public IEnumerator AHostHearsThatItEndsTheGameForBoth()
        {
            foreach (bool isHost in new[] { true, false })
            {
                UiPlayers.Set(Game, true, isHost);
                yield return stage.Press(GamepadButton.Start);
                foreach (string way in new[] { "hub", "quit" })
                {
                    Menus.Q(way).Focus();
                    yield return stage.Press(GamepadButton.South);
                    StringAssert.Contains(isHost ? "ends the game for both" : "Your friend plays on", Text("askText").text);
                    yield return stage.Press(GamepadButton.East);
                }
                yield return stage.Press(GamepadButton.East);
                Assert.AreEqual(MenuScreen.None, Game.Menus.Screen);
            }
            UiPlayers.Set(Game, false, true);
        }

        [UnityTest]
        public IEnumerator TheFirstHintIsForTheDeviceUsedBefore()
        {
            yield return stage.Press(GamepadButton.DpadLeft);
            PromptDevice before = stage.Reader.Device;
            Assert.AreNotEqual(PromptDevice.KeyboardMouse, before);
            PlayerInputReader partner = stage.AddReader();
            Assert.AreEqual(PromptDevice.KeyboardMouse, partner.Device);
            Game.LocalPlayer.Follow(partner);
            Assert.AreEqual(before, partner.Device, "Another orangutan forgets the device");
            Assert.AreEqual(before, Game.Hud.Labels.Device);

            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            yield return null;
            yield return null;
            SandboxGame next = SandboxGame.Instance;
            Assert.AreEqual(before, next.LocalPlayer.Player.Device, "The town forgets the device");
            VisualElement hud = next.Hud.GetComponent<UIDocument>().rootVisualElement;
            yield return SettingsStage.Until(() => next.Hud.HintShown != null, 3f);
            Assert.AreEqual("Move", next.Hud.HintShown);
            Assert.AreEqual("L stick", hud.Q<KeyChip>("hintKey").Text);
            // and the other way round
            yield return stage.Key(Key.LeftArrow);
            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            yield return null;
            Assert.AreEqual(PromptDevice.KeyboardMouse, SandboxGame.Instance.LocalPlayer.Player.Device);
        }

        [UnityTest]
        public IEnumerator ThePauseCardSaysThatTheControllerIsGone()
        {
            yield return stage.Press(GamepadButton.DpadLeft);
            InputSystem.RemoveDevice(stage.Pad);
            yield return SettingsStage.Frames(3);
            Assert.AreEqual(MenuScreen.Pause, Game.Menus.Screen);
            var reason = Menus.Q<Label>("pauseReason");
            Assert.IsTrue(UiScreen.IsShown(reason));
            StringAssert.Contains("Controller disconnected", reason.text);
            yield return stage.Key(Key.Escape);
            Assert.AreEqual(MenuScreen.None, Game.Menus.Screen);
            yield return stage.Key(Key.Escape);
            Assert.AreEqual(MenuScreen.Pause, Game.Menus.Screen);
            Assert.IsFalse(UiScreen.IsShown(reason), "An ordinary pause still gives the old reason");
        }

        [UnityTest]
        public IEnumerator TheLongestPauseCardScrollsWithTheFocus()
        {
            Game.Options.TextSize = 150;
            Game.Options.ScreenEdge = 10;
            Game.Menus.ShowInvite("K7M 2QX", "K7M 2QX");
            PanelShot.Stay(1280, 800);
            yield return SettingsStage.Frames(3);
            yield return stage.Press(GamepadButton.Start);
            var view = Menus.Q("pause").Q<ScrollView>().contentViewport;
            var seen = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 9; i++)
            {
                yield return SettingsStage.Frames(3);
                Rect box = stage.Focused.worldBound, room = view.worldBound;
                Assert.IsTrue(box.yMin >= room.yMin - 2f && box.yMax <= room.yMax + 2f, Focused + " has the focus and is out of view: " + box + " in " + room);
                Rect safe = Menus.Q("safe").worldBound;
                Assert.GreaterOrEqual(room.yMin, safe.yMin);
                Assert.LessOrEqual(room.yMax, safe.yMax);
                seen.Add(Focused);
                yield return stage.Press(GamepadButton.DpadUp);
            }
            Assert.AreEqual(8, seen.Distinct().Count(), string.Join(", ", seen));
        }

        [UnityTest]
        public IEnumerator AControllerHasButtonsAndNoKeys()
        {
            yield return OpenControls();
            var said = new System.Collections.Generic.List<string>();
            stage.Row("padUse").Focus();
            yield return stage.Press(GamepadButton.South, GamepadButton.West);
            yield return stage.Heard();
            said.Add(stage.Page.Ask.Text);
            yield return stage.Press(GamepadButton.East);
            // a second button that belongs to something else, and a standard button that is in use
            stage.Row("padTraverse").Focus();
            yield return stage.Press(GamepadButton.South, GamepadButton.East);
            yield return stage.Heard();
            said.Add(stage.Page.Ask.Text);
            yield return stage.Press(GamepadButton.DpadUp, GamepadButton.South);
            Assert.AreEqual("B", stage.KeyOf("padTraverse"));
            stage.Row("padTraverse").Focus();
            stage.Row("padTraverse").Column = BindingRow.ResetColumn;
            yield return stage.Press(GamepadButton.South);
            Assert.IsTrue(stage.Page.IsAsking, "No question about the standard button");
            said.Add(stage.Page.Ask.Text);
            StringAssert.Contains("standard button", said.Last());
            Assert.IsFalse(said.Any(text => text.Contains(" key")), string.Join("\n", said));
        }
    }
}
