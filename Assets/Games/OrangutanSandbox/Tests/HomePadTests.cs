using System.Collections;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>The page of the treehouse with nothing but a controller in the hands, pressed as a player does.</summary>
    public sealed class HomePadTests
    {
        private const string ScenePath = "Assets/Games/OrangutanSandbox/Scenes/TreehouseHomeCourse.unity";
        private const int Rack = 0, Ramp = 1, Yard = 0, Corner = 1;

        private SettingsStage stage;
        private CosmeticStage body;

        private SandboxGame Game => stage.Game;
        private OrangutanController Ape => Game.Ape;
        private TreehouseHome Home => TreehouseHome.Placed;
        private HomePage Page => Home.Page;
        private VisualElement Root => Page.GetComponent<UIDocument>().rootVisualElement;
        private string Focused => UiPress.Focused(Root)?.name;
        private string Prompt => stage.Hud.Q<KeyChip>("promptKey").Text + " " + stage.Hud.Q<Label>("promptText").text;
        private string Help => string.Join(" ", Root.Query<KeyChip>().ToList().Select(chip => chip.Text));

        [UnitySetUp]
        public IEnumerator Open()
        {
            CosmeticStage.Forget();
            stage = new SettingsStage();
            yield return stage.Open(true, false, true, ScenePath);
            body = new CosmeticStage();
            yield return body.Use(Game);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            yield return stage.Close();
            CosmeticStage.Forget();
        }

        [UnityTest]
        public IEnumerator XOpensTheBoardAndEveryWayOutLeavesTheGameAsItWas()
        {
            PropItem prop = Game.Level.Props.First(p => p.Definition == Home.Hooks[0].Gear.Prop);
            Ape.Receive(prop);
            yield return StandAtBoard();
            StringAssert.StartsWith("X Plan your home", Prompt);
            foreach (GamepadButton way in new[] { GamepadButton.East, GamepadButton.Start, GamepadButton.South })
            {
                yield return stage.Press(GamepadButton.West);
                Assert.IsTrue(Page.IsOpen, "X does not open it before " + way);
                Assert.AreEqual("homeTile0", Focused);
                Assert.IsTrue(ConceptRuntime.Paused);
                if (way == GamepadButton.South)
                {
                    yield return stage.Press(GamepadButton.DpadUp, GamepadButton.DpadUp);
                    Assert.AreEqual("homeLeave", Focused);
                }
                yield return stage.Press(way);
                Assert.IsFalse(Page.IsOpen, way + " does not leave");
                yield return CosmeticStage.Settle(0.3f);
                Assert.IsFalse(Game.Menus.IsOpen, way + " opened the pause menu as well");
                Assert.IsFalse(ConceptRuntime.Paused);
                Assert.AreSame(prop, Ape.Carried, way + " also dropped what it carries");
                Assert.AreEqual(ApeState.Ground, Ape.State, way + " also jumped");
            }
        }

        [UnityTest]
        public IEnumerator TheCrossTheStickAndTheShouldersReachEverything()
        {
            yield return OpenPage();
            yield return Press(GamepadButton.DpadRight, "homeTile1");
            yield return Press(GamepadButton.DpadDown, "homeTile2");
            yield return Press(GamepadButton.DpadUp, "homeTile0");
            yield return Tilt(Vector2.right, "homeTile1");
            yield return Tilt(Vector2.left, "homeTile0");
            yield return Tilt(Vector2.down, "homeTile2");
            yield return Press(GamepadButton.RightShoulder, "homeTile0");
            Assert.IsTrue(IsOn(1), "RB does not turn the page");
            yield return Press(GamepadButton.DpadRight, "homeTile1");
            Assert.IsTrue(Home.Spots[Yard].Looks[1].activeSelf, "It is not shown on the treehouse");
            yield return Press(GamepadButton.RightShoulder, "homeTile0");
            Assert.IsTrue(IsOn(2));
            Assert.IsFalse(Home.Spots[Yard].Looks[1].activeSelf, "What was only looked at stays");
            yield return Press(GamepadButton.RightShoulder, "homeTile0");
            Assert.IsTrue(IsOn(0));
            yield return Press(GamepadButton.LeftShoulder, "homeTile0");
            Assert.IsTrue(IsOn(2), "LB does not turn back");
            yield return Press(GamepadButton.DpadUp, "homeTab2");
            yield return Press(GamepadButton.DpadLeft, "homeTab1");
        }

        [UnityTest]
        public IEnumerator AnUpgradeIsPaidAndALookIsChosenWithA()
        {
            Assert.IsTrue(Game.Wallet.Add(100));
            yield return OpenPage();
            yield return stage.Press(GamepadButton.South);
            Assert.AreEqual(40, Game.Wallet.Coins);
            Assert.IsTrue(Home.Keeper.Save.Has(Home.Catalog.Upgrades[Rack].Id));
            yield return stage.Press(GamepadButton.South);
            Assert.AreEqual(40, Game.Wallet.Coins, "It was paid twice");
            yield return stage.Press(GamepadButton.DpadRight, GamepadButton.South);
            Assert.AreEqual(40, Game.Wallet.Coins);
            Assert.IsFalse(Home.Keeper.Save.Has(Home.Catalog.Upgrades[Ramp].Id), "It was built without enough coins");
            yield return stage.Press(GamepadButton.LeftShoulder, GamepadButton.DpadDown, GamepadButton.DpadDown);
            Assert.AreEqual("homeConfirm", Focused);
            yield return stage.Press(GamepadButton.South);
            Assert.AreEqual("homeTile2", Focused, "The button is off now and cannot keep the focus");
            yield return stage.Press(GamepadButton.East);
            Assert.IsTrue(Home.Upgrades[Rack].Built.activeSelf && Home.Spots[Corner].Looks[2].activeSelf);
            ProfileStore disk = new ProfileStore(ProfileStore.Folder);
            disk.Load();
            Assert.IsTrue(disk.Current.home.Has(Home.Catalog.Upgrades[Rack].Id));
            Assert.AreSame(Home.Catalog.Spots[Corner].Variants[2], HomeKeeper.VariantOf(disk.Current.home, Home.Catalog.Spots[Corner]));
        }

        [UnityTest]
        public IEnumerator TheHelpLineShowsTheDeviceInUse()
        {
            yield return OpenPage();
            Assert.AreEqual("A R1 B", Help);        // a controller of an unknown make
            yield return stage.Key(Key.RightArrow);
            Assert.AreEqual("Enter Tab Esc", Help);
            yield return With<XInputController>(GamepadButton.DpadLeft, "A RB B", "homeTile0");
            yield return With<DualShockGamepad>(GamepadButton.DpadRight, "Cross R1 Circle", "homeTile1");
        }

        [UnityTest]
        public IEnumerator WhenTheControllerIsGoneTheKeyboardGoesOn()
        {
            yield return OpenPage();
            yield return stage.Press(GamepadButton.DpadRight);
            InputSystem.RemoveDevice(stage.Pad);
            yield return SettingsStage.Frames(3);
            Assert.IsTrue(Page.IsOpen);
            Assert.IsFalse(Game.Menus.IsOpen, "The pause menu opened behind the page");
            Assert.AreEqual("homeTile1", Focused);
            yield return stage.Key(Key.LeftArrow);
            Assert.AreEqual("homeTile0", Focused);
            yield return stage.Key(Key.Escape);
            Assert.IsFalse(Page.IsOpen);
            Assert.IsFalse(Game.Menus.IsOpen);
        }

        [UnityTest]
        public IEnumerator WithTheLargestTextTheTileInUseIsWhollyInView()
        {
            Game.Options.TextSize = 150;
            Game.Options.ScreenEdge = 10;
            PanelShot.Stay(1280, 800);
            yield return OpenPage();
            VisualElement room = Root.Q<ScrollView>("homeScroll").contentViewport;
            for (int page = 0; page < 3; page++)
            {
                foreach (GamepadButton next in new[] { GamepadButton.DpadRight, GamepadButton.DpadDown, GamepadButton.DpadUp })
                {
                    yield return stage.Press(next);
                    yield return SettingsStage.Frames(3);
                    Rect tile = UiPress.Focused(Root).Q(className: "tile__plate").worldBound;
                    Assert.IsTrue(tile.yMin >= room.worldBound.yMin - 2f && tile.yMax <= room.worldBound.yMax + 2f, page + " " + Focused + ": " + tile + " in " + room.worldBound);
                }
                CollectionAssert.IsEmpty(UiScreen.Problems(Root, Root.worldBound));
                yield return stage.Press(GamepadButton.RightShoulder);
            }
        }

        [UnityTest]
        public IEnumerator PicturesWithAController()
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("OSB_SHOTS is not set");
            }
            Assert.IsTrue(Game.Wallet.Add(400));
            yield return StandAtBoard();
            PanelShot.Stay(1280, 800);
            yield return CosmeticStage.Settle(0.3f);
            StyleCapture.Shot("home_pad_prompt", 1280, 800);
            yield return stage.Press(GamepadButton.West);
            foreach (int text in new[] { 100, 130, 150 })
            {
                Game.Options.TextSize = text;
                foreach ((int width, int height) in new[] { (1920, 1080), (1280, 800) })
                {
                    PanelShot.Stay(width, height);
                    yield return CosmeticStage.Settle(0.6f);
                    StyleCapture.Shot("home_pad_" + width + "x" + height + "_" + text, width, height);
                    CollectionAssert.IsEmpty(UiScreen.Problems(Root, Root.worldBound), width + " " + text);
                }
            }
            yield return stage.Press(GamepadButton.DpadDown);
            yield return CosmeticStage.Settle(0.6f);
            StyleCapture.Shot("home_pad_1280x800_150_last_tile", 1280, 800);
        }

        // ------------------------------------------------------------------ helpers
        private bool IsOn(int tab) => Root.Q<Button>("homeTab" + tab).ClassListContains("wear__tab--on");

        private IEnumerator Press(GamepadButton button, string to)
        {
            yield return stage.Press(button);
            Assert.AreEqual(to, Focused, button.ToString());
        }

        /// <summary>Another controller is plugged in and used for one press.</summary>
        private IEnumerator With<T>(GamepadButton button, string help, string to) where T : UnityEngine.InputSystem.Gamepad
        {
            T pad = InputSystem.AddDevice<T>();
            InputSystem.QueueStateEvent(pad, new GamepadState(button));
            yield return SettingsStage.Frames(2);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return SettingsStage.Frames(2);
            string shown = Help, focused = Focused;
            InputSystem.RemoveDevice(pad);
            Assert.AreEqual(help, shown);
            Assert.AreEqual(to, focused);
        }

        private IEnumerator Tilt(Vector2 way, string to)
        {
            InputSystem.QueueStateEvent(stage.Pad, new GamepadState { leftStick = way });
            yield return SettingsStage.Frames(2);
            InputSystem.QueueStateEvent(stage.Pad, new GamepadState());
            yield return SettingsStage.Frames(2);
            Assert.AreEqual(to, Focused, "stick " + way);
        }

        private IEnumerator OpenPage()
        {
            yield return StandAtBoard();
            yield return stage.Press(GamepadButton.West);
            Assert.IsTrue(Page.IsOpen, "X does not open it");
        }

        /// <summary>Put there, and from then on only the controller counts.</summary>
        private IEnumerator StandAtBoard()
        {
            Transform area = Home.transform.Find("Board").GetComponentInChildren<StandingArea>().transform;
            Ape.ExternalInput = true;
            yield return body.StandAt(area.TransformPoint(new Vector3(0f, 0.1f, -0.5f)), area.eulerAngles.y);
            Ape.ExternalInput = false;
            yield return stage.Press(GamepadButton.DpadLeft);       // the prompts follow the device touched last
            yield return CosmeticStage.Settle(0.3f);
        }
    }
}
