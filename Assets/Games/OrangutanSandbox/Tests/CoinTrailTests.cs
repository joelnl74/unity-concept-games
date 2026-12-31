using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Where the loose coins hang: none in a wall, none out of reach, and the end of every trail is reached with the buttons of a player.</summary>
    public class CoinTrailTests
    {
        private const float Size = 0.2f;                // half a coin and a little air, m
        private const float NearSomething = 1.7f;       // a hold or a surface is at most this far away, m
        private const float WorkRoom = 4f;              // around the plan board and the workbench of the treehouse, m
        private const float OverHead = 2f;              // what hangs higher than this is in nobody's way, m
        private const float BackSeconds = 5f;           // for one coin on the way back along a trail
        private const string OnlyByCart = "treehouse.ramp";

        /// <summary>Where the walk to the last coin begins and what it passes. Jumps: the coin hangs over his head.</summary>
        private static readonly (string trail, bool jumps, Vector3 from, Vector3[] way)[] Routes =
        {
            ("square.fountain", false, new Vector3(-57.2f, 0.3f, 8.2f), new Vector3[0]),
            ("cafe.wall", false, new Vector3(-48.2f, 0.3f, 12.7f), new Vector3[0]),
            ("books.awning", true, new Vector3(-21.8f, 0.3f, 4.6f), new[] { new Vector3(-21.8f, 3.1f, 6.5f) }),
            ("books.sign", true, new Vector3(-11.5f, 0.3f, 13f), new[] { new Vector3(-14f, 8.9f, 13.4f), new Vector3(-15.4f, 8.9f, 12f) }),
            ("alley_west.arch", true, new Vector3(-9.6f, 0.3f, 12f), new[] { new Vector3(-7f, 8.3f, 12.6f) }),
            ("outfitter.pergola", true, new Vector3(-9.6f, 0.3f, 10.4f), new[] { new Vector3(-7f, 8.3f, 9.7f), new Vector3(4.4f, 8.3f, 9.9f), new Vector3(4.4f, 8.3f, 12f) }),
            ("bakery.balcony", true, new Vector3(16f, 0.3f, 4.6f), new[] { new Vector3(16f, 3.1f, 6.5f), new Vector3(16f, 3.05f, 6.2f), new Vector3(16f, 5.1f, 8.6f) }),
            ("alley_east.rope", false, new Vector3(30.2f, 0.3f, 16f), new Vector3[0]),
            ("boathouse.hoist", false, new Vector3(49.6f, 0.3f, 12f), new[] { new Vector3(47f, 8.1f, 12.4f), new Vector3(44.5f, 8.1f, 13f), new Vector3(44.5f, 11.1f, 10.5f) }),
            ("market.roof", false, new Vector3(77.4f, 0.3f, 17f), new Vector3[0]),
            ("green.bandstand", false, new Vector3(80f, 0.4f, 30.8f), new Vector3[0]),
            ("green.slide", false, new Vector3(63.5f, 0.3f, 26.5f), new Vector3[0]),
            ("back_lane.clothes_line", true, new Vector3(-43.6f, 0.4f, 35.6f), new Vector3[0]),
            ("back_lane.van", false, new Vector3(10.4f, 0.3f, 27.4f), new[] { new Vector3(7.6f, 2.4f, 27.2f), new Vector3(7f, 3.3f, 25.8f) }),
            ("houses.ridge", false, new Vector3(-24.6f, 0.3f, 47f), new[] { new Vector3(-23.4f, 6.8f, 44f) }),
            ("promenade.railing", false, new Vector3(-52.6f, 0.3f, -8f), new Vector3[0]),
            ("docks.piles", false, new Vector3(2f, 0f, -31f), new Vector3[0]),
            ("marina.davit", false, new Vector3(71f, 0f, -21.5f), new Vector3[0]),
            ("marina.shed_roof", false, new Vector3(74.1f, 2.2f, -15f), new[] { new Vector3(76f, 6.2f, -15.2f) }),
            ("yard.containers", false, new Vector3(117f, 0.3f, 39.5f), new Vector3[0]),
            ("hill.branches", true, new Vector3(-52.4f, 10f, 88.2f), new Vector3[0]),
            ("treehouse.branch", false, new Vector3(-43f, 12.8f, 97.5f), new Vector3[0]),
            ("golf.fence", false, new Vector3(-148.8f, 2.8f, 17f), new Vector3[0]),
            ("golf.beam", false, new Vector3(-134.5f, 1.3f, 4f), new[] { new Vector3(-134.5f, 2.7f, 1.8f) }),
            ("golf.clubhouse", false, new Vector3(-197f, 5.8f, 45f), new[] { new Vector3(-200f, 10f, 41.5f) }),
            ("park.chair", false, new Vector3(-77.6f, 0.2f, 24.2f), new[] { new Vector3(-79.5f, 1.1f, 27.4f) }),
            // up beside the winding house: under the jib he is stopped by the bend of the mast
            ("marina.crane", false, new Vector3(97f, 0.4f, 1f), new[] { new Vector3(94.7f, 10.6f, 4.2f) })
        };

        /// <summary>Coins before the last that the walk back along a trail does not pass, each with its own way up. The number counts within the trail.</summary>
        private static readonly (string trail, int coin, bool jumps, Vector3 from, Vector3[] way)[] MoreRoutes =
        {
            ("alley_west.arch", 0, true, new Vector3(-14.6f, 8.9f, 12.6f), new Vector3[0]),
            ("alley_west.arch", 1, true, new Vector3(-14.6f, 8.9f, 12.6f), new Vector3[0]),
            ("outfitter.pergola", 0, false, new Vector3(-5.5f, 8.4f, 16.6f), new Vector3[0]),
            ("outfitter.pergola", 1, false, new Vector3(-5.5f, 8.4f, 16.6f), new Vector3[0]),
            ("outfitter.pergola", 2, false, new Vector3(-5.5f, 8.4f, 16.6f), new Vector3[0]),
            ("outfitter.pergola", 5, true, new Vector3(1.1f, 8.4f, 12f), new Vector3[0]),
            ("alley_east.rope", 0, false, new Vector3(26.8f, 0.3f, 16f), new Vector3[0]),
            ("alley_east.rope", 1, false, new Vector3(26.8f, 0.3f, 16f), new[] { new Vector3(26.6f, 5.3f, 15f) }),
            ("alley_east.rope", 2, false, new Vector3(26.8f, 0.3f, 16f), new[] { new Vector3(26.6f, 5.3f, 15f) }),
            ("alley_east.rope", 3, false, new Vector3(30.2f, 0.3f, 16f), new[] { new Vector3(30.4f, 5.3f, 15f) }),
            ("promenade.railing", 1, false, new Vector3(-57.4f, 0.3f, -8f), new Vector3[0]),
            ("promenade.railing", 2, false, new Vector3(-55.8f, 0.3f, -8f), new Vector3[0]),
            ("docks.piles", 0, false, new Vector3(2f, 0f, -13f), new Vector3[0]),
            ("docks.piles", 2, false, new Vector3(2f, 0f, -27f), new Vector3[0]),
            ("marina.davit", 0, false, new Vector3(63f, 2.2f, -18.5f), new Vector3[0]),
            ("marina.davit", 3, false, new Vector3(63f, 2.2f, -18.5f), new Vector3[0]),
            ("hill.branches", 0, true, new Vector3(-77.1f, 1.8f, 54.6f), new Vector3[0]),
            ("hill.branches", 1, true, new Vector3(-80f, 4.5f, 69.8f), new Vector3[0]),
            ("hill.branches", 2, true, new Vector3(-75f, 7f, 81f), new Vector3[0]),
            ("hill.branches", 3, true, new Vector3(-60.7f, 9f, 87f), new Vector3[0]),
            ("golf.beam", 0, true, new Vector3(-138.4f, 1.8f, 3.4f), new Vector3[0]),
            ("golf.beam", 1, true, new Vector3(-138.4f, 1.8f, 2.5f), new Vector3[0]),
            ("golf.beam", 2, true, new Vector3(-139.4f, 1.6f, 1.5f), new Vector3[0]),
            ("golf.beam", 3, true, new Vector3(-138.4f, 1.4f, 0.5f), new Vector3[0])
        };

        private SandboxGame game;
        private LooseCoins coins;

        [UnitySetUp]
        public IEnumerator Open()
        {
            CosmeticStage.Forget();         // a coin that another test took is gone
            yield return StyleCapture.Load();
            game = SandboxGame.Instance;
            coins = game.LooseCoins;
        }

        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator EveryTrailIsShortAndHasItsOwnName()
        {
            CollectionAssert.AllItemsAreUnique(coins.Trails.Select(t => t.TrailId));
            foreach (CoinTrail trail in coins.Trails)
            {
                Assert.That(trail.transform.childCount, Is.InRange(3, 8), trail.TrailId);
            }
            CollectionAssert.AreEquivalent(Routes.Select(r => r.trail).Append(OnlyByCart), coins.Trails.Select(t => t.TrailId), "A trail that nobody has walked");
            Debug.Log("[Coins] " + coins.Trails.Count + " trails with " + coins.Count + " coins");
            yield return null;
        }

        [UnityTest]
        public IEnumerator NoCoinIsInsideAnythingOrFarFromEverything()
        {
            Physics.SyncTransforms();
            Transform home = game.transform.Find("World/TreehouseHome");
            Vector3[] work = { home.Find("Board").position, home.Find("Upgrades/ToolRack").position };
            List<string> wrong = new List<string>();
            for (int i = 0; i < coins.Count; i++)
            {
                Vector3 at = coins.PlaceOf(i);
                string name = coins.TrailOf(i).TrailId + " " + at;
                Collider[] inside = Physics.OverlapSphere(at, Size, ~0, QueryTriggerInteraction.Ignore);
                if (inside.Length > 0)
                {
                    wrong.Add(name + " is inside " + inside[0].name);
                }
                bool isHeld = Physics.CheckSphere(at, NearSomething, ~0, QueryTriggerInteraction.Ignore) || game.Level.Grips.Any(g => (g.Position - at).magnitude < NearSomething);
                if (!isHeld && coins.TrailOf(i).TrailId != OnlyByCart)
                {
                    wrong.Add(name + " hangs in the air");
                }
                if (work.Any(w => at.y < w.y + OverHead && TownWalk.Flat(w - at).magnitude < WorkRoom))
                {
                    wrong.Add(name + " is where people work");
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
            yield return null;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheEndOfEveryTrailCanBeReached()
        {
            TownWalk walk = new TownWalk(game);
            List<string> missed = new List<string>();
            List<string> left = new List<string>();
            foreach ((string trail, bool jumps, Vector3 from, Vector3[] way) in Routes)
            {
                int last = Enumerable.Range(0, coins.Count).Last(i => coins.TrailOf(i).TrailId == trail);
                Vector3 coin = coins.PlaceOf(last);
                float began = 0f;
                for (int tries = 0; tries < 2 && coins.IsThere(last); tries++)      // who falls down starts again
                {
                    yield return walk.Start(from, way.Length > 0 ? way[0] : coin);
                    began = Time.time;
                    foreach (Vector3 point in way)
                    {
                        yield return walk.Go(point, () => !coins.IsThere(last) || game.Ape.State == ApeState.Ground && TownWalk.Flat(point - game.Ape.transform.position).magnitude < 0.6f && Mathf.Abs(game.Ape.transform.position.y - point.y) < 0.6f, jumps);
                    }
                    for (int again = 0; again < 2 && coins.IsThere(last); again++)
                    {
                        yield return walk.Go(coin, () => !coins.IsThere(last), jumps);
                    }
                    if (coins.IsThere(last))
                    {
                        Debug.Log("[Coins] " + trail + " try " + (tries + 1) + " missed, " + walk.Trail);
                    }
                }
                bool isTaken = !coins.IsThere(last);
                game.Ape.ExternalMove = Vector3.zero;
                StyleCapture.Shot("end_" + trail, 1280, 720, false);
                Debug.Log("[Coins] " + trail + (isTaken ? " end taken in " + (Time.time - began).ToString("0.0") + " s, " : " MISSED, ") + walk.Trail);
                if (!isTaken)
                {
                    missed.Add(trail + " at " + coin + ": " + walk.Trail);
                    continue;
                }
                for (int i = last - 1; i >= 0 && coins.TrailOf(i).TrailId == trail; i--)
                {
                    int next = i;
                    yield return walk.Go(coins.PlaceOf(i), () => !coins.IsThere(next), jumps, BackSeconds);
                    if (coins.IsThere(i))
                    {
                        left.Add(trail + " " + coins.PlaceOf(i));
                    }
                }
            }
            Debug.Log("[Coins] left on the way back: " + left.Count + " " + string.Join(", ", left));
            Assert.IsEmpty(missed, string.Join("\n", missed));
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheCoinsInBetweenCanBeReachedToo()
        {
            TownWalk walk = new TownWalk(game);
            List<string> missed = new List<string>();
            foreach ((string trail, int number, bool jumps, Vector3 from, Vector3[] way) in MoreRoutes)
            {
                int coin = Enumerable.Range(0, coins.Count).First(i => coins.TrailOf(i).TrailId == trail) + number;
                for (int tries = 0; tries < 2 && coins.IsThere(coin); tries++)
                {
                    yield return walk.Start(from, coins.PlaceOf(coin));
                    foreach (Vector3 point in way)
                    {
                        yield return walk.Go(point, () => !coins.IsThere(coin) || game.Ape.State == ApeState.Ground && (point - game.Ape.transform.position).magnitude < 0.8f, jumps);
                    }
                    yield return walk.Go(coins.PlaceOf(coin), () => !coins.IsThere(coin), jumps, 12f);
                    if (coins.IsThere(coin))
                    {
                        Debug.Log("[Coins] " + trail + " " + number + " try " + (tries + 1) + " missed, " + walk.Trail);
                    }
                }
                if (coins.IsThere(coin))
                {
                    missed.Add(trail + " " + number + " at " + coins.PlaceOf(coin) + ": " + walk.Trail);
                }
            }
            Assert.IsEmpty(missed, string.Join("\n", missed));
        }

        [UnityTest]
        public IEnumerator TheArcOverTheRampIsThereOnceTheRampIsBuiltAndACartTakesIt()
        {
            CoinTrail arc = coins.Trails.Single(t => t.TrailId == OnlyByCart);
            int[] all = Enumerable.Range(0, coins.Count).Where(i => coins.TrailOf(i) == arc).ToArray();
            Assert.IsFalse(arc.IsOpen, "The ramp is not built yet");
            game.Ape.Teleport(coins.PlaceOf(all[4]) + Vector3.down * 0.8f);
            yield return StyleCapture.Wait(0.3f);
            Assert.IsTrue(all.All(coins.IsThere), "A coin that nobody can see was taken");
            Transform home = game.transform.Find("World/TreehouseHome");
            home.Find("Upgrades/CartRamp").gameObject.SetActive(true);
            GolfCart cart = game.Cart;
            cart.Place(home.TransformPoint(new Vector3(1f, -4.05f, -9.9f)), home.rotation * Quaternion.Euler(0f, -90f, 0f));
            yield return StyleCapture.Wait(0.3f);
            game.Ape.Teleport(cart.SeatPosition + Vector3.up * 1.2f);
            for (float end = Time.time + 3f; Time.time < end && game.Ape.State != ApeState.Cart;)
            {
                yield return null;
            }
            Assert.AreEqual(ApeState.Cart, game.Ape.State);
            List<string> way = new List<string>();
            for (float end = Time.time + 6f; Time.time < end && home.InverseTransformPoint(cart.transform.position).x > -24f;)
            {
                cart.Drive(1f, 0f, false);
                way.Add(game.Ape.Centre.ToString("F1"));
                yield return new WaitForFixedUpdate();
            }
            Debug.Log("[Coins] over the ramp: " + all.Count(i => !coins.IsThere(i)) + " of 5, " + string.Join(" ", way.Where((w, i) => i % 10 == 0)));
            Assert.IsTrue(all.All(i => !coins.IsThere(i)), "A jump with the cart takes " + all.Count(i => !coins.IsThere(i)));
        }

        [UnityTest]
        public IEnumerator Pictures()
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("OSB_SHOTS is not set");
            }
            yield return StyleCapture.Wait(1f);
            foreach ((string name, Vector3 eye, Vector3 at) in new[]
            {
                ("start", new Vector3(-64f, 2.4f, 0.5f), new Vector3(-54f, 1.2f, 14f)),
                ("cafe", new Vector3(-50.5f, 4.5f, -1.5f), new Vector3(-41f, 4.6f, 9f)),
                ("arch", new Vector3(-15f, 10.6f, 6.5f), new Vector3(-10f, 10.6f, 13f)),
                ("hoist", new Vector3(37f, 6f, -5f), new Vector3(44.5f, 9f, 8f)),
                ("davit", new Vector3(62f, 4f, -27f), new Vector3(70f, 5f, -18f)),
                ("containers", new Vector3(98f, 5f, 33f), new Vector3(107f, 4.5f, 43f)),
                ("golf", new Vector3(-133f, 5f, -7f), new Vector3(-139f, 4.4f, 3f)),
                ("branch", new Vector3(-42.6f, 14.6f, 99.5f), new Vector3(-48f, 12.8f, 94f)),
                ("crane", new Vector3(80f, 12f, -7f), new Vector3(90f, 8.6f, 4f)),
                ("chair", new Vector3(-86f, 2.6f, 23f), new Vector3(-79.6f, 1.6f, 27.6f)),
                ("street_far", new Vector3(-66f, 4f, -2f), new Vector3(0f, 6f, 9f))
            })
            {
                StyleCapture.Frame(eye, at, 55f);
                yield return StyleCapture.Wait(0.4f);
                StyleCapture.Shot("coins_" + name, false);
            }
            StyleCapture.Frame(new Vector3(-66f, 4f, -2f), new Vector3(0f, 6f, 9f), 55f);
            yield return ViewCost.Measure("coins on");
            coins.enabled = false;
            yield return ViewCost.Measure("coins off");
            coins.enabled = true;
            game.Day.Hold(22f);
            StyleCapture.Frame(new Vector3(-50.5f, 4.5f, -1.5f), new Vector3(-41f, 4.6f, 9f), 55f);
            yield return StyleCapture.Wait(0.6f);
            StyleCapture.Shot("coins_night", false);
            StyleCapture.Release();
        }
    }
}
