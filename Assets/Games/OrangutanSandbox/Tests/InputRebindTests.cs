using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    public class InputRebindTests
    {
        const string Store = "osb.test.binds.";

        InputStage stage;
        InputRebinds binds;
        Keyboard keys;
        UnityEngine.InputSystem.Gamepad pad;
        readonly List<InputRebindConflict> conflicts = new();

        InputAction Find(string name) => stage.Reader.Actions.FindAction(name, true);
        string KeyOf(string name) => Find(name).bindings[InputRebinds.FindBinding(Find(name), InputNames.KeyboardMouse)].effectivePath;
        string ButtonOf(string name) => Find(name).bindings[InputRebinds.FindBinding(Find(name), InputNames.Gamepad)].effectivePath;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new InputStage();
            yield return stage.Open();
            stage.Ape.ExternalInput = true;
            keys = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            pad = InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            Forget();
            binds = new InputRebinds(stage.Reader.Actions, Store);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Forget();
            return stage.Close();
        }

        static void Forget()
        {
            PlayerPrefs.DeleteKey(Store + InputNames.KeyboardMouse);
            PlayerPrefs.DeleteKey(Store + InputNames.Gamepad);
        }

        [UnityTest]
        public IEnumerator TheStandardLayoutHasNoConflicts()
        {
            foreach (var action in stage.Reader.Actions)
            {
                if (!InputRebinds.CanRebind(action)) continue;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (action.bindings[i].isComposite) continue;
                    binds.FindConflicts(action, i, action.bindings[i].effectivePath, conflicts);
                    Assert.IsEmpty(conflicts, action.name + " on " + action.bindings[i].effectivePath + " meets " + (conflicts.Count > 0 ? conflicts[0].Action.name : ""));
                }
            }
            yield break;
        }

        [UnityTest]
        public IEnumerator RoundTripThroughStorage()
        {
            var traverse = Find(InputNames.Traverse);
            var move = Find(InputNames.Move);
            Assert.IsTrue(binds.TrySet(traverse, InputRebinds.FindBinding(traverse, InputNames.KeyboardMouse), "<Keyboard>/q", false, conflicts));
            Assert.IsTrue(binds.TrySet(traverse, InputRebinds.FindBinding(traverse, InputNames.Gamepad), "<Gamepad>/rightStickPress", false, conflicts));
            Assert.IsTrue(binds.TrySet(move, InputRebinds.FindBinding(move, InputNames.KeyboardMouse, "up"), "<Keyboard>/i", false, conflicts));
            string keyboard = binds.ToJson(InputNames.KeyboardMouse), controller = binds.ToJson(InputNames.Gamepad);
            Debug.Log("[Input] " + keyboard + "\n" + controller);
            StringAssert.Contains("<Keyboard>/q", keyboard);
            StringAssert.DoesNotContain("Gamepad", keyboard);
            StringAssert.DoesNotContain("Keyboard", controller);

            // the new key works, the old one does not
            yield return stage.Tap(keys.qKey);
            Assert.IsTrue(stage.Reader.Current.Traverse.Pressed);
            yield return null;
            yield return stage.Tap(keys.spaceKey);
            Assert.IsFalse(stage.Reader.Current.Traverse.Pressed);

            // another session
            stage.Reader.Actions.RemoveAllBindingOverrides();
            Assert.AreEqual("<Keyboard>/space", KeyOf(InputNames.Traverse));
            var again = new InputRebinds(stage.Reader.Actions, Store);
            again.Load();
            Assert.AreEqual("<Keyboard>/q", KeyOf(InputNames.Traverse));
            Assert.AreEqual("<Gamepad>/rightStickPress", ButtonOf(InputNames.Traverse));
            Assert.AreEqual("<Keyboard>/i", move.bindings[InputRebinds.FindBinding(move, InputNames.KeyboardMouse, "up")].effectivePath);
            Assert.AreEqual("IASD", ControlNames.Of(move, PromptDevice.KeyboardMouse).Text);

            // one device at a time
            again.Reset(InputNames.Gamepad);
            Assert.AreEqual("<Gamepad>/buttonSouth", ButtonOf(InputNames.Traverse));
            Assert.AreEqual("<Keyboard>/q", KeyOf(InputNames.Traverse));
            again.ResetAll();
            Assert.AreEqual("<Keyboard>/space", KeyOf(InputNames.Traverse));
            var fresh = new InputRebinds(stage.Reader.Actions, Store);
            fresh.Load();
            Assert.AreEqual("<Keyboard>/space", KeyOf(InputNames.Traverse), "Reset was not saved");
        }

        [UnityTest]
        public IEnumerator ATakenButtonIsReportedAndCanBeSwapped()
        {
            var traverse = Find(InputNames.Traverse);
            int own = InputRebinds.FindBinding(traverse, InputNames.KeyboardMouse);
            Assert.IsFalse(binds.TrySet(traverse, own, "<Keyboard>/e", false, conflicts));
            Assert.AreEqual(1, conflicts.Count);
            Assert.AreEqual("Interact", conflicts[0].Action.name);
            Assert.AreEqual("<Keyboard>/space", KeyOf(InputNames.Traverse), "Changed in spite of the conflict");
            Assert.IsTrue(binds.TrySet(traverse, own, "<Keyboard>/e", true, conflicts));
            Assert.AreEqual("<Keyboard>/e", KeyOf(InputNames.Traverse));
            Assert.AreEqual("<Keyboard>/space", KeyOf(InputNames.Interact));

            // the cart uses W too, but jumping has to work in both places
            Assert.IsFalse(binds.TrySet(traverse, own, "<Keyboard>/w", false, conflicts));
            Assert.AreEqual(2, conflicts.Count, "Walking and the throttle");
            // the trigger throws on foot and accelerates in the cart: no conflict between those two
            var use = Find(InputNames.Use);
            binds.FindConflicts(use, InputRebinds.FindBinding(use, InputNames.Gamepad), "<Gamepad>/rightShoulder", conflicts);
            Assert.IsEmpty(conflicts);
            // half a stick is part of the stick
            binds.FindConflicts(traverse, InputRebinds.FindBinding(traverse, InputNames.Gamepad), "<Gamepad>/rightStick/up", conflicts);
            Assert.AreEqual("Look", conflicts[0].Action.name);
            Assert.Throws<System.ArgumentException>(() => binds.TrySet(Find(InputNames.Submit), 0, "<Keyboard>/q", false, conflicts));
            yield break;
        }

        int Slot(string name, string scheme, int n = 0, string part = null)
        {
            var found = new List<int>();
            InputRebinds.FindBindings(Find(name), scheme, part, found);
            return found[n];
        }

        RebindAnswer Ask(string name, string scheme, string path, int n = 0, string part = null) =>
            binds.Check(Find(name), Slot(name, scheme, n, part), path, conflicts, out blocker);

        InputRebindConflict blocker;

        [UnityTest]
        public IEnumerator ASwapNeverMakesANewConflict()
        {
            // throwing on foot has the trigger, which accelerates in the cart: getting out cannot have that
            Assert.AreEqual(RebindAnswer.Crossed, Ask(InputNames.Use, InputNames.Gamepad, "<Gamepad>/buttonWest"));
            Assert.AreEqual("Interact", conflicts[0].Action.name);
            Assert.AreEqual("Throttle", blocker.Action.name);
            Assert.IsFalse(binds.TrySet(Find(InputNames.Use), Slot(InputNames.Use, InputNames.Gamepad), "<Gamepad>/buttonWest", true, conflicts));
            Assert.AreEqual("<Gamepad>/rightTrigger", ButtonOf(InputNames.Use));
            Assert.AreEqual("<Gamepad>/buttonWest", ButtonOf(InputNames.Interact));
            Assert.AreEqual(RebindAnswer.Taken, Ask(InputNames.Traverse, InputNames.Gamepad, "<Gamepad>/buttonWest"));
            Assert.AreEqual(RebindAnswer.Free, Ask(InputNames.Traverse, InputNames.Gamepad, "<Gamepad>/leftStickPress"));
            Assert.AreEqual(RebindAnswer.Same, Ask(InputNames.Drop, InputNames.KeyboardMouse, "<Keyboard>/c"), "It is the second key of the same thing");
            foreach (string path in new[] { "<Keyboard>/escape", "<Keyboard>/f3", "<Keyboard>/backquote" })
                Assert.AreEqual(RebindAnswer.Reserved, Ask(InputNames.Traverse, InputNames.KeyboardMouse, path), path);
            Assert.AreEqual(RebindAnswer.Reserved, Ask(InputNames.Traverse, InputNames.Gamepad, "<Gamepad>/start"));
            Assert.IsFalse(InputRebinds.CanRebind(Find(InputNames.Pause)) || InputRebinds.CanRebind(Find(InputNames.Submit)) || InputRebinds.CanRebind(Find(InputNames.Cancel)));
            yield break;
        }

        [UnityTest]
        public IEnumerator NothingIsLeftWithoutAKey()
        {
            // an empty second key has nothing to give in return
            Assert.AreEqual(RebindAnswer.OnlyOne, Ask(InputNames.Traverse, InputNames.KeyboardMouse, "<Keyboard>/e", 1));
            Assert.AreEqual("Interact", blocker.Action.name);
            Assert.IsFalse(binds.TrySet(Find(InputNames.Traverse), Slot(InputNames.Traverse, InputNames.KeyboardMouse, 1), "<Keyboard>/e", true, conflicts));
            Assert.AreEqual("<Keyboard>/e", KeyOf(InputNames.Interact));
            // dropping has two
            Assert.IsTrue(binds.TrySet(Find(InputNames.Traverse), Slot(InputNames.Traverse, InputNames.KeyboardMouse, 1), "<Keyboard>/leftCtrl", true, conflicts));
            Assert.AreEqual("", KeyOf(InputNames.Drop));
            Assert.AreEqual("C", ControlNames.Of(Find(InputNames.Drop), PromptDevice.KeyboardMouse).Text, "The prompt shows the empty one");
            Assert.AreEqual(RebindAnswer.OnlyOne, Ask(InputNames.Interact, InputNames.KeyboardMouse, "<Keyboard>/c", 1));
            // a file somebody wrote by hand
            string id = Find(InputNames.Traverse).bindings[Slot(InputNames.Traverse, InputNames.KeyboardMouse)].id.ToString();
            Assert.IsTrue(binds.FromJson(InputNames.KeyboardMouse, "{\"version\":1,\"bindings\":[{\"id\":\"" + id + "\",\"path\":\"\"}]}"));
            Assert.AreEqual("<Keyboard>/space", KeyOf(InputNames.Traverse), "Jumping has no key at all");
            yield break;
        }

        [UnityTest]
        public IEnumerator ResettingOneGivesTheOtherItsKeyBack()
        {
            var traverse = Find(InputNames.Traverse);
            binds.TrySet(traverse, Slot(InputNames.Traverse, InputNames.KeyboardMouse), "<Keyboard>/e", true, conflicts);
            Assert.IsTrue(binds.HasOwn(traverse, InputNames.KeyboardMouse, null) && !binds.HasOwn(traverse, InputNames.Gamepad, null));
            Assert.AreEqual(RebindAnswer.Taken, binds.Reset(traverse, InputNames.KeyboardMouse, null, false, conflicts, out _));
            Assert.AreEqual("<Keyboard>/e", KeyOf(InputNames.Traverse));
            Assert.AreEqual(RebindAnswer.Free, binds.Reset(traverse, InputNames.KeyboardMouse, null, true, conflicts, out _));
            Assert.AreEqual("<Keyboard>/space", KeyOf(InputNames.Traverse));
            Assert.AreEqual("<Keyboard>/e", KeyOf(InputNames.Interact));
            Assert.IsFalse(binds.HasOwn(Find(InputNames.Interact), InputNames.KeyboardMouse, null));

            // one direction of walking, and nothing else of it
            var move = Find(InputNames.Move);
            binds.TrySet(move, Slot(InputNames.Move, InputNames.KeyboardMouse, 0, "up"), "<Keyboard>/i", false, conflicts);
            binds.TrySet(move, Slot(InputNames.Move, InputNames.KeyboardMouse, 0, "left"), "<Keyboard>/j", false, conflicts);
            binds.Reset(move, InputNames.KeyboardMouse, "up", false, conflicts, out _);
            Assert.AreEqual("WJSD", ControlNames.Of(move, PromptDevice.KeyboardMouse).Text);
            yield break;
        }

        [UnityTest]
        public IEnumerator SticksChangePlaces()
        {
            binds.AreSticksSwapped = true;
            var again = new InputRebinds(stage.Reader.Actions, Store);
            stage.Reader.Actions.RemoveAllBindingOverrides();
            Assert.IsFalse(again.AreSticksSwapped);
            again.Load();
            Assert.IsTrue(again.AreSticksSwapped, "Not saved");
            stage.Tilt(pad.rightStick, Vector2.up);
            yield return null;
            Assert.Greater(stage.Reader.Current.Move.y, 0.9f);
            Assert.AreEqual(Vector2.zero, stage.Reader.Current.Look);
            stage.Tilt(pad.rightStick, Vector2.right);
            yield return null;
            Assert.Greater(stage.Reader.Current.Steer, 0.9f);
            stage.Tilt(pad.rightStick, Vector2.zero);
            stage.Tilt(pad.leftStick, Vector2.right);
            yield return null;
            Assert.Greater(stage.Reader.Current.Look.x, 0f);
            Assert.AreEqual(Vector2.zero, stage.Reader.Current.Move);
            again.Reset(InputNames.Gamepad);
            Assert.IsFalse(again.AreSticksSwapped);
        }

        [UnityTest]
        public IEnumerator EveryKeyHasAName()
        {
            foreach (string path in new[] { "<Keyboard>/numpad5", "<Keyboard>/capsLock", "<Keyboard>/tab", "<Keyboard>/rightShift", "<Mouse>/backButton", "<Mouse>/forwardButton", "<Keyboard>/f5", "<Keyboard>/slash" })
            {
                string text = ControlNames.OfPath(path, PromptDevice.KeyboardMouse).Text;
                Debug.Log("[Input] " + path + " is called " + text);
                Assert.IsTrue(text.Length is > 0 and < 14 && !text.Contains("<") && text != "none", path + ": " + text);
            }
            Assert.AreEqual("AD", ControlNames.Of(Find(InputNames.Steer), PromptDevice.KeyboardMouse).Text);
            yield break;
        }

        [UnityTest]
        public IEnumerator DamagedOrNewerFilesLeaveTheStandardKeys()
        {
            foreach (string json in new[] { "{ not json", "", "{\"version\":99,\"bindings\":[]}", "{}" })
            {
                Assert.IsFalse(binds.FromJson(InputNames.KeyboardMouse, json), json);
                Assert.AreEqual("<Keyboard>/space", KeyOf(InputNames.Traverse));
            }
            Assert.IsTrue(binds.FromJson(InputNames.KeyboardMouse, "{\"version\":1,\"bindings\":[{\"id\":\"gone\",\"path\":\"<Keyboard>/q\"}]}"));
            Assert.AreEqual("<Keyboard>/space", KeyOf(InputNames.Traverse));
            yield break;
        }

        [UnityTest]
        public IEnumerator ListeningTakesTheNextPressOfTheRightDevice()
        {
            var traverse = Find(InputNames.Traverse);
            string got = "nothing yet";
            using (binds.Listen(traverse, InputRebinds.FindBinding(traverse, InputNames.Gamepad), path => got = path))
            {
                yield return stage.Tap(keys.qKey);
                yield return null;
                Assert.AreEqual("nothing yet", got, "Took a key for a controller binding");
                yield return stage.Tap(pad.leftStickButton);
                yield return null;
                stage.PassTime(0.2);
                yield return null;
                yield return null;
            }
            Assert.AreEqual("<Gamepad>/leftStickPress", got);
            Assert.AreEqual("<Gamepad>/buttonSouth", ButtonOf(InputNames.Traverse), "Listening must not bind");
            using (binds.Listen(traverse, InputRebinds.FindBinding(traverse, InputNames.KeyboardMouse), path => got = path))
            {
                yield return stage.Tap(keys.escapeKey);
                yield return null;
            }
            Assert.IsNull(got, "Escape cancels");
            yield return null;
            Assert.IsTrue(traverse.enabled || stage.Reader.IsBlocked);
        }
    }
}
