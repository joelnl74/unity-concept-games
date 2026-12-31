using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Which hold is next: the one the stick points at, and the near one for somebody who hangs still.</summary>
    public sealed class HoldChoiceTests
    {
        private const float High = 6f;      // m, holds above the floor

        private ClimbStage stage;
        private OrangutanController ape;

        private string Where => ape.State + ", target " + (ape.Target != null ? ape.Target.name : "none");

        [SetUp]
        public void SetUp() => stage = new ClimbStage();

        [TearDown]
        public void CleanUp() => stage.CleanUp();

        private IEnumerator Load()
        {
            yield return stage.Load();
            ape = stage.Ape;
        }

        private void Ready()
        {
            stage.Game.Level.Collect();
            Physics.SyncTransforms();
        }

        /// <summary>One hold where the camera looks, one where the stick points.</summary>
        [UnityTest]
        public IEnumerator TheStickChoosesTheHold([Values(90f, 180f)] float angle)
        {
            yield return Load();
            Vector3 way = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Grip from = stage.Hold("From", new Vector3(0f, High, 0f));
            stage.Hold("Camera", new Vector3(0f, High, 5f));
            Grip meant = stage.Hold("Stick", new Vector3(0f, High, 0f) + way * 5f);
            Ready();
            ape.HangFrom(from);
            yield return ClimbStage.Wait(0.3f);
            ape.ExternalMove = way;
            yield return ClimbStage.Wait(0.1f);
            stage.Game.Cam.Yaw = 0f;
            yield return ClimbStage.Until(() => ape.Target == meant, 0.1f);
            Assert.AreEqual(meant, ape.Target, Where);
        }

        /// <summary>Two holds in line, 4 and 8 m away. Somebody who hangs still means the near one.</summary>
        [UnityTest]
        public IEnumerator HangingStillTheNearHoldIsNext()
        {
            yield return Load();
            Grip from = stage.Hold("From", new Vector3(0f, High, 0f));
            Grip near = stage.Hold("Near", new Vector3(0f, High, 4f));
            stage.Hold("Far", new Vector3(0f, High, 8f));
            Ready();
            ape.HangFrom(from);
            yield return ClimbStage.Wait(1.5f);
            Assert.AreEqual(near, ape.Target, Where);
        }
    }
}
