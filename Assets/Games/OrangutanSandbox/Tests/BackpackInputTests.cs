using System.Collections;
using ConceptGames;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The backpack with nothing but a keyboard, and with nothing but a controller.</summary>
    public class BackpackInputTests
    {
        private SettingsStage stage;

        private MenuScreen Screen => stage.Game.Menus.Screen;
        private BackpackScreen Pack => stage.Game.Menus.Backpack;

        [SetUp]
        public void Make() => stage = new SettingsStage();

        [UnityTearDown]
        public IEnumerator Close() => stage.Close();

        [UnityTest]
        public IEnumerator WithTheKeyboardAlone()
        {
            yield return stage.Open(true, false, false);
            yield return stage.Key(Key.B);
            Assert.AreEqual(MenuScreen.Backpack, Screen);
            yield return stage.Key(Key.Tab);
            Assert.AreEqual(BackpackTab.Clothes, Pack.Tab);
            yield return stage.Key(Key.PageDown);
            Assert.AreEqual(BackpackTab.Collection, Pack.Tab);
            yield return stage.Key(Key.UpArrow, Key.RightArrow);
            Assert.AreEqual(1, IndexOfGroup());
            yield return stage.Key(Key.PageUp);
            Assert.AreEqual(BackpackTab.Clothes, Pack.Tab);
            yield return stage.Key(Key.B);
            Assert.AreEqual(MenuScreen.None, Screen);
            Assert.IsFalse(ConceptRuntime.Paused);
            yield return stage.Key(Key.B, Key.Escape);
            Assert.AreEqual(MenuScreen.None, Screen);
        }

        [UnityTest]
        public IEnumerator WithTheControllerAlone()
        {
            yield return stage.Open(false, false, true);
            yield return stage.Press(GamepadButton.Select);
            Assert.AreEqual(MenuScreen.Backpack, Screen);
            yield return stage.Press(GamepadButton.RightShoulder);
            Assert.AreEqual(BackpackTab.Clothes, Pack.Tab);
            yield return stage.Press(GamepadButton.RightShoulder);
            Assert.AreEqual(BackpackTab.Collection, Pack.Tab);
            yield return stage.Press(GamepadButton.DpadUp, GamepadButton.DpadRight);
            Assert.AreEqual(1, IndexOfGroup());
            yield return stage.Press(GamepadButton.LeftShoulder);
            Assert.AreEqual(BackpackTab.Clothes, Pack.Tab);
            yield return stage.Press(GamepadButton.East);
            Assert.AreEqual(MenuScreen.None, Screen);
            yield return stage.Press(GamepadButton.Select, GamepadButton.Select);
            Assert.AreEqual(MenuScreen.None, Screen);
            yield return stage.Press(GamepadButton.Start, GamepadButton.Select);
            Assert.AreEqual(MenuScreen.Backpack, Screen, "Not from the pause menu");
            yield return stage.Press(GamepadButton.Select);
            Assert.AreEqual(MenuScreen.Pause, Screen);
        }

        /// <summary>A key that also moves the focus opens the backpack, but inside it only moves.</summary>
        [UnityTest]
        public IEnumerator AnotherKeyOpensItAndAMenuKeyStillMovesInTheMenu()
        {
            yield return stage.Open(true, false, false);
            InputAction action = stage.Reader.Actions.FindAction(InputNames.Backpack, true);
            Assert.IsTrue(InputRebinds.CanRebind(action));
            action.ApplyBindingOverride(new InputBinding { overridePath = "<Keyboard>/n", groups = InputNames.KeyboardMouse });
            yield return stage.Key(Key.B);
            Assert.AreEqual(MenuScreen.None, Screen);
            yield return stage.Key(Key.N);
            Assert.AreEqual(MenuScreen.Backpack, Screen);
            yield return stage.Key(Key.N);
            Assert.AreEqual(MenuScreen.None, Screen);
            action.ApplyBindingOverride(new InputBinding { overridePath = "<Keyboard>/downArrow", groups = InputNames.KeyboardMouse });
            yield return stage.Key(Key.DownArrow);
            Assert.AreEqual(MenuScreen.Backpack, Screen);
            string before = stage.Focused.name;
            yield return stage.Key(Key.DownArrow);
            Assert.AreEqual(MenuScreen.Backpack, Screen, "It closed instead of moving");
            Assert.AreNotEqual(before, stage.Focused.name);
        }

        private int IndexOfGroup()
        {
            for (int i = 0; i < Pack.Collection.Groups.Count; i++)
            {
                if (Pack.Collection.Groups[i] == Pack.Collection.Group)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
