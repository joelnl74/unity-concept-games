using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Places where a repaired model changed what one walks on.</summary>
    public class ModelRepairTests
    {
        private CosmeticStage stage;

        private OrangutanController Ape => stage.Ape;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new CosmeticStage();
            yield return stage.Open();
            Ape.ExternalInput = true;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            stage.Close();
            yield return null;
        }

        /// <summary>The camp in the Outfitter's window stands on a lawn that is walked onto without a jump, and off again.</summary>
        [UnityTest]
        public IEnumerator TheLawnInTheOutfitterIsWalkedOntoAndOff()
        {
            yield return stage.StandAt(new Vector3(1.7f, 0.45f, 11f), 180f);
            float floor = Ape.transform.position.y;
            yield return Walk(new Vector2(3.8f, 10.35f), 0.35f);
            yield return Walk(new Vector2(3.9f, 9.3f), 0.35f);
            yield return StyleCapture.Wait(0.5f);
            float lawn = Ape.transform.position.y;
            Debug.Log("[Repair] floor " + floor.ToString("0.000") + ", lawn " + lawn.ToString("0.000"));
            StyleCapture.Shot("repair_outfitter_lawn");
            Assert.AreEqual(ApeState.Ground, Ape.State);
            Assert.Greater(lawn, floor + 0.08f, "Does not stand on the lawn");
            yield return Walk(new Vector2(3.8f, 10.35f), 0.35f);
            yield return Walk(new Vector2(1.7f, 11f), 0.35f);
            Assert.AreEqual(floor, Ape.transform.position.y, 0.03f);
        }

        /// <summary>The path between the park and the golf course: only the path lies on top, without a step, and one walks along it.</summary>
        [UnityTest]
        public IEnumerator TheGolfPathIsWholeAndWalkable()
        {
            Vector2[] line = PathLine();
            Assert.Greater(line.Length, 20, "The path was not found");
            foreach (Vector2 p in line)
            {
                RaycastHit top = Physics.RaycastAll(new Vector3(p.x, 6f, p.y), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => h.rigidbody == null && h.point.y < 1.5f).OrderBy(h => h.distance).First();
                StringAssert.Contains("Path", top.collider.name, "On the path at " + p);
            }
            yield return stage.StandAt(new Vector3(line[0].x, 0.6f, line[0].y), 270f);
            foreach (Vector2 p in line.Where((_, i) => i % 6 == 5))
            {
                yield return Walk(p, 0.6f);
                Assert.AreEqual(ApeState.Ground, Ape.State);
            }
            StyleCapture.Shot("repair_golf_path");
        }

        /// <summary>The middle of the path from x -90 to -103, every 0.5 m.</summary>
        private static Vector2[] PathLine()
        {
            MeshCollider path = Object.FindObjectsByType<MeshCollider>().First(c => c.name == "GolfPathEast");
            return Enumerable.Range(0, 27).Select(i => -90f - i * 0.5f).Select(x =>
            {
                float[] on = Enumerable.Range(0, 200).Select(k => -12f + k * 0.1f)
                    .Where(z => path.Raycast(new Ray(new Vector3(x, 6f, z), Vector3.down), out _, 12f)).ToArray();
                return on.Length == 0 ? Vector2.zero : new Vector2(x, on[on.Length / 2]);
            }).Where(p => p != Vector2.zero).ToArray();
        }

        /// <summary>Dormers, lanterns and the camp's tent and hammock are solid: one comes away again from every side of them.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator NobodyGetsStuckAtTheHouseTopsOrTheCamp()
        {
            Vector2[] places =
            {
                new Vector2(-54.7f, 41.1f), new Vector2(-49.3f, 39.7f), new Vector2(-24.7f, 41.1f), new Vector2(-19.3f, 39.7f), new Vector2(-7.1f, 41.1f), new Vector2(-0.9f, 39.7f),
                new Vector2(48.9f, 41.1f), new Vector2(55.1f, 39.7f), new Vector2(-33.4f, 69.2f), new Vector2(-26.6f, 67.6f), new Vector2(0.6f, 67f), new Vector2(34.6f, 69f),
                new Vector2(-38f, 39.5f), new Vector2(14f, 39.5f), new Vector2(32f, 39.5f), new Vector2(-60f, 65.2f), new Vector2(66f, 65.2f), new Vector2(-25f, 99.4f), new Vector2(-40f, 107.9f)
            };
            yield return ComesAwayFrom(places, float.MinValue, 140);
        }

        /// <summary>Planters, skylights, vents, the table with its chairs and the deck chairs on the shop roofs are solid: nobody gets stuck between them.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator NobodyGetsStuckBetweenTheRoofFurniture()
        {
            yield return ComesAwayFrom(RoofFurniture.Select(piece => new Vector2(piece.x, piece.z)).ToArray(), 7f, 150);
        }

        [UnityTest]
        public IEnumerator TheRoofFurnitureCarriesHim()
        {
            foreach (Vector3 piece in RoofFurniture)
            {
                Assert.IsTrue(Physics.Raycast(new Vector3(piece.x, 13f, piece.z), Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore));
                Assert.AreEqual("COL_RoofThings", hit.collider.name, "At " + piece);
                Assert.AreEqual(piece.y, hit.point.y, 0.03f, "At " + piece);
                Assert.IsFalse(hit.collider.TryGetComponent(out Renderer drawn) && drawn.enabled, "It must not be seen");
                if (System.Array.IndexOf(RoofFurniture, piece) >= FirstVent)
                {
                    continue;               // a vent is too thin to stand on
                }
                Ape.Teleport(hit.point + Vector3.up * 0.1f);
                yield return StyleCapture.Wait(0.4f);
                Assert.AreEqual(ApeState.Ground, Ape.State, "On " + piece);
                Assert.AreEqual(piece.y, Ape.transform.position.y, 0.12f, "On " + piece);
            }
            yield return stage.StandAt(new Vector3(33.5f, 8.7f, 23f), 180f);
            StyleCapture.Frame(new Vector3(42.5f, 11.2f, 16f), new Vector3(35f, 8.3f, 21f), 55f);
            StyleCapture.Shot("repair_roof_boathouse", false);
            yield return stage.StandAt(new Vector3(-0.9f, 8.4f, 22.6f), 120f);
            StyleCapture.Frame(new Vector3(-4.2f, 10.6f, 17.6f), new Vector3(1f, 8.6f, 21.2f), 55f);
            StyleCapture.Shot("repair_roof_table", false);
        }

        /// <summary>With the button held from the bookshop over the roofs to the hoist: the furniture behind changes nothing on the way.</summary>
        [UnityTest]
        public IEnumerator TheFurnitureIsNotInTheWayOfTheSwingToTheHoist()
        {
            string[] way = { "roof_books", "alley_west", "pergola_0", "pergola_1", "roof_bakery_0", "roof_bakery_1", "alley_east", "roof_boathouse", "hoist" };
            Collider things = Object.FindObjectsByType<Collider>().Single(c => c.name == "COL_RoofThings");
            KeepMovingMode before = Ape.Input.Options.KeepMoving;
            Ape.Input.Options.StopSaving();
            Ape.Input.Options.KeepMoving = KeepMovingMode.Hold;
            string[] trips = new string[4];         // without, with, without, with: what differs between two of a kind is chance
            float nearest = float.MaxValue;
            for (int trip = 0; trip < trips.Length; trip++)
            {
                things.enabled = trip % 2 == 1;
                Physics.SyncTransforms();
                for (int leg = 0; leg + 1 < way.Length; leg++)
                {
                    // each leg by itself, so that a gap that needs more than the button does not hide the ones behind it
                    Grip from = Object.FindObjectsByType<Grip>().Single(g => g.Name == way[leg]);
                    Grip to = Object.FindObjectsByType<Grip>().Single(g => g.Name == way[leg + 1]);
                    Vector3 ahead = Vector3.ProjectOnPlane(to.Position - from.Position, Vector3.up).normalized;
                    stage.Game.Cam.Yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
                    Ape.HangFrom(from);
                    yield return StyleCapture.Wait(0.4f);
                    Ape.ExternalTraverse = true;
                    Ape.PressTraverse();
                    for (float end = Time.time + 6f; Time.time < end && !(Ape.State == ApeState.Swing && Ape.Hold == to);)
                    {
                        Ape.ExternalMove = Vector3.ProjectOnPlane(to.Position - Ape.transform.position, Vector3.up).normalized;
                        nearest = Mathf.Min(nearest, 17.4f - Ape.Centre.z);
                        yield return null;
                    }
                    trips[trip] += way[leg] + " > " + (Ape.State == ApeState.Swing && Ape.Hold == to ? to.Name : Ape.State + " at " + Ape.Centre.ToString("F1")) + "\n";
                    Ape.ExternalTraverse = false;
                    Ape.ExternalMove = Vector3.zero;
                }
            }
            Ape.Input.Options.KeepMoving = before;
            Debug.Log("[Repair] swing to the hoist, never closer to the furniture than " + nearest.ToString("0.0") + " m; without, with, without, with it\n" + string.Join("--\n", trips));
            Assert.Less(nearest, 20f, "Did not swing at all");
            Assert.Greater(nearest, 1.5f, "Comes close to the furniture");
            for (int trip = 1; trip < trips.Length; trip += 2)
            {
                StringAssert.Contains("roof_boathouse > hoist", trips[trip]);
            }
        }

        /// <summary>Middle of the top of every piece, except the chairs.</summary>
        private static readonly Vector3[] RoofFurniture =
        {
            new Vector3(1f, 9f, 20.6f),
            new Vector3(-6.6f, 8.78f, 18.3f), new Vector3(4f, 8.78f, 24f), new Vector3(-2f, 8.78f, 24f), new Vector3(11.2f, 9.98f, 22.7f), new Vector3(24.9f, 9.98f, 21.6f), new Vector3(-15f, 9.38f, 22.5f),
            new Vector3(-27.8f, 9.38f, 21f), new Vector3(33.5f, 8.58f, 23f), new Vector3(46.9f, 8.58f, 21.6f), new Vector3(-34f, 8.38f, 22.9f), new Vector3(-31f, 8.38f, 22.9f),
            new Vector3(-19.5f, 9.17f, 20.6f), new Vector3(15.6f, 9.77f, 20.4f), new Vector3(37.2f, 8.37f, 20.4f), new Vector3(-44f, 8.17f, 21.5f),
            new Vector3(-16.6f, 9.61f, 19.4f), new Vector3(18.6f, 10.21f, 21.9f), new Vector3(40.2f, 8.81f, 22.6f),
            new Vector3(-37f, 8.533f, 21.5f), new Vector3(7.9f, 8.933f, 22.6f)
        };

        private const int FirstVent = 16;

        /// <summary>From eight sides: against the thing first, then along it and away. Any one of the ways has to lead out.</summary>
        private IEnumerator ComesAwayFrom(Vector2[] places, float lowest, int least)
        {
            List<string> stuck = new List<string>();
            int tried = 0;
            foreach (Vector2 place in places)
            {
                for (int side = 0; side < 8; side++)
                {
                    Vector3 off = Quaternion.Euler(0f, side * 45f, 0f) * Vector3.forward;
                    Vector3 from = new Vector3(place.x, 0f, place.y) + off * 1.5f;
                    if (!Physics.Raycast(new Vector3(from.x, 30f, from.z), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore) || hit.point.y < lowest)
                    {
                        continue;
                    }
                    tried++;
                    Ape.ExternalMove = Vector3.zero;
                    Ape.Teleport(hit.point + Vector3.up * 0.15f);
                    yield return StyleCapture.Wait(0.4f);
                    yield return Push(-off, 0.7f);
                    Vector3 start = Ape.transform.position;
                    float best = 0f;
                    foreach (float turn in new[] { 0f, 90f, -90f, 180f })
                    {
                        yield return Push(Quaternion.Euler(0f, turn, 0f) * off, 1.4f);
                        best = Mathf.Max(best, Vector3.Distance(start, Ape.transform.position));
                        if (best > 1.6f)
                        {
                            break;
                        }
                    }
                    if (best <= 1.6f)
                    {
                        stuck.Add(place + " side " + side * 45 + ": " + Ape.State + " at " + Ape.transform.position + ", moved " + best.ToString("0.00"));
                    }
                }
            }
            Debug.Log("[Repair] tried " + tried + " places, stuck " + stuck.Count);
            Assert.Greater(tried, least);
            Assert.IsEmpty(string.Join("\n", stuck));
        }

        /// <summary>From the south one walks into the tent and out again.</summary>
        [UnityTest]
        public IEnumerator TheTentIsWalkedIntoAndOutOf()
        {
            Physics.Raycast(new Vector3(-25f, 30f, 95.5f), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore);
            yield return stage.StandAt(hit.point + Vector3.up * 0.15f, 0f);
            Vector3 outside = Ape.transform.position;
            yield return Push(Vector3.forward, 3f);
            StyleCapture.Shot("repair_tent");
            float inside = Ape.transform.position.z;
            yield return Push(Vector3.back, 3f);
            Debug.Log("[Repair] tent: from z " + outside.z.ToString("0.0") + " to " + inside.ToString("0.0") + " and back to " + Ape.transform.position.z.ToString("0.0"));
            Assert.Less(Ape.transform.position.z, 97f, "Does not come out of the tent");
        }

        /// <summary>The way up to the jib of the marina crane starts on the back beam, so that has to be drawn where it is solid.</summary>
        [UnityTest]
        public IEnumerator TheBackBeamOfTheCraneIsDrawnWhereItIsSolid()
        {
            Assert.IsTrue(Physics.Raycast(new Vector3(97.6f, 11f, 4f), Vector3.down, out RaycastHit top, 3f, ~0, QueryTriggerInteraction.Ignore), "Not solid");
            Bounds drawn = Object.FindObjectsByType<MeshRenderer>().Single(r => r.name == "MarinaCrane").bounds;
            Assert.AreEqual(top.collider.bounds.max.x, drawn.max.x, 0.03f);
            yield return stage.StandAt(top.point + Vector3.up * 0.1f, 90f);
            yield return StyleCapture.Wait(0.5f);
            Assert.AreEqual(ApeState.Ground, Ape.State);
            Assert.AreEqual(top.point.y, Ape.transform.position.y, 0.1f);
            StyleCapture.Frame(new Vector3(102.5f, 6f, -3f), new Vector3(96f, 8.2f, 4f), 50f);
            StyleCapture.Shot("repair_crane_near", false);
        }

        private IEnumerator Push(Vector3 way, float seconds)
        {
            for (float end = Time.time + seconds; Time.time < end;)
            {
                Ape.ExternalMove = way * 0.6f;
                yield return null;
            }
            Ape.ExternalMove = Vector3.zero;
        }

        private IEnumerator Walk(Vector2 place, float speed)
        {
            for (float end = Time.time + 9f; ;)
            {
                Vector3 to = new Vector3(place.x, 0f, place.y) - Ape.transform.position;
                to.y = 0f;
                if (to.magnitude < 0.3f)
                {
                    break;
                }
                Assert.Less(Time.time, end, "Stuck at " + Ape.transform.position + " on the way to " + place);
                Ape.ExternalMove = to.normalized * Mathf.Clamp(to.magnitude, 0.3f, speed);
                yield return null;
            }
            Ape.ExternalMove = Vector3.zero;
        }
    }
}
