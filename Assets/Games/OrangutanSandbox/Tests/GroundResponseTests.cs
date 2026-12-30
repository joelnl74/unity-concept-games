using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// How quickly the orangutan answers the stick on foot. The numbers were measured before it went on all fours; the drawn
    /// gait may never make any of them more than 5 % worse.
    /// </summary>
    public class GroundResponseTests
    {
        private const float Slack = 1.05f;
        private static readonly Vector3 Far = new Vector3(600f, 20f, 600f);

        private SandboxGame game;
        private OrangutanController ape;
        private GameObject floor;

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            if (floor != null)
            {
                Object.Destroy(floor);
            }
        }

        private IEnumerator Load()
        {
            yield return StyleCapture.Load();
            game = SandboxGame.Instance;
            game.Level.Area.enabled = false;        // it would fetch the orangutan back
            ape = game.Ape;
            Time.captureFramerate = 100;            // two frames per physics step
            floor = new GameObject("Floor");
            floor.transform.position = Far + Vector3.down * 0.5f;
            floor.AddComponent<BoxCollider>().size = new Vector3(200f, 1f, 200f);
            yield return Stand();
        }

        private IEnumerator Stand()
        {
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(Far + Vector3.up * 0.05f);
            yield return StyleCapture.Wait(1f);
            Assert.AreEqual(ApeState.Ground, ape.State);
        }

        private IEnumerator Until(System.Func<bool> done)
        {
            for (float end = Time.time + 3f; !done();)
            {
                Assert.Less(Time.time, end, "It never got there");
                yield return new WaitForFixedUpdate();
            }
        }

        /// <summary>Lets go of a waiting time right after a physics step, so that every measurement starts at the same point.</summary>
        private static IEnumerator Settle(float seconds)
        {
            yield return StyleCapture.Wait(seconds);
            yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator StartsStopsAndTurnsAsQuicklyAsOnTwoLegs()
        {
            yield return Load();
            yield return Settle(0.1f);
            float full = ape.Tuning.RunSpeed * 0.98f, from = Time.fixedTime;
            ape.ExternalMove = Vector3.forward;
            yield return Until(() => ape.Velocity.z >= full && Mathf.Abs(Mathf.DeltaAngle(ape.Facing, 0f)) < 5f);
            float start = Time.fixedTime - from;
            yield return Settle(0.5f);

            Vector3 at = ape.Body.position;
            from = Time.fixedTime;
            ape.ExternalMove = Vector3.zero;
            yield return Until(() => ape.Velocity.magnitude < 0.05f);
            float stop = Time.fixedTime - from, distance = (ape.Body.position - at).magnitude;

            yield return Settle(0.5f);
            from = Time.fixedTime;
            ape.ExternalMove = Vector3.back;
            yield return Until(() => ape.Velocity.z <= -full && Mathf.Abs(Mathf.DeltaAngle(ape.Facing, 180f)) < 5f);
            float standingTurn = Time.fixedTime - from;

            yield return Settle(0.5f);
            from = Time.fixedTime;
            ape.ExternalMove = Vector3.forward;
            yield return Until(() => ape.Velocity.z >= full && Mathf.Abs(Mathf.DeltaAngle(ape.Facing, 0f)) < 5f);
            float reversal = Time.fixedTime - from;

            yield return Settle(0.5f);
            from = Time.fixedTime;
            ape.ExternalMove = Vector3.right;
            yield return Until(() => ape.Velocity.x >= full && Mathf.Abs(Mathf.DeltaAngle(ape.Facing, 90f)) < 5f);
            float corner = Time.fixedTime - from;

            yield return Settle(0.5f);
            float ground = ape.Body.position.y, top = 0f;
            from = Time.fixedTime;
            ape.PressTraverse();
            float leaves = 0f;
            while (Time.fixedTime - from < 1.5f && (leaves == 0f || ape.State != ApeState.Ground))
            {
                yield return new WaitForFixedUpdate();
                top = Mathf.Max(top, ape.Body.position.y - ground);
                if (leaves == 0f && ape.Body.position.y - ground > 0.02f)
                {
                    leaves = Time.fixedTime - from;
                }
            }

            Debug.Log("[Response] " + string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "full speed {0:0.000} s, stop {1:0.000} s in {2:0.000} m, turn from standing {3:0.000} s, reversal {4:0.000} s, corner {5:0.000} s, jump off after {6:0.000} s, {7:0.000} m high, capsule {8:0.00} x {9:0.00}",
                start, stop, distance, standingTurn, reversal, corner, leaves, top, ape.Size.Radius, ape.Size.Height));
            // measured the same way while it still ran on two legs
            Assert.LessOrEqual(start, 0.160f * Slack, "Slower to full speed");
            Assert.LessOrEqual(stop, 0.220f * Slack, "Slower to stop");
            Assert.LessOrEqual(distance, 0.660f * Slack, "Slides further");
            Assert.LessOrEqual(standingTurn, 0.300f * Slack, "Slower to turn round from standing");
            Assert.LessOrEqual(reversal, 0.320f * Slack, "Slower to turn round at speed");
            Assert.LessOrEqual(corner, 0.220f * Slack, "Slower round a corner");
            Assert.LessOrEqual(leaves, 0.021f, "The jump waits");
            Assert.AreEqual(1.712f, top, 0.03f, "Another jump");
            Assert.AreEqual(0.30f, ape.Size.Radius, 1e-3f);
            Assert.AreEqual(1.16f, ape.Size.Height, 1e-3f);
        }
    }
}
