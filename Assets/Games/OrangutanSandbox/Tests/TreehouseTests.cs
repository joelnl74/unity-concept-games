using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The treehouse as a place to play: up the trunk, round it both ways, the three ways on from the low deck, the swing, and the ways back.</summary>
    [TestFixture(false)]
    [TestFixture(true)]
    public class TreehouseTests
    {
        private const float Low = TreehouseStage.Low, BranchTop = -1.7f;

        /// <summary>On top of the broad branch, from the low deck to the other tree.</summary>
        private static readonly Vector2[] Walk = { new Vector2(-8.3f, -2.6f), new Vector2(-11.4f, -3.3f), new Vector2(-14.6f, -4f), new Vector2(-17.2f, -4.6f) };

        private static readonly Vector3 OtherTree = new Vector3(-19f, 0f, -5f);

        private static readonly Vector3 MiddleOfTheLowBough = new Vector3(-13f, 0f, -6.15f), MiddleOfTheRail = new Vector3(-8.6f, 0f, -0.8f), MiddleOfTheHighBough = new Vector3(-16.7f, 0f, -3.45f), MiddleOfTheRim = new Vector3(-2.22f, 0f, -2.87f);

        private readonly TreehouseStage stage;

        /// <summary>Everything here has to work in the town as well as in the test scene of the place.</summary>
        public TreehouseTests(bool isInTown) => stage = new TreehouseStage(isInTown);

        private OrangutanController Ape => stage.Ape;
        private Transform House => stage.Tree.Find("House");
        private Vector3 InToTheHouse => House.forward;
        private Vector3 InToTheWall => -House.right;

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        /// <summary>From the end of the trail over the boards on the trunk to the gangway and the low deck.</summary>
        [UnityTest]
        public IEnumerator FromTheTrailUpTheTrunkToTheLowDeck()
        {
            yield return stage.Load();
            float began = Time.time;
            yield return stage.Stand(-3f, -4.2f, -6.5f, TreehouseStage.Way(1f, 0.4f));
            yield return stage.Go(1.5f, -2.9f, 5f);
            yield return UpTheTrunk();
            yield return RoundToTheLowDeck(-1f);
            Debug.Log("[Treehouse] trail, trunk, boards, low deck: " + (Time.time - began).ToString("0.0") + " s");
        }

        /// <summary>Above the edge of a board there is bark. The search for a place to stand must not find one inside the wood.</summary>
        [UnityTest]
        public IEnumerator NobodyClimbsOffABoardIntoTheTrunk()
        {
            yield return stage.Load();
            BodySize body = new BodySize(0.3f, 1.16f);
            BoxCollider[] boards = stage.Tree.Find("Steps").GetComponentsInChildren<BoxCollider>();
            Assert.AreEqual(4, boards.Length);
            foreach (BoxCollider board in boards)
            {
                for (float side = -0.45f; side < 0.5f; side += 0.15f)
                {
                    Vector3 lip = board.transform.TransformPoint(board.center + new Vector3(board.size.x * 0.5f, board.size.y * 0.5f, side)), inward = -board.transform.right;
                    if (LandingQuery.Above(lip, inward, body, out ObstacleInfo found))
                    {
                        Vector3 feet = stage.Tree.InverseTransformPoint(found.Top.IsFree ? found.Top.Feet : found.Behind.Feet);
                        Assert.Greater(new Vector2(feet.x, feet.z).magnitude, 1.5f, board.name + " leads into the trunk, to " + feet.ToString("0.00"));
                    }
                }
            }
        }

        /// <summary>The rooms are closed. Whoever holds on below the deck, wherever that is, must not be offered a place inside them.</summary>
        [UnityTest]
        public IEnumerator NobodyClimbsThroughTheFloorIntoAClosedRoom()
        {
            yield return stage.Load();
            BodySize body = new BodySize(0.3f, 1.16f);
            int asked = 0, inside = 0, above = 0;
            string first = "none";
            for (int angle = 0; angle < 360; angle += 6)
            {
                for (float radius = 1.3f; radius < 5f; radius += 0.3f)
                {
                    for (float height = -2.1f; height < 4f; height += 0.3f)
                    {
                        Vector3 inward = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                        Vector3 lip = House.TransformPoint(Vector3.up * height - inward * radius);
                        if (IsInARoom(House.InverseTransformPoint(lip)))
                        {
                            continue;
                        }
                        asked++;
                        if (!LandingQuery.Above(lip, House.TransformDirection(inward), body, out ObstacleInfo found))
                        {
                            continue;
                        }
                        Vector3 feet = House.InverseTransformPoint(found.Top.IsFree ? found.Top.Feet : found.Behind.Feet) + Vector3.up * 0.1f;
                        above += height < -0.4f && feet.y > 0f ? 1 : 0;
                        if (IsInARoom(feet))
                        {
                            inside++;
                            first = inside == 1 ? "from " + House.InverseTransformPoint(lip).ToString("0.0") + " to " + feet.ToString("0.0") : first;
                        }
                    }
                }
            }
            Debug.Log("[Treehouse] places to climb up to: " + asked + " asked, " + inside + " in a closed room, " + above + " on the terrace from under its floor");
            Assert.AreEqual(0, inside, first);
        }

        /// <summary>The boxes that fill the closed rooms stay behind the walls: nothing lies in them, and neither a hand nor the camera meets them from outside.</summary>
        [UnityTest]
        public IEnumerator WhatFillsTheRoomsIsNeverMet()
        {
            yield return stage.Load();
            BoxCollider[] cores = House.GetComponentsInChildren<BoxCollider>().Where(c => c.name.EndsWith("Core")).ToArray();
            CollectionAssert.AreEquivalent(new[] { "HouseCore", "AtticCore", "UpperCore" }, cores.Select(c => c.name));
            foreach (BoxCollider core in cores)
            {
                Collider[] inside = Physics.OverlapBox(core.transform.TransformPoint(core.center), core.size * 0.5f, core.transform.rotation, ~0, QueryTriggerInteraction.Collide);
                Assert.IsEmpty(inside.Where(c => c.attachedRigidbody != null || c.GetComponentInParent<PropItem>() != null).Select(c => c.name), "Things in " + core.name);
            }
            Transform kept = stage.Game.transform.Find("World/LostAndFound");
            foreach (Renderer thing in kept.GetComponentsInChildren<Renderer>().Concat(stage.Game.Level.Props.SelectMany(p => p.GetComponentsInChildren<Renderer>())))
            {
                Assert.IsFalse(IsInARoom(House.InverseTransformPoint(thing.bounds.center)), thing.name + " is in a room");
            }
            int seen = 0;
            for (int angle = 0; angle < 360; angle += 5)
            {
                for (float height = -2f; height < 7f; height += 0.4f)
                {
                    for (float aside = -2.4f; aside < 2.5f; aside += 0.4f)
                    {
                        Quaternion turn = Quaternion.Euler(0f, angle, 0f);
                        Vector3 from = House.TransformPoint(turn * new Vector3(aside, height, -8f)), way = House.TransformDirection(turn * Vector3.forward);
                        foreach (float radius in new[] { 0.01f, 0.25f })        // a hand and the camera
                        {
                            // a cast that starts in the rope bridge misses the house, which is the same collider
                            if (!Physics.CheckSphere(from, radius, Layers.World, QueryTriggerInteraction.Ignore) && Physics.SphereCast(from, radius, way, out RaycastHit hit, 12f, Layers.World, QueryTriggerInteraction.Ignore))
                            {
                                seen++;
                                Assert.IsFalse(cores.Contains(hit.collider), hit.collider.name + " is met from " + House.InverseTransformPoint(from).ToString("0.0") + " at " + House.InverseTransformPoint(hit.point).ToString("0.00"));
                            }
                        }
                    }
                }
            }
            Debug.Log("[Treehouse] looked at the house from outside: " + seen + " hits, none on what fills the rooms");
        }

        /// <summary>From the shelf in the east to the low deck in the west, once past the north side of the trunk and once past the south, and back.</summary>
        [UnityTest]
        public IEnumerator RoundTheTrunkInBothDirections([Values(1f, -1f)] float side)
        {
            yield return stage.Load();
            yield return stage.Stand(1.68f, Low, -0.48f, TreehouseStage.Way(0f, side));
            yield return RoundToTheLowDeck(side);
            yield return BackToTheEast(-side);
        }

        /// <summary>From the last board across to the rim under the round window, and over it on to the terrace.</summary>
        [UnityTest]
        public IEnumerator FromTheBoardsToTheRimUnderTheRoundWindow()
        {
            yield return stage.Load();
            yield return stage.Stand(-0.66f, -1.86f, -1.5f, stage.Towards(MiddleOfTheRim));
            yield return stage.Take(stage.Towards(MiddleOfTheRim), "WindowRim");
            yield return ClimbStage.Wait(1f);
            Ape.ExternalMove = InToTheHouse;        // at the far end of the swing the button means the low bough in view, so wait for the offer as a player does
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.ClimbUp, 1.5f);
            Assert.AreEqual(TraverseOffer.ClimbUp, Ape.Offer, "No way up from the rim: " + stage.Where);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 4f);
            Ape.ExternalMove = Vector3.zero;
            yield return stage.Settled();
            Assert.AreEqual(0f, stage.Here.y, 0.3f, "On the terrace: " + stage.Where);
        }

        /// <summary>What is kept in the lost and found stands at the wall of the house, and the clock hangs on the other one.</summary>
        [UnityTest]
        public IEnumerator TheShelfAndTheClockAreWithinReach()
        {
            yield return stage.Load();
            Transform kept = stage.Game.transform.Find("World/LostAndFound");
            yield return Terrace(-1f, -3.4f);
            yield return ThroughTheHouse(-3.2f, -2.95f, -4.3f, -1.7f, -4.4f, 0.7f);
            Assert.Less(Vector3.Distance(Ape.Centre, kept.Find("Shelf").position + Vector3.up), 1.6f, "At the shelf: " + stage.Where);
            Vector3 clock = kept.Find("Finds/treehouse.hut.roof").GetComponent<Renderer>().bounds.center;
            yield return Terrace(3.05f, 1.6f);
            Ape.ExternalMove = InToTheWall;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Climb, 1.5f);
            Ape.PressTraverse();
            yield return ClimbStage.Up(Ape, () => (Ape.Centre - clock).magnitude < 1.1f, 3f);
            Assert.Less((Ape.Centre - clock).magnitude, 1.35f, "At the clock: " + stage.Where);
        }

        [UnityTest]
        public IEnumerator FromTheHomeDeckOverTheRopeBridgeAndBack()
        {
            yield return stage.Load();
            yield return Terrace(3.1f, 0.75f);
            yield return ThroughTheHouse(10.8f, -1.55f);
            Assert.Greater(stage.Here.y, 0.2f, "On the lookout: " + stage.Where);
            yield return ThroughTheHouse(3.1f, 0.75f);
            Assert.AreEqual(0f, stage.Here.y, 0.3f, "Back on the home deck: " + stage.Where);
        }

        /// <summary>Two boughs, then the rail of the low deck, and over it.</summary>
        [UnityTest]
        public IEnumerator FromBoughToBoughToTheHomeRail()
        {
            yield return stage.Load();
            yield return ToTheHighBough();
            yield return Onwards();
        }

        /// <summary>Takes the first bough and does nothing for a while. It hangs still, and can still go on from there.</summary>
        [UnityTest]
        public IEnumerator AStoppedHangIsNoDeadEnd()
        {
            yield return stage.Load();
            yield return ToTheHighBough();
            Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(6f);
            Assert.AreEqual(ApeState.Swing, Ape.State, stage.Where);
            Assert.Less(Ape.Velocity.magnitude, 0.6f, "It hangs still");
            Debug.Log("[Treehouse] stopped hang: " + Ape.Velocity.magnitude.ToString("0.00") + " m/s after 6 s");
            yield return Onwards();
        }

        /// <summary>Whoever hangs still and looks at the next hold is offered that one, wherever the hand is. The long swing past the low bough is only offered while swinging.</summary>
        [UnityTest]
        public IEnumerator TheHoldInViewIsTheOneOnOffer()
        {
            yield return stage.Load();
            foreach ((string from, string to, Vector3 at) in new[]
            {
                ("HighBough", "LowBough", MiddleOfTheLowBough), ("LowBough", "HomeRail", MiddleOfTheRail),
                ("LowBough", "HighBough", MiddleOfTheHighBough),
            })
            {
                Grip hold = stage.Hold(from);
                foreach (Vector3 hand in new[] { hold.Start, hold.Position, hold.End })
                {
                    Ape.ExternalMove = Vector3.zero;
                    Ape.HangFrom(hold, hand);
                    stage.Look(stage.Towards(at));
                    yield return ClimbStage.Wait(1.2f);
                    Assert.AreEqual(to, Ape.Target != null ? Ape.Target.Name : "none", "From " + from + " at " + stage.Tree.InverseTransformPoint(hand).ToString("0.0") + ": " + stage.Where);
                }
            }
        }

        /// <summary>The longest swing of the place: past the low bough straight to the home rail.</summary>
        [UnityTest]
        public IEnumerator FromTheHighBoughStraightToTheHomeRail()
        {
            yield return stage.Load();
            yield return ToTheHighBough();
            float far = Vector3.Distance(Ape.HoldPoint, stage.At(-8.6f, -0.85f, -0.8f));
            yield return stage.Leap(stage.Towards(MiddleOfTheRail), 0.4f, "HomeRail");
            yield return stage.Holds("HomeRail");
            Debug.Log("[Treehouse] longest swing: " + far.ToString("0.0") + " m");
            yield return OverTheRail();
        }

        [UnityTest]
        public IEnumerator TheSwingWorksTheOtherWayRound()
        {
            yield return stage.Load();
            Grip rail = stage.Hold("HomeRail");
            Ape.HangFrom(rail, rail.Position);
            yield return ClimbStage.Wait(0.5f);
            yield return stage.Leap(stage.Towards(MiddleOfTheLowBough), 0.05f, "LowBough");
            yield return stage.Holds("LowBough");
            yield return stage.Leap(stage.Towards(MiddleOfTheHighBough), 0.2f, "HighBough");
            yield return stage.Holds("HighBough");
        }

        /// <summary>
        /// From the high bough straight at the rail, without a target: on the first swing, on the second, or after a while. It comes down
        /// on the broad branch and walks home, or on the slope beside it and gets back into the line by the lower fork.
        /// </summary>
        [UnityTest]
        public IEnumerator AfterAMissedLeapThereIsAWayBack([Values(0.1f, 0.5f, 1.8f)] float late)
        {
            yield return stage.Load();
            yield return ToTheHighBough();
            Vector3 way = stage.Towards(MiddleOfTheRail);
            stage.Look(way);
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.StateTime > late && Vector3.Dot(Ape.Centre - Ape.HoldPoint, way) > 0.4f && Vector3.Dot(Ape.Velocity, way) > 0f, 5f);
            Ape.PressDrop();
            Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Until(() => Ape.OnFeet && Ape.StateTime > 0.3f, 4f);
            yield return stage.Settled(5f);
            Vector3 fell = stage.Here;
            Debug.Log("[Treehouse] missed leap after " + late + " s: fell to " + fell.ToString("0.0"));
            if (fell.y > BranchTop - 0.3f)
            {
                foreach (Vector2 p in Walk.Reverse().Where(p => p.x > fell.x))
                {
                    yield return stage.Go(p.x, p.y, 12f, 0.25f, 0.8f);
                }
                Assert.AreEqual(Low, stage.Here.y, 0.15f, "On the low deck: " + stage.Where);
                yield break;
            }
            yield return stage.Go(-16.8f, -8.3f, 8f, 0.5f);
            yield return stage.Take(TreehouseStage.Way(-0.4f, 0.9f), "LowerFork");
            yield return stage.Take(stage.Towards(MiddleOfTheLowBough), "LowBough");
            yield return stage.Leap(stage.Towards(MiddleOfTheRail), 0.25f, "HomeRail");
            yield return stage.Holds("HomeRail");
            yield return OverTheRail();
        }

        /// <summary>The way back without a swing: from the clearing up the boards on the other tree, and home over the broad branch.</summary>
        [UnityTest]
        public IEnumerator FromTheClearingUpTheOtherTreeAndHome()
        {
            yield return stage.Load();
            yield return stage.Stand(-17.6f, -4.7f, -7.4f, stage.Towards(OtherTree));
            yield return stage.OnTheWall(stage.Towards(OtherTree));
            for (float end = Time.time + 12f; Time.time < end && stage.Here.y < Low + 0.1f;)
            {
                yield return ClimbStage.Up(Ape, () => stage.Here.y > Low + 0.1f || Ape.State == ApeState.Ground && Ape.StateTime > 0.2f, 6f);
                if (Ape.State == ApeState.Ground && stage.Here.y < Low + 0.1f)
                {
                    yield return stage.OnTheWall(stage.Towards(OtherTree));
                }
            }
            yield return ClimbStage.Until(() =>
            {
                Vector3 inwards = stage.Towards(OtherTree);
                Ape.ExternalMove = Ape.State == ApeState.Climb ? Vector3.Cross(Vector3.up, inwards) : Vector3.zero;
                bool isOverTheBranch = Physics.Raycast(Ape.Centre, Vector3.down, out RaycastHit hit, 1.5f, Layers.World, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.8f;
                if (isOverTheBranch && Ape.State == ApeState.Climb && Ape.StateTime > 0.3f)
                {
                    Ape.PressDrop();
                }
                return Ape.State == ApeState.Ground && stage.Here.y > Low;
            }, 6f);
            yield return stage.Settled();
            yield return OverTheBranch(1f, false);
        }

        /// <summary>One hand stays with the banana, the other does every hold. Without it the hands take turns.</summary>
        [UnityTest]
        public IEnumerator HandsTakeTurnsUnlessOneCarriesSomething([Values(false, true)] bool isCarrying)
        {
            yield return stage.Load();
            if (isCarrying)
            {
                PropItem banana = stage.Game.Level.Props.Where(p => p.name.StartsWith("Banana")).OrderBy(p => Vector3.Distance(p.transform.position, stage.At(-2.7f, 0f, -1.33f))).First();
                Vector3 place = InTheHouse(-0.9f, -3.4f), before = InTheHouse(-0.2f, -3.4f);
                yield return stage.Stand(place.x, 0f, place.z, House.right);
                banana.Body.position = stage.At(before.x, 0.05f, before.z);
                yield return ClimbStage.Until(() => Ape.NearProp == banana, 1.5f);
                Ape.PressInteract();
                yield return ClimbStage.Until(() => Ape.Carried == banana, 1f);
                Assert.AreEqual(banana, Ape.Carried);
            }
            List<int> hands = new List<int>();
            yield return ToTheHighBough();
            hands.Add(Ape.HandSide);
            yield return stage.Leap(stage.Towards(MiddleOfTheLowBough), 0.2f, "LowBough");
            yield return stage.Holds("LowBough");
            hands.Add(Ape.HandSide);
            yield return stage.Leap(stage.Towards(MiddleOfTheRail), 0.25f, "HomeRail");
            yield return stage.Holds("HomeRail");
            hands.Add(Ape.HandSide);
            Debug.Log("[Treehouse] hands " + (isCarrying ? "with a banana: " : "empty: ") + string.Join(", ", hands));
            Assert.AreEqual(isCarrying, Ape.Carried != null);
            if (isCarrying)
            {
                Assert.AreEqual(1, hands.Distinct().Count(), "The hand with the banana took a hold");
            }
            else
            {
                Assert.AreNotEqual(hands[0], hands[1], "The same hand twice");
                Assert.AreNotEqual(hands[1], hands[2], "The same hand twice");
            }
            yield return OverTheRail();
        }

        [UnityTest]
        public IEnumerator ASlowWalkOverTheBroadBranch([Values(1f, -1f)] float direction)
        {
            yield return stage.Load();
            Vector2 from = direction > 0f ? Walk[3] : Walk[0];
            yield return stage.Stand(from.x, direction > 0f ? -1.5f : Low, from.y, TreehouseStage.Way(direction, 0.2f * direction));
            yield return OverTheBranch(direction, true);
        }

        /// <summary>Without any climbing: from the clearing up both stairs to the door, round the house, and down again.</summary>
        [UnityTest]
        public IEnumerator TheStairsAlwaysLeadHome()
        {
            yield return stage.Load();
            float began = Time.time;
            yield return stage.Stand(-7.9f, -4.1f, -8.6f, TreehouseStage.Way(0f, 1f));
            yield return stage.Go(-7.9f, -3.1f, 6f);
            Assert.AreEqual(Low, stage.Here.y, 0.3f, "On the low deck: " + stage.Where);
            yield return StairUp();
            Debug.Log("[Treehouse] clearing, low deck, terrace on foot: " + (Time.time - began).ToString("0.0") + " s");
            yield return ThroughTheHouse(-3.2f, -2.95f, -4.3f, -1.7f, -4.4f, 1.5f, -3.9f, 2.95f, 3.05f, 2.95f, 3.05f, -0.4f);
            Assert.AreEqual(0f, stage.Here.y, 0.3f, "Round the house: " + stage.Where);
            yield return ThroughTheHouse(3.05f, 2.95f, -3.9f, 2.95f, -4.4f, 1.5f, -4.3f, -1.7f, -3.2f, -2.95f, -1.62f, -3.6f);
            yield return StairDown();
            yield return stage.Go(-7.9f, -3.1f, 6f);
            yield return stage.Go(-7.9f, -8.6f, 6f);
            Assert.Less(stage.Here.y, -3.8f, "Down in the clearing: " + stage.Where);
        }

        /// <summary>The view along the whole line never cuts into something and never loses the orangutan for long.</summary>
        [UnityTest]
        public IEnumerator TheCameraKeepsTheOrangutanInSight()
        {
            yield return stage.Load();
            CameraProbe probe = new GameObject("Probe").AddComponent<CameraProbe>();
            probe.Game = stage.Game;
            List<string> found = new List<string>();
            foreach ((string name, IEnumerator part) in new (string, IEnumerator)[]
            {
                ("round_north", RoundNorth()), ("boards", Boards()), ("stairs", Stairs()), ("swing", Swing()), ("branch_home", BranchFrom(1f)), ("branch_out", BranchFrom(-1f)),
            })
            {
                int clips = probe.Clips, lost = probe.BodyLost;
                yield return part;
                found.Add(name + ": " + (probe.Clips - clips) + " frames cut into something, " + (probe.BodyLost - lost) + " without a view of the orangutan");
                StyleCapture.Shot("camera_" + name, 960, 540, false);
            }
            Debug.Log("[Treehouse] camera, longest " + probe.LongestLost.ToString("0.00") + " s without a view\n" + string.Join("\n", found) + "\nfirst " + probe.FirstClip + " / " + probe.FirstLost);
            Assert.AreEqual(0, probe.Clips, string.Join("\n", found) + "\n" + probe.FirstClip);
            Assert.Less(probe.LongestLost, 0.4f, string.Join("\n", found) + "\n" + probe.FirstLost);
        }

        [UnityTest]
        public IEnumerator TheHoldsAreFoundAndTheLanternBelongsToTheTreehouse()
        {
            yield return stage.Load();
            Grip[] holds = stage.Tree.GetComponentsInChildren<Grip>();
            CollectionAssert.AreEquivalent(new[] { "HomeRail", "HighBough", "LowBough", "LowerFork", "WindowRim" }, holds.Select(h => h.Name));
            CollectionAssert.IsSubsetOf(holds, stage.Game.Level.Grips);
            Assert.IsTrue(holds.All(h => h.IsSpan && h.Support != null && h.IdText.StartsWith("treehouse_")), string.Join(", ", holds.Select(h => h.IdText)));
            TownLamp lamp = stage.Tree.Find("LowDeck").GetComponentInChildren<TownLamp>();
            Assert.IsTrue(stage.Tree.GetComponentsInChildren<TownLamp>().All(l => l.Group == lamp.Group && lamp.Group != null));
            yield return stage.Stand(-6.8f, Low, -1.6f, TreehouseStage.Way(-1f, 0f));
            stage.Game.Day.Hold(12f);
            yield return ClimbStage.Wait(0.5f);
            Assert.IsFalse(lamp.Bulb.enabled, "The lantern is off by day");
            stage.Game.Day.Hold(20f);
            yield return ClimbStage.Wait(0.5f);
            Assert.IsTrue(lamp.Bulb.enabled, "The lantern is on at 20:00");
        }

        /// <summary>
        /// Up to the shelves beside the trunk. Now and then it catches the edge of the terrace above them instead and is home at once.
        /// That is fine for a player, but not the way to be tested here: then once more from below.
        /// </summary>
        private IEnumerator UpTheTrunk()
        {
            for (int tries = 0; tries < 6; tries++)
            {
                yield return stage.OnTheWall(stage.Towards(Vector3.zero));
                yield return ClimbStage.Up(Ape, () => stage.Here.y > Low - 0.1f || Ape.State == ApeState.Ground && Ape.StateTime > 0.2f, 6f);
                for (int i = 0; i < 4 && stage.Here.y < Low - 0.3f; i++)        // stood up on one of the boards: go on from there
                {
                    yield return stage.OnTheWall(stage.Towards(Vector3.zero));
                    yield return ClimbStage.Up(Ape, () => stage.Here.y > Low - 0.1f || Ape.State == ApeState.Ground && Ape.StateTime > 0.2f, 4f);
                }
                yield return ClimbStage.Until(() => Ape.State != ApeState.Mantle, 1.5f);
                if (stage.Here.y < Low * 0.5f)
                {
                    yield break;
                }
                Debug.Log("[Treehouse] from the trunk straight up to the terrace: " + stage.Where);
                yield return stage.Stand(1.5f, -4.2f, -2.9f, TreehouseStage.Way(-0.46f, 0.89f));
            }
        }

        /// <summary>Round the trunk over the shelves: walking where there is one, climbing sideways where there is none.</summary>
        private IEnumerator RoundToTheLowDeck(float side)
        {
            yield return RoundTo(side, 208f);
            yield return stage.Go(-5.9f, -2.6f, 4f);
            yield return stage.Settled();
            Assert.AreEqual(Low, stage.Here.y, 0.25f, "On the low deck: " + stage.Where);
        }

        private IEnumerator BackToTheEast(float side)
        {
            yield return stage.Go(-1.7f, -1.0f, 4f);
            yield return RoundTo(side, 344f);
            Assert.AreEqual(Low, stage.Here.y, 0.3f, "On the shelf in the east: " + stage.Where);
        }

        private IEnumerator RoundTo(float side, float angle)
        {
            const float Radius = 1.8f;
            float climbed = 0f;
            for (float end = Time.time + 25f; Time.time < end && Mathf.Abs(Mathf.DeltaAngle(stage.Round, angle)) > 8f;)
            {
                Vector3 inwards = stage.Towards(Vector3.zero), along = Vector3.Cross(Vector3.up, inwards) * side;
                if (Ape.State == ApeState.Climb)
                {
                    climbed += Time.deltaTime;
                    bool isOnABrace = new Vector2(stage.Here.x, stage.Here.z).magnitude > 2.15f;
                    bool isBelowTheShelves = stage.Here.y < Low - 0.05f;
                    Ape.ExternalMove = isBelowTheShelves ? inwards : isOnABrace ? (along + inwards).normalized : along;
                    bool isOverShelf = IsShelfBelow(Ape.Centre) && IsShelfBelow(Ape.Centre + along * 0.3f);
                    if (isOverShelf && Ape.StateTime > 0.3f)
                    {
                        Ape.PressDrop();
                    }
                }
                else if (Ape.OnFeet)
                {
                    bool isEdge = !Physics.Raycast(Ape.Centre + along * 0.55f, Vector3.down, 1.4f, Layers.World, QueryTriggerInteraction.Ignore);
                    float off = new Vector2(stage.Here.x, stage.Here.z).magnitude - Radius;
                    Ape.ExternalMove = isEdge ? inwards : (along + inwards * off).normalized * 0.6f;
                    if (isEdge && Ape.Offer == TraverseOffer.Climb)
                    {
                        Ape.PressTraverse();
                    }
                }
                yield return null;
            }
            Ape.ExternalMove = Vector3.zero;
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(stage.Round, angle)), 10f, "Round the trunk to " + angle + ", now " + stage.Round.ToString("0") + ": " + stage.Where);
            yield return stage.Settled();
            Assert.Greater(climbed, 0.2f, "It never had to hold on to the trunk");
        }

        private static bool IsShelfBelow(Vector3 from)
        {
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, 1.6f, Layers.World, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.8f && hit.collider.name.StartsWith("COL_Treehouse");
        }

        /// <summary>Below the roof of the house or in the small room above it, seen from the front of the house.</summary>
        private static bool IsInARoom(Vector3 p)
        {
            float roof = 4.9f - 0.8f * Mathf.Abs(p.x + 0.4f);
            bool isInTheHouse = p.x > -3.1f && p.x < 2.3f && Mathf.Abs(p.z) < 2.4f && p.y > 0f && p.y < roof - 0.1f;
            bool isUpstairs = p.x > 1.4f && p.x < 3.45f && p.z > 0.55f && p.z < 2.75f && p.y > 4.1f && p.y < 5.95f;
            return isInTheHouse || isUpstairs;
        }

        private IEnumerator StairUp()
        {
            yield return ThroughTheHouse(-1.62f, -7.5f, -1.62f, -3.6f);
            Assert.AreEqual(0f, stage.Here.y, 0.3f, "On the terrace: " + stage.Where);
        }

        private IEnumerator StairDown()
        {
            yield return ThroughTheHouse(-1.62f, -7.6f);
            Assert.AreEqual(Low, stage.Here.y, 0.3f, "On the low deck: " + stage.Where);
        }

        /// <summary>The house stands turned on its tree. Its own places are given from its front: x to the right, z into it.</summary>
        private Vector3 InTheHouse(float x, float z)
        {
            return stage.Tree.InverseTransformPoint(House.TransformPoint(new Vector3(x, 0f, z)));
        }

        private IEnumerator Terrace(float x, float z)
        {
            Vector3 p = InTheHouse(x, z);
            yield return stage.Stand(p.x, 0f, p.z, InToTheHouse);
        }

        /// <summary>Walks to these places of the house one after the other: x, z, x, z.</summary>
        private IEnumerator ThroughTheHouse(params float[] places)
        {
            for (int i = 0; i < places.Length; i += 2)
            {
                Vector3 p = InTheHouse(places[i], places[i + 1]);
                yield return stage.Go(p.x, p.z, 8f, 0.4f);
            }
        }

        private IEnumerator ToTheHighBough()
        {
            yield return stage.Stand(-17.35f, 0.42f, -4.6f, TreehouseStage.Way(0.6f, 0.5f));
            yield return stage.Take(TreehouseStage.Way(0.75f, 0.6f), "HighBough");
        }

        private IEnumerator Onwards()
        {
            float began = Time.time;
            yield return stage.Leap(stage.Towards(MiddleOfTheLowBough), 0.2f, "LowBough");
            yield return stage.Holds("LowBough");
            yield return stage.Leap(stage.Towards(MiddleOfTheRail), 0.25f, "HomeRail");
            yield return stage.Holds("HomeRail");
            Debug.Log("[Treehouse] high bough, low bough, home rail: " + (Time.time - began).ToString("0.0") + " s");
            yield return OverTheRail();
        }

        private IEnumerator OverTheRail()
        {
            Ape.ExternalMove = TreehouseStage.Way(1f, 0f);
            yield return ClimbStage.Wait(0.4f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 4f);
            Ape.ExternalMove = Vector3.zero;
            yield return stage.Settled();
            Assert.AreEqual(Low, stage.Here.y, 0.3f, "On the low deck: " + stage.Where);
            Assert.Greater(stage.Here.x, -8.6f, stage.Where);
        }

        private IEnumerator OverTheBranch(float direction, bool isSlow)
        {
            float began = Time.time, lowest = 99f;
            Vector2[] way = direction > 0f ? Walk.Reverse().ToArray() : Walk;
            foreach (Vector2 p in way)
            {
                yield return stage.Go(p.x, p.y, 12f, 0.25f, isSlow ? 0.35f : 0.8f);
                lowest = Mathf.Min(lowest, stage.Here.y);
            }
            Assert.Greater(lowest, Low - 0.15f, "It fell off: " + stage.Where);
            Debug.Log("[Treehouse] " + (isSlow ? "slow " : "") + "walk over the branch " + (direction > 0f ? "home" : "out") + ": " + (Time.time - began).ToString("0.0") + " s, never below " + lowest.ToString("0.00"));
        }

        private IEnumerator RoundNorth()
        {
            yield return stage.Stand(1.68f, Low, -0.48f, TreehouseStage.Way(0f, 1f));
            yield return RoundToTheLowDeck(1f);
        }

        private IEnumerator Boards()
        {
            yield return stage.Stand(1.5f, -4.2f, -2.9f, stage.Towards(Vector3.zero));
            yield return UpTheTrunk();
            yield return RoundToTheLowDeck(-1f);
        }

        private IEnumerator Stairs()
        {
            yield return stage.Stand(-7.9f, -4.1f, -8.6f, TreehouseStage.Way(0f, 1f));
            yield return stage.Go(-7.9f, -3.1f, 6f);
            yield return StairUp();
        }

        private IEnumerator Swing()
        {
            yield return ToTheHighBough();
            yield return Onwards();
        }

        private IEnumerator BranchFrom(float direction)
        {
            Vector2 from = direction > 0f ? Walk[3] : Walk[0];
            yield return stage.Stand(from.x, direction > 0f ? -1.5f : Low, from.y, TreehouseStage.Way(direction, 0.2f * direction));
            yield return OverTheBranch(direction, false);
        }
    }
}
