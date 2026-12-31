using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The rules around a single grab. How much speed a whole run keeps is measured by SignatureStuntTests.</summary>
    public class GrabSpeedTests
    {
        SandboxGame game;
        OrangutanTuning tuning;

        IEnumerator GrabFromTheStreet(System.Action<OrangutanTuning> change)
        {
            Time.captureFramerate = 60;
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            var ape = game.Ape;
            ape.ExternalInput = true;
            ape.Tuning = tuning = Object.Instantiate(ape.Tuning);      // never write to the real asset
            change(tuning);
            ape.Teleport(new Vector3(-37f, 0.4f, 4.6f));
            game.Cam.Yaw = 0f;
            game.Cam.Pitch = -15f;
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0, ape.GrabCount);
            StringAssert.Contains("none yet", game.DebugStatus());
            ape.PressTraverse();
            float end = Time.time + 3f;
            while (ape.GrabCount == 0 && Time.time < end) yield return null;
            Assert.AreEqual(1, ape.GrabCount, "Never grabbed anything");
            Debug.Log("[GrabSpeed] " + game.DebugStatus().Replace("\n", " ; "));
        }

        [TearDown]
        public void RestoreClock() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator ReturnedSpeedIsCappedAndShown()
        {
            yield return GrabFromTheStreet(t => { t.KeepAtLeast = 1f; t.ReturnShare = 1f; t.MaxReturn = 0.4f; });
            var g = game.Ape.LastGrab;
            Assert.Greater(g.Before, 1f);
            Assert.Greater(g.Returned, 0f);
            Assert.LessOrEqual(g.Returned, 0.4f + 1e-4f);
            StringAssert.Contains("kept " + (g.Kept * 100f).ToString("0") + "%", game.DebugStatus());
        }

        [UnityTest]
        public IEnumerator TheArmGivesAndComesBack()
        {
            // a flight arrives square to the arm, so this is somebody who falls into it: straight down at 4 m/s
            yield return GrabFromTheStreet(t => { t.MaxStretch = 0.15f; t.StretchPerSpeed = 0.1f; });
            var tuning = game.Ape.Tuning;
            var swing = new SwingMotor();
            var hand = new Vector3(600f, 40f, 600f);
            swing.Take(hand + Vector3.down * tuning.ArmLength, Vector3.down * 4f, Vector3.zero);
            float most = 0f, now = 0f;
            for (int i = 0; i < 75; i++)
            {
                swing.Step(hand, Vector3.zero, Vector3.zero, Vector3.zero, tuning.DragIdle, tuning.MaxSwingSpeed, tuning, 0.02f);
                now = (swing.Position - hand).magnitude - tuning.ArmLength;
                most = Mathf.Max(most, now);
            }
            Assert.Greater(most, 0.05f, "The arm did not stretch");
            Assert.LessOrEqual(most, 0.151f);
            Assert.Less(now, 0.01f, "The arm stayed stretched");
        }

        [UnityTest]
        public IEnumerator TheTuningAssetIsInPlace()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            Assert.AreEqual("OrangutanTuning", SandboxGame.Instance.Ape.Tuning.name);
        }
    }
}
