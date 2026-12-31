using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Walks and climbs to every find with the same buttons as a player, from a street, a path or a deck. Picking them up is
    /// not a part of this: an arm's length away is enough.
    /// </summary>
    public class FindReachTests
    {
        private const float ArmsLength = 1.35f;         // from the middle of the body to the middle of the find, m
        private const float Beside = 0.6f;              // a point on the way counts as reached from here, m
        private const string Jumped = "bakery balcony";     // first at the edge of the awning, then from its front at the balcony. Everywhere else he walks up and climbs
        private const float LegSeconds = 20f;
        private const float RunUp = 0.12f;              // before a jump from standing, s

        private static readonly (string place, Vector3 from, Vector3[] way)[] Routes =
        {
            ("hill.trail.fallen_log", new Vector3(-57.5f, 3.5f, 75f), new Vector3[0]),
            ("square.fountain.bowl", new Vector3(-54.6f, 0.5f, 13.5f), new Vector3[0]),
            ("docks.west.end", new Vector3(-39.2f, 0f, -26f), new Vector3[0]),
            ("back_lane.garden_shed.roof", new Vector3(-43.5f, 0.5f, 46.4f), new Vector3[0]),
            ("golf.green.second", new Vector3(-151f, 8.6f, 63f), new Vector3[0]),
            ("west_park.fire_pit", new Vector3(-84f, 0.5f, 8f), new Vector3[0]),
            ("main_street.outfitter.pergola", new Vector3(-9.6f, 0.3f, 10.4f), new[] { new Vector3(-7f, 8.3f, 9.7f), new Vector3(6.6f, 8.3f, 9.6f), new Vector3(6.4f, 8.3f, 10.9f) }),
            // past the lobster pots, as anybody would: straight on he runs into them
            ("docks.east.end", new Vector3(44.6f, 0f, -26f), new[] { new Vector3(44.7f, -0.6f, -30.8f) }),
            ("main_street.cafe.balcony", new Vector3(-29.7f, 0.3f, 3.8f), new[] { new Vector3(-29.9f, 4.6f, 8f) }),
            ("main_street.boathouse.hoist", new Vector3(49.6f, 0.3f, 12f), new[] { new Vector3(47f, 8.1f, 12.4f), new Vector3(44.5f, 8.1f, 13f), new Vector3(44.5f, 11.1f, 10.5f) }),
            ("golf.cart_shelter.roof", new Vector3(-138.8f, 3.7f, 20f), new Vector3[0]),
            ("treehouse.hut.roof", new Vector3(-33.1f, 14.8f, 96.2f), new Vector3[0]),
            ("marina.crane.jib", new Vector3(99.5f, 0.4f, 4f), new Vector3[0]),
            ("green.bandstand.roof", new Vector3(80f, 0.4f, 30.8f), new Vector3[0]),
            ("main_street.bakery.roof", new Vector3(27.6f, 0.3f, 13f), new Vector3[0]),
            ("main_street.books.roof", new Vector3(-11.5f, 0.3f, 13f), new[] { new Vector3(-14f, 8.9f, 13.4f) }),
        };

        private SandboxGame game;
        private OrangutanController ape;
        private readonly List<string> trail = new List<string>();

        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator EveryFindCanBeReached()
        {
            yield return StyleCapture.Load();
            game = SandboxGame.Instance;
            ape = game.Ape;
            Transform finds = game.transform.Find("World/LostAndFound/Finds");
            CollectionAssert.AreEquivalent(Routes.Select(r => r.place), finds.Cast<Transform>().Select(t => t.name));
            List<string> missed = new List<string>();
            foreach ((string place, Vector3 from, Vector3[] way) in Routes)
            {
                Vector3 find = finds.Find(place).GetComponent<Renderer>().bounds.center;
                yield return Start(from, way.Length > 0 ? way[0] : find);
                float began = Time.time;
                foreach (Vector3 point in way)
                {
                    yield return Go(point, () => Flat(point - ape.transform.position).magnitude < Beside && Mathf.Abs(ape.transform.position.y - point.y) < 0.6f);
                }
                yield return Go(find, () => (ape.Centre - find).magnitude < ArmsLength);
                bool isThere = (ape.Centre - find).magnitude < ArmsLength;
                ape.ExternalMove = Vector3.zero;
                game.Cam.Yaw = Yaw(find - ape.Centre);
                yield return StyleCapture.Wait(0.5f);
                StyleCapture.Shot("find_" + place, 1280, 720, false);
                Debug.Log("[Find] " + place + (isThere ? " reached in " + (Time.time - began).ToString("0.0") + " s, " : " MISSED, ") + string.Join(" > ", trail));
                if (!isThere)
                {
                    missed.Add(place + " at " + find + ": " + string.Join(" > ", trail));
                }
            }
            Assert.IsEmpty(missed, string.Join("\n", missed));
        }

        /// <summary>These had holds until everything could be climbed.</summary>
        [UnityTest]
        public IEnumerator BalconiesAndTheCraneAreClimbedWithoutHolds()
        {
            yield return StyleCapture.Load();
            game = SandboxGame.Instance;
            ape = game.Ape;
            List<string> missed = new List<string>();
            foreach ((string name, Vector3 from, Vector3[] way) in new[]
            {
                (Jumped, new Vector3(16f, 0.3f, 4.6f), new[] { new Vector3(16f, 3.1f, 6.5f), new Vector3(16f, 3.05f, 6.2f), new Vector3(16f, 5.1f, 8.6f) }),
                ("cafe balcony", new Vector3(-29.7f, 0.3f, 3.8f), new[] { new Vector3(-29.9f, 4.6f, 8f), new Vector3(-34f, 4.6f, 8f) }),
                ("crane jib", new Vector3(99.5f, 0.4f, 4f), new[] { new Vector3(91f, 9.1f, 4f) }),
            })
            {
                yield return Start(from, way[0]);
                foreach (Vector3 point in way)
                {
                    yield return Go(point, () => ape.State == ApeState.Ground && Flat(point - ape.transform.position).magnitude < Beside && Mathf.Abs(ape.transform.position.y - point.y) < 0.6f, name == Jumped);
                }
                Vector3 last = way[way.Length - 1];
                bool isThere = ape.State == ApeState.Ground && Flat(last - ape.transform.position).magnitude < Beside + 0.4f && Mathf.Abs(ape.transform.position.y - last.y) < 0.6f;
                StyleCapture.Shot("up_" + name.Replace(' ', '_'), 1280, 720, false);
                Debug.Log("[Find] " + name + (isThere ? " climbed, " : " MISSED, ") + string.Join(" > ", trail));
                if (!isThere)
                {
                    missed.Add(name + ": " + string.Join(" > ", trail));
                }
            }
            Assert.IsEmpty(missed, string.Join("\n", missed));
        }

        private IEnumerator Start(Vector3 from, Vector3 towards)
        {
            trail.Clear();
            ape.ExternalMove = Vector3.zero;
            if (!ape.OnFeet)
            {
                ape.PressDrop();
            }
            ape.Teleport(from);
            game.Cam.Yaw = Yaw(towards - from);
            game.Cam.Pitch = 8f;
            game.Cam.Snap();
            yield return ClimbStage.Until(() => ape.State == ApeState.Ground && ape.GroundedTime > 0.15f, 2f);
            Note();
        }

        /// <summary>
        /// Towards the point, with a jump first if the way up is an edge overhead. Up whatever is in the way: the traverse button when it
        /// offers a climb or a vault, or when it no longer gets ahead.
        /// </summary>
        private IEnumerator Go(Vector3 to, System.Func<bool> isThere, bool isJumping = false)
        {
            Vector3 first = to - ape.transform.position;
            bool leaps = isJumping && ape.State == ApeState.Ground && first.y > 1f;
            float end = Time.time + LegSeconds, press = 0f, held = 0f, leap = Time.time + (Flat(ape.Velocity).magnitude < 1f ? RunUp : 0f);
            Vector3 before = ape.transform.position;
            while (!isThere() && Time.time < end)
            {
                Vector3 way = Flat(to - ape.transform.position);
                bool isAbove = to.y > ape.transform.position.y + 0.5f;
                ape.ExternalMove = ape.State == ApeState.Climb && isAbove ? Flat(-ape.WallNormal).normalized : way.normalized * Mathf.Clamp(way.magnitude, 0.35f, 1f);
                if (ape.State == ApeState.Climb && way.magnitude > 0.1f && !isAbove)
                {
                    ape.ExternalMove = way.normalized;
                }
                held = (ape.transform.position - before).magnitude / Mathf.Max(Time.deltaTime, 0.001f) < 0.5f ? held + Time.deltaTime : 0f;
                before = ape.transform.position;
                bool isOffered = ape.Offer != TraverseOffer.None && (isAbove || held > 0.2f);
                if (leaps && Time.time > leap)
                {
                    ape.PressTraverse();
                    press = Time.time + 0.15f;
                    leaps = false;
                }
                else if (Time.time > press && (isOffered || ape.State == ApeState.Ground && held > 0.4f))
                {
                    ape.PressTraverse();
                    press = Time.time + 0.25f;
                    held = 0f;
                }
                bool isStuck = ape.State == ApeState.Climb && held > 1f;        // below an eave: let go and try again
                if (ape.State == ApeState.Swing || isStuck)
                {
                    ape.PressDrop();        // a lamp or branch on the way
                    leaps = isJumping;
                    leap = Time.time + 0.5f;
                    held = 0f;
                }
                yield return null;
                Note();
            }
        }

        private void Note()
        {
            string now = ape.State.ToString();
            if (trail.Count == 0 || !trail[trail.Count - 1].StartsWith(now))
            {
                trail.Add(now + " " + ape.transform.position.ToString("F1"));
                if (trail.Count > 40)
                {
                    trail.RemoveAt(1);
                }
            }
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
    }
}
