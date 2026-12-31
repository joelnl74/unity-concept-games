using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The walls, trunks, ladders and low things of the real town, used the way a player would.</summary>
    public class ClimbTownTests
    {
        private SandboxGame game;
        private OrangutanController ape;

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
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

        private IEnumerator Stand(Vector3 at, float yaw)
        {
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(at);
            game.Cam.Yaw = yaw;
            game.Cam.Pitch = 8f;
            game.Cam.Snap();
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground && ape.GroundedTime > 0.15f, 2f);
            Assert.AreEqual(ApeState.Ground, ape.State);
        }

        private IEnumerator TakeHold(Vector3 towards)
        {
            ape.ExternalMove = towards;
            yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Climb, 2f);
            Assert.AreEqual(TraverseOffer.Climb, ape.Offer, "There is no offer to climb at " + ape.transform.position + ", target " + ape.Target);
            ape.PressTraverse();
            string trail = "";
            yield return ClimbStage.Until(() => { trail += Where + "\n"; return ape.State == ApeState.Climb; }, 0.3f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where + " trail " + trail);
        }

        private string Where => ape.State + " at " + ape.transform.position + (ape.IsHeldBack ? ", held back" : "") + ", offer " + ape.Offer + ", target " + ape.Target;

        /// <summary>Straight up from here until it stands above y.</summary>
        private IEnumerator UpTo(float y, float seconds)
        {
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground && ape.transform.position.y > y || ape.State == ApeState.Air && ape.StateTime > 0.3f, seconds);
            Assert.AreEqual(ApeState.Ground, ape.State, "Stopped: " + Where);
            Assert.Greater(ape.transform.position.y, y, Where);
        }

        [UnityTest]
        public IEnumerator EveryHouseCanBeClimbedFromThePavement()
        {
            yield return Load();
            foreach ((string name, Vector3 from, Vector3 way, float roof) in new[]
            {
                ("cafe", new Vector3(-47.6f, 0.3f, 12f), Vector3.right, 7.5f), ("books", new Vector3(-11.5f, 0.3f, 13f), Vector3.left, 8.5f),
                ("outfitter", new Vector3(-9.6f, 0.3f, 12f), Vector3.right, 8f), ("bakery", new Vector3(27.6f, 0.3f, 13f), Vector3.left, 9.1f), ("boathouse", new Vector3(49.6f, 0.3f, 12f), Vector3.left, 7.8f),
            })
            {
                yield return Stand(from, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
                yield return TakeHold(way);
                float began = Time.time;
                yield return ClimbStage.Wait(1.4f);
                StyleCapture.Shot("town_wall_" + name, false);
                yield return UpTo(roof, 9f);
                Debug.Log("[Climb] " + name + " from the street to the roof in " + (Time.time - began).ToString("0.0") + " s");
            }
        }

        /// <summary>The cloth covers the whole front. The way up is from the wall back to the edge of it, onto it, and on up the wall.</summary>
        [UnityTest]
        public IEnumerator TheFrontsAreClimbedOverTheirAwnings()
        {
            yield return Load();
            foreach (Grip grip in game.Level.Grips)
            {
                if (grip.name.StartsWith("awning") || grip.name.StartsWith("cafe_awning") || grip.name.StartsWith("balcony"))
                {
                    grip.gameObject.SetActive(false);       // only the cafe has any, for the stunt: the edge itself has to do
                }
            }
            List<string> wrong = new List<string>();
            foreach ((string name, float x, float front, float roof) in new[] { ("cafe", -41f, 9f, 7.5f), ("books", -21f, 9.6f, 8.5f), ("outfitter", 0.5f, 9f, 8f), ("bakery", 24f, 9.8f, 9.1f), ("boathouse", 39.5f, 9f, 7.8f) })
            {
                // the front edge is 3.2 m before the wall. A jump at it, and the hands take it
                yield return Stand(new Vector3(x, 0.3f, front - 5.2f), 0f);
                ape.ExternalMove = Vector3.forward;
                yield return ClimbStage.Wait(0.12f);
                ape.PressTraverse();
                yield return ClimbStage.Until(() => ape.State == ApeState.Air && ape.Offer == TraverseOffer.Climb, 1.2f);
                string at = Where;
                ape.PressTraverse();
                yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.3f);
                ape.ExternalMove = Vector3.zero;
                yield return ClimbStage.Wait(0.7f);
                at += " > " + Where;
                StyleCapture.Shot("town_awning_hang_" + name);
                if (!ape.IsHanging)
                {
                    wrong.Add(name + ": not hanging from the awning, " + at);
                    continue;
                }
                ape.ExternalMove = Vector3.right;
                yield return ClimbStage.Wait(0.6f);
                StyleCapture.Shot("town_awning_along_" + name, false);
                ape.ExternalMove = Vector3.forward;
                yield return ClimbStage.Until(() => ape.State == ApeState.Mantle && ape.MoveShare > 0.5f, 1.5f);
                StyleCapture.Shot("town_awning_up_" + name, false);
                yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 1.5f);
                at += " > " + Where;
                Debug.Log("[Climb] " + name + ": " + at);
                if (ape.State != ApeState.Ground || ape.transform.position.y < 2.5f)
                {
                    wrong.Add(name + ": not on the awning, " + at);
                    continue;
                }
                ape.ExternalMove = Vector3.forward;
                yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Climb, 2f);
                ape.PressTraverse();
                yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.3f);
                yield return ClimbStage.Until(() => ape.State != ApeState.Climb && ape.State != ApeState.Mantle, 9f);
                if (ape.State != ApeState.Ground || ape.transform.position.y < roof)
                {
                    wrong.Add(name + ": not on the roof, " + Where + " after " + at);
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [UnityTest]
        public IEnumerator RoundTheCornerOverAWindowAndTheCornice()
        {
            yield return Load();
            yield return Stand(new Vector3(-9.6f, 0.3f, 10.6f), 90f);
            yield return TakeHold(Vector3.right);
            yield return ClimbStage.Until(() => ape.Centre.y > 5.6f || ape.State != ApeState.Climb, 6f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            ape.ExternalMove = Vector3.back;
            for (int i = 0; i < 60 && ape.WallNormal.z > -0.5f; i++)
            {
                yield return ClimbStage.Wait(0.05f);
                if (i % 6 == 5)
                {
                    StyleCapture.Shot("town_corner_" + i / 6, false);
                }
            }
            ape.ExternalMove = Vector3.right;
            yield return ClimbStage.Until(() => ape.WallNormal.z < -0.95f || ape.State != ApeState.Climb, 2f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            Assert.Less(ape.WallNormal.z, -0.9f, "It has to be on the front now: " + Where);
            StyleCapture.Shot("town_corner_round", false);
            yield return ClimbStage.Until(() => ape.Centre.x > -4.9f || ape.IsHeldBack || ape.State != ApeState.Climb, 5f);
            Debug.Log("[Climb] across the front to " + Where);
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.8f);
            StyleCapture.Shot("town_window_rest", false);
            ape.ExternalMove = Vector3.forward;
            for (int i = 0; i < 12 && ape.State == ApeState.Climb; i++)
            {
                yield return ClimbStage.Wait(0.3f);
                StyleCapture.Shot("town_window_up_" + i, false);
            }
            yield return UpTo(8f, 5f);
        }

        [UnityTest]
        public IEnumerator InnerCornersAreRounded()
        {
            yield return Load();
            // the outfitter stands 0.8 m further forward than the bakery
            yield return Stand(new Vector3(11f, 4.6f, 8.7f), 0f);
            yield return TakeHold(Vector3.forward);
            yield return ClimbStage.Until(() => ape.Centre.y > 6f || ape.State != ApeState.Climb, 6f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            ape.ExternalMove = Vector3.left;
            yield return ClimbStage.Until(() => ape.WallNormal.x > 0.8f || ape.State != ApeState.Climb, 6f);
            StyleCapture.Shot("town_inner_corner", false);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            Assert.Greater(ape.WallNormal.x, 0.8f, "On the side of the outfitter: " + Where);
            ape.ExternalMove = Vector3.back;
            yield return ClimbStage.Until(() => ape.WallNormal.z < -0.9f || ape.State != ApeState.Climb, 3f);
            Assert.Less(ape.WallNormal.z, -0.9f, "And round it to its front: " + Where);
        }

        [UnityTest]
        public IEnumerator BackDownOverTheEdgeOfARoof()
        {
            yield return Load();
            foreach ((string name, Vector3 from, Vector3 way) in new[] { ("cafe_side", new Vector3(-45f, 8.2f, 13f), Vector3.left), ("outfitter_front", new Vector3(3f, 8.6f, 10f), Vector3.back), ("quay", new Vector3(12f, 0.4f, -9.95f), Vector3.back) })
            {
                yield return Stand(from, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
                float stood = ape.transform.position.y;
                ape.ExternalMove = way * 0.4f;
                yield return ClimbStage.Until(() => ape.CanClimbDown, 1.5f);
                Assert.IsTrue(ape.CanClimbDown, name + ": " + Where);
                ape.ExternalMove = Vector3.zero;
                yield return ClimbStage.Wait(0.25f);
                StyleCapture.Shot("town_down_" + name + "_0");
                ape.PressDrop();
                for (int i = 1; i < 5; i++)
                {
                    yield return ClimbStage.Until(() => ape.State != ApeState.Mantle || ape.MoveShare < 1f - 0.2f * i, 1f);
                    StyleCapture.Shot("town_down_" + name + "_" + i, false);
                }
                yield return ClimbStage.Until(() => ape.State == ApeState.Climb && ape.StateTime > 0.6f, 1.5f);
                Assert.AreEqual(ApeState.Climb, ape.State, name + ": " + Where);
                Assert.IsTrue(ape.IsAtEdge, name + ": it hangs from the edge");
                StyleCapture.Shot("town_hang_" + name, false);
                ape.ExternalMove = Vector3.Cross(Vector3.up, -way);
                Vector3 before = ape.Centre;
                yield return ClimbStage.Wait(1f);
                StyleCapture.Shot("town_shuffle_" + name, false);
                Assert.Greater((ape.Centre - before).magnitude, 0.6f, name + ": along the edge");
                Assert.Less(Mathf.Abs(ape.Centre.y - before.y), 0.35f, name);
                ape.ExternalMove = -way;
                yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 2.5f);
                Assert.AreEqual(ApeState.Ground, ape.State, name + ": " + Where);
                Assert.Greater(ape.transform.position.y, stood - 0.3f, name);
            }
        }

        [UnityTest]
        public IEnumerator TreesCanBeClimbed()
        {
            yield return Load();
            foreach ((string name, Vector3 from) in new[] { ("street", new Vector3(-55.5f, 0.3f, 5.6f)), ("street_2", new Vector3(-55.6f, 0.3f, 5.3f)), ("street_3", new Vector3(-55.35f, 0.3f, 5.1f)), ("street_4", new Vector3(-55.5f, 0.3f, 4.9f)), ("street_5", new Vector3(-55.45f, 0.3f, 5.47f)), ("street_east", new Vector3(50.4f, 0.3f, 3.9f)), ("promenade", new Vector3(2f, 0.3f, -7.4f)), ("cedar", new Vector3(47.5f, 0.4f, 30.6f)), ("cedar_2", new Vector3(37f, 0.4f, 30.8f)) })
            {
                yield return Stand(from, 0f);
                yield return TakeHold(Vector3.forward);
                float start = ape.Centre.y;
                yield return ClimbStage.Up(ape, () => ape.Centre.y > start + 0.6f, 2f);
                StyleCapture.Shot("town_tree_" + name, false);
                Assert.Greater(ape.Centre.y, start + 0.5f, name + ": " + Where);
                Vector3 before = ape.WallNormal;
                ape.ExternalMove = Quaternion.Euler(0f, 90f, 0f) * -ape.WallNormal;
                yield return ClimbStage.Until(() => Vector3.Angle(before, ape.WallNormal) > 60f, 1.5f);
                Assert.Greater(Vector3.Angle(before, ape.WallNormal), 60f, name + ": round the trunk, from " + before + " " + Where);
                ape.PressDrop();
            }
        }

        [UnityTest]
        public IEnumerator TheQuaySavesItFromTheBay()
        {
            yield return Load();
            foreach (float x in new[] { 5.7f, 10f, -14.2f, 20.5f, 30f })
            {
                ape.ExternalMove = Vector3.zero;
                ape.Teleport(new Vector3(x + 0.1f, 0.7f, -11.4f));
                game.Cam.Yaw = 0f;
                game.Cam.Pitch = 15f;
                yield return ClimbStage.Until(() => ape.Centre.y < 0.3f, 1f);
                ape.ExternalMove = Vector3.forward;
                yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Climb, 0.5f);
                ape.PressTraverse();
                yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.5f);
                Assert.AreEqual(ApeState.Climb, ape.State, "Nothing to catch at " + x);
                yield return ClimbStage.Wait(0.3f);
                StyleCapture.Shot("town_quay_" + x, false);
                yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 2f);
                Assert.AreEqual(ApeState.Ground, ape.State, x + ": " + Where);
                Assert.Greater(ape.transform.position.y, 0f);
                Assert.Greater(ape.transform.position.z, -10.6f);
            }
        }

        /// <summary>Everything low on Main Street at a full run. What ends in the bay has to stay a jump.</summary>
        [UnityTest]
        public IEnumerator LowThingsOnMainStreetVault()
        {
            yield return Load();
            List<string> wrong = new List<string>();
            foreach ((string name, Vector3 from, Vector3 way, bool isVault) in new[]
            {
                ("planter across", new Vector3(40.4f, 0.3f, -0.5f), Vector3.back, true),
                ("planter along", new Vector3(23.8f, 0.3f, -5.2f), Vector3.right, true),
                ("square planter", new Vector3(-10.5f, 0.3f, 2.8f), Vector3.forward, true),
                ("bench from the front", new Vector3(-4f, 0.3f, -4.9f), Vector3.back, false),
                ("bench along", new Vector3(-8.5f, 0.3f, -8.3f), Vector3.right, false),
                ("bollard", new Vector3(-22f, 0.3f, 0.5f), Vector3.back, true),
                ("fence to the bay", new Vector3(-26f, 0.3f, -5.4f), Vector3.back, false),
                ("open railing at the dock", new Vector3(-40f, 0.3f, -5.4f), Vector3.back, false),
            })
            {
                yield return Stand(from, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
                ape.ExternalMove = way;
                yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Vault || ape.GroundedTime < 0.01f, 0.95f);
                bool isOffered = ape.Offer == TraverseOffer.Vault;
                if (isOffered != isVault)
                {
                    wrong.Add(name + (isOffered ? ": should not vault" : ": no vault") + " at " + ape.transform.position + ", target " + ape.Target);
                }
                if (!isOffered)
                {
                    continue;
                }
                float before = Vector3.ProjectOnPlane(ape.Velocity, Vector3.up).magnitude;
                ape.PressTraverse();
                yield return ClimbStage.Until(() => ape.State == ApeState.Vault && ape.MoveShare > 0.55f, 0.6f);
                StyleCapture.Shot("town_vault_" + name.Replace(' ', '_'), false);
                yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 1.5f);
                float after = Vector3.ProjectOnPlane(ape.Velocity, Vector3.up).magnitude;
                Debug.Log("[Climb] " + name + ": " + before.ToString("0.0") + " > " + after.ToString("0.0") + " m/s, " + ape.State + " at " + ape.transform.position);
                if (ape.State != ApeState.Ground || after < 0.8f * before)
                {
                    wrong.Add(name + ": " + before.ToString("0.0") + " > " + after.ToString("0.0") + " m/s, " + ape.State);
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }
    }
}
