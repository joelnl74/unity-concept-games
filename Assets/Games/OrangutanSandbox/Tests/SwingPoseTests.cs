using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// How the orangutan looks on a hold: never on its head, hand on the bar, and not the same way twice in a row.
    /// OSB_SHOTS saves a row of side views for every way to hang.
    /// </summary>
    public class SwingPoseTests
    {
        SandboxGame game;
        OrangutanPose pose;
        CameraProbe probe;

        IEnumerator Load()
        {
            Time.captureFramerate = 60;
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            game.Ape.ExternalInput = true;
            pose = game.Ape.GetComponent<OrangutanPose>();
            probe = new GameObject("Probe").AddComponent<CameraProbe>();
            probe.Game = game;
            probe.Folder = System.Environment.GetEnvironmentVariable("OSB_SHOTS");
            yield return new WaitForSeconds(0.3f);
        }

        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        /// <summary>Pushes until the swing carries the body over the bar, the case that used to end in a handstand.</summary>
        [UnityTest]
        public IEnumerator ABigSwingNeverStandsItOnItsHead([Values(0, 1, 2, 3)] int style)
        {
            yield return Load();
            var ape = game.Ape;
            pose.ExternalStyle = style;
            var hold = game.Level.Grips.First(g => g.Name == "roof_bakery_0");
            ape.HangFrom(hold);
            game.Cam.Yaw = 90f;
            game.Cam.Snap();
            float highest = -9f, worst = 0f, worstTurn = 0f, hand = 0f;
            int bucket = -9, shots = 0;
            string worstAt = null, turnAt = null;
            var last = Quaternion.identity;
            probe.EachFrame = p =>
            {
                if (ape.State != ApeState.Swing || ape.StateTime < 0.2f) { last = pose.BodyRotation; return; }
                float angle = Vector3.SignedAngle(Vector3.up, ape.SwingUp, Vector3.back), tilt = Vector3.Angle(Vector3.up, pose.BodyUp);
                highest = Mathf.Max(highest, ape.Centre.y - hold.Position.y);
                if (tilt > worst) { worst = tilt; worstAt = "arm at " + angle.ToString("0"); }
                float turn = Quaternion.Angle(last, pose.BodyRotation) / Time.deltaTime;
                if (turn > worstTurn) { worstTurn = turn; turnAt = "arm at " + angle.ToString("0"); }
                last = pose.BodyRotation;
                hand = Mathf.Max(hand, (pose.HoldingHand - hold.Position).magnitude);
                int b = Mathf.RoundToInt(angle / 30f);
                if (b == bucket || shots >= 40) return;
                bucket = b;
                var cam = game.Cam.transform;
                cam.position = hold.Position + new Vector3(1.6f, 0.5f, -2.9f);
                cam.LookAt(hold.Position + Vector3.down * 0.1f);
                p.Shot("pose_" + style + "_" + (shots++).ToString("00"));
            };
            float end = Time.time + 9f;
            while (Time.time < end)
            {
                ape.ExternalMove = ape.Velocity.x < -0.1f ? Vector3.left : Vector3.right;      // pumps in time with the swing
                yield return null;
            }
            Debug.Log("[Pose] style " + style + ": body " + highest.ToString("0.00") + " m over the hold, tilt at most " + worst.ToString("0") + " (" + worstAt + "), fastest turn " + worstTurn.ToString("0") + " deg/s (" + turnAt + "), hand at most " + hand.ToString("0.00") + " m off the hold");
            Assert.AreEqual(ApeState.Swing, ape.State);
            Assert.Greater(highest, 0.6f, "This swing was meant to go over the bar");
            Assert.Less(worst, 85f, "The body is drawn upside down, " + worstAt);
            Assert.Less(worstTurn, 900f, "The body snaps round, " + turnAt);
            Assert.Less(hand, 0.12f, "The hand is not on the hold");
        }

        [UnityTest]
        public IEnumerator HoldsAreTakenInDifferentWays()
        {
            yield return Load();
            var seen = new List<int>();
            foreach (var g in game.Level.Grips.Where((g, i) => i % 3 == 0))
            {
                game.Ape.HangFrom(g);
                yield return null;
                yield return null;
                seen.Add(pose.GrabStyle);
            }
            Debug.Log("[Pose] styles: " + string.Join(" ", seen));
            Assert.GreaterOrEqual(seen.Distinct().Count(), 3);
            for (int i = 1; i < seen.Count; i++) Assert.AreNotEqual(seen[i - 1], seen[i], "The same way twice in a row, at hold " + i);
        }

        /// <summary>The marker is for finding the next hold. It stays away while the player is aiming something on foot.</summary>
        [UnityTest]
        public IEnumerator NoMarkerWhileCarryingOnFootOrParked()
        {
            yield return Load();
            var ape = game.Ape;
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(new Vector3(-37f, 0.4f, 4.6f));
            game.Cam.Yaw = 0f;
            yield return new WaitForSeconds(0.6f);
            Assert.IsNotNull(ape.Target);
            Assert.AreSame(ape.Target, game.Highlight.Shown);
            var prop = game.Level.Props.First(p => !p.IsBlower && !p.Held && !p.IsForSale && p.Belonging == null);      // goods on a shelf are never offered
            prop.transform.position = prop.Body.position = ape.Centre + Vector3.forward * 0.7f;
            Physics.SyncTransforms();
            float end = Time.time + 0.5f;
            while (ape.NearProp == null && Time.time < end) yield return null;
            ape.PressInteract();
            yield return null;
            yield return null;
            Assert.IsNotNull(ape.Carried);
            Assert.IsNull(game.Highlight.Shown, "The marker is in the way while aiming");
            Assert.IsNotNull(ape.Target, "Space must still work");
            ape.PressTraverse();
            Assert.AreEqual(ApeState.Reach, ape.State);
        }
    }
}
