#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The rules of climbing on plain boxes and posts, far away from the town: what takes hold, what lets go, what stays put.
    /// The town itself is in ClimbTownTests and ClimbSurveyTests.
    /// </summary>
    public sealed class ClimbTests
    {
        private static readonly Limb[] Four = { Limb.HandL, Limb.HandR, Limb.FootL, Limb.FootR };

        private ClimbStage stage;
        private OrangutanController ape;

        [SetUp]
        public void Prepare()
        {
            stage = new ClimbStage();
        }

        [TearDown]
        public void CleanUp()
        {
            stage.CleanUp();
        }

        private IEnumerator Load(int fps = 60)
        {
            yield return stage.Load(fps);
            ape = stage.Ape;
        }

        private string Where => ape.State + " at " + (ape.transform.position - ClimbStage.Far) + (ape.IsHeldBack ? ", held back" : "") + ", offer " + ape.Offer;

        /// <summary>On the wall in front of it, still pushing towards it.</summary>
        private IEnumerator Grab(Vector3 from, float yaw = 0f)
        {
            yield return stage.Stand(from, yaw);
            ape.ExternalMove = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Climb, 1.5f);
            Assert.AreEqual(TraverseOffer.Climb, ape.Offer, "No offer: " + Where);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.4f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
        }

        [UnityTest]
        public IEnumerator HandsAndFeetStayWhereTheyTookHold()
        {
            yield return Load();
            stage.Box("Wall", new Vector3(0f, 5f, 2f), new Vector3(8f, 10f, 2f));
            yield return Grab(Vector3.zero);
            yield return ClimbStage.Wait(0.8f);
            var held = new Dictionary<Limb, Vector3>();
            var taken = new List<Limb>();
            float worst = 0f, face = ClimbStage.Far.z + 1f;
            int least = 4;
            for (float end = Time.time + 2.5f; Time.time < end;)
            {
                yield return null;
                int holding = 0;
                foreach (Limb limb in Four)
                {
                    LimbState now = stage.Pose.Read(limb);
                    if (!stage.Pose.HoldsWall(limb) || now.Weight < 1f)
                    {
                        if (held.Remove(limb))
                        {
                            taken.Add(limb);
                        }
                        continue;
                    }
                    holding++;
                    if (held.TryGetValue(limb, out Vector3 was))
                    {
                        worst = Mathf.Max(worst, (now.Drawn - was).magnitude);
                    }
                    else
                    {
                        held[limb] = now.Drawn;
                        Assert.AreEqual(face, now.Target.z, 0.02f, limb + " has to be on the wall");
                    }
                }
                least = Mathf.Min(least, holding);
            }
            Assert.Less(worst, 0.03f, "A hand or foot slid, m");
            Assert.GreaterOrEqual(least, 1, "It never hangs in the air");
            var hands = taken.Where(l => l == Limb.HandL || l == Limb.HandR).ToList();
            Assert.GreaterOrEqual(hands.Count, 4, "Steps of the hands");
            for (int i = 1; i < hands.Count; i++)
            {
                Assert.AreNotEqual(hands[i - 1], hands[i], "One hand after the other");
            }

            // letting go of the stick it hangs still, on both hands
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.9f);
            Vector3 place = ape.Centre;
            Assert.IsTrue(stage.Pose.HoldsWall(Limb.HandL) && stage.Pose.HoldsWall(Limb.HandR), "Both hands hold");
            yield return ClimbStage.Wait(0.6f);
            Assert.Less((ape.Centre - place).magnitude, 0.005f);
        }

        [UnityTest]
        public IEnumerator EveryWayIsOpenFromTheFirstPush()
        {
            yield return Load();
            stage.Box("Wall", new Vector3(0f, 5f, 2f), new Vector3(12f, 10f, 2f));
            yield return Grab(Vector3.zero);
            yield return ClimbStage.Wait(1.2f);
            // the push comes at every moment of whatever it counts by itself
            for (int i = 0; i < 12; i++)
            {
                ape.ExternalMove = Vector3.zero;
                yield return ClimbStage.Wait(0.3f + i * 0.021f);
                Vector3 way = i % 3 == 0 ? Vector3.right : i % 3 == 1 ? Vector3.left : i % 2 == 0 ? Vector3.forward : Vector3.back;
                Vector3 before = ape.Centre;
                ape.ExternalMove = way;
                yield return ClimbStage.Wait(0.4f);
                Assert.IsFalse(ape.IsHeldBack, way + " on an open wall: " + Where);
                Assert.Greater((ape.Centre - before).magnitude, 0.25f, way + ": " + Where);
            }
        }

        [UnityTest]
        public IEnumerator OverTheTopWhenThereIsRoomAndStayingWhenThereIsNot()
        {
            yield return Load();
            stage.Box("Free", new Vector3(0f, 1.5f, 2f), new Vector3(4f, 3f, 2f));
            stage.Box("Closed", new Vector3(10f, 1.5f, 2f), new Vector3(4f, 3f, 2f));
            stage.Box("Lid", new Vector3(10f, 7.5f, 2.1f), new Vector3(4f, 8f, 2f)).AddComponent<NotClimbable>();      // 0.5 m above the top
            yield return Grab(Vector3.zero);
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 5f);
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.Greater(ape.transform.position.y, ClimbStage.Far.y + 2.9f);

            yield return Grab(new Vector3(10f, 0f, 0f));
            yield return ClimbStage.Until(() => ape.IsHeldBack, 5f);
            Assert.IsTrue(ape.IsHeldBack, "It shows that it cannot get up there: " + Where);
            Vector3 place = ape.Centre;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                Assert.AreEqual(ApeState.Climb, ape.State, Where);
                Assert.Less((ape.Centre - place).magnitude, 0.08f, "and stays where it is");
            }
        }

        [UnityTest]
        public IEnumerator LettingGoLeapingAndSteppingOff()
        {
            yield return Load();
            stage.Box("Wall", new Vector3(0f, 5f, 2f), new Vector3(8f, 10f, 2f));
            yield return Grab(Vector3.zero);
            ape.ExternalMove = Vector3.zero;
            // the same press again at once does nothing
            ape.PressTraverse();
            yield return null;
            Assert.AreEqual(ApeState.Climb, ape.State, "A second press right after the grab");
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.Centre.y > ClimbStage.Far.y + 3f, 3f);

            ape.PressDrop();
            yield return ClimbStage.Until(() => ape.State != ApeState.Climb, 0.2f);
            Assert.AreEqual(ApeState.Air, ape.State, "Drop lets go");
            Assert.Less(Vector3.ProjectOnPlane(ape.Velocity, Vector3.up).magnitude, 1.5f);
            for (int i = 0; i < 12; i++)
            {
                yield return null;
                Assert.AreNotEqual(ApeState.Climb, ape.State, "It does not take the same wall again by itself");
            }
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 2f);

            yield return Grab(Vector3.zero);
            yield return ClimbStage.Until(() => ape.Centre.y > ClimbStage.Far.y + 2.5f, 3f);
            ape.ExternalMove = Vector3.back;
            yield return ClimbStage.Wait(0.1f);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Air, 0.3f);
            Assert.AreEqual(ApeState.Air, ape.State, Where);
            Assert.Less(ape.Velocity.z, -2.5f, "Away from the wall");
            Assert.Greater(ape.Velocity.y, 1f, "and up");
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 2f);

            yield return Grab(Vector3.zero);
            yield return ClimbStage.Wait(0.6f);
            ape.ExternalMove = Vector3.back;
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 3f);
            Assert.AreEqual(ApeState.Ground, ape.State, "Down to the floor it stands again: " + Where);
        }

        [UnityTest]
        public IEnumerator AMissedGrabIsAJumpAndKeepsItsSpeed()
        {
            yield return Load();
            stage.Box("Beside", new Vector3(3.2f, 4f, 5f), new Vector3(1f, 8f, 20f));
            yield return stage.Stand(new Vector3(0f, 0f, -6f), 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.8f);
            float before = ape.Velocity.z;
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Air, 0.2f);
            yield return ClimbStage.Wait(0.15f);
            ape.PressTraverse();        // nothing in front of it
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                Assert.AreNotEqual(ApeState.Climb, ape.State, "A wall it runs past is not a wall it wants");
            }
            Assert.Greater(ape.Velocity.z, before * 0.85f);
        }

        [UnityTest]
        public IEnumerator OnePawIsForWhatItCarries()
        {
            yield return Load();
            stage.Box("Wall", new Vector3(0f, 5f, 2f), new Vector3(8f, 10f, 2f));
            PropItem light = stage.Game.Level.Props.First(p => p.Belonging == null && p.Body.mass < 4f && !p.IsBlower), heavy = stage.Game.Level.Props.FirstOrDefault(p => p.Belonging == null && p.Body.mass > 5f);
            yield return PickUp(light);
            yield return Grab(Vector3.zero);
            yield return ClimbStage.Wait(0.6f);
            Limb free = ape.HandSide > 0 ? Limb.HandR : Limb.HandL, full = ape.HandSide > 0 ? Limb.HandL : Limb.HandR;
            float start = ape.Centre.y;
            bool hasHeld = false;
            for (float end = Time.time + 1.2f; Time.time < end;)
            {
                yield return null;
                hasHeld |= stage.Pose.HoldsWall(free);
                Assert.IsFalse(stage.Pose.HoldsWall(full), "That hand is full");
            }
            Assert.IsTrue(hasHeld);
            Assert.IsNotNull(ape.Carried);
            Assert.Greater(ape.Centre.y, start + 0.4f, "One hand is slower, not stuck");
            ape.PressDrop();
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 2f);
            if (ape.Carried != null)
            {
                ape.Throw();
            }
            if (heavy == null)
            {
                yield break;
            }
            yield return PickUp(heavy);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.9f);
            ape.PressTraverse();
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                Assert.AreNotEqual(ApeState.Climb, ape.State, "Too heavy to climb with");
            }
        }

        private IEnumerator PickUp(PropItem item)
        {
            yield return stage.Stand(Vector3.zero, 0f);
            item.Body.position = item.transform.position = ClimbStage.Far + new Vector3(0f, 0.3f, 0.55f);
            item.Body.linearVelocity = Vector3.zero;
            yield return ClimbStage.Until(() => ape.NearProp == item, 1f);
            Assert.AreEqual(item, ape.NearProp);
            ape.PressInteract();
            Assert.AreEqual(item, ape.Carried);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AWallThatMovesTakesItAlong()
        {
            yield return Load();
            GameObject lift = stage.Box("Lift", new Vector3(0f, 3f, 1.6f), new Vector3(3f, 6f, 1f));
            ClimbStage.Support(lift, "test_lift", SupportMotion.Animated);
            stage.Game.Level.Collect();
            yield return Grab(Vector3.zero);
            yield return ClimbStage.Wait(0.8f);
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.5f);
            Vector3 place = lift.transform.InverseTransformPoint(ape.Centre);
            for (int i = 0; i < 60; i++)
            {
                lift.transform.position += new Vector3(2f, 1f, 0f) * Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            Vector3 now = lift.transform.InverseTransformPoint(ape.Centre);
            Assert.Less(Vector3.Scale(now - place, lift.transform.localScale).magnitude, 0.12f, "It stays on its place on the wall");
            Assert.Greater(ape.WallVelocity.x, 1.2f);
            // gone: in the air, with the speed it had
            Object.Destroy(lift);
            yield return ClimbStage.Until(() => ape.State != ApeState.Climb, 0.2f);
            Assert.AreEqual(ApeState.Air, ape.State);
            Assert.AreEqual(2f, ape.Velocity.x, 0.6f, "It keeps the speed of the wall");
        }

        [UnityTest]
        public IEnumerator SomeThingsAreNotForClimbing()
        {
            yield return Load();
            stage.Box("Wall", new Vector3(0f, 5f, 2f), new Vector3(8f, 10f, 2f)).AddComponent<NotClimbable>();
            yield return stage.Stand(Vector3.zero, 0f);
            ape.ExternalMove = Vector3.forward;
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                Assert.AreNotEqual(TraverseOffer.Climb, ape.Offer);
            }
        }

        [UnityTest]
        public IEnumerator AnEdgeInTheAirIsEnoughToHangFrom()
        {
            yield return Load();
            GameObject canopy = stage.Box("Canopy", new Vector3(0f, 2.9f, 3f), new Vector3(6f, 0.1f, 3f));
            canopy.AddComponent<NotClimbable>();
            yield return stage.Stand(new Vector3(0f, 0f, -0.6f), 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.1f);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Air && ape.Offer == TraverseOffer.Climb, 1f);
            Assert.AreEqual(TraverseOffer.Climb, ape.Offer, Where);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.2f);
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.8f);
            Assert.IsTrue(ape.IsHanging, Where);
            Assert.AreEqual(ClimbStage.Far.y + 2.95f, stage.Pose.Read(Limb.HandL).Target.y, 0.03f, "Its hands are on the edge");
            // along it, and up. What it does at the end of an edge is in ShimmyTests
            ape.ExternalMove = Vector3.right;
            yield return ClimbStage.Until(() => ape.Centre.x > ClimbStage.Far.x + 2.3f, 3.5f);
            Assert.AreEqual(ApeState.Climb, ape.State, Where);
            Assert.Greater(ape.Centre.x, ClimbStage.Far.x + 2.3f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 2f);
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.Greater(ape.transform.position.y, ClimbStage.Far.y + 2.8f);
        }

        [UnityTest]
        public IEnumerator PolesAreHeldAllRound()
        {
            yield return Load();
            stage.Post("Pole", new Vector3(0f, 0f, 1.6f), 5f, 0.08f);
            yield return Grab(new Vector3(0.1f, 0f, 0f));
            yield return ClimbStage.Up(ape, () => false, 1f);
            foreach (Limb hand in new[] { Limb.HandL, Limb.HandR })
            {
                if (stage.Pose.HoldsWall(hand))
                {
                    Vector3 at = stage.Pose.Read(hand).Target - ClimbStage.Far;
                    Assert.Less(new Vector2(at.x, at.z - 1.6f).magnitude, 0.09f, hand + " closes round the pole");
                }
            }
            yield return ClimbStage.Up(ape, () => ape.IsHeldBack, 4f);
            Assert.AreEqual(ApeState.Climb, ape.State, "The end of a pole is no place to stand: " + Where);
            Assert.Greater(ape.Centre.y, ClimbStage.Far.y + 3.5f);
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.5f);
            Assert.AreEqual(ApeState.Climb, ape.State);
        }

        [UnityTest]
        public IEnumerator AVaultKeepsTheSpeedAtAnyFrameRate([Values(30, 60, 120)] int fps)
        {
            yield return Load(fps);
            stage.Box("Bench", new Vector3(0f, 0.3f, 6f), new Vector3(3f, 0.6f, 0.5f));
            stage.Box("Blocked", new Vector3(20f, 0.3f, 6f), new Vector3(3f, 0.6f, 0.5f));
            stage.Box("Behind", new Vector3(20f, 2f, 7.2f), new Vector3(3f, 4f, 1f));
            yield return stage.Stand(new Vector3(0f, 0f, -1f), 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Vault, 2f);
            Assert.AreEqual(TraverseOffer.Vault, ape.Offer, Where);
            float before = ape.Velocity.z;
            ape.PressTraverse();
            float least = before;
            yield return ClimbStage.Until(() =>
            {
                least = Mathf.Min(least, ape.Velocity.z);
                return ape.State == ApeState.Ground && ape.transform.position.z > ClimbStage.Far.z + 6.4f;
            }, 2f);
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.GreaterOrEqual(least, 0.8f * before, "m/s at " + fps + " fps");

            yield return stage.Stand(new Vector3(20f, 0f, -1f), 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.transform.position.z > ClimbStage.Far.z + 4f, 2f);
            Assert.AreNotEqual(TraverseOffer.Vault, ape.Offer, "There is no room behind it");
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Air, 0.2f);
            Assert.AreEqual(ApeState.Air, ape.State, "so it is an ordinary jump");
        }

        /// <summary>Hanging from an edge under eaves with the open roof above them: it swings out round them and climbs on top, and not through them.</summary>
        [UnityTest]
        public IEnumerator RoundDeepEavesOnToTheRoof([Values(0.3f, 0.7f, 1.1f)] float deep)
        {
            yield return HangUnderEaves(deep);
            ape.ExternalMove = Vector3.forward;
            int pictures = 0;
            for (float end = Time.time + 3f; Time.time < end && ape.State != ApeState.Ground;)
            {
                yield return null;
                if (ape.State != ApeState.Mantle)
                {
                    continue;
                }
                Assert.IsFalse(Physics.CheckSphere(ape.Centre, 0.17f, Layers.World), "Through the eaves: " + Where + " at " + (ape.Centre - ClimbStage.Far) + ", share " + ape.MoveShare);
                if (ape.MoveShare > 0.1f + 0.1f * pictures)
                {
                    stage.Picture("eaves_" + deep + "_" + pictures++, new Vector3(3.7f, 0.1f, 0.2f), 50f);
                }
            }
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.Greater(ape.transform.position.y, ClimbStage.Far.y + 4f);
        }

        /// <summary>A beam as narrow as the jib of the crane sticks out far over the hands: it goes up beside it and on to it.</summary>
        [UnityTest]
        public IEnumerator PastTheSideOfABeamOnToIt()
        {
            yield return HangUnder("Beam", new Vector3(0f, 4.07f, 0.5f), new Vector3(0.45f, 0.3f, 9f));
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.State == ApeState.Mantle, 1f);
            Assert.AreEqual(ApeState.Mantle, ape.State, Where);
            int pictures = 0;
            while (ape.State == ApeState.Mantle)
            {
                Assert.IsFalse(Physics.CheckSphere(ape.Centre, 0.17f, Layers.World), "Through the beam: " + (ape.Centre - ClimbStage.Far) + ", share " + ape.MoveShare);
                if (ape.MoveShare > 0.1f + 0.1f * pictures)
                {
                    stage.Picture("beam_" + pictures++, new Vector3(3.7f, 0.1f, 0.2f), 50f);
                }
                yield return null;
            }
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.5f);
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.Greater(ape.transform.position.y, ClimbStage.Far.y + 4f, "It stands on the beam");
        }

        /// <summary>The same eaves with a floor over the whole roof: that is a room, and it stays where it hangs.</summary>
        [UnityTest]
        public IEnumerator NotIntoARoomAboveTheEaves()
        {
            yield return HangUnderEaves(0.7f, hasCeiling: true);
            ape.ExternalMove = Vector3.forward;
            for (float end = Time.time + 1.5f; Time.time < end;)
            {
                yield return null;
                Assert.AreEqual(ApeState.Climb, ape.State, Where);
            }
        }

        private IEnumerator HangUnderEaves(float deep, bool hasCeiling = false)
        {
            return HangUnder("Eaves", new Vector3(0f, 4.07f, 3.5f - deep * 0.5f), new Vector3(6f, 0.16f, 4f + deep), hasCeiling);
        }

        private IEnumerator HangUnder(string what, Vector3 at, Vector3 size, bool hasCeiling = false)
        {
            yield return Load();
            stage.Box("Board", new Vector3(0f, 2.9f, 3f), new Vector3(6f, 0.1f, 3f)).AddComponent<NotClimbable>();
            stage.Box(what, at, size);
            if (hasCeiling)
            {
                stage.Box("Ceiling", new Vector3(0f, 6.4f, 3f), new Vector3(6f, 0.2f, 8f));
            }
            yield return stage.Stand(new Vector3(0f, 0f, -0.6f), 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.1f);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Air && ape.Offer == TraverseOffer.Climb, 1f);
            Assert.AreEqual(TraverseOffer.Climb, ape.Offer, Where);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.2f);
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.8f);
            Assert.IsTrue(ape.IsHanging, Where);
        }

        [UnityTest]
        public IEnumerator SteepRoofsHaveRoomToStand()
        {
            yield return Load();
            var body = new BodySize(0.3f, 1.16f);
            foreach (float slope in new[] { 0f, 20f, 34.4f, 40f, 44f })
            {
                GameObject roof = stage.Box("Roof" + slope, new Vector3(30f, 3f, slope), new Vector3(4f, 0.4f, 4f));
                roof.transform.rotation = Quaternion.Euler(-slope, 0f, 0f);
                Physics.SyncTransforms();
                // the eave: the lowest front edge of the top
                Vector3 lip = roof.transform.TransformPoint(new Vector3(0f, 0.5f, -0.5f));
                Assert.IsTrue(LandingQuery.Above(lip, Vector3.forward, body, out ObstacleInfo found) && found.Top.IsFree, slope + " degrees");
                Object.DestroyImmediate(roof);
            }
        }

        [UnityTest]
        public IEnumerator ClimbingCostsLittleAndLeavesNoGarbage()
        {
            yield return Load();
            stage.Box("Wall", new Vector3(0f, 20f, 2f), new Vector3(8f, 40f, 2f));
            Physics.SyncTransforms();
            var motors = new ClimbMotor[2];
            for (int i = 0; i < 2; i++)
            {
                motors[i] = new ClimbMotor(ape.Tuning.Climb, ape.Size);
                Vector3 centre = ClimbStage.Far + new Vector3(i * 2f - 1f, 1.5f, 0.5f);
                Assert.IsTrue(motors[i].Probe.FindWall(centre, Vector3.forward, 1.2f, true, out Vector3 point, out Vector3 normal, out Collider wall));
                motors[i].Take(wall, centre, normal, point, Vector3.zero, 1.2f);
            }
            const int Steps = 500;
            Run(motors, 50);
            foreach (ClimbMotor motor in motors)
            {
                motor.Probe.Casts = 0;
            }
            using (var garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC.Alloc"))
            {
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                var watch = System.Diagnostics.Stopwatch.StartNew();
                Run(motors, Steps);
                watch.Stop();
                long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
                float casts = motors.Sum(m => m.Probe.Casts) / (2f * Steps);
                double cost = watch.Elapsed.TotalMilliseconds / Steps;
                Debug.Log("[Climb] two of them: " + cost.ToString("0.000") + " ms a physics step, " + casts.ToString("0.0") + " casts each, " + bytes + " bytes");
                Assert.LessOrEqual(bytes, 0);
                Assert.Less(casts, 26f, "casts per step");
                Assert.Less(cost, 0.4, "ms per step for two");
            }
        }

        private static void Run(ClimbMotor[] motors, int steps)
        {
            for (int s = 0; s < steps; s++)
            {
                for (int i = 0; i < motors.Length; i++)
                {
                    motors[i].Follow(0.02f);
                    motors[i].Step(new Vector2(s % 100 < 50 ? 0.4f : -0.4f, 0.8f), 1f, 0.02f, -100f);
                }
            }
        }
    }
}
#endif
