#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Holds with a length, climb surfaces, moving supports, places to land, and how the next hold is chosen. Everything that
    /// is needed is put up inside the test, far away from the block. What it logs as "[Reach]" is in CONTRACT_TRAVERSAL.md.
    /// </summary>
    public class TraversalKitTests
    {
        private const string CoursePath = "Assets/Games/OrangutanSandbox/Prefabs/Testing/TraversalCourse.prefab";
        private static readonly Vector3 Far = new Vector3(600f, 20f, 600f);
        private static readonly BodySize Adult = new BodySize(0.3f, 1.16f);

        private readonly List<GameObject> made = new List<GameObject>();
        private SandboxGame game;
        private OrangutanController ape;

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            foreach (GameObject thing in made.Where(m => m != null))
            {
                Object.DestroyImmediate(thing);
            }
            made.Clear();
        }

        // ------------------------------------------------------------------ helpers
        private GameObject Thing(string name, Vector3 at, Transform parent = null)
        {
            var thing = new GameObject(name);
            thing.transform.SetParent(parent, false);
            thing.transform.position = at;
            made.Add(thing);
            return thing;
        }

        private GameObject Box(string name, Vector3 at, Vector3 size, Transform parent = null)
        {
            GameObject box = Thing(name, at, parent);
            box.AddComponent<BoxCollider>().size = size;
            return box;
        }

        private static void Set(Object on, params (string field, object value)[] fields)
        {
            var edit = new SerializedObject(on);
            foreach ((string field, object value) in fields)
            {
                SerializedProperty p = edit.FindProperty(field);
                Assert.IsNotNull(p, on.GetType().Name + " has no field " + field);
                switch (value)
                {
                    case Transform[] many:
                        p.arraySize = many.Length;
                        for (int i = 0; i < many.Length; i++)
                        {
                            p.GetArrayElementAtIndex(i).objectReferenceValue = many[i];
                        }
                        break;
                    case Vector3 v: p.vector3Value = v; break;
                    case bool b: p.boolValue = b; break;
                    case string s: p.stringValue = s; break;
                    case float f: p.floatValue = f; break;
                    default: p.intValue = Convert.ToInt32(value); break;
                }
            }
            edit.ApplyModifiedPropertiesWithoutUndo();
        }

        private Grip Hold(string name, Vector3 at, Transform parent = null)
        {
            return Thing(name, at, parent).AddComponent<Grip>();
        }

        private Grip Bar(string name, Vector3 from, Vector3 to, Transform parent = null)
        {
            Grip grip = Hold(name, (from + to) * 0.5f, parent);
            Set(grip, ("spanMarkers", new[] { Thing("Start", from, grip.transform).transform, Thing("End", to, grip.transform).transform }));
            return grip;
        }

        private static void Support(GameObject thing, string id, SupportMotion motion)
        {
            thing.SetActive(false);         // as in a saved scene: the fields are there before it wakes up
            Set(thing.AddComponent<ContactSupport>(), ("placementId", id), ("motion", motion));
            thing.SetActive(true);
        }

        private static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end)
            {
                yield return null;
            }
        }

        /// <summary>The game, with the orangutan on a floor of its own far from the block.</summary>
        private IEnumerator LoadFarAway()
        {
            Time.captureFramerate = 60;
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            game.Level.Area.enabled = false;        // it would fetch the orangutan back
            ape = game.Ape;
            ape.ExternalInput = true;
            Box("Floor", Far + Vector3.down * 0.5f, new Vector3(80f, 1f, 80f));
            yield return Stand(Far);
        }

        private IEnumerator Stand(Vector3 at)
        {
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(at + Vector3.up * 0.05f);
            game.Cam.Yaw = 90f;
            game.Cam.Pitch = 0f;
            yield return Until(() => ape.State == ApeState.Ground && ape.GroundedTime > 0.1f, 2f);
            Assert.AreEqual(ApeState.Ground, ape.State);
        }

        private GripCandidate Seen(Grip grip)
        {
            Assert.IsTrue(ape.Candidates.Any(c => c.Id == grip.Id), grip.name + " was not looked at");
            return ape.Candidates.First(c => c.Id == grip.Id);
        }

        // ------------------------------------------------------------------ geometry
        [Test]
        public void TheClosestSpotOnABarIsRight()
        {
            Grip point = Hold("Point", new Vector3(1f, 2f, 3f));
            Assert.AreEqual(point.Position, point.Closest(Vector3.zero));
            Assert.AreEqual(point.Position, point.ClosestToRay(new Ray(Vector3.zero, Vector3.up)));
            Assert.AreEqual(point.Position, point.Start);

            Grip bar = Bar("Bar", new Vector3(-3f, 2f, 0f), new Vector3(3f, 2f, 0f));
            Assert.AreEqual(1f, bar.Closest(new Vector3(1f, 9f, 4f)).x, 1e-4f);
            Assert.AreEqual(2.92f, bar.Closest(new Vector3(50f, 0f, 0f)).x, 1e-4f, "The hand has to stay on the bar");
            Assert.AreEqual(-1f, bar.ClosestToRay(new Ray(new Vector3(-1f, 2f, -5f), Vector3.forward)).x, 1e-4f);
            // along the bar any spot is as close; the start of the path decides
            Assert.AreEqual(-2f, bar.ClosestToPath(new Vector3(-2f, 0f, 0f), new Vector3(2f, 0f, 0f)).x, 1e-4f);

            // and in general: never worse than trying a lot of spots
            var random = new System.Random(1);
            Vector3 Any() => new Vector3((float)random.NextDouble() * 10f - 5f, (float)random.NextDouble() * 6f - 1f, (float)random.NextDouble() * 10f - 5f);
            for (int n = 0; n < 200; n++)
            {
                Vector3 from = Any(), to = Any();
                float Gap(Vector3 p) => (p - from - Vector3.ClampMagnitude((to - from).normalized * Mathf.Max(0f, Vector3.Dot(p - from, (to - from).normalized)), (to - from).magnitude)).magnitude;
                float best = Enumerable.Range(0, 201).Min(i => Gap(Vector3.Lerp(bar.Start, bar.End, i / 200f)));
                Assert.LessOrEqual(Gap(bar.ClosestToPath(from, to)), best + 1e-3f, "path " + from + " > " + to);
            }
        }

        [Test]
        public void ClimbSurfacesKeepAClimberOnThem()
        {
            ClimbSurface trunk = Thing("Trunk", new Vector3(5f, 1f, 5f)).AddComponent<ClimbSurface>();
            Set(trunk, ("shape", ClimbShape.Trunk), ("radius", 0.5f), ("height", 6f), ("arc", 360f));
            ClimbPoint at = trunk.Closest(new Vector3(8f, 3f, 5f));
            Assert.Less((at.Point - new Vector3(5.5f, 3f, 5f)).magnitude, 1e-3f);
            Assert.Less((at.Normal - Vector3.right).magnitude, 1e-3f);
            Assert.Less((at.Up - Vector3.up).magnitude, 1e-3f);
            // to the climber's right: facing the trunk from the +X side, that is +Z
            Assert.Greater(Vector3.Dot(at.Along, Vector3.forward), 0.999f);
            Vector2 coord = at.Coord;
            float turned = 0f;
            for (int i = 0; i < 40; i++)
            {
                ClimbPoint next = trunk.Step(coord, new Vector2(0.1f, 0f), out Vector2 past);
                Assert.AreEqual(Vector2.zero, past);
                Assert.AreEqual(0.5f, new Vector2(next.Point.x - 5f, next.Point.z - 5f).magnitude, 1e-3f, "Left the bark");
                turned += Vector3.Angle(at.Normal, next.Normal);
                at = next;
                coord = next.Coord;
            }
            Assert.AreEqual(4f / 0.5f * Mathf.Rad2Deg, turned, 1f, "Did not go round");
            at = trunk.Step(coord, new Vector2(0f, 9f), out Vector2 over);
            Assert.AreEqual(7f, at.Point.y, 1e-3f);
            Assert.Greater(over.y, 3f, "The top has to be noticed");

            ClimbSurface wall = Thing("Wall", Vector3.zero).AddComponent<ClimbSurface>();
            wall.transform.rotation = Quaternion.Euler(0f, 180f, 0f);       // faces -Z
            Set(wall, ("width", 2f), ("height", 4f), ("top", ClimbTop.Mantle));
            at = wall.Closest(new Vector3(0.4f, 1f, -3f));
            Assert.Less((at.Point - new Vector3(0.4f, 1f, 0f)).magnitude, 1e-3f);
            Assert.Greater(Vector3.Dot(at.Along, Vector3.right), 0.999f, "Facing +Z, right is +X");
            at = wall.Step(at.Coord, new Vector2(1f, 0.5f), out over);
            Assert.AreEqual(1f, at.Point.x, 1e-3f);
            Assert.AreEqual(0.4f, over.x, 1e-3f, "The corner has to be noticed");
            Assert.AreEqual(4f, wall.TopEdge(at.Coord).Point.y, 1e-3f);
            Assert.IsTrue(wall.Allows(new Vector3(0f, 1f, -1f)));
            Assert.IsFalse(wall.Allows(new Vector3(0f, 1f, 1f)));
        }

        [Test]
        public void PlacesToLandAreMeasured()
        {
            Box("Floor", Far + Vector3.down * 0.5f, new Vector3(40f, 1f, 40f));
            Box("Bench", Far + new Vector3(2f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 2f));
            Physics.SyncTransforms();
            Assert.IsTrue(LandingQuery.Ahead(Far, Vector3.right, 3f, 0.25f, 1.5f, Adult, out ObstacleInfo bench));
            Assert.AreEqual(0.5f, bench.Height, 0.01f);
            Assert.AreEqual(0.5f, bench.Thickness, 0.02f);
            Assert.AreEqual(Far.x + 1.75f, bench.Edge.x, 0.02f);
            Assert.IsTrue(bench.Behind.IsFree && bench.IsPathClear && bench.IsExitClear);
            Assert.AreEqual(Far.y, bench.Behind.Feet.y, 0.01f);
            Assert.IsFalse(LandingQuery.Ahead(Far, Vector3.left, 3f, 0.25f, 1.5f, Adult, out _), "Nothing there");

            Box("Post behind it", Far + new Vector3(3.3f, 1f, 0f), new Vector3(0.4f, 2f, 1f));
            Physics.SyncTransforms();
            Assert.IsTrue(LandingQuery.Ahead(Far, Vector3.right, 3f, 0.25f, 1.5f, Adult, out bench));
            Assert.IsFalse(bench.IsExitClear, "It would run into the post");
            Box("Cupboard over it", Far + new Vector3(2f, 2f, 0f), new Vector3(0.5f, 2.2f, 2f));
            Physics.SyncTransforms();
            Assert.IsFalse(LandingQuery.Ahead(Far, Vector3.right, 3f, 0.25f, 1.5f, Adult, out bench) && bench.IsPathClear, "The cupboard is in the way");

            Vector3 roof = Far + new Vector3(0f, 0f, 12f);
            Box("House", roof + new Vector3(0f, 2f, 3f), new Vector3(8f, 4f, 6f));
            Physics.SyncTransforms();
            Vector3 lip = roof + new Vector3(0f, 3.8f, -0.15f);
            Assert.IsTrue(LandingQuery.Above(lip, Vector3.forward, Adult, out ObstacleInfo top));
            Assert.IsTrue(top.Top.IsFree && top.IsExitClear);
            Assert.AreEqual(0.2f, top.Height, 0.01f);
            Assert.IsFalse(LandingQuery.Above(lip, Vector3.back, Adult, out _), "No roof on this side");
            Assert.IsFalse(LandingQuery.Ahead(roof + Vector3.back * 2f, Vector3.forward, 3f, 0.25f, 1.5f, Adult, out _), "That is a wall");
            Box("Low ceiling", roof + new Vector3(0f, 6.8f, 3f), new Vector3(8f, 4f, 6f));
            Physics.SyncTransforms();
            Assert.IsFalse(LandingQuery.Above(lip, Vector3.forward, Adult, out top) && top.Top.IsFree, "No room to stand");
        }

        /// <summary>There is a good floor above the hands, but the way up to it goes through a terrace, or through the wall of a closed house.</summary>
        [Test]
        public void NobodyClimbsUpThroughAFloorOrAWall()
        {
            Vector3 lip = Far + new Vector3(0f, 3f, 0f);
            Box("Board", lip + new Vector3(0f, -0.1f, 0.2f), new Vector3(3f, 0.2f, 0.4f));
            Box("Terrace over it", lip + new Vector3(0f, 1f, 0f), new Vector3(6f, 0.2f, 6f));
            Physics.SyncTransforms();
            Assert.IsFalse(LandingQuery.Above(lip, Vector3.forward, Adult, out _), "Through the terrace");

            lip += new Vector3(20f, 0f, 0f);
            Box("Board", lip + new Vector3(0f, -0.1f, 0.2f), new Vector3(3f, 0.2f, 0.4f));
            Box("Floor of the house", lip + new Vector3(0f, 0.9f, 3.4f), new Vector3(6f, 0.2f, 6f));
            Physics.SyncTransforms();
            Assert.IsTrue(LandingQuery.Above(lip, Vector3.forward, Adult, out ObstacleInfo open) && open.Top.IsFree, "Without a wall it is a way in");
            Assert.AreEqual(1f, open.Height, 0.01f);
            Box("Wall of the house", lip + new Vector3(0f, 2.2f, 0.45f), new Vector3(6f, 2.4f, 0.1f));
            Physics.SyncTransforms();
            Assert.IsFalse(LandingQuery.Above(lip, Vector3.forward, Adult, out _), "Through the wall");
        }

        // ------------------------------------------------------------------ choosing, as pure rules
        private static GripSnapshot Snap(ulong id, Vector3 from, Vector3 to)
        {
            return new GripSnapshot { Id = new GripId(id), Start = from, End = to, Position = from, Rotation = Quaternion.identity, Hands = HandMask.Both, Actions = GripActions.Hang, IsEnabled = true };
        }

        private static GripQuery Ask()
        {
            return new GripQuery
            {
                ShoulderNow = Vector3.zero, ShoulderSoon = Vector3.right, BodyCentre = Vector3.down * 0.4f, Direction = Vector3.right, Reach = 5f, IdealReach = 2.5f, MaxRise = 6f, MaxDrop = 1.5f,
                FreeHands = HandMask.Both, NeededActions = GripActions.Hang,
                Rules = new GripScoreRules { PerpendicularFullSpeed = 6f, KeepTarget = 1.5f, OnwardWeight = 3f, ArmLength = 0.92f, HangDrop = 0.85f, CatchDistance = 0.45f, Gravity = 17f, ReachSpeed = 9f, ReachSpeedTimed = 12.5f, TimedReleaseSpeed = 6f, ReachSpeedBackswing = 7f, BackswingSpeed = 6f, ArcSpeedTimed = 12.5f, LongestFlight = 1f },
            };
        }

        private static List<GripCandidate> Find(GripQuery query, params GripSnapshot[] grips)
        {
            var search = new LinearGripQuery();
            var found = new List<GripCandidate>();
            search.SetGrips(grips.ToList());
            search.Find(query, found);
            return found;
        }

        [Test]
        public void EveryRejectionHasItsReason()
        {
            Vector3 ahead = new Vector3(3f, 1f, 0f);
            GripRejection Why(Func<GripSnapshot, GripSnapshot> grip, Func<GripQuery, GripQuery> query = null)
            {
                return Find(query == null ? Ask() : query(Ask()), grip(Snap(7, ahead, ahead)))[0].Rejection;
            }
            Assert.AreEqual(GripRejection.None, Why(g => g));
            Assert.AreEqual(GripRejection.Disabled, Why(g => { g.IsEnabled = false; return g; }));
            Assert.AreEqual(GripRejection.JustReleased, Why(g => g, q => { q.OutgoingGuard = new GripId(7); return q; }));
            Assert.AreEqual(GripRejection.WrongAction, Why(g => { g.Actions = GripActions.Brace; return g; }));
            Assert.AreEqual(GripRejection.NoFreeHand, Why(g => { g.Hands = HandMask.Right; return g; }, q => { q.FreeHands = HandMask.Left; return q; }));
            Assert.AreEqual(GripRejection.NotFromTheCart, Why(g => { g.Kind = GripKind.LampPost; return g; }, q => { q.IsFromCart = true; return q; }));
            Assert.AreEqual(GripRejection.NotFromTheCart, Why(g => { g.Kind = GripKind.Rope; return g; }, q => { q.IsFromCart = true; return q; }));
            Assert.AreEqual(GripRejection.OutOfReach, Why(g => { g.Start = g.End = Vector3.right * 6f; return g; }));
            Assert.AreEqual(GripRejection.TooHigh, Why(g => g, q => { q.MaxRise = 0.5f; return q; }));
            Assert.AreEqual(GripRejection.TooLow, Why(g => { g.Start = g.End = new Vector3(3f, -2f, 0f); return g; }));
            Assert.AreEqual(GripRejection.WrongDirection, Why(g => g, q => { q.Direction = Vector3.left; return q; }));
            Assert.AreEqual(GripRejection.WrongSide, Why(g => { g.ApproachNormal = Vector3.right; return g; }));
            Assert.AreEqual(GripRejection.None, Why(g => { g.ApproachNormal = Vector3.left; return g; }));
            Assert.IsEmpty(Find(Ask(), Snap(7, Vector3.right * 40f, Vector3.right * 40f)), "Far away is not worth mentioning");
            Assert.IsEmpty(Find(new GripQuery { Holding = new GripId(7), Reach = 5f }, Snap(7, ahead, ahead)), "The hold in the hand is no answer");
        }

        [Test]
        public void TheOrderDoesNotDependOnTheScene()
        {
            var a = new Vector3(3f, 1f, 1f);
            var b = new Vector3(3f, 1f, -1f);
            GripSnapshot[] grips = { Snap(9, a, a), Snap(4, b, b), Snap(2, Vector3.left * 3f, Vector3.left * 3f), Snap(6, new Vector3(-4f, 2f, 0f), new Vector3(4f, 2f, 0f)) };
            List<GripCandidate> one = Find(Ask(), grips), other = Find(Ask(), grips.Reverse().ToArray());
            CollectionAssert.AreEqual(one, other);
            Assert.AreEqual(5, one.Count, "Three points, and two spots on the bar");
            List<GripCandidate> equal = one.Where(c => c.Id.Value == 9 || c.Id.Value == 4).ToList();
            Assert.AreEqual(equal[0].Score, equal[1].Score, 1e-6f);
            Assert.AreEqual(4UL, equal[0].Id.Value, "Equal scores go by ID");
            Assert.AreEqual(GripRejection.WrongDirection, one.Last().Rejection, "Rejected ones come last");
            // the target so far is kept, unless another one is clearly better
            GripQuery query = Ask();
            query.CurrentTarget = new GripId(9);
            Assert.AreEqual(9UL, Find(query, grips[0], grips[1])[0].Id.Value);
            // a hold on a wall that is in the way of going on loses from a free one
            grips[1].SurfaceNormal = Vector3.left;
            Assert.AreEqual(9UL, Find(Ask(), grips[0], grips[1])[0].Id.Value);
        }

        [Test]
        public void ALongBarIsTakenWhereItIsHandy()
        {
            GripSnapshot bar = Snap(1, new Vector3(-6f, 2f, 0f), new Vector3(6f, 2f, 0f));
            List<GripCandidate> found = Find(Ask(), bar);
            Assert.AreEqual(1f, found[0].Point.x, 1e-4f, "A little ahead, where the stick points");
            Assert.AreEqual(0f, found[1].Point.x, 1e-4f, "And straight above, in case that is blocked");
            Assert.Less((found[0].LocalPoint - new Vector3(7f, 0f, 0f)).magnitude, 1e-4f);
        }

        [Test]
        public void IdsLastAndTellCopiesApart()
        {
            Assert.AreEqual(GripId.From("cafe", "bar"), GripId.From("cafe", "bar"));
            Assert.AreNotEqual(GripId.From("cafe", "bar"), GripId.From("caf", "ebar"));
            Assert.AreEqual("621dbaa3011a0ada", GripId.From("cafe", "bar").ToString(), "Saves depend on this value");
            GameObject one = Thing("Beam", Vector3.zero), two = Thing("Beam", Vector3.up);
            Set(one.AddComponent<ContactSupport>(), ("placementId", "beam_1"));
            Set(two.AddComponent<ContactSupport>(), ("placementId", "beam_2"));
            Grip a = Hold("Bar", Vector3.zero, one.transform), b = Hold("Bar", Vector3.up, two.transform);
            Assert.AreNotEqual(a.Id, b.Id);
            Assert.AreEqual(GripId.From("beam_1", "Bar"), a.Id);
            // two with the same ID: said out loud, and only one of them takes part
            Grip copy = Hold("Bar", Vector3.up * 2f, one.transform);
            var registry = new GripRegistry();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("beam_1/Bar is used by two holds"));
            registry.Refresh(new List<Grip> { a, copy, b });
            Assert.AreEqual(2, registry.Snapshots.Count);
            Assert.AreSame(a, registry.Find(copy.Id));
        }

        // ------------------------------------------------------------------ supports that move
        /// <summary>Reads speeds where the motor does: inside FixedUpdate.</summary>
        private class SpeedProbe : MonoBehaviour
        {
            public Grip Grip;
            public Func<Vector3> Expected;
            /// <summary>Gets the time as a double: after an hour a float is up to 0.1 ms off, and that is 1 % of a step.</summary>
            public Action<double> Drive;
            public bool DrivesEachFrame;
            public float Worst, Fastest;
            public int Steps;

            private void Update()
            {
                if (DrivesEachFrame)
                {
                    Drive?.Invoke(Time.timeAsDouble);
                }
            }

            private void FixedUpdate()
            {
                if (++Steps > 5)
                {
                    Vector3 speed = Grip.VelocityAt(Grip.Position), wanted = Expected();
                    Worst = Mathf.Max(Worst, (speed - wanted).magnitude);
                    Fastest = Mathf.Max(Fastest, wanted.magnitude);
                }
                if (!DrivesEachFrame)
                {
                    Drive?.Invoke(Time.fixedTimeAsDouble);
                }
            }
        }

        [UnityTest]
        public IEnumerator SpeedOfAHoldOnAMovingThingIsRight([Values("kinematic", "dynamic", "animated")] string how)
        {
            Time.captureFramerate = 60;
            const float Turn = 90f;             // degrees per second
            Vector3 slide = new Vector3(2f, 0.5f, 0f);
            GameObject thing = Thing("Mover", Far);
            Rigidbody body = null;
            if (how != "animated")
            {
                body = thing.AddComponent<Rigidbody>();
                body.useGravity = false;
                body.isKinematic = how == "kinematic";
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.angularDamping = body.linearDamping = 0f;
                body.maxAngularVelocity = 20f;
            }
            Support(thing, "mover", how == "animated" ? SupportMotion.Animated : SupportMotion.Rigidbody);
            Grip grip = Hold("Hold", Far + new Vector3(0f, 0f, 3f), thing.transform);
            var probe = Thing("Probe", Vector3.zero).AddComponent<SpeedProbe>();
            double start = Time.fixedTimeAsDouble, startFrame = Time.timeAsDouble;
            probe.Grip = grip;
            probe.DrivesEachFrame = how == "animated";
            probe.Expected = () => slide + Vector3.Cross(Vector3.up * (Turn * Mathf.Deg2Rad), grip.Position - thing.transform.position);
            if (how == "dynamic")
            {
                body.linearVelocity = slide;
                body.angularVelocity = Vector3.up * (Turn * Mathf.Deg2Rad);
            }
            else if (how == "kinematic")
            {
                probe.Drive = t =>
                {
                    float since = (float)(t - start);
                    body.MovePosition(Far + slide * since);
                    body.MoveRotation(Quaternion.Euler(0f, Turn * since, 0f));
                };
            }
            else
            {
                probe.Drive = t =>
                {
                    float since = (float)(t - startFrame);
                    thing.transform.SetPositionAndRotation(Far + slide * since, Quaternion.Euler(0f, Turn * since, 0f));
                };
            }
            yield return Until(() => probe.Steps > 60, 4f);
            Debug.Log("[Traversal] " + how + ": " + probe.Fastest.ToString("0.00") + " m/s, off by at most " + probe.Worst.ToString("0.000"));
            Assert.Greater(probe.Fastest, 5f);
            Assert.Less(probe.Worst, probe.Fastest * 0.02f);
        }

        [UnityTest]
        public IEnumerator SwingingFromAMovingHoldWorks()
        {
            yield return LoadFarAway();
            GameObject thing = Thing("Mover", Far + new Vector3(0f, 2.6f, 0f), game.Level.transform);
            var body = thing.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            Support(thing, "mover", SupportMotion.Rigidbody);
            Grip bar = Bar("Moving bar", thing.transform.position + new Vector3(-1f, 0f, 1f), thing.transform.position + new Vector3(1f, 0f, 1f), thing.transform);
            game.Level.Collect();
            const float Speed = 2f;
            Vector3 from = body.position;
            double start = Time.fixedTimeAsDouble;
            var probe = Thing("Probe", Vector3.zero).AddComponent<SpeedProbe>();
            probe.Grip = bar;
            probe.Expected = () => Vector3.right * Speed;
            probe.Drive = t => body.MovePosition(from + Vector3.right * (Speed * (float)(t - start)));
            yield return null;
            yield return Until(() => ape.Target == bar, 1f);
            Assert.AreSame(bar, ape.Target);
            ape.PressTraverse();
            yield return Until(() => ape.State == ApeState.Swing, 2f);
            Assert.AreEqual(ApeState.Swing, ape.State, "Missed the moving bar");
            Vector3 local = bar.ToLocal(ape.HoldPoint);
            float longest = 0f, end = Time.time + 2f;
            Vector3 sum = Vector3.zero;
            int n = 0;
            while (Time.time < end)
            {
                yield return new WaitForFixedUpdate();
                longest = Mathf.Max(longest, (ape.Body.position + Vector3.up * 0.55f - bar.ToWorld(local)).magnitude);
                sum += ape.Velocity;
                n++;
            }
            Debug.Log("[Traversal] on a hold at " + Speed + " m/s: average " + (sum / n) + ", arm at most " + longest.ToString("0.00"));
            Assert.Less((bar.ToLocal(ape.HoldPoint) - local).magnitude, 1e-3f, "The hand slid along the bar");
            Assert.AreEqual(Speed, ape.HoldVelocity.x, 0.05f);
            Assert.AreEqual(Speed, (sum / n).x, 0.6f, "It has to be carried along");
            Assert.Less(longest, 1.2f, "The arm got too long");
            // and off again, with its own speed and not a second helping of the bar's
            Vector3 before = ape.Velocity;
            Object.DestroyImmediate(bar.gameObject);
            Assert.AreEqual(ApeState.Air, ape.State);
            Assert.Less((ape.Velocity - before).magnitude, 0.01f);
        }

        // ------------------------------------------------------------------ on the orangutan
        [UnityTest]
        public IEnumerator AHoldThatGoesAwayIsLetGoAtOnce([Values("disabled", "unusable", "destroyed", "in flight")] string how)
        {
            yield return LoadFarAway();
            Grip grip = Hold("Loose", Far + new Vector3(1.5f, 2.6f, 0f), game.Level.transform);
            game.Level.Collect();
            yield return null;
            yield return null;
            Assert.AreSame(grip, ape.Target);
            ape.PressTraverse();
            yield return Until(() => ape.State == (how == "in flight" ? ApeState.Reach : ApeState.Swing), 2f);
            yield return how == "in flight" ? null : new WaitForSeconds(0.3f);
            Assert.AreSame(grip, ape.Hold);
            Vector3 speed = ape.Velocity;
            Assert.Greater(speed.magnitude, 0.3f);
            switch (how)
            {
                case "disabled": grip.gameObject.SetActive(false); break;
                case "unusable": grip.IsUsable = false; break;
                default: Object.DestroyImmediate(grip.gameObject); break;
            }
            Assert.AreEqual(ApeState.Air, ape.State, "Still " + ape.State);
            Assert.IsNull(ape.Hold);
            Assert.IsNull(ape.Target);
            Assert.Less((ape.Velocity - speed).magnitude, 0.01f, "Lost its speed");
            yield return Until(() => ape.State == ApeState.Ground, 2f);
            Assert.AreEqual(ApeState.Ground, ape.State);
            Assert.IsNull(ape.Target);
        }

        [UnityTest]
        public IEnumerator WallsAndWrongSidesAreRespected()
        {
            yield return LoadFarAway();
            // A house with a bar on its far side: in reach, in the right direction, but the house is in between
            GameObject wall = Box("Wall", Far + new Vector3(2f, 2f, 0f), new Vector3(0.4f, 4f, 6f));
            Grip behind = Hold("Behind", Far + new Vector3(3.4f, 2.4f, 0f), game.Level.transform);
            Grip side = Hold("Beside", Far + new Vector3(3f, 2.6f, 0.4f), game.Level.transform);
            game.Level.Collect();
            ape.ExplainsAll = true;
            yield return null;
            yield return null;
            Assert.IsNull(ape.Target);
            Assert.AreEqual(GripRejection.Blocked, Seen(behind).Rejection);
            Object.DestroyImmediate(wall);
            yield return null;
            Assert.IsNotNull(ape.Target);
            Assert.AreEqual(GripRejection.None, Seen(behind).Rejection);
            // from here only its far side can be taken
            Set(behind, ("approachNormal", Vector3.right));
            yield return null;
            Assert.AreEqual(GripRejection.WrongSide, Seen(behind).Rejection);
            Assert.AreSame(side, ape.Target, "The next best one has to be tried");
        }

        [UnityTest]
        public IEnumerator TheFreeHandTakesTheHold()
        {
            yield return LoadFarAway();
            Grip grip = Hold("Near", Far + new Vector3(1.5f, 2.6f, 0f), game.Level.transform);
            Grip next = Hold("Next", Far + new Vector3(5.5f, 2.6f, 0f), game.Level.transform);
            Grip right = Hold("Right only", Far + new Vector3(1.6f, 2.6f, 0.2f), game.Level.transform);
            Set(right, ("hands", HandMask.Right));
            game.Level.Collect();
            PropItem prop = game.Level.Props.First(p => !p.IsBlower && p.Belonging == null && p.Body.mass < 3f);
            prop.transform.position = prop.Body.position = ape.Centre + Vector3.right * 0.7f;
            yield return Until(() => ape.NearProp == prop, 0.5f);
            ape.PressInteract();
            yield return null;
            yield return null;
            Assert.AreSame(prop, ape.Carried);
            Assert.AreEqual(HandMask.Left, ape.FreeHands);
            Assert.AreEqual(GripRejection.NoFreeHand, Seen(right).Rejection);
            Assert.AreSame(grip, ape.Target);
            ape.PressTraverse();
            Assert.AreEqual(-1, ape.HandSide, "The right hand is full");
            yield return Until(() => ape.State == ApeState.Swing, 2f);
            yield return Until(() => ape.StateTime > 0.3f && ape.Target == next, 3f);
            ape.PressTraverse();
            Assert.AreSame(next, ape.Hold);
            Assert.AreEqual(-1, ape.HandSide, "It cannot change hands in the air");
            Assert.AreSame(prop, ape.Carried);
        }

        [UnityTest]
        public IEnumerator ChoosingAHoldMakesNoGarbage()
        {
            yield return LoadFarAway();
            yield return Stand(Far);
            Bar("Long", Far + new Vector3(1f, 2.6f, -4f), Far + new Vector3(1f, 2.6f, 4f), game.Level.transform);
            Hold("Point", Far + new Vector3(2f, 2.6f, 0f), game.Level.transform);
            game.Level.Collect();
            var find = (Action)Delegate.CreateDelegate(typeof(Action), ape, "FindTargets");
            find();
            find();
            Assert.IsNotNull(ape.Target);
            Assert.That(() => { find(); }, Is.Not.AllocatingGCMemory());
            TestDelegate land = () =>
            {
                LandingQuery.Ahead(Far, Vector3.right, 3f, 0.25f, 1.5f, Adult, out _);
                LandingQuery.Above(Far, Vector3.right, Adult, out _);
            };
            land();     // the very first call loads the code, which counts as garbage
            Assert.That(land, Is.Not.AllocatingGCMemory());
            // and in the middle of the block, with everything around
            ape.Teleport(new Vector3(-37f, 0.4f, 4.6f));
            game.Level.Collect();
            yield return new WaitForSeconds(0.3f);
            find();
            Assert.IsNotNull(ape.Target);
            Assert.That(() => { find(); }, Is.Not.AllocatingGCMemory());
        }

        // ------------------------------------------------------------------ how far it gets
        [UnityTest]
        public IEnumerator ReachIsMeasured()
        {
            yield return LoadFarAway();
            Grip grip = Hold("Goal", Far, game.Level.transform);
            Grip first = Hold("First", Far, game.Level.transform);
            game.Level.Collect();
            const float Height = 3f;       // of the hold above the feet
            Vector3 aside = new Vector3(0f, 0f, 500f);
            bool isCaught = false;

            IEnumerator FromStanding(float gap)
            {
                first.transform.position = Far + aside;
                grip.transform.position = Far + new Vector3(gap, Height, 0f);
                yield return Stand(Far);
                yield return null;
                ape.PressTraverse();
                yield return Until(() => ape.State == ApeState.Swing || ape.State == ApeState.Ground && ape.StateTime > 0.1f, 2f);
                isCaught = ape.State == ApeState.Swing;
            }

            IEnumerator FromARun(float gap)
            {
                first.transform.position = Far + aside;
                grip.transform.position = Far + new Vector3(gap, Height, 0f);
                yield return Stand(Far + Vector3.left * 8f);
                ape.ExternalMove = Vector3.right;
                yield return Until(() => ape.transform.position.x > Far.x - 0.1f, 3f);
                if (ape.Target == null)
                {
                    ape.PressTraverse();
                    yield return Until(() => ape.Target != null || ape.State == ApeState.Ground && ape.StateTime > 0.1f, 2f);
                }
                if (ape.Target != null)
                {
                    ape.PressTraverse();
                    yield return Until(() => ape.State == ApeState.Swing || ape.State == ApeState.Ground, 2f);
                }
                isCaught = ape.State == ApeState.Swing;
            }

            IEnumerator FromASwing(float gap)
            {
                first.transform.position = Far + Vector3.up * 4f;
                grip.transform.position = Far + new Vector3(gap, 4f, 0f);
                yield return Stand(Far);
                ape.HangFrom(first);
                isCaught = false;
                float end = Time.time + 6f;
                while (Time.time < end && !isCaught)
                {
                    ape.ExternalMove = ape.Velocity.x < -0.1f ? Vector3.left : Vector3.right;
                    if (ape.State == ApeState.Swing && ape.StateTime > 1.5f && ape.Velocity.x > 4f && ape.Target == grip)
                    {
                        ape.PressTraverse();
                        yield return Until(() => ape.State != ApeState.Reach, 2f);
                        isCaught = ape.State == ApeState.Swing && ape.Hold == grip;
                        break;
                    }
                    yield return null;
                }
            }

            var results = new List<string>();
            var gaps = new List<float>();
            foreach ((string name, Func<float, IEnumerator> attempt, float near, float far) in new (string, Func<float, IEnumerator>, float, float)[]
                { ("standing", FromStanding, 1f, 8f), ("running jump", FromARun, 3f, 16f), ("swing release", FromASwing, 4f, 16f) })
            {
                float yes = near, no = far;
                while (no - yes > 0.15f)
                {
                    float gap = (yes + no) * 0.5f;
                    yield return attempt(gap);
                    if (isCaught)
                    {
                        yes = gap;
                    }
                    else
                    {
                        no = gap;
                    }
                }
                gaps.Add(yes);
                results.Add(name + " " + yes.ToString("0.0") + " m");
            }

            // jumps with nothing to grab
            grip.transform.position = first.transform.position = Far + aside;
            foreach (bool isRunning in new[] { false, true })
            {
                yield return Stand(Far + Vector3.left * 8f);
                ape.ExternalMove = isRunning ? Vector3.right : Vector3.zero;
                yield return new WaitForSeconds(isRunning ? 0.8f : 0f);
                float from = ape.transform.position.x, highest = 0f;
                ape.PressTraverse();
                ape.ExternalMove = Vector3.right;
                yield return null;
                while (ape.State != ApeState.Ground)
                {
                    highest = Mathf.Max(highest, ape.transform.position.y - Far.y);
                    yield return null;
                }
                results.Add((isRunning ? "running" : "standing") + " jump over a gap " + (ape.transform.position.x - from).ToString("0.0") + " m, " + highest.ToString("0.0") + " m high");
            }
            Debug.Log("[Reach] hold 3 m above the feet (4 m from a swing): " + string.Join("; ", results));
            Assert.Greater(gaps[0], 2.5f);
            Assert.Greater(gaps[1], gaps[0] + 1f);
            Assert.Greater(gaps[2], 8f);
        }

        // ------------------------------------------------------------------ the course, laid out by hand in the Editor
        [UnityTest]
        public IEnumerator TheTestCourseIsComplete()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoursePath);
            if (prefab == null)
            {
                Assert.Ignore(CoursePath + " has not been laid out yet. The list of parts is in CONTRACT_TRAVERSAL.md.");
            }
            yield return LoadFarAway();
            GameObject course = Object.Instantiate(prefab, Far + new Vector3(200f, 0f, 0f), Quaternion.identity, game.Level.transform);
            made.Add(course);
            game.Level.Collect();
            Physics.SyncTransforms();
            var grips = course.GetComponentsInChildren<Grip>().ToDictionary(g => g.name);
            foreach (string part in new[] { "Awning_Frame", "Sill", "Balcony_Rail", "Corner_Front", "Corner_Side", "Cornice", "Gap_Beam", "Branch", "Platform_Bar", "Dock_Edge", "Return_0", "Return_1", "Return_2", "Return_3" })
            {
                Assert.IsTrue(grips.ContainsKey(part), "No hold called " + part);
            }
            Assert.AreEqual(grips.Count, grips.Values.Select(g => g.Id).Distinct().Count(), "Two holds share an ID");
            Assert.IsTrue(course.GetComponentsInChildren<ClimbSurface>().Any(s => s.Shape == ClimbShape.Trunk));
            Transform bench = course.transform.Find("Bench");
            Assert.IsTrue(LandingQuery.Ahead(bench.position + new Vector3(-2f, -bench.position.y + course.transform.position.y, 0f), Vector3.right, 3f, 0.25f, 1.5f, Adult, out ObstacleInfo low));
            Assert.IsTrue(low.Behind.IsFree && low.IsPathClear, "The bench cannot be vaulted");
            Assert.IsTrue(LandingQuery.Above(grips["Cornice"].Closest(grips["Cornice"].Position), Vector3.forward, Adult, out ObstacleInfo roof) && roof.Top.IsFree, "No way onto the roof");
            Assert.IsTrue(LandingQuery.Above(grips["Dock_Edge"].Closest(grips["Dock_Edge"].Position), Vector3.right, Adult, out roof) && roof.Top.IsFree, "No way onto the dock");
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(grips["Platform_Bar"].VelocityAt(grips["Platform_Bar"].Position).magnitude, 0.2f, "The platform stands still");
        }
    }
}
#endif
