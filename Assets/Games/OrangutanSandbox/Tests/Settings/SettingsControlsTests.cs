using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace OrangutanSandbox.Tests
{
    /// <summary>The page for changing keys, used from the pause menu with one kind of device and nothing else.</summary>
    public class SettingsControlsTests
    {
        SettingsStage stage;

        SandboxGame Game => stage.Game;
        ControlsPage Page => stage.Page;
        string Prompt(HudAction action) => Game.Hud.Labels.GlyphOf(action).Text;

        [UnityTearDown]
        public IEnumerator Close() => stage.Close();

        IEnumerator Open(bool keyboard, bool mouse, bool pad)
        {
            stage = new SettingsStage();
            yield return stage.Open(keyboard, mouse, pad);
        }

        void Has(string name, string when) => Assert.AreEqual(name, stage.Focused?.name, "The focus " + when);

        IEnumerator Walk(System.Func<IEnumerator> next, string to)
        {
            for (int i = 0; i < 40 && stage.Focused?.name != to; i++)
            {
                yield return next();
                Assert.IsNotNull(stage.Focused, "The focus is gone on the way to " + to);
            }
            Has(to, "never gets to " + to);
        }

        // ------------------------------------------------------------------ keyboard only
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WithTheKeyboardOnly()
        {
            yield return Open(true, false, false);
            yield return stage.Key(Key.Escape);
            Assert.AreEqual(MenuScreen.Pause, Game.Menus.Screen);
            yield return stage.Key(Key.DownArrow, Key.Enter);
            Assert.AreEqual(MenuScreen.Settings, Game.Menus.Screen);
            yield return stage.Key(Key.Tab, Key.Tab, Key.Tab, Key.Tab);
            Has("controlsTab", "after four pages");
            Assert.AreEqual(0, Page.List, "It opens with the list of the other device");
            yield return Walk(() => stage.Key(Key.DownArrow), "keyTraverse");
            Assert.AreEqual("Space", stage.KeyOf("keyTraverse"));

            // a new key
            yield return stage.Key(Key.Enter);
            Assert.IsTrue(Page.IsListening, "It does not wait for a key");
            Has("askFirst", "while waiting");
            StringAssert.Contains("Esc", Page.Ask.Text);
            yield return stage.Key(Key.G);
            yield return stage.Heard();
            Assert.IsFalse(Page.IsAsking);
            Assert.AreEqual("G", stage.KeyOf("keyTraverse"));
            Assert.AreEqual("G", Prompt(HudAction.Traverse), "The prompts show the old key");
            Has("keyTraverse", "after a key");
            Assert.AreEqual("Reset", stage.KeyOf("keyTraverse", BindingRow.ResetColumn));

            // the keys that move and confirm in the menu can be picked too, without moving or confirming anything
            foreach (var (key, name) in new[] { (Key.DownArrow, "Down"), (Key.Enter, "Enter"), (Key.Space, "Space") })
            {
                yield return stage.Key(Key.Enter, key);
                yield return stage.Heard();
                if (Page.IsAsking) yield return stage.Key(Key.UpArrow, Key.Enter);      // walking back uses that one: swap, the last answer
                Has("keyTraverse", "after picking " + name);
                Assert.AreEqual(name, stage.KeyOf("keyTraverse"));
            }
            Assert.AreEqual("G", stage.KeyOf("keyBack", 1), "The swap gave walking back something else");

            // cancel
            yield return stage.Key(Key.Enter, Key.Escape);
            yield return stage.Heard();
            Assert.IsFalse(Page.IsAsking);
            Assert.AreEqual(MenuScreen.Settings, Game.Menus.Screen, "Cancelling a key closes the page");
            Assert.AreEqual("Space", stage.KeyOf("keyTraverse"));
            Has("keyTraverse", "after cancelling");

            // taken: ask, choose another, swap
            yield return stage.Key(Key.Enter, Key.E);
            yield return stage.Heard();
            Assert.IsTrue(Page.IsAsking);
            Assert.AreEqual("E is taken", Page.Ask.Title);
            StringAssert.Contains("Drive, pick up, put down", Page.Ask.Text);
            Assert.AreEqual("Space", stage.KeyOf("keyTraverse"), "Changed before an answer");
            Assert.AreEqual("Cancel", ((Button)stage.Focused).text, "The focus is not on the safe answer");
            yield return stage.Key(Key.DownArrow, Key.Enter);
            Assert.IsTrue(Page.IsListening, "Choose another does not wait again");
            yield return stage.Key(Key.E);
            yield return stage.Heard();
            yield return stage.Key(Key.UpArrow, Key.Enter);
            Assert.AreEqual("E", stage.KeyOf("keyTraverse"));
            Assert.AreEqual("Space", stage.KeyOf("keyInteract"));
            Assert.AreEqual("Space", Prompt(HudAction.Interact));

            // a second key
            yield return stage.Key(Key.RightArrow, Key.Enter, Key.H);
            yield return stage.Heard();
            Assert.AreEqual("H", stage.KeyOf("keyTraverse", 1));

            // reset this one: the other one gets its key back in return
            yield return stage.Key(Key.RightArrow, Key.Enter);
            Assert.IsTrue(Page.IsAsking, "Its standard key is used by something else");
            yield return stage.Key(Key.DownArrow, Key.Enter);
            Assert.AreEqual("Space", stage.KeyOf("keyTraverse"));
            Assert.AreEqual("E", stage.KeyOf("keyInteract"));
            Assert.AreEqual("\u2013", stage.KeyOf("keyTraverse", 1));
            Assert.IsNull(stage.KeyOf("keyTraverse", BindingRow.ResetColumn), "Nothing is changed any more");

            // what must not be changed says so
            yield return Walk(() => stage.Key(Key.UpArrow), "resetBindings");
            yield return Walk(() => stage.Key(Key.UpArrow), "keyPause");
            yield return stage.Key(Key.Enter);
            Assert.IsTrue(Page.IsAsking && !Page.IsListening);
            yield return stage.Key(Key.Enter);
            Has("keyPause", "after the answer");

            // all of them
            yield return Walk(() => stage.Key(Key.UpArrow), "keyHandbrake");
            yield return stage.Key(Key.Enter, Key.H);
            yield return stage.Heard();
            Assert.AreEqual("H", Prompt(HudAction.Handbrake));
            yield return Walk(() => stage.Key(Key.DownArrow), "resetBindings");
            yield return stage.Key(Key.Enter, Key.Enter);
            Assert.AreEqual("H", Prompt(HudAction.Handbrake), "The first answer is the harmless one");
            yield return stage.Key(Key.Enter, Key.DownArrow, Key.Enter);
            Assert.AreEqual("Shift", Prompt(HudAction.Handbrake));
            Has("resetBindings", "after resetting");

            // out again, and the game goes on with what is set
            yield return stage.Key(Key.Escape, Key.Escape);
            Assert.AreEqual(MenuScreen.None, Game.Menus.Screen);
            Assert.IsFalse(ConceptRuntime.Paused);
        }

        [UnityTest]
        public IEnumerator TheNewKeyWorksAndTheOldOneDoesNot()
        {
            yield return Open(true, false, false);
            Game.Ape.ExternalInput = true;
            yield return OpenControls();
            Page.ShowList(0);
            stage.Row("keyTraverse").Focus();
            yield return stage.Key(Key.Enter, Key.G);
            yield return stage.Heard();
            Game.Menus.Resume();
            yield return SettingsStage.Frames(3);
            int presses = 0;
            foreach (var key in new[] { Key.Space, Key.G })
            {
                InputSystem.QueueStateEvent(stage.Keys, new KeyboardState(key));
                for (int i = 0; i < 3; i++)
                {
                    yield return null;
                    if (stage.Reader.Current.Traverse.Pressed) presses++;
                }
                InputSystem.QueueStateEvent(stage.Keys, new KeyboardState());
                yield return SettingsStage.Frames(2);
                Assert.AreEqual(key == Key.G ? 1 : 0, presses, key.ToString());
            }
        }

        [UnityTest]
        public IEnumerator WaitingEndsByItself()
        {
            yield return Open(true, false, true);
            yield return OpenControls();
            Page.ShowList(1);
            stage.Row("padTraverse").Focus();
            yield return stage.Key(Key.Enter);
            Assert.IsTrue(Page.IsListening);
            yield return stage.Key(Key.Q);
            Assert.IsTrue(Page.IsListening, "A key counts as a button of a controller");
            float started = Time.realtimeSinceStartup;
            yield return SettingsStage.Until(() => !Page.IsListening, 12f);
            Assert.IsFalse(Page.IsAsking, "A player without that controller is stuck");
            Assert.AreEqual(stage.Reader.Config.RebindTime, Time.realtimeSinceStartup - started, 1f);
            Has("padTraverse", "when the time is over");
            // and with the keyboard at once
            yield return SettingsStage.Until(() => !Page.IsDeaf, 1f);
            yield return stage.Key(Key.Enter);
            Assert.IsTrue(Page.IsListening);
            yield return stage.Key(Key.Escape);
            Assert.IsFalse(Page.IsListening);
            Assert.AreEqual(MenuScreen.Settings, Game.Menus.Screen);
            Assert.AreEqual("A", stage.KeyOf("padTraverse"));
        }

        // ------------------------------------------------------------------ controller only
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WithTheControllerOnly()
        {
            yield return Open(false, false, true);
            yield return stage.Press(GamepadButton.Start);
            Assert.AreEqual(MenuScreen.Pause, Game.Menus.Screen);
            yield return stage.Press(GamepadButton.DpadDown, GamepadButton.South);
            Assert.AreEqual(MenuScreen.Settings, Game.Menus.Screen);
            yield return stage.Press(GamepadButton.LeftShoulder);
            Has("controlsTab", "one page back from the first");
            Assert.AreEqual(1, Page.List, "It opens with the list of the other device");
            yield return Walk(() => stage.Press(GamepadButton.DpadDown), "padTraverse");

            // B goes back in menus. Here it is a button like the others
            yield return stage.Press(GamepadButton.South, GamepadButton.East);
            yield return stage.Heard();
            Assert.IsTrue(Page.IsAsking, "Dropping has that button");
            Assert.AreEqual(MenuScreen.Settings, Game.Menus.Screen);
            yield return stage.Press(GamepadButton.DpadUp, GamepadButton.South);
            Assert.AreEqual("B", stage.KeyOf("padTraverse"));
            Assert.AreEqual("A", stage.KeyOf("padDrop"));
            Assert.AreEqual("B", Prompt(HudAction.Traverse));
            Has("padTraverse", "after swapping");

            // A still confirms
            yield return stage.Press(GamepadButton.South, GamepadButton.LeftStick);
            yield return stage.Heard();
            Assert.AreEqual("L3", stage.KeyOf("padTraverse"));

            // Menu cancels
            yield return stage.Press(GamepadButton.South, GamepadButton.Start);
            yield return stage.Heard();
            Assert.AreEqual(MenuScreen.Settings, Game.Menus.Screen);
            Assert.AreEqual("L3", stage.KeyOf("padTraverse"));

            // a stick is no button
            yield return stage.Press(GamepadButton.South);
            InputSystem.QueueStateEvent(stage.Pad, new GamepadState { leftStick = Vector2.up, rightStick = Vector2.left });
            yield return SettingsStage.Frames(10);
            Assert.IsTrue(Page.IsListening, "Took a stick");
            InputSystem.QueueStateEvent(stage.Pad, new GamepadState());
            yield return stage.Press(GamepadButton.Start);
            yield return stage.Heard();

            // a trade that would break the cart is refused: the trigger that throws on foot accelerates at the wheel
            yield return Walk(() => stage.Press(GamepadButton.DpadDown), "padUse");
            yield return stage.Press(GamepadButton.South, GamepadButton.West);
            yield return stage.Heard();
            StringAssert.Contains("Accelerate", Page.Ask.Text);
            Assert.AreEqual(2, Page.Ask.Root.Query<Button>().ToList().Count(b => b.style.display == DisplayStyle.Flex), "Swap is offered");
            yield return stage.Press(GamepadButton.East);
            Assert.IsFalse(Page.IsAsking, "B does not close the question");
            Assert.AreEqual(MenuScreen.Settings, Game.Menus.Screen);
            Assert.AreEqual("R2", stage.KeyOf("padUse"));
            Assert.AreEqual("X", stage.KeyOf("padInteract"));

            // sticks
            yield return Walk(() => stage.Press(GamepadButton.DpadUp), "sticks");
            yield return stage.Press(GamepadButton.DpadRight);
            Assert.IsTrue(stage.Reader.Rebinds.AreSticksSwapped);
            Assert.AreEqual("R stick", Prompt(HudAction.Move));
            Assert.AreEqual("L stick", Prompt(HudAction.Look));
            Assert.AreEqual("R stick", Prompt(HudAction.Steer));

            yield return Walk(() => stage.Press(GamepadButton.DpadUp), "resetBindings");
            yield return stage.Press(GamepadButton.South, GamepadButton.DpadDown, GamepadButton.South);
            Assert.AreEqual("A", Prompt(HudAction.Traverse));
            Assert.AreEqual("L stick", Prompt(HudAction.Move));
            yield return stage.Press(GamepadButton.East, GamepadButton.East);
            Assert.AreEqual(MenuScreen.None, Game.Menus.Screen);
        }

        [UnityTest]
        public IEnumerator AControllerThatRepeatsItselfDoesNotConfirmTheMenu()
        {
            // PlayStation controllers send their whole state all the time, also while a button is only held
            yield return Open(false, false, true);
            yield return OpenControls();
            Page.ShowList(1);
            stage.Row("padDrop").Focus();
            yield return stage.Press(GamepadButton.South);
            Assert.IsTrue(Page.IsListening);
            for (float end = Time.realtimeSinceStartup + 0.8f; Time.realtimeSinceStartup < end;)
            {
                InputSystem.QueueStateEvent(stage.Pad, new GamepadState(GamepadButton.South));
                yield return null;
            }
            Assert.IsFalse(Page.IsListening);
            Assert.IsTrue(Page.IsAsking, "The question about the taken button answered itself");
            StringAssert.Contains("Jump", Page.Ask.Text);
            InputSystem.QueueStateEvent(stage.Pad, new GamepadState());
            yield return stage.Heard();
            yield return stage.Press(GamepadButton.DpadUp, GamepadButton.South);
            Assert.AreEqual("A", stage.KeyOf("padDrop"));
            Assert.AreEqual("B", stage.KeyOf("padTraverse"));
        }

        // ------------------------------------------------------------------ mouse only
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WithTheMouseOnly()
        {
            yield return Open(false, true, false);
            Game.ToggleMenu();          // there is no key for it without a keyboard; everything after this is the mouse
            yield return SettingsStage.Frames(4);
            yield return stage.Click(stage.Menus.Q("openSettings"));
            Assert.AreEqual(MenuScreen.Settings, Game.Menus.Screen);
            yield return stage.Click(stage.Menus.Q("controlsTab"));
            Assert.AreEqual(4, Game.Menus.Settings.Page);
            yield return SettingsStage.Frames(3);
            var jump = stage.Row("keyTraverse");
            yield return stage.PointAt(jump);
            Has("keyTraverse", "does not follow the mouse");

            // the button that clicks can be picked, and the click does nothing else
            yield return stage.Click(Cell(jump, 0));
            Assert.IsTrue(Page.IsListening);
            yield return stage.PointAt(stage.Menus.Q("askTitle"));
            yield return stage.Click();
            yield return stage.Heard();
            Assert.IsTrue(Page.IsAsking);
            Assert.AreEqual("LMB is taken", Page.Ask.Title);
            StringAssert.Contains("Throw, blow", Page.Ask.Text);
            yield return stage.Click(stage.Menus.Q("askThird"));
            Assert.IsFalse(Page.IsAsking);
            Assert.AreEqual("LMB", stage.KeyOf("keyTraverse"));
            Assert.AreEqual("Space", stage.KeyOf("keyUse"));
            Assert.AreEqual("Space", stage.KeyOf("keyCartUse"));

            // the other buttons, also those at the side
            yield return stage.Click(Cell(jump, 1));
            yield return stage.Click(MouseButton.Back);
            yield return stage.Heard();
            Assert.AreEqual("Mouse 4", stage.KeyOf("keyTraverse", 1));

            // a click on Cancel is no choice
            yield return stage.Click(Cell(jump, 1));
            Assert.IsTrue(Page.IsListening);
            yield return stage.Click(stage.Menus.Q("askFirst"));
            yield return stage.Heard();
            Assert.IsFalse(Page.IsAsking || Page.IsListening);
            Assert.AreEqual("Mouse 4", stage.KeyOf("keyTraverse", 1));

            // reset it
            yield return stage.Click(Cell(jump, BindingRow.ResetColumn));
            Assert.IsTrue(Page.IsAsking);
            yield return stage.Click(stage.Menus.Q("askSecond"));
            Assert.AreEqual("Space", stage.KeyOf("keyTraverse"));
            Assert.AreEqual("LMB", stage.KeyOf("keyUse"));

            // a click beside everything keeps a focus
            yield return stage.PointAt(new Vector2(4f, 4f));
            yield return stage.Click();
            yield return SettingsStage.Frames(3);
            Assert.IsNotNull(stage.Focused, "Lost by a click into the empty");

            yield return stage.Click(stage.Menus.Q("settingsBack"));
            Assert.AreEqual(MenuScreen.Pause, Game.Menus.Screen);
            yield return stage.Click(stage.Menus.Q("resume"));
            Assert.AreEqual(MenuScreen.None, Game.Menus.Screen);
        }

        static VisualElement Cell(BindingRow row, int i) => row.Query(className: "binding__cell").ToList()[i];

        // ------------------------------------------------------------------ all of it
        IEnumerator OpenControls()
        {
            Game.ToggleMenu();
            yield return SettingsStage.Frames(3);
            UiPress.Submit(stage.Menus.Q("openSettings"));
            Game.Menus.Settings.Open(4);
            yield return SettingsStage.Frames(3);
        }

        /// <summary>Up, down, left, right and confirm on everything there is, in both lists.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheFocusIsNeverLost()
        {
            yield return Open(true, false, true);
            yield return OpenControls();
            foreach (int list in new[] { 0, 1 })
            {
                Page.ShowList(list);
                stage.Menus.Q("device").Focus();
                var seen = new HashSet<string>();
                while (seen.Add(stage.Focused.name) && seen.Count < 60)
                {
                    string at = stage.Focused.name;
                    if (at.StartsWith("key") || at.StartsWith("pad"))
                    {
                        yield return stage.Key(Key.Enter);
                        Assert.IsTrue(Page.IsAsking, at + " does nothing");
                        Assert.IsNotNull(stage.Focused, "Asking about " + at);
                        yield return stage.Key(Key.Escape);
                        yield return stage.Heard();
                        Assert.IsFalse(Page.IsAsking);
                        Has(at, "after asking about " + at);
                        yield return stage.Key(Key.RightArrow, Key.LeftArrow);
                        Has(at, "after left and right");
                    }
                    yield return stage.Press(GamepadButton.DpadDown);
                    Assert.IsNotNull(stage.Focused, "Below " + at);
                }
                Assert.Contains("resetBindings", seen.ToList());
                Assert.Contains("settingsBack", seen.ToList());
                Assert.Greater(seen.Count, list == 0 ? 22 : 16);
            }
        }

        [UnityTest]
        public IEnumerator EveryActionOfTheGameIsInTheLists()
        {
            yield return Open(true, true, true);
            yield return OpenControls();
            var missing = new List<string>();
            for (int list = 0; list < 2; list++)
            {
                Page.ShowList(list);
                string scheme = list == 0 ? InputNames.KeyboardMouse : InputNames.Gamepad;
                var rows = stage.Menus.Q(list == 0 ? "keyboardList" : "controllerList").Query<BindingRow>().ToList();
                foreach (var action in stage.Reader.Actions.Where(InputRebinds.CanRebind))
                {
                    for (int i = 0; i < action.bindings.Count; i++)
                    {
                        var b = action.bindings[i];
                        bool isStick = b.path == "<Gamepad>/leftStick" || b.path == "<Gamepad>/rightStick";
                        if (b.isComposite || isStick || !InputRebinds.IsFor(b, scheme)) continue;
                        if (rows.Count(r => r.Covers(action, i)) != 1) missing.Add(scheme + " " + action.actionMap.name + "/" + action.name + " " + b.name + " " + b.path);
                    }
                }
                foreach (var row in rows)
                    if (row.TextAt(0) is null or "none" or "\u2013") missing.Add(row.name + " shows no key");
            }
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [UnityTest]
        public IEnumerator WithTwoPlayersTheOtherOnePlaysOn()
        {
            yield return Open(true, false, true);
            Game.Menus.StopsTime = false;
            Game.LocalPlayer.IsSolo = false;
            yield return OpenControls();
            Page.ShowList(0);
            Assert.AreEqual(1f, Time.timeScale);
            float before = Time.time;
            stage.Row("keyTraverse").Focus();
            yield return stage.Key(Key.Enter, Key.G);
            yield return stage.Heard();
            Assert.AreEqual("G", Prompt(HudAction.Traverse));
            Assert.Greater(Time.time, before + 0.1f, "The town stands still");
            Assert.AreEqual(default(InputFrame).Move, stage.Reader.Current.Move);
            Assert.AreEqual(ApeState.Ground, Game.Ape.State, "It jumped while the player was in the menu");

            // this player is given another orangutan in the middle of it
            var other = stage.AddReader();
            stage.Row("keyDrop").Focus();
            yield return stage.Key(Key.Enter);
            Assert.IsTrue(Page.IsListening);
            Game.LocalPlayer.Follow(other);
            Assert.IsFalse(Page.IsListening, "It listens for somebody who is gone");
            Assert.AreEqual("G", Prompt(HudAction.Traverse), "The new orangutan forgot the keys");
            Assert.IsNotNull(stage.Focused);
            Game.LocalPlayer.Follow(Game.Ape.Input);
            Object.Destroy(other.gameObject);
        }
    }
}
