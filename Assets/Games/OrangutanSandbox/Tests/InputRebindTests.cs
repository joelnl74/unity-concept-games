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
            Assert.IsTrue(stage.Reader.Current.Traverse);
            yield return null;
            yield return stage.Tap(keys.spaceKey);
            Assert.IsFalse(stage.Reader.Current.Traverse);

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
            binds.FindConflicts(use, InputRebinds.FindBinding(use, InputNames.Gamepad), "<Gamepad>/leftTrigger", conflicts);
            Assert.IsEmpty(conflicts);
            // half a stick is part of the stick
            binds.FindConflicts(traverse, InputRebinds.FindBinding(traverse, InputNames.Gamepad), "<Gamepad>/rightStick/up", conflicts);
            Assert.AreEqual("Look", conflicts[0].Action.name);
            Assert.Throws<System.ArgumentException>(() => binds.TrySet(Find(InputNames.Submit), 0, "<Keyboard>/q", false, conflicts));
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
