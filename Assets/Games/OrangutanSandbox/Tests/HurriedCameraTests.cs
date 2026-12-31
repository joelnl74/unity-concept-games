using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Round a narrow corner the camera turns by itself. With real keys, because those count from the view.</summary>
    public class HurriedCameraTests
    {
        private readonly InputStage stage = new();

        [UnitySetUp]
        public IEnumerator Open() => stage.Open();

        [UnityTearDown]
        public IEnumerator Close() => stage.Close();

        [UnityTest]
        public IEnumerator WayStaysStraightWhileTheCameraHurriesRoundTheBoat()
        {
            Time.captureFramerate = 60;
            Keyboard keys = InputSystem.AddDevice<Keyboard>();
            yield return InputStage.Until(() => stage.Ape.State == ApeState.Ground, 5f);
            stage.Ape.Teleport(new Vector3(81.9f, 2.1f, -17.6f));
            stage.Game.Cam.Yaw = 180f;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
            }
            float before = stage.Game.Cam.Yaw;
            stage.Down(keys.wKey);
            yield return InputStage.Until(() => stage.Ape.transform.position.z < -21.4f, 3f);
            stage.Up(keys.wKey);
            stage.Down(keys.dKey);
            yield return null;
            yield return null;
            yield return null;
            Vector3 way = stage.Ape.MoveInput;
            float bend = 0f, turned = 0f;
            for (int i = 0; i < 50; i++)
            {
                yield return null;
                bend = Mathf.Max(bend, Vector3.Angle(way, stage.Ape.MoveInput));
                turned = Mathf.Max(turned, Mathf.Abs(Mathf.DeltaAngle(before, stage.Game.Cam.Yaw)));
            }
            Assert.Greater(turned, 45f, "The camera comes round the corner");
            // the slow drift that always follows the direction of travel turns it a little before the hurry begins
            Assert.Less(bend, 10f, "The way it walks bends with the view");
            stage.Up(keys.dKey);
            yield return null;
            yield return null;
            yield return null;
            float off = Vector3.Angle(stage.Game.Cam.Forward, Quaternion.Euler(stage.Game.Cam.Pitch, stage.Game.Cam.Yaw, 0f) * Vector3.forward);
            Assert.Less(off, 0.1f, "Forward is where the camera looks again");
        }
    }
}
