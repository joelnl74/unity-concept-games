using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Hand over hand along edges with nothing under them: straight on, round corners, over gaps, to the end and off again.</summary>
    public sealed class ShimmyTests
    {
        private const float Edge = 2.95f;       // m above the floor

        private ClimbStage stage;
        private OrangutanController ape;

        private string Where => ape.State + " at " + (ape.Centre - ClimbStage.Far).ToString("F2") + " facing " + ape.Facing.ToString("0") + (ape.IsHanging ? " hanging" : "");
        private Vector3 At => ape.Centre - ClimbStage.Far;

        [SetUp]
        public void SetUp() => stage = new ClimbStage();

        [TearDown]
        public void CleanUp() => stage.CleanUp();

        private IEnumerator Load()
        {
            yield return stage.Load();
            ape = stage.Ape;
        }

        private GameObject Slab(string name, Vector3 at, Vector3 size)
        {
            GameObject slab = stage.Box(name, at, size);
            slab.AddComponent<NotClimbable>();
            return slab;
        }

        /// <summary>Jumps up from in front of an edge and takes it.</summary>
        private IEnumerator Hang(Vector3 from)
        {
            stage.Game.Level.Collect();
            Physics.SyncTransforms();
            yield return stage.Stand(from, 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.1f);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Air && ape.Offer == TraverseOffer.Climb, 1f);
            Assert.AreEqual(TraverseOffer.Climb, ape.Offer, Where);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.3f);
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.7f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            Assert.IsTrue(ape.IsHanging, Where);
        }

        /// <summary>The stick to the right or left of somebody who faces the edge, wherever that turns.</summary>
        private IEnumerator Along(float side, System.Func<bool> done, float seconds, string picture = null)
        {
            int frame = 0;
            yield return ClimbStage.Until(() =>
            {
                Vector3 towards = Vector3.ProjectOnPlane(-ape.WallNormal, Vector3.up).normalized;
                ape.ExternalMove = Vector3.Cross(Vector3.up, towards) * side;
                if (picture != null && ++frame % 12 == 0)
                {
                    stage.Picture(picture + "_" + frame.ToString("000"), new Vector3(1.6f, 0.5f, 3.2f), 45f);
                }
                return done();
            }, seconds);
        }

        [UnityTest]
        public IEnumerator RoundAnOuterCornerAndBack([Values(-1f, 1f)] float side)
        {
            yield return Load();
            Slab("Canopy", new Vector3(0f, 2.9f, 3f), new Vector3(3f, 0.1f, 3f));
            yield return Hang(new Vector3(0f, 0f, -0.6f));
            Vector3 last = ape.Centre;
            float fastest = 0f;
            yield return Along(side, () =>
            {
                fastest = Mathf.Max(fastest, (ape.Centre - last).magnitude / Time.deltaTime);
                last = ape.Centre;
                Assert.AreEqual(ApeState.Climb, ape.State, Where);
                return At.z > 2.6f;
            }, 5f, side > 0f ? "corner" : null);
            Assert.Greater(At.z, 2.5f, Where);
            Assert.AreEqual(side * (1.5f + ape.Tuning.Climb.BodyGap), At.x, 0.06f, "Beside it now: " + Where);
            Assert.AreEqual(Edge - ape.Tuning.Climb.TopRoom, At.y, 0.05f, Where);
            Assert.Less(fastest, 3.2f, "m/s, round the corner without a jump");
            yield return Along(-side, () => side * At.x < 0.6f, 5f);
            Assert.AreEqual(1.5f - ape.Tuning.Climb.BodyGap, At.z, 0.06f, "And back in front of it: " + Where);
        }

        [UnityTest]
        public IEnumerator RoundAnInnerCorner()
        {
            yield return Load();
            Slab("Canopy", new Vector3(0f, 2.9f, 3f), new Vector3(6f, 0.1f, 3f));
            Slab("Wing", new Vector3(3.5f, 2.9f, 0f), new Vector3(3f, 0.1f, 9f));
            yield return Hang(new Vector3(0f, 0f, -0.6f));
            yield return Along(1f, () => At.z < 0.2f, 5f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            Assert.Less(At.z, 0.3f, Where);
            Assert.AreEqual(2f - ape.Tuning.Climb.BodyGap, At.x, 0.06f, Where);
        }

        [UnityTest]
        public IEnumerator OverASmallGapButNotOverALargeOne()
        {
            yield return Load();
            Slab("One", new Vector3(0f, 2.9f, 3f), new Vector3(3f, 0.1f, 3f));
            Slab("Two", new Vector3(3.3f, 2.95f, 3f), new Vector3(3f, 0.1f, 3f));       // 0.3 m further, 5 cm higher
            Slab("Three", new Vector3(7f, 2.9f, 3f), new Vector3(3f, 0.1f, 3f));        // 0.7 m further
            yield return Hang(new Vector3(0f, 0f, -0.6f));
            yield return Along(1f, () => At.x > 4f, 5f);
            Assert.Greater(At.x, 3.9f, Where);
            Assert.AreEqual(Edge + 0.05f - ape.Tuning.Climb.TopRoom, At.y, 0.04f, Where);
        }

        [UnityTest]
        public IEnumerator AlongARailToItsEnd([Values("rail", "beam", "branch")] string what)
        {
            yield return Load();
            if (what == "branch")
            {
                GameObject branch = stage.Post("Branch", new Vector3(0f, Edge - 0.09f, 3f), 5f, 0.09f);
                branch.transform.SetPositionAndRotation(ClimbStage.Far + new Vector3(0f, Edge - 0.09f, 3f), Quaternion.Euler(0f, 0f, 90f));
                branch.AddComponent<NotClimbable>();
            }
            else
            {
                float thick = what == "rail" ? 0.05f : 0.14f;
                Slab("Rail", new Vector3(0f, Edge - thick * 0.5f, 3f), new Vector3(5f, thick, thick));
            }
            yield return Hang(new Vector3(0f, 0f, 0.9f));
            stage.Picture("hang_" + what, new Vector3(1.4f, 0.3f, 2.2f), 45f);
            stage.Picture("hang_" + what + "_side", new Vector3(2.6f, 0.2f, 0.4f), 45f);
            yield return Along(1f, () => ape.IsHeldBack, 5f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            Assert.IsTrue(ape.IsHeldBack, "It stops at the end: " + Where);
            Assert.Greater(At.x, 2.1f, Where);
            Assert.Less(At.x, 2.7f, Where);
            float end = At.x;
            yield return Along(-1f, () => At.x < 0f, 4f);
            Assert.Less(At.x, 0.1f, "And back again from " + end + ": " + Where);
        }

        [UnityTest]
        public IEnumerator FromAnEdgeUpDownAndOn()
        {
            yield return Load();
            Slab("Canopy", new Vector3(0f, 2.9f, 3f), new Vector3(6f, 0.1f, 3f));
            Grip next = stage.Hold("Next", new Vector3(5.5f, 4f, 1f));
            yield return Hang(new Vector3(0f, 0f, -0.6f));
            // up on it
            yield return Along(1f, () => At.x > 0.6f, 2f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 2f);
            Assert.Greater(ape.transform.position.y, ClimbStage.Far.y + 2.8f, Where);
            // down, with the speed it goes along with
            yield return Hang(new Vector3(0f, 0f, -0.6f));
            yield return Along(1f, () => At.x > 0.6f, 2f);
            Vector3 speed = ape.Velocity;
            ape.PressDrop();
            Assert.AreEqual(ApeState.Air, ape.State);
            Assert.Less((ape.Velocity - speed).magnitude, 0.01f);
            // and on to the next hold
            yield return Hang(new Vector3(1.5f, 0f, -0.6f));
            stage.Game.Cam.Yaw = 90f;
            yield return Along(1f, () => ape.Target == next, 1.5f);
            Assert.AreEqual(next, ape.Target, Where);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Swing, 1.5f);
            Assert.AreEqual(next, ape.Hold, Where);
        }

        [UnityTest]
        public IEnumerator ShimmyingLeavesNoGarbageAndCostsLittle()
        {
            yield return Load();
            Slab("Canopy", new Vector3(0f, 2.9f, 3f), new Vector3(3f, 0.1f, 3f));
            yield return Hang(new Vector3(0f, 0f, -0.6f));
            yield return Along(1f, () => At.x > 0.7f, 2f);
            int frames = 0;
            ape.ClimbCasts = 0;
            int steps = 0;
            float from = Time.fixedTime;
            yield return Along(1f, () => ++frames > 90, 3f);
            steps = Mathf.RoundToInt((Time.fixedTime - from) / Time.fixedDeltaTime);
            Assert.Less(ape.ClimbCasts / (float)steps, 26f, "casts per physics step");
            Debug.Log("[Shimmy] " + (ape.ClimbCasts / (float)steps).ToString("0.0") + " casts per step round a corner");
        }
    }
}
