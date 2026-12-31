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
            List<string> stuck = new List<string>();
            int tried = 0;
            foreach (Vector2 place in places)
            {
                for (int side = 0; side < 8; side++)
                {
                    Vector3 off = Quaternion.Euler(0f, side * 45f, 0f) * Vector3.forward;
                    Vector3 from = new Vector3(place.x, 0f, place.y) + off * 1.5f;
                    if (!Physics.Raycast(new Vector3(from.x, 30f, from.z), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        continue;
                    }
                    tried++;
                    Ape.ExternalMove = Vector3.zero;
                    Ape.Teleport(hit.point + Vector3.up * 0.15f);
                    yield return StyleCapture.Wait(0.4f);
                    // against the thing first, then along it and away: any one of the ways has to lead out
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
            Assert.Greater(tried, 140);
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
