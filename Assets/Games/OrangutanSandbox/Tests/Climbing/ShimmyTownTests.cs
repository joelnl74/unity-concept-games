using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Hand over hand along the real edges of the town: an awning, a railing, a roof, and round their corners.</summary>
    public sealed class ShimmyTownTests
    {
        private SandboxGame game;
        private OrangutanController ape;

        private string Where => ape.State + " at " + ape.Centre.ToString("F2") + " facing " + ape.Facing.ToString("0") + (ape.IsHanging ? " hanging" : "") + (ape.IsHeldBack ? " held back" : "") + ", offer " + ape.Offer;

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator AlongTheCafeAwning()
        {
            yield return Load();
            yield return JumpAtTheAwning();
            Assert.IsTrue(ape.IsHanging, Where);
            yield return AlongAndBack("awning", 1.5f);
        }

        [UnityTest]
        public IEnumerator AlongTheRailingOfTheBalcony()
        {
            yield return Load();
            // the two holds are at its ends: half way, from the street
            Vector3 rail = (game.Level.Grips.First(g => g.Name == "balcony_cafe_0").Position + game.Level.Grips.First(g => g.Name == "balcony_cafe_2").Position) * 0.5f;
            yield return Take(EdgeAt(rail + new Vector3(0f, 0.4f, -1.5f), Vector3.forward, rail.y - 0.3f), Vector3.forward);
            yield return AlongAndBack("railing", 1.5f);
        }

        [UnityTest]
        public IEnumerator AlongTheEdgeOfARoof()
        {
            yield return Load();
            yield return Take(EdgeAt(new Vector3(-41f, 9.5f, 9f), Vector3.forward, 6.5f), Vector3.forward);
            yield return AlongAndBack("roof", 1.5f);
        }

        /// <summary>To the end of the cafe awning and on round it, as far as it goes.</summary>
        [UnityTest]
        public IEnumerator RoundTheCornerOfTheAwning()
        {
            yield return Load();
            yield return JumpAtTheAwning();
            float facing = ape.Facing;
            yield return Along(1f, () => ape.IsHeldBack || Mathf.Abs(Mathf.DeltaAngle(facing, ape.Facing)) > 80f, 12f);
            Debug.Log("[Shimmy] corner of the awning: " + Where);
            StyleCapture.Shot("shimmy_corner", false);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
        }

        private IEnumerator Load()
        {
            Time.captureFramerate = 60;
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            ape = game.Ape;
            ape.ExternalInput = true;
        }

        /// <summary>The first edge that somebody meets who looks down on it, going this way.</summary>
        private static Vector3 EdgeAt(Vector3 from, Vector3 way, float lowest = 2f)
        {
            for (float far = 0f; far < 8f; far += 0.02f)
            {
                if (Physics.Raycast(from + way * far, Vector3.down, out RaycastHit top, from.y - lowest, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    return top.point;
                }
            }
            Assert.Fail("No edge from " + from);
            return default;
        }

        /// <summary>From the street, the way a player does it.</summary>
        private IEnumerator JumpAtTheAwning()
        {
            foreach (Grip grip in game.Level.Grips.Where(g => g.name.StartsWith("awning") || g.name.StartsWith("cafe_awning")))
            {
                grip.gameObject.SetActive(false);       // the edge itself has to do
            }
            Vector3 edge = EdgeAt(new Vector3(-41f, 4.5f, 4f), Vector3.forward);
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(new Vector3(edge.x, 0.3f, edge.z - 2f));
            game.Cam.Yaw = 0f;
            game.Cam.Pitch = 8f;
            game.Cam.Snap();
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground && ape.GroundedTime > 0.15f, 2f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.12f);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Air && ape.Offer == TraverseOffer.Climb, 1.2f);
            Assert.AreEqual(TraverseOffer.Climb, ape.Offer, Where);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.3f);
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.8f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
        }

        /// <summary>In the air in front of it, and the button.</summary>
        private IEnumerator Take(Vector3 edge, Vector3 towards)
        {
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(edge - towards * 0.75f + Vector3.down * 1.3f);
            game.Cam.Yaw = Mathf.Atan2(towards.x, towards.z) * Mathf.Rad2Deg;
            game.Cam.Pitch = 8f;
            game.Cam.Snap();
            ape.ExternalMove = towards;
            yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Climb, 0.5f);
            Assert.AreEqual(TraverseOffer.Climb, ape.Offer, "At the edge " + edge + ": " + Where);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.3f);
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.8f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
        }

        private IEnumerator AlongAndBack(string name, float metres)
        {
            Vector3 began = ape.Centre;
            StyleCapture.Shot("shimmy_" + name + "_0", false);
            yield return Along(1f, () => (ape.Centre - began).magnitude > metres * 0.5f, 3f);
            StyleCapture.Shot("shimmy_" + name + "_1", false);
            yield return Along(1f, () => (ape.Centre - began).magnitude > metres, 3f);
            Debug.Log("[Shimmy] " + name + ": from " + began.ToString("F2") + ", now " + Where);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            Assert.Greater((ape.Centre - began).magnitude, metres * 0.95f, Where);
            Assert.AreEqual(began.y, ape.Centre.y, 0.15f, Where);
            yield return Along(-1f, () => (ape.Centre - began).magnitude < 0.15f, 4f);
            StyleCapture.Shot("shimmy_" + name + "_2", false);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            Assert.Less((ape.Centre - began).magnitude, 0.2f, Where);
        }

        private IEnumerator Along(float side, System.Func<bool> done, float seconds)
        {
            yield return ClimbStage.Until(() =>
            {
                Vector3 towards = Vector3.ProjectOnPlane(-ape.WallNormal, Vector3.up).normalized;
                ape.ExternalMove = Vector3.Cross(Vector3.up, towards) * side;
                return done();
            }, seconds);
            ape.ExternalMove = Vector3.zero;
        }
    }
}
