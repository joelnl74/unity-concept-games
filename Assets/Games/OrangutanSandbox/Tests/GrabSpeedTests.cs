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
            yield return GrabFromTheStreet(t => { t.MaxStretch = 0.15f; t.StretchPerSpeed = 0.1f; });
            float most = 0f, end = Time.time + 1.5f;
            while (Time.time < end) { most = Mathf.Max(most, game.Ape.ArmStretch); yield return null; }
            Assert.Greater(most, 0.05f, "The arm did not stretch");
            Assert.LessOrEqual(most, 0.151f);
            Assert.Less(game.Ape.ArmStretch, 0.01f, "The arm stayed stretched");
        }

        [UnityTest]
        public IEnumerator TheTuningAssetIsInPlace()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            Assert.AreEqual("OrangutanTuning", SandboxGame.Instance.Ape.Tuning.name);
        }
    }
}
