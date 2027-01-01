using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Faults found while playing, each on a small stage of its own, so that they do not come back.</summary>
    public sealed class TraversalFaultTests
    {
        private ClimbStage stage;
        private OrangutanController ape;

        private Vector3 At => ape.transform.position - ClimbStage.Far;
        private string Where => ape.State + " at " + At.ToString("F2") + ", offer " + ape.Offer + ", target " + (ape.Target != null ? ape.Target.name : "none");

        [SetUp]
        public void SetUp() => stage = new ClimbStage();

        [TearDown]
        public void CleanUp() => stage.CleanUp();

        private IEnumerator Load(int fps = 60)
        {
            yield return stage.Load(fps);
            ape = stage.Ape;
        }

        private void Ready()
        {
            stage.Game.Level.Collect();
            Physics.SyncTransforms();
        }

        /// <summary>1. Pressed at the top of the jump, the chest is level with the front of the eave.</summary>
        [UnityTest]
        public IEnumerator AnEaveIsClimbedFromItsFront([Values(0.13f, 0.26f)] float thick, [Values(2.1f, 2.5f, 2.8f)] float height)
        {
            yield return Load();
            GameObject roof = stage.Box("Roof", Vector3.zero, new Vector3(5f, thick, 3f));
            roof.transform.SetPositionAndRotation(ClimbStage.Far + new Vector3(0f, height + 0.6f, 2.2f), Quaternion.Euler(-26f, 0f, 0f));
            Ready();
            yield return stage.Stand(new Vector3(0f, 0f, 0.1f), 0f);
            ape.ExternalMove = Vector3.forward * 0.3f;
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Air, 0.3f);
            yield return ClimbStage.Until(() => ape.Velocity.y < 0.5f && ape.Offer == TraverseOffer.Climb, 1f);
            Assert.AreEqual(TraverseOffer.Climb, ape.Offer, "Set up: " + Where);
            ape.PressTraverse();
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground && At.y > height - 0.2f, 3f);
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.Greater(At.y, height - 0.2f, Where);
        }

        /// <summary>2. Stands still on a floor that moves sideways.</summary>
        [UnityTest]
        public IEnumerator GroundThatMovesTakesItAlong()
        {
            yield return Load();
            GameObject floor = stage.Box("Raft", new Vector3(0f, 0.5f, 0f), new Vector3(4f, 1f, 4f));
            Rigidbody body = floor.AddComponent<Rigidbody>();
            body.isKinematic = true;
            ClimbStage.Support(floor, "test_raft", SupportMotion.Rigidbody);
            Ready();
            yield return stage.Stand(Vector3.up, 0f);
            float began = At.x - (body.position.x - ClimbStage.Far.x);
            for (int i = 0; i < Mathf.RoundToInt(2f / Time.fixedDeltaTime); i++)
            {
                body.MovePosition(body.position + Vector3.right * (2f * Time.fixedDeltaTime));
                yield return new WaitForFixedUpdate();
            }
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.AreEqual(began, At.x - (body.position.x - ClimbStage.Far.x), 0.1f, "It stays on its spot: " + Where);
            Assert.AreEqual(2f, ape.Velocity.x, 0.2f);
        }

        /// <summary>4. Along a bar with nothing on either side: it does not land on what it hung from.</summary>
        [UnityTest]
        public IEnumerator AlongABarItDoesNotHopOntoTheBar()
        {
            yield return Load();
            stage.Box("Bar", new Vector3(0f, 5f, 0f), new Vector3(0.24f, 0.24f, 5f)).AddComponent<NotClimbable>();
            Grip hold = stage.Hold("Bar hold", new Vector3(0f, 5f, 0f));
            Ready();
            ape.HangFrom(hold);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.4f);
            ape.PressTraverse();
            bool isOnIt = false;
            yield return ClimbStage.Until(() =>
            {
                isOnIt |= ape.State == ApeState.Ground && At.y > 4.5f;
                return isOnIt || ape.State == ApeState.Ground;
            }, 3f);
            Assert.IsFalse(isOnIt, "It stands on the bar: " + Where);
        }

        /// <summary>4. A hold under a ceiling: the floor above it is no place to hop to. From the edge of the same slab it is.</summary>
        [UnityTest]
        public IEnumerator NobodyHopsThroughACeiling([Values(false, true)] bool isAtTheEdge)
        {
            const float Top = 5.8f;
            yield return Load();
            stage.Box("Slab", new Vector3(0f, Top - 0.2f, isAtTheEdge ? 4.2f : 0f), new Vector3(8f, 0.4f, 8f)).AddComponent<NotClimbable>();
            Grip hold = stage.Hold("Under the slab", new Vector3(0f, 5f, 0f));
            Ready();
            ape.HangFrom(hold);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.4f);
            ape.PressTraverse();
            float highest = 0f;
            yield return ClimbStage.Until(() =>
            {
                highest = Mathf.Max(highest, At.y);
                return ape.State == ApeState.Ground;
            }, 3f);
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.AreEqual(isAtTheEdge, highest > Top - 0.2f, "Highest " + highest.ToString("F2") + ": " + Where);
        }

        /// <summary>5. A rail on a bank, round stones behind it and a drop of 2.4 m, as on the golf course.</summary>
        [UnityTest]
        public IEnumerator ARailOnABankIsVaulted()
        {
            yield return Load();
            stage.Box("Bank", new Vector3(0f, 1.2f, -5f), new Vector3(6f, 2.4f, 12.4f));
            stage.Box("Rail", new Vector3(0f, 2.9f, 0.9f), new Vector3(6f, 1f, 0.12f));
            for (float x = -2.8f; x < 3f; x += 0.4f)
            {
                GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                stone.transform.SetParent(stage.Thing("Stone", new Vector3(x, 2.25f, 1.45f)).transform, false);
                stone.transform.localScale = Vector3.one * 0.5f;
            }
            Ready();
            yield return stage.Stand(new Vector3(0f, 2.4f, -6f), 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Vault || At.z > 0f, 3f);
            Assert.AreEqual(TraverseOffer.Vault, ape.Offer, Where);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Vault, 0.3f);
            Assert.AreEqual(ApeState.Vault, ape.State, Where);
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground, 2f);
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.Less(At.y, 0.2f, "Down on the path: " + Where);
        }

        /// <summary>9. A bar well behind a fence: the fence comes first. A bar right over it still wins.</summary>
        [UnityTest]
        public IEnumerator AHoldFurtherOnDoesNotStopTheVault([Values(4.3f, 5.5f)] float bar)
        {
            yield return Load();
            stage.Box("Fence", new Vector3(0f, 0.45f, 4f), new Vector3(6f, 0.9f, 0.12f));
            stage.Hold("Bar", new Vector3(0f, 2.6f, bar));
            Ready();
            yield return stage.Stand(Vector3.zero, 0f);
            ape.ExternalMove = Vector3.forward;
            bool isOffered = false;
            yield return ClimbStage.Until(() => (isOffered |= ape.Offer == TraverseOffer.Vault) || At.z > 3.4f, 2f);
            Assert.AreEqual(bar > 5f, isOffered, Where);
        }

        /// <summary>7. With the camera along the drive the bough is offered long enough to press. Writes down what else there is on the way.</summary>
        [UnityTest]
        public IEnumerator WhatTheCartIsOfferedOnItsWayNorth([Values(5f, 11f)] float speed)
        {
            GolfStage golf = new GolfStage(true);
            yield return golf.Load();
            yield return golf.Drive(new Vector3(-133.2f, 0f, -2.7f), true, speed);
            golf.Look(golf.Cart.transform.forward);
            Grip bough = golf.Hold("Bough_0");
            golf.Ape.ExplainsAll = true;
            float offeredFor = 0f;
            List<string> diary = new List<string>();
            yield return ClimbStage.Until(() =>
            {
                golf.Steer(true, speed);
                Vector3 to = bough.Position - golf.Ape.Centre;
                if (to.magnitude < 9f)
                {
                    offeredFor += golf.Ape.Target == bough ? Time.deltaTime : 0f;
                    string why = string.Join(" ", golf.Ape.Candidates.Where(c => c.Id == bough.Id).Select(c => c.Rejection + " " + c.Score.ToString("0.0")));
                    diary.Add(golf.Ape.Centre.ToString("0.0") + " camera " + golf.Game.Cam.Yaw.ToString("0") + ", " + to.magnitude.ToString("0.0") + " m: " + why + ", target " + (golf.Ape.Target != null ? GolfStage.NameOf(golf.Ape.Target) : "none"));
                }
                return golf.Cart.transform.position.z > 8f;
            }, 8f);
            golf.Ape.ExplainsAll = false;
            Time.captureFramerate = 0;
            Debug.Log("[Bough] north at " + speed + ", bough offered for " + offeredFor.ToString("0.00") + " s\n" + string.Join("\n", diary));
            Assert.Greater(offeredFor, 0.25f, "Time enough to press");
        }

        /// <summary>7. And the press takes it there.</summary>
        [UnityTest]
        public IEnumerator FromTheCartToTheBoughOnTheWayNorth([Values(5f, 11f)] float speed)
        {
            GolfStage golf = new GolfStage(true);
            yield return golf.Load();
            yield return golf.Drive(new Vector3(-133.2f, 0f, -2.7f), true, speed);
            golf.Look(golf.Cart.transform.forward);
            Grip bough = golf.Hold("Bough_0");
            yield return ClimbStage.Until(() =>
            {
                golf.Steer(true, speed);
                return golf.Ape.Target == bough && Vector3.Distance(golf.Ape.Centre, bough.Position) < 6f;
            }, 8f);
            Assert.AreEqual(bough, golf.Ape.Target, golf.Where);
            golf.Ape.PressTraverse();
            yield return golf.Holds("Bough_0");
            Time.captureFramerate = 0;
        }

        // ------------------------------------------------------------------ what it touches is taken away
        /// <summary>A crate that somebody carries off while it stands or walks on it.</summary>
        [UnityTest]
        public IEnumerator TheThingUnderItsFeetMayVanish([Values(false, true)] bool isMoving, [Values(false, true)] bool isOnlySwitchedOff)
        {
            yield return Load(144);         // so that it is drawn once more before the physics notices
            GameObject crate = Movable("Crate", new Vector3(0f, 0.5f, 3f), new Vector3(4f, 1f, 8f));
            yield return stage.Stand(Vector3.up, 0f);
            yield return ClimbStage.Wait(0.5f);
            ape.ExternalMove = isMoving ? Vector3.forward : Vector3.zero;
            yield return ClimbStage.Until(() => (!isMoving || At.z > 1.5f) && AnyLimbOn(crate), 2f);
            Assert.IsTrue(AnyLimbOn(crate), "Set up: it stands on the crate");
            yield return TakeAway(crate, isOnlySwitchedOff);
            yield return ClimbStage.Wait(1f);
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.AreEqual(0f, At.y, 0.1f, "On the floor below: " + Where);
        }

        /// <summary>The same for the hands: a wall that it climbs.</summary>
        [UnityTest]
        public IEnumerator TheWallInItsHandsMayVanish([Values(false, true)] bool isMoving)
        {
            yield return Load();
            GameObject wall = Movable("Wall", new Vector3(0f, 3f, 1.6f), new Vector3(3f, 6f, 1f));
            yield return stage.Stand(Vector3.zero, 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Climb, 1.5f);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.4f);
            yield return ClimbStage.Wait(0.6f);
            ape.ExternalMove = isMoving ? Vector3.forward : Vector3.zero;
            yield return ClimbStage.Wait(0.3f);
            Assert.AreEqual(ApeState.Climb, ape.State, "Set up: " + Where);
            Assert.IsTrue(AnyLimbOn(wall), "Set up: it holds on to the wall");
            yield return TakeAway(wall, false);
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(1.2f);
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
        }

        /// <summary>The bar it hangs from, and a thing in its hand.</summary>
        [UnityTest]
        public IEnumerator WhatIsInItsHandMayVanish([Values(false, true)] bool isTheBar)
        {
            yield return Load();
            GameObject gone;
            if (isTheBar)
            {
                gone = Movable("Bar", new Vector3(0f, 4f, 0f), new Vector3(3f, 0.12f, 0.12f));
                Grip hold = stage.Hold("On the bar", new Vector3(0f, 4f, 0f));
                hold.transform.SetParent(gone.transform, true);
                Ready();
                ape.HangFrom(hold);
            }
            else
            {
                // a copy, that nobody in the town looks after
                PropItem thing = Object.Instantiate(stage.Game.Level.Props.First(p => p != null && p.gameObject.activeInHierarchy && p.Body.mass < 3f && p.Drink == null));
                thing.Init(stage.Game);
                Assert.IsTrue(ape.Receive(thing), "Set up: it takes the thing");
                gone = thing.gameObject;
            }
            yield return ClimbStage.Wait(0.5f);
            Assert.AreEqual(isTheBar ? ApeState.Swing : ApeState.Ground, ape.State, "Set up: " + Where);
            yield return TakeAway(gone, false);
            yield return ClimbStage.Wait(1.2f);
            Assert.AreEqual(ApeState.Ground, ape.State, Where);
            Assert.IsTrue(ape.Carried == null, "Nothing in its hand");
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.5f);
            Assert.Greater(ape.Velocity.magnitude, 2f, "It goes on as always");
        }

        /// <summary>
        /// 10. A press at the farthest place where a wall is offered, and a little nearer: it stays on. With a moulding at the height of the
        /// hands the wall itself is further from the body than what was found.
        /// </summary>
        [UnityTest]
        public IEnumerator FromTheFarthestPlaceItStaysOnTheWall([Values("Wall", "Corner", "Trunk")] string shape, [Values(0f, 0.4f)] float moulding)
        {
            yield return Load();
            Quaternion turned = Quaternion.Euler(0f, shape == "Corner" ? 45f : 0f, 0f);
            Thing(0f, 6f, 0f);
            if (moulding > 0f)
            {
                Thing(1.4f, 0.25f, moulding);
            }
            Ready();
            ClimbConfig climb = ape.Tuning.Climb;
            ClimbMotor motor = new ClimbMotor(climb, ape.Size);
            Vector3 centre = ClimbStage.Far + new Vector3(0.1f, 0.55f, -0.5f), point, normal;
            Collider found;
            while (!motor.Probe.FindWall(centre, Vector3.forward, climb.ReachOnFoot, true, out point, out normal, out found) && centre.z < ClimbStage.Far.z + 3f)
            {
                centre += Vector3.forward * 0.005f;
            }
            string lost = "";
            int presses = 0;
            for (int i = 0; i < 14; i++, centre += Vector3.forward * 0.01f)      // as far as it runs in one physics step
            {
                if (!motor.Probe.FindWall(centre, Vector3.forward, climb.ReachOnFoot, true, out point, out normal, out found))
                {
                    continue;
                }
                presses++;
                motor.Leave();
                motor.Take(found, centre, normal, point, Vector3.forward * 6.6f, 1.2f * Vector3.ProjectOnPlane(point - centre, Vector3.up).magnitude + 0.1f);
                for (int step = 1; step <= 20; step++)
                {
                    motor.Follow(0.02f);
                    if (!motor.Step(Vector2.up, 1f, 0.02f, ClimbStage.Far.y + climb.FootRoom))
                    {
                        lost += i + " cm nearer, step " + step + "; ";
                        break;
                    }
                }
            }
            Debug.Log("[Take] " + shape + " moulding " + moulding + ": " + presses + " presses, lost " + lost);
            Assert.Greater(presses, 5, "Set up: the wall is offered");
            Assert.IsEmpty(lost, shape);

            void Thing(float foot, float height, float wider)
            {
                GameObject thing = shape == "Trunk" ? stage.Post(shape, new Vector3(0f, foot, 3f), height, 0.35f + wider)
                    : stage.Box(shape, new Vector3(0f, foot + height * 0.5f, 3f), new Vector3(3f + 2f * wider, height, 3f + 2f * wider));
                thing.transform.rotation = turned;
            }
        }

        private GameObject Movable(string name, Vector3 at, Vector3 size)
        {
            GameObject thing = stage.Box(name, at, size);
            thing.AddComponent<Rigidbody>().isKinematic = true;
            ClimbStage.Support(thing, "test_" + name.ToLowerInvariant(), SupportMotion.Rigidbody);
            Ready();
            return thing;
        }

        private static IEnumerator TakeAway(GameObject thing, bool isOnlySwitchedOff)
        {
            if (isOnlySwitchedOff)
            {
                thing.SetActive(false);
            }
            else
            {
                Object.Destroy(thing);
            }
            yield return null;
        }

        /// <summary>A hand or foot is planted on it, and goes along with it.</summary>
        private bool AnyLimbOn(GameObject thing)
        {
            Collider solid = thing.GetComponent<Collider>();
            return new[] { Limb.HandL, Limb.HandR, Limb.FootL, Limb.FootR }.Select(stage.Pose.Read).Any(limb => limb.IsPlanted && (solid.ClosestPoint(limb.Target) - limb.Target).magnitude < 0.05f);
        }
    }
}
