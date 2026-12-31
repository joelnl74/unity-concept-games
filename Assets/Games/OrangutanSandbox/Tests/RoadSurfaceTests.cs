using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The ring road is one smooth surface: nothing of the ground lies on it, and the cart stays level on it in every lane.
    /// Every run logs a "[Road]" line with what it measured.
    /// </summary>
    public class RoadSurfaceTests
    {
        private const float HalfWidth = 3.7f;
        private const float Tolerance = 0.01f;
        private const float MaxTilt = 1.5f;

        private static readonly (string name, Vector2 middle)[] Corners =
        {
            ("south-west", new Vector2(-65f, 5f)), ("south-east", new Vector2(81f, 5f)),
            ("north-east", new Vector2(81f, 49f)), ("north-west", new Vector2(-65f, 49f))
        };

        private SandboxGame game;

        private static string N(float v) => v.ToString("0.000", CultureInfo.InvariantCulture);

        [TearDown]
        public void RestoreClock() => Time.captureFramerate = 0;

        private IEnumerator Load()
        {
            Time.captureFramerate = 50;     // one frame per physics step, as fast as the computer can go
            Random.InitState(1);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            game.Ape.ExternalInput = true;
        }

        [UnityTest]
        public IEnumerator NothingOfTheGroundLiesOnTheRoad()
        {
            yield return Load();
            LoopPath loop = game.Level.Loop;
            MeshCollider road = game.GetComponentsInChildren<MeshCollider>().Single(c => c.name == "Road");
            Dictionary<string, (int count, float worst, Vector3 at)> found = new Dictionary<string, (int, float, Vector3)>();
            int places = 0;
            for (float s = 0f; s < loop.Length; s += 0.5f)
            {
                Vector3 across = Vector3.Cross(Vector3.up, loop.Direction(s));
                for (float side = -HalfWidth; side <= HalfWidth; side += 0.3f)
                {
                    Vector3 from = loop.At(s) + across * side;
                    from.y = 0.6f;
                    Ray down = new Ray(from, Vector3.down);
                    if (!road.Raycast(down, out RaycastHit asphalt, 2f))
                    {
                        continue;       // the straight pieces of the road cut the corner a little
                    }
                    places++;
                    foreach (RaycastHit hit in Physics.RaycastAll(down, 2f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        float over = hit.point.y - asphalt.point.y;
                        if (hit.collider == road || hit.rigidbody != null || !(hit.collider is MeshCollider) || over <= Tolerance)
                        {
                            continue;
                        }
                        found.TryGetValue(hit.collider.name, out (int count, float worst, Vector3 at) known);
                        found[hit.collider.name] = over > known.worst ? (known.count + 1, over, hit.point) : (known.count + 1, known.worst, known.at);
                    }
                }
            }
            string list = string.Join("; ", found.Select(f => f.Key + " at " + f.Value.count + " places, up to " + N(f.Value.worst) + " m at " + f.Value.at.ToString("0.0")));
            Debug.Log("[Road] looked at " + places + " places, on the road: " + (list == "" ? "nothing" : list));
            Assert.Greater(places, 15000);
            Assert.IsEmpty(list);
        }

        /// <summary>Paths, pavement and yard reach the road and each other: what lies on top at these places, x to the right and z up.</summary>
        [UnityTest]
        public IEnumerator PavementAndPathsMeet()
        {
            yield return Load();
            foreach ((float x, float z, string name) in new[]
            {
                (-75.4f, 38f, "Promenade"), (-66.5f, 57.5f, "Promenade"), (-72.3f, 48.2f, "TrailSurface"), (-77.5f, 34.6f, "ParkPath"),
                (-77.2f, 7.85f, "ParkPath"), (-73.2f, 4.25f, "GolfPathEast"), (88.5f, 0.5f, "Road"), (86.5f, -3.5f, "Road")
            })
            {
                RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, 1f, z), Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore);
                RaycastHit top = hits.Where(h => h.rigidbody == null).OrderBy(h => h.distance).First();
                Assert.AreEqual(name, top.collider.name, "at " + x + ", " + z);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheCartStaysLevelRoundTheBlock([Values(-2f, 0f, 2f)] float lane)
        {
            yield return Load();
            GolfCart cart = game.Cart;
            LoopPath loop = game.Level.Loop;
            game.Ape.Teleport(cart.SeatPosition + Vector3.up * 1.2f);
            for (float end = Time.time + 3f; game.Ape.State != ApeState.Cart && Time.time < end;)
            {
                yield return null;
            }
            Assert.AreEqual(ApeState.Cart, game.Ape.State, "Could not get into the cart");
            for (int i = 0; i < 100; i++)
            {
                cart.Drive(0.6f, Aim(loop, cart, lane), false);
                yield return new WaitForFixedUpdate();
            }
            float[] tilt = new float[Corners.Length], jolt = new float[Corners.Length];
            float at = loop.Closest(cart.transform.position, out _), done = 0f, was = cart.Body.linearVelocity.y;
            for (int step = 0; done < loop.Length && step < 5000; step++)
            {
                cart.Drive(cart.Speed < 9f ? 1f : 0f, Aim(loop, cart, lane), false);
                yield return new WaitForFixedUpdate();
                float s = loop.Closest(cart.transform.position, out _);
                done += loop.Gap(at, s);
                at = s;
                Vector2 here = new Vector2(cart.transform.position.x, cart.transform.position.z);
                int corner = System.Array.FindIndex(Corners, c => Vector2.Distance(c.middle, here) < 18f);
                float up = cart.Body.linearVelocity.y;
                if (corner >= 0)
                {
                    tilt[corner] = Mathf.Max(tilt[corner], Vector3.Angle(cart.transform.up, Vector3.up));
                    jolt[corner] = Mathf.Max(jolt[corner], Mathf.Abs(up - was));
                }
                was = up;
            }
            Debug.Log("[Road] lane " + N(lane) + ": " + string.Join("; ", Corners.Select((c, i) => c.name + " tilt " + N(tilt[i]) + " deg, jolt " + N(jolt[i]) + " m/s")));
            Assert.GreaterOrEqual(done, loop.Length, "It did not get round");
            Assert.Less(tilt.Max(), MaxTilt);
        }

        private static float Aim(LoopPath loop, GolfCart cart, float lane)
        {
            float s = loop.Closest(cart.transform.position, out _) + 5f;
            Vector3 to = cart.transform.InverseTransformPoint(loop.At(s) + Vector3.Cross(Vector3.up, loop.Direction(s)) * lane);
            return Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg / 20f, -1f, 1f);
        }
    }
}
