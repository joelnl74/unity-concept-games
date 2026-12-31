using System.Collections;
using System.Collections.Generic;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace OrangutanSandbox.Tests
{
    /// <summary>What the reader makes of each device. The orangutan itself stands still here: InputRunTests play the game.</summary>
    public class InputReaderTests
    {
        InputStage stage;
        PlayerInputReader reader;
        Keyboard keys;
        Mouse mouse;
        UnityEngine.InputSystem.Gamepad pad;

        InputFrame Now => reader.Current;
        SandboxGame game => SandboxGame.Instance;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new InputStage();
            yield return stage.Open();
            stage.Ape.ExternalInput = true;
            reader = stage.Reader;
            keys = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            pad = InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Close() => stage.Close();

        // ------------------------------------------------------------------ every action
        IEnumerator PressedOnce(string name, ButtonControl button, System.Func<InputFrame, bool> pressed)
        {
            Assert.IsFalse(pressed(Now), name + " was on before " + button.path);
            stage.Down(button);
            yield return null;
            Assert.IsTrue(pressed(Now), name + " did not answer to " + button.path);
            yield return null;
            Assert.IsFalse(pressed(Now), name + " counted twice for one press of " + button.path);
            stage.Up(button);
            yield return null;
            Assert.IsFalse(pressed(Now), name + " answered to letting go of " + button.path);
        }

        IEnumerator HeldWhileDown(string name, ButtonControl button, System.Func<InputFrame, bool> held)
        {
            stage.Down(button);
            yield return null;
            yield return null;
            Assert.IsTrue(held(Now), name + " is not held by " + button.path);
            stage.Up(button);
            yield return null;
            Assert.IsFalse(held(Now), name + " stays on after " + button.path);
        }

        IEnumerator Gives(string name, ButtonControl button, System.Func<InputFrame, Vector2> value, Vector2 expected)
        {
            stage.Down(button);
            yield return null;
            Assert.Less((value(Now) - expected).magnitude, 0.001f, name + " with " + button.path + " gave " + value(Now));
            stage.Up(button);
            yield return null;
            Assert.AreEqual(Vector2.zero, value(Now), name + " after " + button.path);
        }

        [UnityTest]
        public IEnumerator EveryActionOnKeyboardAndMouse()
        {
            yield return Gives("Move", keys.wKey, f => f.Move, Vector2.up);
            yield return Gives("Move", keys.sKey, f => f.Move, Vector2.down);
            yield return Gives("Move", keys.aKey, f => f.Move, Vector2.left);
            yield return Gives("Move", keys.dKey, f => f.Move, Vector2.right);
            yield return Gives("Move", keys.upArrowKey, f => f.Move, Vector2.up);
            yield return Gives("Move", keys.leftArrowKey, f => f.Move, Vector2.left);
            yield return PressedOnce("Traverse", keys.spaceKey, f => f.Traverse.Pressed);
            yield return PressedOnce("Drop", keys.leftCtrlKey, f => f.Drop);
            yield return PressedOnce("Drop", keys.cKey, f => f.Drop);
            yield return PressedOnce("Interact", keys.eKey, f => f.Interact);
            yield return PressedOnce("CallCart", keys.rKey, f => f.CallCart);
            yield return PressedOnce("Use", mouse.leftButton, f => f.Use.Pressed);
            yield return HeldWhileDown("Use", mouse.leftButton, f => f.Use.Held);
            yield return PressedOnce("Use in the cart", mouse.leftButton, f => f.CartUse.Pressed);
            yield return HeldWhileDown("Use in the cart", mouse.leftButton, f => f.CartUse.Held);
            yield return HeldWhileDown("Handbrake", keys.leftShiftKey, f => f.Handbrake);
            yield return Gives("Throttle", keys.wKey, f => new Vector2(f.Steer, f.Throttle), Vector2.up);
            yield return Gives("Brake", keys.sKey, f => new Vector2(f.Steer, f.Throttle), Vector2.down);
            yield return Gives("Steer", keys.dKey, f => new Vector2(f.Steer, f.Throttle), Vector2.right);
            yield return Gives("Steer", keys.leftArrowKey, f => new Vector2(f.Steer, f.Throttle), Vector2.left);
            // two keys share the full amount, as they always did here
            stage.Down(keys.wKey);
            stage.Down(keys.aKey);
            yield return null;
            Assert.Less((Now.Move - new Vector2(-1f, 1f).normalized).magnitude, 0.001f);
            Assert.AreEqual(0.7071f, Now.Throttle, 0.001f);
            Assert.AreEqual(-0.7071f, Now.Steer, 0.001f);
            stage.Down(keys.sKey);
            yield return null;
            Assert.AreEqual(0f, Now.Throttle, "W and S together");
            Assert.AreEqual(-1f, Now.Move.x, 0.001f);
            foreach (var key in new[] { keys.wKey, keys.aKey, keys.sKey }) stage.Up(key);
            yield return null;
            Assert.AreEqual(Vector2.zero, Now.Move);
            foreach (var key in new[] { keys.backquoteKey, keys.f3Key })
            {
                bool wasOpen = game.Menus.IsDebugOpen;
                yield return stage.Tap(key);
                Assert.AreNotEqual(wasOpen, game.Menus.IsDebugOpen, key.path + " does not open or close the debug panel");
                yield return null;
                Assert.AreNotEqual(wasOpen, game.Menus.IsDebugOpen, "One press counted twice");
            }
            yield return stage.Tap(keys.escapeKey);
            Assert.IsTrue(ConceptRuntime.Paused, "Escape does not pause");
            yield return null;
            Assert.IsTrue(ConceptRuntime.Paused, "One press of Escape counted twice");
            yield return PressedOnce("Next page", keys.pageDownKey, f => f.Page == 1);
            yield return PressedOnce("Previous page", keys.pageUpKey, f => f.Page == -1);
            yield return stage.Tap(keys.escapeKey);
            Assert.IsFalse(ConceptRuntime.Paused, "Escape does not go back to the game");
            Assert.AreEqual(PromptDevice.KeyboardMouse, reader.Device);
        }

        [UnityTest]
        public IEnumerator EveryActionOnAController()
        {
            stage.Tilt(pad.leftStick, Vector2.up);
            stage.Tilt(pad.rightStick, Vector2.right);
            yield return null;
            Assert.AreEqual(1f, Now.Move.y, 0.001f);
            Assert.Greater(Now.Look.x, 0f);
            Assert.AreEqual(0f, Now.Look.y, 0.001f);
            Assert.IsTrue(Now.IsLooking);
            stage.Tilt(pad.leftStick, Vector2.left);
            stage.Tilt(pad.rightStick, Vector2.zero);
            yield return null;
            Assert.AreEqual(-1f, Now.Steer, 0.001f);
            Assert.AreEqual(0f, Now.Throttle, "The stick must not drive");
            Assert.IsFalse(Now.IsLooking);
            stage.Tilt(pad.leftStick, Vector2.zero);
            yield return null;
            yield return PressedOnce("Traverse", pad.buttonSouth, f => f.Traverse.Pressed);
            yield return PressedOnce("Drop", pad.buttonEast, f => f.Drop);
            yield return PressedOnce("Interact", pad.buttonWest, f => f.Interact);
            yield return PressedOnce("CallCart", pad.buttonNorth, f => f.CallCart);
            yield return PressedOnce("Use", pad.rightTrigger, f => f.Use.Pressed);
            yield return HeldWhileDown("Use", pad.rightTrigger, f => f.Use.Held);
            yield return PressedOnce("Use in the cart", pad.rightShoulder, f => f.CartUse.Pressed);
            yield return HeldWhileDown("Use in the cart", pad.rightShoulder, f => f.CartUse.Held);
            yield return HeldWhileDown("Handbrake", pad.leftShoulder, f => f.Handbrake);
            stage.Pull(pad.rightTrigger, 0.5f);
            yield return null;
            Assert.AreEqual((0.5f - 0.06f) / 0.94f, Now.Throttle, 0.01f, "Half a trigger is not half throttle");
            Assert.IsFalse(Now.CartUse.Held, "Accelerating blows");
            stage.Pull(pad.rightTrigger, 0f);
            stage.Pull(pad.leftTrigger, 1f);
            yield return null;
            Assert.AreEqual(-1f, Now.Throttle, 0.001f);
            stage.Pull(pad.leftTrigger, 0f);
            yield return stage.Tap(pad.startButton);
            Assert.IsTrue(ConceptRuntime.Paused, "Menu does not pause");
            yield return null;
            Assert.IsTrue(ConceptRuntime.Paused);
            yield return PressedOnce("Next page", pad.rightShoulder, f => f.Page == 1);
            yield return PressedOnce("Previous page", pad.leftShoulder, f => f.Page == -1);
            yield return stage.Tap(pad.startButton);
            Assert.IsFalse(ConceptRuntime.Paused);
            Assert.AreEqual(PromptDevice.Generic, reader.Device);
        }

        // ------------------------------------------------------------------ presses
        [UnityTest]
        public IEnumerator NoPressIsLostOrDoubledAtAnyFrameRate([Values(12, 60, 165)] int rate)
        {
            stage.Ape.ExternalInput = false;
            yield return InputStage.Until(() => stage.Ape.State == ApeState.Ground, 3f);
            Time.captureFramerate = rate;
            yield return null;
            int seen = 0, jumps = 0;
            const int Times = 5;
            for (int i = 0; i < Times; i++)
            {
                yield return InputStage.Until(() => stage.Ape.State == ApeState.Ground && stage.Ape.StateTime > 0.2f, 4f);
                // down and up again before the next frame: the shortest press there is
                stage.Down(keys.spaceKey);
                stage.Up(keys.spaceKey);
                bool wasUp = false;
                for (float end = Time.time + 0.4f; Time.time < end;)
                {
                    yield return null;
                    if (Now.Traverse.Pressed) seen++;
                    bool isUp = stage.Ape.State != ApeState.Ground;
                    if (isUp && !wasUp) jumps++;
                    wasUp = isUp;
                }
            }
            Assert.AreEqual(Times, seen);
            Assert.AreEqual(Times, jumps);
        }

        [UnityTest]
        public IEnumerator AButtonHeldThroughAMenuHasToBePressedAgain()
        {
            yield return stage.Tap(pad.startButton);
            Assert.IsTrue(ConceptRuntime.Paused);
            stage.Down(pad.buttonSouth);        // "Resume"
            yield return null;
            Assert.IsFalse(Now.Traverse.Pressed, "The game hears buttons under a menu");
            game.Menus.Resume();
            for (int i = 0; i < 5; i++)
            {
                yield return null;
                Assert.IsFalse(Now.Traverse.Pressed, "Confirming Resume jumped");
            }
            stage.Up(pad.buttonSouth);
            yield return null;
            yield return PressedOnce("Traverse", pad.buttonSouth, f => f.Traverse.Pressed);
        }

        [UnityTest]
        public IEnumerator ThePromptsFollowTheDeviceInUse()
        {
            Assert.AreSame(game.LocalPlayer.Labels, game.Hud.Labels, "The HUD does not listen to this player");
            Assert.AreSame(game.LocalPlayer.Labels, game.Menus.Labels, "The menus do not listen to this player");
            yield return stage.Tap(pad.buttonWest);
            yield return null;
            Assert.AreNotEqual(PromptDevice.KeyboardMouse, game.Hud.Labels.Device);
            Assert.AreEqual("A", game.Hud.Labels.GlyphOf(HudAction.Traverse).Text);
            yield return stage.Tap(keys.eKey);
            yield return null;
            Assert.AreEqual(PromptDevice.KeyboardMouse, game.Hud.Labels.Device);
            Assert.AreEqual("Space", game.Hud.Labels.GlyphOf(HudAction.Traverse).Text);
        }

        [UnityTest]
        public IEnumerator HoldsCanBeToggles()
        {
            reader.Options.ToggleUse = reader.Options.ToggleHandbrake = true;
            reader.SetContext(true, true, true);
            yield return stage.Tap(pad.leftShoulder);
            yield return stage.Tap(pad.rightTrigger);
            yield return null;
            yield return null;
            Assert.IsTrue(Now.Handbrake && Now.Use.Held && Now.CartUse.Held);
            yield return stage.Tap(pad.leftShoulder);
            yield return stage.Tap(pad.rightTrigger);
            yield return null;
            Assert.IsFalse(Now.Handbrake || Now.Use.Held || Now.CartUse.Held);
            yield return stage.Tap(pad.leftShoulder);
            yield return stage.Tap(pad.rightTrigger);
            yield return null;
            reader.SetContext(false, false, false);    // out of the cart, blower put down
            yield return null;
            Assert.IsFalse(Now.Handbrake || Now.Use.Held, "A toggle outlived what it was for");
        }

        [UnityTest]
        public IEnumerator TheTraverseButtonIsHeldOrTogglesOrNeither()
        {
            reader.Options.KeepMoving = KeepMovingMode.Hold;
            stage.Down(pad.buttonSouth);
            yield return null;
            yield return null;
            Assert.IsTrue(Now.Traverse.Held && !Now.Traverse.Pressed);
            stage.Up(pad.buttonSouth);
            yield return null;
            yield return null;
            Assert.IsFalse(Now.Traverse.Held);
            reader.Options.KeepMoving = KeepMovingMode.Toggle;
            reader.SetContext(false, false, true);
            yield return stage.Tap(pad.buttonSouth);
            yield return null;
            Assert.IsTrue(Now.Traverse.Held, "One press keeps it down");
            stage.Down(pad.buttonSouth);
            yield return null;
            Assert.IsFalse(Now.Traverse.Held || Now.Traverse.Pressed, "The next one only ends it");
            stage.Up(pad.buttonSouth);
            yield return stage.Tap(pad.buttonSouth);
            yield return null;
            reader.SetContext(false, false, false);     // back on its feet
            yield return null;
            Assert.IsFalse(Now.Traverse.Held, "A toggle outlived the flight");
        }

        // ------------------------------------------------------------------ looking around
        [UnityTest]
        public IEnumerator TheMouseTurnsAsFarAsBeforeAtAnyFrameRate([Values(30, 144)] int rate)
        {
            // the old way: counts x 0.5 (done by the old system on Windows) x 0.1 (axis setting) x 2.1 and 1.7 (camera setting)
            var before = new Vector2(0.5f * 0.1f * 2.1f, 0.5f * 0.1f * 1.7f);
            stage.Ape.ExternalInput = false;
            Time.captureFramerate = rate;
            yield return null;
            float yaw = stage.Game.Cam.Yaw, pitch = stage.Game.Cam.Pitch;
            for (int i = 0; i < 10; i++)
            {
                stage.Slide(mouse, new Vector2(12f, -7f));
                yield return null;
            }
            yield return null;      // the camera turns after this code has run
            Assert.AreEqual(120f * before.x, Mathf.DeltaAngle(yaw, stage.Game.Cam.Yaw), 0.01f);
            Assert.AreEqual(70f * before.y, stage.Game.Cam.Pitch - pitch, 0.01f);
        }

        [UnityTest]
        public IEnumerator TheStickTurnsAsFastAtAnyFrameRate()
        {
            var turned = new List<float>();
            foreach (int rate in new[] { 30, 60, 240 })
            {
                Time.captureFramerate = rate;
                stage.Tilt(pad.rightStick, new Vector2(0.6f, 0f));
                yield return null;
                float sum = 0f;
                for (int i = 0; i < rate; i++)
                {
                    yield return null;
                    sum += Now.Look.x;
                }
                turned.Add(sum);
            }
            Debug.Log("[Input] right stick at 0.6 for one second at 30, 60, 240 fps: " + string.Join(", ", turned) + " degrees");
            float expected = 210f * Mathf.Pow((0.6f - 0.15f) / 0.8f, 1.8f);
            foreach (float t in turned) Assert.AreEqual(expected, t, expected * 0.01f);
        }

        [UnityTest]
        public IEnumerator SpeedAndInvertAreThePlayersChoice()
        {
            Time.captureFramerate = 60;
            var o = reader.Options;
            o.MouseSpeed = new Vector2(2f, 0.5f);
            o.InvertMouseY = true;
            stage.Slide(mouse, new Vector2(10f, 10f));
            yield return null;
            Assert.AreEqual(10f * 0.105f * 2f, Now.Look.x, 0.001f);
            Assert.AreEqual(-10f * 0.085f * 0.5f, Now.Look.y, 0.001f);
            o.StickSpeed = new Vector2(0.5f, 2f);
            o.InvertStickX = true;
            stage.Tilt(pad.rightStick, new Vector2(1f, 0f));
            yield return null;
            Assert.AreEqual(-210f * 0.5f / 60f, Now.Look.x, 0.01f);
            stage.Tilt(pad.rightStick, new Vector2(0f, 1f));
            yield return null;
            Assert.AreEqual(130f * 2f / 60f, Now.Look.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator TheCameraNeverWorksAgainstASlowStick()
        {
            // running to the side the camera would drift round behind the orangutan
            stage.Ape.ExternalInput = false;
            Time.captureFramerate = 240;
            yield return InputStage.Until(() => stage.Ape.State == ApeState.Ground, 3f);
            stage.Tilt(pad.leftStick, Vector2.right);
            yield return InputStage.Until(() => false, 0.5f);
            stage.Tilt(pad.rightStick, new Vector2(-0.22f, 0f));
            yield return null;
            float asked = 0f, yaw = stage.Game.Cam.Yaw, most = 0f;
            for (float end = Time.time + 2.5f; Time.time < end;)
            {
                asked += Now.Look.x;        // the camera turns by this after this code has run
                most = Mathf.Max(most, Mathf.Abs(Now.Look.x));
                yield return null;
            }
            Debug.Log("[Input] slow stick: asked " + asked + ", turned " + Mathf.DeltaAngle(yaw, stage.Game.Cam.Yaw) + ", most per frame " + most);
            Assert.Less(most, 0.05f, "Too fast to prove anything");
            Assert.AreEqual(asked, Mathf.DeltaAngle(yaw, stage.Game.Cam.Yaw), 0.05f, "The camera turned by itself against the stick");
            // and it does help once the thumb is off it
            stage.Tilt(pad.rightStick, Vector2.zero);
            yaw = stage.Game.Cam.Yaw;
            stage.Tilt(pad.leftStick, Vector2.left);        // the other way, with room to run
            yield return InputStage.Until(() => false, 2.5f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw, stage.Game.Cam.Yaw)), 3f, "The gentle help is gone");
        }

        // ------------------------------------------------------------------ sticks
        [Test]
        public void DeadZoneAndCurve()
        {
            var shape = new StickShape(0.2f, 0.9f, 2f);
            Assert.AreEqual(Vector2.zero, shape.Apply(new Vector2(0.14f, 0.14f)));
            Assert.Greater(shape.Apply(new Vector2(0.21f, 0f)).x, 0f);
            Assert.Less(shape.Apply(new Vector2(0.21f, 0f)).x, 0.01f, "It jumps at the edge of the dead zone");
            Assert.AreEqual(0.25f, shape.Apply(new Vector2(0.55f, 0f)).x, 0.001f);
            Assert.AreEqual(1f, shape.Apply(new Vector2(0f, -0.9f)).magnitude, 0.001f);
            Assert.AreEqual(1f, shape.Apply(new Vector2(0.9f, 0.9f)).magnitude, 0.001f, "A diagonal is not longer");
            var raw = new Vector2(0.5f, 0.1f);
            Assert.Less(Vector2.Angle(raw, shape.Apply(raw)), 0.01f, "The direction snaps to an axis");
            float last = 0f;
            for (float x = 0f; x <= 1f; x += 0.01f)
            {
                float now = shape.Apply(new Vector2(x, 0f)).x;
                Assert.GreaterOrEqual(now, last - 0.0001f);
                last = now;
            }
        }

        [UnityTest]
        public IEnumerator WalkingSpeedFollowsTheStick()
        {
            stage.Ape.ExternalInput = false;
            yield return InputStage.Until(() => stage.Ape.State == ApeState.Ground, 3f);
            var speeds = new List<float>();
            foreach (float tilt in new[] { 0.1f, 0.4f, 0.65f, 1f })
            {
                stage.Tilt(pad.leftStick, new Vector2(0f, tilt));
                yield return InputStage.Until(() => false, 0.7f);
                speeds.Add(stage.Ape.Velocity.magnitude);
            }
            Debug.Log("[Input] walking at 0.1, 0.4, 0.65 and full tilt: " + string.Join(", ", speeds) + " m/s");
            Assert.Less(speeds[0], 0.1f, "It walks inside the dead zone");
            Assert.Greater(speeds[1], 0.3f);
            Assert.Greater(speeds[2], speeds[1] + 0.5f);
            Assert.AreEqual(stage.Ape.Tuning.RunSpeed, speeds[3], 0.3f);
        }

        // ------------------------------------------------------------------ devices
        [UnityTest]
        public IEnumerator PromptsFollowTheDeviceInUse()
        {
            int changes = 0;
            reader.DeviceChanged += () => changes++;
            var labels = stage.Local.Labels;
            int told = 0;
            labels.Changed += () => told++;
            Assert.AreEqual("Space", labels.GlyphOf(HudAction.Traverse).Text);

            // drift and knocks
            stage.Tilt(pad.leftStick, new Vector2(0.25f, 0f));
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(PromptDevice.KeyboardMouse, reader.Device, "A drifting stick changed the prompts");
            stage.Tilt(pad.leftStick, new Vector2(0.8f, 0f));
            yield return null;
            Assert.AreEqual(PromptDevice.Generic, reader.Device);
            Assert.AreEqual("A", labels.GlyphOf(HudAction.Traverse).Text);
            stage.Tilt(pad.leftStick, Vector2.zero);
            yield return null;
            Time.captureFramerate = 60;
            for (int i = 0; i < 6; i++)
            {
                stage.Slide(mouse, new Vector2(4f, 0f));
                yield return null;
            }
            Assert.AreEqual(PromptDevice.Generic, reader.Device, "A knock against the table changed the prompts");
            for (int i = 0; i < 8; i++)
            {
                stage.Slide(mouse, new Vector2(20f, 5f));
                yield return null;
            }
            Assert.AreEqual(PromptDevice.KeyboardMouse, reader.Device);

            // any button at all, also one that does nothing, and in the pause menu too
            yield return stage.Tap(pad.dpad.up);
            Assert.AreEqual(PromptDevice.Generic, reader.Device);
            yield return stage.Tap(keys.tKey);
            Assert.AreEqual(PromptDevice.KeyboardMouse, reader.Device);
            yield return stage.Tap(keys.escapeKey);
            Assert.IsTrue(ConceptRuntime.Paused);
            yield return null;
            yield return stage.Tap(pad.dpad.down);
            Assert.AreEqual(PromptDevice.Generic, reader.Device);
            Assert.AreEqual(5, changes);
            Assert.AreEqual(5, told);
        }

        [UnityTest]
        public IEnumerator EachMakeHasItsOwnNames()
        {
            var labels = stage.Local.Labels;
            var xbox = InputSystem.AddDevice<XInputController>();
            var sony = InputSystem.AddDevice<DualShockGamepad>();
            yield return null;
            yield return stage.Tap(xbox.buttonSouth);
            Assert.AreEqual(PromptDevice.Xbox, reader.Device);
            Assert.AreEqual("A", labels.GlyphOf(HudAction.Traverse).Text);
            Assert.AreEqual("RT", labels.GlyphOf(HudAction.Use).Text);
            Assert.AreEqual("Menu", labels.GlyphOf(HudAction.Pause).Text);
            Assert.AreEqual("xbox/rightTrigger", labels.NameOf(HudAction.Use, PromptDevice.Xbox).GlyphKey);
            labels.IsDriving = true;
            Assert.AreEqual("RB", labels.GlyphOf(HudAction.Use).Text, "In the cart the trigger accelerates");
            labels.IsDriving = false;
            yield return stage.Tap(sony.buttonNorth);
            Assert.AreEqual(PromptDevice.PlayStation, reader.Device);
            Assert.AreEqual(VectorShapeKind.Cross, labels.GlyphOf(HudAction.Traverse).Shape);
            Assert.AreEqual(VectorShapeKind.Square, labels.GlyphOf(HudAction.Interact).Shape);
            Assert.AreEqual("Cross", labels.GlyphOf(HudAction.Traverse).Text);
            Assert.AreEqual("R2", labels.GlyphOf(HudAction.Use).Text);
            Assert.AreEqual("Options", labels.GlyphOf(HudAction.Pause).Text);
            yield return stage.Tap(keys.wKey);
            Assert.AreEqual("WASD", labels.GlyphOf(HudAction.Move).Text);
            Assert.AreEqual("Mouse", labels.GlyphOf(HudAction.Look).Text);
            Assert.AreEqual("LMB", labels.GlyphOf(HudAction.Use).Text);
            Assert.AreEqual("Shift", labels.GlyphOf(HudAction.Handbrake).Text);
            Assert.AreEqual("Esc", labels.GlyphOf(HudAction.Back).Text);
            Assert.AreEqual("Enter", labels.GlyphOf(HudAction.Submit).Text);
            Assert.AreEqual("keyboard/w+a+s+d", labels.NameOf(HudAction.Move, PromptDevice.KeyboardMouse).GlyphKey);
            foreach (PromptDevice device in System.Enum.GetValues(typeof(PromptDevice)))
            {
                var row = new List<string>();
                foreach (HudAction action in System.Enum.GetValues(typeof(HudAction)))
                {
                    if (action == HudAction.None) continue;
                    var name = labels.NameOf(action, device);
                    row.Add(action + "=" + name.Text);
                    Assert.IsFalse(name.Text.Length == 0 || name.Text == "none", action + " has no name on " + device);
                }
                Debug.Log("[Input] " + device + ": " + string.Join(", ", row));
            }
        }

        [UnityTest]
        public IEnumerator TwoReadersWithTwoDevicesDoNotCross()
        {
            var second = InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            reader.AssignDevices(keys, mouse);
            var other = stage.AddReader(pad);
            yield return null;
            stage.Down(keys.wKey);
            stage.Down(keys.spaceKey);
            yield return null;
            Assert.IsTrue(reader.Current.Traverse.Pressed && reader.Current.Move.y > 0.9f);
            Assert.IsFalse(other.Current.Traverse.Pressed || other.Current.Move != Vector2.zero, "The second player hears the first one's keys");
            stage.Down(pad.buttonWest);
            stage.Tilt(pad.leftStick, Vector2.left);
            stage.Slide(mouse, new Vector2(30f, 0f));
            yield return null;
            Assert.IsTrue(other.Current.Interact && other.Current.Move.x < -0.9f);
            Assert.AreEqual(Vector2.zero, other.Current.Look);
            Assert.IsFalse(reader.Current.Interact);
            Assert.Less((reader.Current.Move - Vector2.up).magnitude, 0.001f);
            Assert.Greater(reader.Current.Look.x, 0f);
            Assert.AreEqual(PromptDevice.KeyboardMouse, reader.Device);
            Assert.AreEqual(PromptDevice.Generic, other.Device);

            // somebody else's controller belongs to neither
            stage.Down(second.buttonSouth);
            yield return null;
            Assert.IsFalse(reader.Current.Traverse.Pressed || other.Current.Traverse.Pressed);

            // bindings are apart too
            Assert.IsTrue(other.Rebinds.TrySet(other.Actions.FindAction(InputNames.CallCart), 1, "<Gamepad>/leftStickPress", false, new List<InputRebindConflict>()));
            Assert.AreEqual("<Gamepad>/buttonNorth", reader.Actions.FindAction(InputNames.CallCart).bindings[1].effectivePath);

            // off, as on somebody else's machine
            other.enabled = false;
            Assert.AreEqual(Vector2.zero, other.Current.Move);
            stage.Up(pad.buttonWest);
            yield return null;
            stage.Down(pad.buttonWest);
            yield return null;
            Assert.IsFalse(other.Current.Interact);
        }

        [UnityTest]
        public IEnumerator LosingFocusLetsGoOfEverything()
        {
            reader.Options.ToggleHandbrake = true;
            reader.SetContext(true, true, true);
            stage.Down(keys.wKey);
            stage.Down(mouse.leftButton);
            stage.Tilt(pad.rightStick, Vector2.right);
            yield return stage.Tap(keys.leftShiftKey);
            Assert.IsTrue(Now.Move.y > 0f && Now.Use.Held && Now.IsLooking && Now.Handbrake);
            reader.SendMessage("OnApplicationFocus", false);
            Assert.AreEqual(default(InputFrame), Now, "Not at once");
            stage.Down(pad.buttonSouth);
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Assert.AreEqual(default(InputFrame), Now, "It listens in the background");
            }
            reader.SendMessage("OnApplicationFocus", true);
            yield return null;
            Assert.IsFalse(Now.Use.Held || Now.Use.Pressed || Now.Traverse.Pressed || Now.Handbrake, "Something pressed before is back");
            stage.Up(pad.buttonSouth);
            yield return null;
            yield return PressedOnce("Traverse", pad.buttonSouth, f => f.Traverse.Pressed);
        }

        [UnityTest]
        public IEnumerator UnpluggingPausesSoloAndSaysWhy()
        {
            string said = null;
            stage.Local.ControllerLost += text => said = text;
            stage.Tilt(pad.leftStick, Vector2.up);
            yield return null;
            Assert.AreEqual(PromptDevice.Generic, reader.Device);
            InputSystem.RemoveDevice(pad);
            yield return null;
            Assert.IsTrue(ConceptRuntime.Paused, "The game goes on without a controller");
            Assert.IsNotNull(said);
            Assert.AreEqual(said, stage.Local.PauseReason);
            Assert.AreEqual(PromptDevice.KeyboardMouse, reader.Device);
            Assert.AreEqual(Vector2.zero, Now.Move);
            yield return stage.Tap(keys.escapeKey);
            Assert.IsFalse(ConceptRuntime.Paused, "No way back with the keyboard");
            Assert.IsNull(stage.Local.PauseReason);
            // back in, it simply works
            LogAssert.ignoreFailingMessages = true;     // the fixture checks a cache that only it switches on, and finds the old tilt in it
            InputSystem.AddDevice(pad);
            yield return null;
            yield return PressedOnce("Traverse", pad.buttonSouth, f => f.Traverse.Pressed);

            // a controller nobody was using
            var spare = InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            yield return null;
            said = null;
            InputSystem.RemoveDevice(spare);
            yield return null;
            Assert.IsFalse(ConceptRuntime.Paused);
            Assert.IsNull(said);

            // co-op: the other one plays on
            stage.Local.IsSolo = false;
            reader.AssignDevices(pad);
            yield return stage.Tap(pad.buttonEast);
            InputSystem.RemoveDevice(pad);
            yield return null;
            Assert.IsFalse(ConceptRuntime.Paused);
            Assert.IsNotNull(said);
            Assert.AreEqual(default(InputFrame), Now);
            InputSystem.AddDevice(pad);
            yield return null;
            yield return PressedOnce("Traverse", pad.buttonSouth, f => f.Traverse.Pressed);
        }

        [UnityTest]
        public IEnumerator SharedKeysAreLeftToThisGameOnlyWhileItRuns()
        {
            Assert.IsTrue(ConceptServices.Ensure().LeavesKeysToGame);
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Hub");
            Assert.IsFalse(ConceptServices.Ensure().LeavesKeysToGame, "Escape and F3 are dead in the hub");
        }

        [UnityTest]
        public IEnumerator ReadingMakesNoGarbage()
        {
            stage.Down(keys.wKey);
            stage.Tilt(pad.rightStick, new Vector2(0.5f, 0.2f));
            stage.Slide(mouse, new Vector2(3f, 1f));
            yield return null;
            reader.Sample();
            Assert.That(() => reader.Sample(), Is.Not.AllocatingGCMemory());
            yield return stage.Tap(pad.startButton);
            yield return null;
            reader.Sample();
            Assert.That(() => reader.Sample(), Is.Not.AllocatingGCMemory());
        }
    }
}
