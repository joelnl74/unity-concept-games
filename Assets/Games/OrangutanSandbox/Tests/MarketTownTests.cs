using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The supermarket where it stands in the town: the road in front of it, the way round it, and the people in and near it.</summary>
    public class MarketTownTests
    {
        private const float CartHalfWidth = 1.1f, CartTop = 2.2f;

        private const float ApeRadius = 0.34f;      // m, a hand's breadth more than its body
        private const float PlanWide = 12f, PlanDeep = 7f, PlanStep = 0.1f;

        private readonly MarketStage stage = new MarketStage();

        private List<Townsperson> People => stage.Game.Level.People;

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator TheCartRoadStaysFree()
        {
            yield return stage.Load(60, true);
            LoopPath loop = stage.Game.Level.Loop;
            Vector3 half = new Vector3(CartHalfWidth, (CartTop - 0.4f) * 0.5f, 0.5f);
            for (float s = 0f; s < loop.Length; s += 1f)
            {
                Vector3 at = loop.At(s);
                Vector3 way = loop.At((s + 0.5f) % loop.Length) - at;
                Collider[] hits = Physics.OverlapBox(at + Vector3.up * (0.4f + half.y), half, Quaternion.LookRotation(way), Layers.World | (1 << Layers.Prop), QueryTriggerInteraction.Ignore);
                Assert.IsEmpty(hits.Where(h => h.transform.IsChildOf(stage.Market)), "Something of the supermarket stands on the road at " + at);
            }
        }

        /// <summary>Along the alley, behind the building, down the other side and back over the pavement, with nothing but the stick.</summary>
        [UnityTest]
        public IEnumerator ThePlayerWalksRoundIt()
        {
            yield return stage.Load(60, true);
            yield return stage.Stand(-13f, 0f, -5f, stage.Way(0f, 1f));
            yield return stage.Go(-13.4f, 17.6f, 12f, 0.6f);
            yield return stage.Go(12.6f, 17.6f, 12f, 0.6f);
            yield return stage.Go(12.6f, -3f, 14f, 0.6f);
            yield return stage.Go(-12f, -5.6f, 14f, 0.6f);
        }

        /// <summary>In from the pavement, past the fruit and out again, whatever the shoppers happen to be doing.</summary>
        [UnityTest]
        public IEnumerator ThePlayerWalksInAtOneDoorAndOutAtTheOther([Values(1, 2, 3)] int chance)
        {
            yield return stage.Load(60, true);
            yield return Mingle(chance);
            yield return stage.Stand(9.9f, 0f, -3.4f, stage.Way(0f, 1f));
            yield return stage.Go(9.4f, 2.8f, 5f);
            yield return stage.Go(1.4f, 2.8f, 5f);
            yield return stage.Go(-3.6f, 3.6f, 5f);
            yield return stage.Go(-9.3f, 3.5f, 5f);
            yield return stage.Go(-9.9f, -3f, 5f);
        }

        /// <summary>A player gets from door to door with every shopper standing at any place of their stroll, all of them together.</summary>
        [UnityTest]
        public IEnumerator NobodyOnTheirStrollClosesTheWayThrough()
        {
            yield return stage.Load(60, true);
            foreach (Townsperson who in People)
            {
                who.gameObject.SetActive(false);
            }
            Physics.SyncTransforms();
            Townsperson[] shoppers = Shoppers();
            Vector2[][] places = shoppers.Select(p => Places(p, 7, 3).Select(at => new Vector2(stage.Seen(at).x, stage.Seen(at).z)).ToArray()).ToArray();
            bool[,] closed = FloorPlan();
            int tried = 0;
            foreach (Vector2 a in places[0])
            {
                foreach (Vector2 b in places[1])
                {
                    foreach (Vector2 c in places[2])
                    {
                        tried++;
                        Assert.IsTrue(IsThrough(closed, new[] { a, b, c }), "No way through with the shoppers at " + a + ", " + b + " and " + c);
                    }
                }
            }
            Debug.Log("[Market] the way through is open with the shoppers in " + tried + " arrangements");
            Assert.Greater(tried, 1000);
        }

        /// <summary>Everybody whose spot is in the shop, in front of it or behind it gets about and is never lost in a wall.</summary>
        [UnityTest]
        public IEnumerator PeopleGetAboutInAndRoundIt()
        {
            yield return stage.Load(60, true);
            stage.Ape.Teleport(new Vector3(-20f, 9.5f, 14f));
            Townsperson[] near = People.Where(p => Mathf.Abs(stage.Seen(p.Home).x) < 14f && stage.Seen(p.Home).z > -4f && stage.Seen(p.Home).z < 22f).ToArray();
            Assert.GreaterOrEqual(near.Length, 5, "The shoppers, the one in front and the one behind");
            float[] west = near.Select(p => p.transform.position.x).ToArray(), east = west.ToArray();
            float[] furthest = new float[near.Length];
            Time.timeScale = 4f;
            for (float end = Time.time + 150f; Time.time < end;)
            {
                yield return null;
                for (int i = 0; i < near.Length; i++)
                {
                    Vector3 at = near[i].transform.position;
                    west[i] = Mathf.Min(west[i], at.x);
                    east[i] = Mathf.Max(east[i], at.x);
                    furthest[i] = Mathf.Max(furthest[i], Vector3.Distance(at, near[i].Home));
                }
            }
            string report = string.Join("\n", near.Select((p, i) => p.name + " walked over " + (east[i] - west[i]).ToString("0.0") + " m, at most " + furthest[i].ToString("0.0") + " m from home, now " + stage.Seen(p.transform.position).ToString("0.0") + " " + p.Describe()));
            Debug.Log("[Market] " + report);
            for (int i = 0; i < near.Length; i++)
            {
                Assert.Greater(east[i] - west[i], 2f, near[i].name + " hardly moves\n" + report);
                Assert.Less(furthest[i], near[i].Config.StrollRange + 4f, near[i].name + " has run off\n" + report);
                Assert.Less(Mathf.Abs(near[i].transform.position.y - near[i].Home.y), 0.6f, near[i].name + " is not on the floor\n" + report);
            }
        }

        /// <summary>From every place of their stroll and whichever way they look, each shopper walks to their door without a long wait.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator EveryShopperFindsTheDoorFromAnywhereOnTheirStroll()
        {
            yield return stage.Load(60, true);
            Random.InitState(1);
            stage.Ape.Teleport(new Vector3(-20f, 9.5f, 14f));
            HomeDoor[] doors = stage.Game.GetComponentsInChildren<HomeDoor>();
            Townsperson[] shoppers = Shoppers();
            Vector3[][] places = shoppers.Select(p => Places(p, 8, 3).ToArray()).ToArray();
            Assert.GreaterOrEqual(places.Min(p => p.Length), 20);
            var failed = new List<string>();
            float longest = 0f;
            Time.timeScale = 4f;
            for (int round = 0; round < places.Max(p => p.Length); round++)
            {
                for (int i = 0; i < shoppers.Length; i++)
                {
                    if (shoppers[i].IsAway)
                    {
                        shoppers[i].ComeOut(places[i][round % places[i].Length]);
                    }
                    PutDown(shoppers[i], places[i][round % places[i].Length]);
                    shoppers[i].HeadFor(doors.OrderBy(d => (d.Spot - shoppers[i].Home).sqrMagnitude).First(), 12f);
                }
                float began = Time.time;
                bool[] isThere = new bool[shoppers.Length];
                while (isThere.Contains(false) && Time.time < began + 40f)
                {
                    yield return null;
                    for (int i = 0; i < shoppers.Length; i++)
                    {
                        if (shoppers[i].IsAtDoor)
                        {
                            isThere[i] = true;
                            shoppers[i].GoInside();         // out of the way of the next one, as at night
                        }
                    }
                }
                longest = Mathf.Max(longest, Time.time - began);
                for (int i = 0; i < shoppers.Length; i++)
                {
                    if (!isThere[i])
                    {
                        failed.Add(shoppers[i].name + " from " + stage.Seen(places[i][round % places[i].Length]).ToString("0.0") + " got to " + stage.Seen(shoppers[i].transform.position).ToString("0.0") + " " + shoppers[i].Describe());
                    }
                }
            }
            Debug.Log("[Market] to the doors from " + places.Sum(p => p.Length) + " places, at most " + longest.ToString("0.0") + " s");
            Assert.IsEmpty(failed, string.Join("\n", failed));
        }

        /// <summary>Two of the shoppers leave by the doors in the evening while a player watches from the street, one stays.</summary>
        [UnityTest]
        public IEnumerator InTheEveningTheShoppersGoToTheDoors([Values(1, 2, 3)] int chance)
        {
            yield return stage.Load(60, true);
            yield return Mingle(chance);
            TownNight night = stage.Game.GetComponentInChildren<TownNight>();
            Townsperson[] shoppers = Shoppers();
            Townsperson[] leaving = shoppers.Where(p => !night.NightOwls.Contains(p)).ToArray();
            Assert.AreEqual(2, leaving.Length);
            stage.Ape.Teleport(stage.At(0f, 0.3f, -8f));     // near enough that nobody may vanish on the way, too far off to stop for
            stage.Game.Day.Hold(20f);
            HomeDoor[] doors = night.GetComponentsInChildren<HomeDoor>().Where(d => d.name.StartsWith("Market")).ToArray();
            Assert.AreEqual(2, doors.Length);
            bool[] isThere = new bool[leaving.Length];
            Time.timeScale = 4f;
            for (float end = Time.time + 120f; Time.time < end && isThere.Contains(false);)
            {
                yield return null;
                for (int i = 0; i < leaving.Length; i++)
                {
                    isThere[i] |= doors.Any(d => Vector3.Distance(leaving[i].transform.position, d.Spot) < d.Reach + 0.2f);    // there, or gone in from there
                }
            }
            string report = string.Join("\n", shoppers.Select(p => p.name + " at " + stage.Seen(p.transform.position).ToString("0.0") + " " + p.Describe()));
            Debug.Log("[Market] " + report);
            Assert.IsFalse(isThere.Contains(false), report);
            Assert.IsFalse(shoppers.Single(p => night.NightOwls.Contains(p)).IsAway);
        }

        /// <summary>For the report: from the street, the harbour, above, behind, and from inside to the street.</summary>
        [UnityTest]
        public IEnumerator Pictures([Values(false, true)] bool night)
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("Pictures only: set OSB_SHOTS");
            }
            yield return stage.Load(60, true);
            stage.Game.Day.Hold(night ? 20f : stage.Game.Day.Config.StartHour);
            yield return stage.Stand(9.9f, 0f, -4.4f, stage.Way(0f, 1f));
            yield return ClimbStage.Wait(1f);
            Shoot("street", night, new Vector3(17f, 4.5f, -15f), new Vector3(1f, 3.6f, 4f), 48f);
            Shoot("street_west", night, new Vector3(-27f, 2.4f, -9.4f), new Vector3(0f, 3.4f, 2f), 55f);
            Shoot("front", night, new Vector3(0f, 2.4f, -14f), new Vector3(0f, 3.6f, 4f), 62f);
            Shoot("harbour", night, new Vector3(6f, 3f, -44f), new Vector3(-6f, 4.5f, 6f), 45f);
            Shoot("above", night, new Vector3(34f, 34f, -34f), new Vector3(-4f, 0f, 8f), 45f);
            Shoot("behind", night, new Vector3(22f, 24f, 42f), new Vector3(0f, 0f, 16f), 50f);
            Shoot("playground", night, new Vector3(1.5f, 5f, 17.6f), new Vector3(-6f, 0.3f, 22f), 62f);
            Shoot("back_lane", night, new Vector3(-13.6f, 1.9f, 17.6f), new Vector3(4f, 1.4f, 19.6f), 62f);
            Shoot("alley", night, new Vector3(-14f, 1.9f, -8f), new Vector3(-13.6f, 2.4f, 10f), 60f);
            Shoot("to_the_street", night, new Vector3(-3.5f, 2.0f, 6.9f), new Vector3(3f, 2.1f, -6f), 60f);
            Shoot("room", night, new Vector3(-10.4f, 2.6f, 2.2f), new Vector3(4f, 1.6f, 7.5f), 64f);
            yield return null;                      // the picture itself would be counted as well
            foreach (string view in new[] { "with", "without" })
            {
                StyleCapture.Frame(stage.At(17f, 4.5f, -15f), stage.At(1f, 3.6f, 4f), 48f);
                StyleCapture.Cost("town_street_" + view + Name(night));
                StyleCapture.Frame(stage.At(-70f, 2.4f, -9.4f), stage.At(0f, 3.4f, 2f), 60f);
                StyleCapture.Cost("town_from_afar_" + view + Name(night));
                stage.Market.gameObject.SetActive(false);
                yield return null;
            }
        }

        private Townsperson[] Shoppers()
        {
            Townsperson[] shoppers = People.Where(p => stage.Seen(p.Home).z > 0f && stage.Seen(p.Home).z < 16f && Mathf.Abs(stage.Seen(p.Home).x) < 12f).ToArray();
            Assert.AreEqual(3, shoppers.Length);
            return shoppers;
        }

        /// <summary>Lets everybody stroll for a while, so that they stand somewhere else every time.</summary>
        private IEnumerator Mingle(int chance)
        {
            Random.InitState(chance);
            stage.Ape.Teleport(new Vector3(-20f, 9.5f, 14f));
            Time.timeScale = 4f;
            yield return ClimbStage.Wait(8f + chance * 3.7f);
            Time.timeScale = 1f;
        }

        /// <summary>Where they can stand on their stroll: the area they pick their next goal from, without what is in the furniture.</summary>
        private static IEnumerable<Vector3> Places(Townsperson who, int along, int across)
        {
            for (int i = 0; i < along; i++)
            {
                for (int k = 0; k < across; k++)
                {
                    Vector3 at = who.Home + new Vector3(Mathf.Lerp(-1f, 1f, i / (along - 1f)) * who.Config.StrollRange, 0f, Mathf.Lerp(-0.4f, 0.4f, k / (across - 1f)));
                    if (!Physics.CheckCapsule(at + Vector3.up * 0.4f, at + Vector3.up * 1.4f, 0.25f, Layers.World | (1 << Layers.Prop), QueryTriggerInteraction.Ignore))
                    {
                        yield return at;
                    }
                }
            }
        }

        private static void PutDown(Townsperson who, Vector3 at)
        {
            who.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            who.Body.position = at;
            who.Body.linearVelocity = Vector3.zero;
        }

        /// <summary>Which places on the floor the orangutan cannot stand on, without the people.</summary>
        private bool[,] FloorPlan()
        {
            bool[,] closed = new bool[Mathf.RoundToInt(PlanWide * 2f / PlanStep) + 1, Mathf.RoundToInt(PlanDeep / PlanStep) + 1];
            for (int i = 0; i < closed.GetLength(0); i++)
            {
                for (int k = 0; k < closed.GetLength(1); k++)
                {
                    Vector3 at = stage.At(i * PlanStep - PlanWide, 0f, k * PlanStep);
                    closed[i, k] = Physics.CheckCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 0.9f, ApeRadius, Layers.World | (1 << Layers.Prop), QueryTriggerInteraction.Ignore);
                }
            }
            return closed;
        }

        private static bool IsThrough(bool[,] closed, Vector2[] people)
        {
            const float Apart = ApeRadius + 0.24f;
            int wide = closed.GetLength(0), deep = closed.GetLength(1);
            bool[] seen = new bool[wide * deep];
            var open = new Queue<int>();
            int from = Mathf.RoundToInt((PlanWide + 9.9f) / PlanStep), to = Mathf.RoundToInt((PlanWide - 9.9f) / PlanStep);
            open.Enqueue(from);
            seen[from] = true;
            while (open.Count > 0)
            {
                int at = open.Dequeue(), x = at % wide, z = at / wide;
                if (at == to)
                {
                    return true;
                }
                for (int n = 0; n < 4; n++)
                {
                    int i = x + (n == 0 ? 1 : n == 1 ? -1 : 0), k = z + (n == 2 ? 1 : n == 3 ? -1 : 0);
                    if (i < 0 || k < 0 || i >= wide || k >= deep || seen[k * wide + i] || closed[i, k])
                    {
                        continue;
                    }
                    var place = new Vector2(i * PlanStep - PlanWide, k * PlanStep);
                    if ((place - people[0]).sqrMagnitude < Apart * Apart || (place - people[1]).sqrMagnitude < Apart * Apart || (place - people[2]).sqrMagnitude < Apart * Apart)
                    {
                        continue;
                    }
                    seen[k * wide + i] = true;
                    open.Enqueue(k * wide + i);
                }
            }
            return false;
        }

        private static string Name(bool night) => night ? "_night" : "_day";

        private void Shoot(string name, bool night, Vector3 eye, Vector3 lookAt, float fov)
        {
            StyleCapture.Frame(stage.At(eye.x, eye.y, eye.z), stage.At(lookAt.x, lookAt.y, lookAt.z), fov);
            foreach (Light flash in stage.Game.Fx.GetComponentsInChildren<Light>())
            {
                flash.enabled = false;              // the people take pictures too, and theirs would bleach this one
            }
            StyleCapture.Shot("town_" + name + Name(night), 1920, 1080, false);
        }
    }
}
