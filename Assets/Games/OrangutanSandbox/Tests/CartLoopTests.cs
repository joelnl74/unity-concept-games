using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Several loops in one town: which one the empty cart follows, and that it gets round the golf path in the real town.
    /// The places of the choice are drawn from above, with x to the right and z up.
    /// </summary>
    public class CartLoopTests
    {
        private readonly GolfStage stage = new GolfStage(true);
        private readonly List<GameObject> made = new List<GameObject>();
        private GolfCartConfig config;

        private OrangutanController Ape => stage.Ape;
        private GolfCart Cart => stage.Cart;

        private static string N(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);

        [SetUp]
        public void Prepare() => config = ScriptableObject.CreateInstance<GolfCartConfig>();

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            Object.DestroyImmediate(config);
            made.ForEach(Object.DestroyImmediate);
            made.Clear();
        }

        // ------------------------------------------------------------------ the choice
        private LoopPath Make(bool isTwoWay, params Vector2[] points)
        {
            GameObject road = new GameObject("Loop");
            made.Add(road);
            foreach (Vector2 p in points)
            {
                GameObject point = new GameObject("Point");
                point.transform.SetParent(road.transform);
                point.transform.position = new Vector3(p.x, 0f, p.y);
            }
            LoopPath loop = road.AddComponent<LoopPath>();
            SerializedObject set = new SerializedObject(loop);
            set.FindProperty("isTwoWay").boolValue = isTwoWay;
            set.ApplyModifiedPropertiesWithoutUndo();
            loop.Rebuild();
            return loop;
        }

        // eastwards along z 0, back far away
        private LoopPath Street(bool isTwoWay = false) => Make(isTwoWay, new Vector2(-100f, 0f), new Vector2(100f, 0f), new Vector2(100f, 100f), new Vector2(-100f, 100f));

        // comes in beside the street, shares it for a while and leaves to the south
        private LoopPath Branch() => Make(false, new Vector2(-60f, -20f), new Vector2(-20f, 0.4f), new Vector2(20f, 0.4f), new Vector2(60f, -20f), new Vector2(60f, -80f), new Vector2(-60f, -80f));

        [Test]
        public void ItKeepsItsLoopWhereTwoRunTogether()
        {
            LoopPath street = Street(), branch = Branch();
            foreach (LoopPath own in new[] { street, branch })
            {
                LoopFollower route = new LoopFollower();
                route.Track(new[] { own }, new Vector3(-19f, 0f, 0.2f), Vector3.right, config);
                int changes = 0;
                for (float x = -19f; x < 19f; x += 0.25f)
                {
                    LoopPath before = route.Loop;
                    // swerves over both centre lines all the time
                    route.Track(new[] { street, branch }, new Vector3(x, 0f, Mathf.Sin(x * 2f)), Quaternion.Euler(0f, 90f + 20f * Mathf.Cos(x * 2f), 0f) * Vector3.forward, config);
                    changes += route.Loop != before ? 1 : 0;
                }
                Assert.AreEqual(0, changes, "It switches back and forth");
                Assert.AreSame(own, route.Loop);
            }
        }

        [Test]
        public void ItChangesOnceWhenItTurnsOff()
        {
            LoopPath street = Street(), branch = Branch();
            LoopFollower route = new LoopFollower();
            route.Track(new[] { street }, new Vector3(-10f, 0f, 0f), Vector3.right, config);
            int changes = 0;
            for (float s = branch.Closest(new Vector3(-10f, 0f, 0f), out _); s < 115f; s += 0.25f)
            {
                LoopPath before = route.Loop;
                route.Track(new[] { street, branch }, branch.At(s), branch.Direction(s), config);
                changes += route.Loop != before ? 1 : 0;
            }
            Assert.AreEqual(1, changes);
            Assert.AreSame(branch, route.Loop);
        }

        [Test]
        public void CrossingALoopIsNotDrivingAlongIt()
        {
            LoopPath street = Street(true), across = Make(false, new Vector2(0f, -50f), new Vector2(0f, 50f), new Vector2(-300f, 50f), new Vector2(-300f, -50f));
            LoopFollower route = new LoopFollower();
            for (float x = -10f; x < 10f; x += 0.5f)
            {
                route.Track(new[] { across, street }, new Vector3(x, 0f, 1f), Vector3.right, config);
                Assert.AreSame(street, route.Loop, "at " + x);
            }
        }

        [Test]
        public void AgainstThePointsOnlyWhereThatIsAllowed()
        {
            LoopFollower route = new LoopFollower();
            route.Track(new[] { Street() }, Vector3.zero, Vector3.left, config);
            Assert.IsNull(route.Loop, "one way");
            route.Track(new[] { Street(true) }, Vector3.zero, Vector3.left, config);
            Assert.IsNotNull(route.Loop);
            Assert.AreEqual(-1f, route.Way);
            route.Track(new[] { Street(true) }, Vector3.zero, Vector3.right, config);
            Assert.AreEqual(1f, route.Way);
        }

        [Test]
        public void TooFarAwayIsNoLoop()
        {
            LoopFollower route = new LoopFollower();
            route.Track(new[] { Street(true) }, new Vector3(0f, 0f, -config.LoopReach - 0.1f), Vector3.right, config);
            Assert.IsNull(route.Loop);
        }

        // ------------------------------------------------------------------ in the town
        /// <summary>Once round the golf path without a driver, both ways, past everything that stands in the town.</summary>
        [UnityTest]
        public IEnumerator InTheTownItGoesRoundTheGolfPath([Values(false, true)] bool north, [Values(9f, 16f)] float lead)
        {
            yield return stage.Load();
            yield return stage.Drive(new Vector3(-149.7f, 0f, 18.8f), north, 6f);
            Ape.LeaveCart(Vector3.up * 9f, true);
            LoopPath loop = stage.Path;
            Assert.AreSame(loop, Cart.CruiseLoop);
            float way = north ? -1f : 1f, worst = 0f, travelled = 0f, slowest = 99f, stood = 0f;
            float before = loop.Closest(Cart.transform.position, out _);
            Vector3 worstAt = Vector3.zero;
            Time.timeScale = 3f;
            float start = Time.time;
            while (Time.time < start + 70f && travelled < loop.Length)
            {
                // keep the orangutan out of the way, always a little ahead and in the air
                float s = loop.Closest(Cart.transform.position, out float off);
                if (off > worst)
                {
                    worst = off;
                    worstAt = Cart.transform.position;
                }
                travelled += way * loop.Gap(before, s);
                before = s;
                slowest = Mathf.Min(slowest, Cart.Speed);
                stood += Cart.Speed < 0.5f ? Time.deltaTime : 0f;
                if (Ape.State != ApeState.Air || Ape.transform.position.y < 30f)
                {
                    Ape.Teleport(loop.At(s + way * lead) + Vector3.up * 45f);
                }
                Assert.IsTrue(Cart.Cruising, "It gave up at " + Cart.transform.position + " after " + N(travelled) + " m");
                yield return null;
            }
            Debug.Log("[CartLoop] golf path " + (north ? "north" : "south") + ", the orangutan " + N(lead) + " m ahead: " + N(travelled) + " of " + N(loop.Length) + " m in " + N(Time.time - start) + " s, at most " + N(worst) + " m from the middle at " + worstAt.ToString("0.0")
                + ", slowest " + N(slowest) + " m/s, stood " + N(stood) + " s");
            Assert.GreaterOrEqual(travelled, loop.Length, "It got stuck at " + Cart.transform.position);
            Assert.Less(worst, 4f, "It left the path");
        }

        /// <summary>The street stays as it was: its own loop, and against it the cart rolls out.</summary>
        [UnityTest]
        public IEnumerator InTheStreetNothingChanges([Values(false, true)] bool against)
        {
            yield return stage.Load();
            LoopPath street = stage.Game.Level.Loop;
            float s = street.Closest(new Vector3(0f, 0f, 0f), out _);
            Vector3 way = street.Direction(s) * (against ? -1f : 1f);
            Cart.Place(street.At(s) + Vector3.up * 0.3f, Quaternion.LookRotation(way));
            Ape.Teleport(Cart.SeatPosition + Vector3.up * 1.2f);
            yield return ClimbStage.Until(() => Ape.State == ApeState.Cart, 2f);
            Cart.Body.linearVelocity = way * 6f;
            yield return new WaitForFixedUpdate();
            Ape.LeaveCart(Vector3.up * 9f, true);
            Assert.AreSame(against ? null : street, Cart.CruiseLoop);
            yield return ClimbStage.Wait(1.5f);
            Assert.AreEqual(!against, Cart.Cruising);
        }

        /// <summary>The empty cart slows down for bends its wheels cannot take at full speed. The street has none, so there it never does.</summary>
        [UnityTest]
        public IEnumerator TheStreetHasNoTightBend()
        {
            yield return stage.Load();
            LoopPath street = stage.Game.Level.Loop;
            float tightest = float.MaxValue;
            for (float s = 0f; s < street.Length; s += 0.5f)
            {
                tightest = Mathf.Min(tightest, street.Bend(s), street.Bend(-s));
            }
            Assert.Greater(tightest, 13f);
        }

        /// <summary>Called on the golf course it comes along the golf path, in the street along the street.</summary>
        [UnityTest]
        public IEnumerator ACalledCartComesOnTheNearestRoad()
        {
            yield return stage.Load();
            yield return stage.Stand(GolfStage.Ground(-156f, 9f), GolfStage.North);
            stage.Game.CallCart();
            stage.Path.Closest(Cart.transform.position, out float off);
            Assert.Less(off, 0.5f);
            Assert.Less(Vector3.Distance(Cart.transform.position, Ape.transform.position), 14f);
            Ape.Teleport(stage.Game.Level.Loop.At(40f) + Vector3.up * 0.3f);
            yield return ClimbStage.Wait(0.3f);
            stage.Game.CallCart();
            stage.Game.Level.Loop.Closest(Cart.transform.position, out off);
            Assert.Less(off, 0.5f);
        }
    }
}
