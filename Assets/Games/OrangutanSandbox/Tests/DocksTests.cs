using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The three docks for the small boats: the railing of the boardwalk is open there, and one just walks down.</summary>
    public class DocksTests
    {
        private const float Boardwalk = 0.14f, Dock = -0.63f, Street = -7.2f, FarDown = -25f, RailingZ = -9.7f, End = -36.5f, FreeSide = 0.7f;

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
        }

        /// <summary>Straight down the ramp and back up, in the middle and near both edges of it, without a jump and without a hand on anything.</summary>
        [UnityTest]
        public IEnumerator OneWalksDownAndBackUp([Values(-40f, 2f, 44f)] float dock, [Values(-0.6f, 0f, 0.6f)] float beside)
        {
            yield return StyleCapture.Load(60);
            OrangutanController ape = SandboxGame.Instance.Ape;
            ape.Teleport(new Vector3(dock + beside, Boardwalk + 0.2f, Street));
            yield return StyleCapture.Wait(0.5f);
            foreach (float end in new[] { FarDown, Street })
            {
                Vector3 way = end < ape.transform.position.z ? Vector3.back : Vector3.forward;
                float lowest = 99f;
                for (float late = Time.time + 6f; Time.time < late && Vector3.Dot(new Vector3(0f, 0f, end) - ape.transform.position, way) > 0f;)
                {
                    // on the dock crates and a lamp stand at the edges: along its middle there
                    float x = ape.transform.position.z < -12.8f ? dock : dock + beside;
                    ape.ExternalMove = (way + Vector3.right * Mathf.Clamp(x - ape.transform.position.x, -0.5f, 0.5f)).normalized;
                    yield return null;
                    Assert.IsTrue(ape.State == ApeState.Ground || ape.State == ApeState.Air, ape.State + " at " + ape.transform.position);
                    lowest = Mathf.Min(lowest, ape.transform.position.y);
                }
                ape.ExternalMove = Vector3.zero;
                Assert.LessOrEqual(Vector3.Dot(new Vector3(0f, 0f, end) - ape.transform.position, way), 0f, "Stopped at " + ape.transform.position);
                Assert.Greater(lowest, Dock - 0.1f, "Never in the water");
                yield return StyleCapture.Wait(0.3f);
                Assert.AreEqual(end == Street ? Boardwalk : Dock, ape.transform.position.y, 0.1f);
            }
        }

        /// <summary>Past the lobster pots to the end. Without the button it holds on to nothing: no post, no crate and not the edge.</summary>
        [UnityTest]
        public IEnumerator OneWalksToTheEndWithoutHoldingOnToAnything([Values(-40f, 2f, 44f)] float dock)
        {
            yield return StyleCapture.Load(60);
            OrangutanController ape = SandboxGame.Instance.Ape;
            ape.Teleport(new Vector3(dock + FreeSide, Dock + 0.2f, -14.5f));
            yield return StyleCapture.Wait(0.5f);
            for (float late = Time.time + 6f; Time.time < late && ape.transform.position.z > End;)
            {
                ape.ExternalMove = Vector3.back;
                yield return null;
                Assert.IsTrue(ape.State == ApeState.Ground || ape.State == ApeState.Air, ape.State + " at " + ape.transform.position);
                Assert.Greater(ape.transform.position.y, Dock - 0.1f, "Off the dock at " + ape.transform.position);
            }
            ape.ExternalMove = Vector3.zero;
            Assert.LessOrEqual(ape.transform.position.z, End, "Stopped at " + ape.transform.position);
        }

        /// <summary>Between the ramp and the railing there is no gap: straight on beside the ramp it stays up on the boardwalk.</summary>
        [UnityTest]
        public IEnumerator NobodyStepsOffBesideTheRamp([Values(-40f, 2f, 44f)] float dock, [Values(-1.5f, 1.5f)] float beside)
        {
            yield return StyleCapture.Load(60);
            OrangutanController ape = SandboxGame.Instance.Ape;
            ape.Teleport(new Vector3(dock + beside, Boardwalk + 0.2f, Street));
            yield return StyleCapture.Wait(0.5f);
            ape.ExternalMove = Vector3.back;
            yield return StyleCapture.Wait(2f);
            Assert.Greater(ape.transform.position.z, RailingZ, "Through the railing: " + ape.transform.position);
            Assert.AreEqual(Boardwalk, ape.transform.position.y, 0.1f);
        }

        [UnityTest]
        public IEnumerator FromTheStreetAndFromTheDock()
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("Pictures only: set OSB_SHOTS");
            }
            yield return StyleCapture.Load(60);
            foreach ((string name, float x) in new[] { ("west", -40f), ("middle", 2f), ("east", 44f) })
            {
                StyleCapture.Frame(new Vector3(x + 2.6f, 2.6f, -4.6f), new Vector3(x, 0.2f, -14f), 60f);
                yield return null;
                StyleCapture.Shot("dock_" + name + "_street", 1280, 720, false);
                StyleCapture.Frame(new Vector3(x - 0.6f, 1.2f, -17f), new Vector3(x + 0.2f, 0.4f, -9f), 60f);
                yield return null;
                StyleCapture.Shot("dock_" + name + "_dock", 1280, 720, false);
                StyleCapture.Frame(new Vector3(x + 0.5f, 7f, -7.5f), new Vector3(x + 0.5f, 0f, -10.6f), 45f);
                yield return null;
                StyleCapture.Shot("dock_" + name + "_above", 1280, 720, false);
            }
        }
    }
}
