using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The treehouse as a place to play: up the trunk, round it both ways, the three ways on from the low deck, the swing, and the ways back.</summary>
    public class TreehouseTests
    {
        private const float Low = TreehouseStage.Low;

        /// <summary>On top of the broad branch, from the low deck to the other tree.</summary>
        private static readonly Vector2[] Walk = { new Vector2(-8.3f, -2.6f), new Vector2(-11.4f, -3.3f), new Vector2(-14.6f, -4f), new Vector2(-17.2f, -4.6f) };

        private static readonly Vector3 OtherTree = new Vector3(-19f, 0f, -5f);

        private static readonly Vector3 MiddleOfTheLowBough = new Vector3(-13f, 0f, -6.15f), MiddleOfTheRail = new Vector3(-8.6f, 0f, -0.8f), MiddleOfTheHighBough = new Vector3(-16.7f, 0f, -3.45f);

        private readonly TreehouseStage stage = new TreehouseStage();

        private OrangutanController Ape => stage.Ape;

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        /// <summary>From the end of the trail over the boards on the trunk to the shelf, and on to the low deck.</summary>
        [UnityTest]
        public IEnumerator FromTheTrailUpTheTrunkToTheLowDeck()
        {
            yield return stage.Load();
            float began = Time.time;
            yield return stage.Stand(-3f, -4.2f, -6.5f, TreehouseStage.Way(1f, 0.4f));
            yield return stage.Go(1.2f, -3.6f, 5f);
            yield return UpTheTrunk();
            yield return RoundToTheLowDeck(1f);
            Debug.Log("[Treehouse] trail, trunk, round the curve, low deck: " + (Time.time - began).ToString("0.0") + " s");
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

        /// <summary>From the shelf in the east to the low deck in the west, once past the north side of the trunk and once past the south, and back.</summary>
        [UnityTest]
        public IEnumerator RoundTheTrunkInBothDirections([Values(1f, -1f)] float side)
        {
            yield return stage.Load();
            yield return stage.Stand(1.75f, Low, 0.06f, TreehouseStage.Way(0f, side));
            yield return RoundToTheLowDeck(side);
            yield return BackToTheEast(-side);
        }

        [UnityTest]
        public IEnumerator FromTheLowDeckUpTheLadderToTheHomeDeck()
        {
            yield return stage.Load();
            yield return stage.Stand(-6.2f, Low, -0.8f, TreehouseStage.Way(1f, 0f));
            yield return LadderUp();
        }

        [UnityTest]
        public IEnumerator FromTheHomeDeckOverTheRopeBridgeAndBack()
        {
            yield return stage.Load();
            yield return stage.Stand(-4.5f, 0f, 1.2f, TreehouseStage.Way(-1f, 0.2f));
            yield return stage.Go(-12.3f, 3.3f, 8f, 0.5f);
            Assert.Greater(stage.Here.y, 0.2f, "On the lookout: " + stage.Where);
            yield return stage.Go(-4.5f, 1.2f, 8f, 0.5f);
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

        /// <summary>From the high bough straight at the rail, too early and without a target: down between the trees, and by the lower fork back into the line.</summary>
        [UnityTest]
        public IEnumerator AfterAMissedLeapTheForkLeadsBackToTheLine()
        {
            yield return stage.Load();
            yield return ToTheHighBough();
            Vector3 way = stage.Towards(MiddleOfTheRail);
            stage.Look(way);
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.StateTime > 0.5f && Vector3.Dot(Ape.Centre - Ape.HoldPoint, way) > 0.4f && Vector3.Dot(Ape.Velocity, way) > 0f, 5f);
            Ape.PressDrop();
            Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Until(() => Ape.OnFeet && Ape.StateTime > 0.3f, 4f);
            yield return stage.Settled(5f);
            Vector3 fell = stage.Here;
            Assert.Less(fell.y, -3f, "On the slope: " + stage.Where);
            yield return stage.Go(-16.8f, -8.3f, 8f, 0.5f);
            yield return stage.Take(TreehouseStage.Way(-0.4f, 0.9f), "LowerFork");
            yield return stage.Take(stage.Towards(MiddleOfTheLowBough), "LowBough");
            Debug.Log("[Treehouse] missed leap: fell to " + fell.ToString("0.0") + ", over the fork back on the low bough");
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
                PropItem banana = stage.Game.Level.Props.Where(p => p.name.StartsWith("Banana")).OrderBy(p => Vector3.Distance(p.transform.position, stage.At(-3f, 0f, -2.4f))).First();
                yield return stage.Stand(-3f, 0f, -1.6f, TreehouseStage.Way(0f, -1f));
                banana.Body.position = stage.At(-3f, 0.05f, -2.3f);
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

        /// <summary>Without any climbing: from the trail up the stairs to the home deck.</summary>
        [UnityTest]
        public IEnumerator TheStairsAlwaysLeadHome()
        {
            yield return stage.Load();
            yield return stage.Stand(-9.2f, -4.2f, -9.2f, TreehouseStage.Way(1f, 1f));
            yield return stage.Go(-3.2f, -3.2f, 8f, 0.5f);
            Assert.AreEqual(0f, stage.Here.y, 0.35f, "On the home deck: " + stage.Where);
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
                ("round_north", RoundNorth()), ("ladder", Ladder()), ("swing", Swing()), ("branch_home", BranchFrom(1f)), ("branch_out", BranchFrom(-1f)),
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
            CollectionAssert.AreEquivalent(new[] { "HomeRail", "HighBough", "LowBough", "LowerFork" }, holds.Select(h => h.Name));
            CollectionAssert.IsSubsetOf(holds, stage.Game.Level.Grips);
            Assert.IsTrue(holds.All(h => h.IsSpan && h.Support != null && h.IdText.StartsWith("treehouse_")), string.Join(", ", holds.Select(h => h.IdText)));
            TownLamp lamp = stage.Tree.GetComponentInChildren<TownLamp>();
            Assert.IsNotNull(lamp.Group);
            yield return stage.Stand(-6.8f, Low, -1.6f, TreehouseStage.Way(-1f, 0f));
            stage.Game.Day.Hold(12f);
            yield return ClimbStage.Wait(0.5f);
            Assert.IsFalse(lamp.Bulb.enabled, "The lantern is off by day");
            stage.Game.Day.Hold(20f);
            yield return ClimbStage.Wait(0.5f);
            Assert.IsTrue(lamp.Bulb.enabled, "The lantern is on at 20:00");
        }

        private IEnumerator UpTheTrunk()
        {
            yield return stage.OnTheWall(stage.Towards(Vector3.zero));
            yield return ClimbStage.Up(Ape, () => stage.Here.y > Low - 0.1f || Ape.State == ApeState.Ground && Ape.StateTime > 0.2f, 6f);
            for (int i = 0; i < 4 && stage.Here.y < Low - 0.3f; i++)        // stood up on one of the boards: go on from there
            {
                yield return stage.OnTheWall(stage.Towards(Vector3.zero));
                yield return ClimbStage.Up(Ape, () => stage.Here.y > Low - 0.1f || Ape.State == ApeState.Ground && Ape.StateTime > 0.2f, 4f);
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
            yield return RoundTo(side, 2f);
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

        private IEnumerator LadderUp()
        {
            yield return stage.Go(-5.35f, -0.55f, 3f, 0.3f);
            yield return stage.Climb(TreehouseStage.Way(0.966f, 0.259f), -0.1f, 5f);
            yield return stage.Settled();
            Assert.AreEqual(0f, stage.Here.y, 0.25f, "On the home deck: " + stage.Where);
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
            yield return stage.Stand(1.75f, Low, 0.06f, TreehouseStage.Way(0f, 1f));
            yield return RoundToTheLowDeck(1f);
        }

        private IEnumerator Ladder()
        {
            yield return stage.Stand(-6.2f, Low, -0.8f, TreehouseStage.Way(1f, 0f));
            yield return LadderUp();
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
