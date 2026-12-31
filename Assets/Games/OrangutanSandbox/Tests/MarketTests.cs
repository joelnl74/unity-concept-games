using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The supermarket as a place to play: the way over its shelves, the ways out, the things in it, camera and lamps.</summary>
    public class MarketTests
    {
        private const float ShelfTop = 2.3f;

        private readonly MarketStage stage = new MarketStage();

        private OrangutanController Ape => stage.Ape;

        [TearDown]
        public void CleanUp() => Time.captureFramerate = 0;

        /// <summary>Over the low display, up the end of the racks, along the bar to the next racks, on to the upper floor and down the stairs.</summary>
        [UnityTest]
        public IEnumerator TheLineFromTheEastDoorToTheStairs()
        {
            yield return stage.Load();
            yield return FromTheEast();
        }

        [UnityTest]
        public IEnumerator TheLineFromTheWestDoorBarToBar()
        {
            yield return stage.Load();
            yield return FromTheWest();
        }

        /// <summary>The aisle is closed from the island to the racks. The way over the shelves does not need it, and the stack itself can be climbed.</summary>
        [UnityTest]
        public IEnumerator ABlockedAisleStopsNobody()
        {
            yield return stage.Load();
            Block(3.2f, 6.0f, 2.9f);
            yield return FromTheEast();
            yield return stage.Stand(5.2f, 0f, 6f, stage.Way(-1f, 0f));
            yield return stage.Climb(stage.Way(-1f, 0f), 1.9f, 6f);
            yield return stage.Go(1.6f, 6f, 4f);
            Assert.Less(stage.Here.y, 0.3f, "Down on the other side: " + stage.Where);
        }

        /// <summary>Lets go of the bar in the middle: down to the floor, and from there back up at both racks or out of both doors.</summary>
        [UnityTest]
        public IEnumerator AfterAMissThereIsAWayOutAndAWayBack()
        {
            yield return stage.Load();
            yield return stage.Stand(4f, 2.4f, 8f, stage.Way(-1f, 0f));
            yield return stage.Go(3.4f, 8f, 2f);
            Ape.ExternalMove = stage.Way(-1f, 0f);
            yield return ClimbStage.Until(() => Ape.Target != null, 1f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Swing, 1.5f);
            Ape.ExternalMove = Vector3.zero;
            Ape.PressDrop();
            yield return ClimbStage.Until(() => Ape.OnFeet && Ape.StateTime > 0.3f, 4f);
            Assert.Less(stage.Here.y, 0.3f, "On the floor: " + stage.Where);
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 3f);
            Vector3 fell = stage.Here;
            yield return stage.Go(2.4f, 8f, 4f);
            yield return stage.Climb(stage.Way(1f, 0f), ShelfTop, 5f);
            yield return stage.Stand(fell.x, 0f, fell.z, stage.Way(-1f, 0f));
            yield return stage.Go(-0.9f, 8f, 4f);
            yield return stage.Climb(stage.Way(-1f, 0f), ShelfTop, 5f);
            foreach (float door in new[] { 9.9f, -9.9f })
            {
                yield return stage.Stand(fell.x, 0f, fell.z, stage.Way(door, 0f));
                yield return stage.Go(door > 0f ? 2.6f : -0.5f, 6.4f, 4f);
                yield return stage.Go(door > 0f ? 8.2f : -7.7f, door > 0f ? 5.9f : 5.6f, 5f);
                yield return stage.Go(door > 0f ? 8.35f : -7.6f, 3f, 5f);
                yield return stage.Go(door, 1.8f, 5f);
                yield return stage.Go(door, -2f, 4f);
            }
        }

        [UnityTest]
        public IEnumerator TheMovingTrolleyTipsTheFruit()
        {
            yield return stage.Load();
            PropItem trolley = Loose("Trolley_1");
            List<PropItem> fruit = stage.Market.Find("Loose").GetComponentsInChildren<PropItem>().Where(p => p.Definition.Food && stage.Seen(p.Home).x < 4f).ToList();
            Assert.AreEqual(8, fruit.Count);
            yield return ClimbStage.Wait(1.5f);
            Assert.IsFalse(trolley.Moved, "It stands still until somebody pushes it");
            Assert.IsFalse(fruit.Any(f => f.Moved), "The fruit stays in the crate until then");
            yield return stage.Stand(8f, 0f, 5.5f, stage.Way(-1f, 0f));
            Ape.ExternalMove = stage.Way(-1f, 0f);
            yield return ClimbStage.Until(() => stage.Seen(trolley.transform.position).x < 4.6f, 4f);
            Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(2.5f);
            float went = (trolley.transform.position - trolley.Home).magnitude;
            int rolling = fruit.Count(f => Vector3.Distance(f.transform.position, f.Home) > 0.5f);
            Debug.Log("[Market] pushed trolley: went " + went.ToString("0.0") + " m, " + rolling + " of 8 pieces of fruit out of the crate");
            Assert.Greater(went, 0.8f, "The orangutan can push it");
            Assert.GreaterOrEqual(rolling, 3, "It tips the crate");
            Assert.Greater(trolley.transform.up.y, 0.8f, "It stays on its wheels");
            Ape.PressTraverse();
            yield return ClimbStage.Wait(1f);
            yield return stage.Go(7.5f, 5.6f, 5f);
        }

        /// <summary>One good shove is enough, nobody has to keep pushing.</summary>
        [UnityTest]
        public IEnumerator AShovedTrolleyStartsTheChainReaction()
        {
            yield return stage.Load();
            StreetChain chain = stage.Market.GetComponentInChildren<StreetChain>();
            CollectionAssert.Contains(stage.Game.Level.Chains, chain);
            yield return ClimbStage.Wait(1f);
            foreach (PropItem p in chain.Items)
            {
                if (p.name.StartsWith("Trolley") || p.name.StartsWith("Orange"))
                {
                    p.Body.linearVelocity = stage.Way(-1f, 0f) * 5f;
                }
            }
            yield return ClimbStage.Wait(3f);
            int spilled = chain.Items.Count(p => p.name.Contains("Apple") && Vector3.Distance(p.transform.position, p.Home) > 0.5f);
            Debug.Log("[Market] shoved trolley: " + spilled + " of 8 apples out of the crate");
            Assert.GreaterOrEqual(spilled, 4);
            chain.PutBack(stage.Game);
            yield return ClimbStage.Wait(2.5f);
            Assert.Less(chain.Items.Max(p => Vector3.Distance(p.transform.position, p.Home)), 0.3f, "The chain can be put back");
        }

        /// <summary>A trolley that comes along the aisle meets somebody who stands in the way.</summary>
        [UnityTest]
        public IEnumerator ARollingTrolleyDoesNotTrapThePlayer()
        {
            yield return stage.Load();
            PropItem trolley = Loose("Trolley_1");
            yield return stage.Stand(1.8f, 0f, 6.2f, stage.Way(1f, 0f));
            trolley.Body.position = stage.At(6.5f, 0.03f, 6.2f);
            trolley.Body.linearVelocity = stage.Way(-1f, 0f) * 6f;
            yield return ClimbStage.Wait(2.5f);
            Assert.Greater(stage.Here.y, -0.1f, stage.Where);
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 3f);
            yield return stage.Go(1.8f, 6.8f, 3f);
            yield return stage.Go(7.4f, 6.4f, 5f);
        }

        [UnityTest]
        public IEnumerator ASmallThingComesAlongOverTheShelves()
        {
            yield return stage.Load();
            PropItem banana = Loose("Banana_1");
            banana.Body.position = stage.At(9.6f, 0.05f, 7f);
            yield return stage.Stand(9.9f, 0f, 6.1f, stage.Way(-0.3f, 1f));
            yield return ClimbStage.Until(() => Ape.NearProp == banana, 1.5f);
            Ape.PressInteract();
            yield return ClimbStage.Until(() => Ape.Carried == banana, 1.5f);
            Assert.AreEqual(banana, Ape.Carried);
            yield return stage.Go(7.15f, 6.2f, 4f);
            yield return stage.Go(7.15f, 8f, 4f);
            yield return stage.Climb(stage.Way(-1f, 0f), ShelfTop, 5f);
            Assert.AreEqual(banana, Ape.Carried, "Still in its hand on top of the racks");
        }

        /// <summary>The view along the whole way, close under the truss as well, never cuts into something and never sits inside a wall.</summary>
        [UnityTest]
        public IEnumerator TheCameraStaysInTheRoom()
        {
            yield return stage.Load();
            foreach ((string name, Vector3 at) in new[]
            {
                ("before the door", new Vector3(9.9f, 1f, -2f)), ("doorway", new Vector3(9.9f, 1f, 0.2f)), ("produce", new Vector3(0f, 1.5f, 5.5f)), ("between the racks", new Vector3(3f, 1f, 9.8f)),
                ("under the ridge", new Vector3(2f, 8.8f, 8f)), ("upper floor", new Vector3(-9f, 5f, 8f)), ("below the upper floor", new Vector3(-9f, 1.5f, 8f)), ("tills", new Vector3(9f, 1.5f, 11.5f)),
            })
            {
                Assert.IsFalse(ChaseCamera.Enclosed(stage.At(at.x, at.y, at.z)), name + " counts as inside a wall");
            }
            CameraProbe probe = new GameObject("Probe").AddComponent<CameraProbe>();
            probe.Game = stage.Game;
            List<string> found = new List<string>();
            foreach ((string name, Vector3 from, Vector3 to) in new[]
            {
                ("through the east door", new Vector3(9.9f, 0f, -3f), new Vector3(9.9f, 0f, 3.6f)), ("back out", new Vector3(9.9f, 0f, 3.6f), new Vector3(9.9f, 0f, -3f)),
                ("along the produce", new Vector3(7.5f, 0f, 5.2f), new Vector3(4.2f, 0f, 5.6f)), ("on racks A", new Vector3(6.4f, 2.4f, 8f), new Vector3(3.3f, 2.4f, 8f)),
                ("on racks A along the bar", new Vector3(3.3f, 2.4f, 8f), new Vector3(6.4f, 2.4f, 8f)), ("back aisle", new Vector3(6f, 0f, 9.8f), new Vector3(-3f, 0f, 9.8f)),
                ("tie beam inwards", new Vector3(4f, 5.9f, 4.7f), new Vector3(4f, 5.9f, 5.8f)), ("tie beam to the street", new Vector3(0f, 5.9f, 5.8f), new Vector3(0f, 5.9f, 4.7f)),
                ("upper floor", new Vector3(-9f, 3.8f, 12f), new Vector3(-7.4f, 3.8f, 5.5f)), ("below the upper floor", new Vector3(-7.9f, 0f, 2.4f), new Vector3(-7.9f, 0f, 12f)),
                ("up the stairs", new Vector3(-1.2f, 0f, 14.45f), new Vector3(-7f, 3.8f, 14.45f)),
            })
            {
                Vector3 way = stage.Way(to.x - from.x, to.z - from.z);
                probe.enabled = false;
                yield return stage.Stand(from.x, from.y, from.z, way);
                yield return ClimbStage.Wait(0.4f);
                int clips = probe.Clips, lost = probe.BodyLost;
                probe.enabled = true;
                yield return stage.Go(to.x, to.z, 6f, 0.4f);
                yield return ClimbStage.Wait(0.3f);
                found.Add(name + ": " + (probe.Clips - clips) + " frames cut into something, " + (probe.BodyLost - lost) + " without a view of the orangutan");
                StyleCapture.Shot("camera_" + name.Replace(' ', '_'), 960, 540, false);
            }
            Debug.Log("[Market] camera\n" + string.Join("\n", found) + "\nfirst " + probe.FirstClip + " / " + probe.FirstLost);
            Assert.AreEqual(0, probe.Clips, string.Join("\n", found) + "\n" + probe.FirstClip);
            Assert.Less(probe.LongestLost, 0.3f, string.Join("\n", found) + "\n" + probe.FirstLost);
        }

        [UnityTest]
        public IEnumerator TheLampsComeOnAtNight()
        {
            yield return stage.Load();
            TownLamp[] lamps = stage.Market.GetComponentsInChildren<TownLamp>();
            Assert.Greater(lamps.Length, 3);
            stage.Game.Day.Hold(12f);
            yield return stage.Stand(4f, 0f, 5.6f, stage.Way(-1f, 0f));
            yield return ClimbStage.Wait(0.5f);
            float byDay = lamps.Where(l => l.Bulb.enabled).Sum(l => l.Bulb.intensity);
            stage.Game.Day.Hold(20f);
            yield return ClimbStage.Wait(0.5f);
            float byNight = lamps.Where(l => l.Bulb.enabled).Sum(l => l.Bulb.intensity);
            Assert.IsTrue(lamps.All(l => l.Bulb.enabled && l.Bulb.intensity > 1f), "All lamps of the shop are on at 20:00");
            Assert.Greater(byNight, byDay * 1.8f);
        }

        /// <summary>Wherever the orangutan gets to, no lamp is so close that it burns out in the picture.</summary>
        [UnityTest]
        public IEnumerator NoLampIsTooCloseToThePlayer()
        {
            yield return stage.Load();
            stage.Game.Day.Hold(20f);
            yield return stage.Stand(4f, 0f, 5.6f, stage.Way(-1f, 0f));
            yield return ClimbStage.Wait(0.5f);
            foreach ((string name, Vector3 at) in new[]
            {
                ("on bar 1", new Vector3(4.9f, 3.1f, 5.6f)), ("on bar 2", new Vector3(1.7f, 3.1f, 7.5f)), ("on the east racks", new Vector3(4.8f, 3.1f, 7.8f)), ("on the west racks", new Vector3(-3.3f, 3.1f, 7.8f)),
                ("on the back racks", new Vector3(4f, 3.1f, 11.6f)), ("on the back racks in the west", new Vector3(-2.8f, 3.1f, 11.6f)), ("at the café table", new Vector3(-9.2f, 4.6f, 8.2f)), ("below the upper floor", new Vector3(-9.2f, 1.1f, 7.6f)), ("in the aisle", new Vector3(5f, 0.8f, 5f)),
            })
            {
                float light = stage.Market.GetComponentsInChildren<TownLamp>().Where(l => l.Bulb.enabled).Sum(l => Reaches(l.Bulb, stage.At(at.x, at.y, at.z)));
                Assert.Less(light, 3f, name + " it is burnt out");
                Assert.Greater(light, 0.3f, name + " it is dark");
            }
        }

        /// <summary>The planters stand at the back of the front racks: free to run past, and no obstacle when climbing up behind them.</summary>
        [UnityTest]
        public IEnumerator ThePlantersOnTheRacksAreNoDeadEnd()
        {
            yield return stage.Load();
            yield return stage.Stand(6.3f, 2.4f, 7.8f, stage.Way(-1f, 0f));
            yield return stage.Go(3.4f, 7.8f, 2.5f);
            Assert.Greater(stage.Here.y, ShelfTop, "Past the planter: " + stage.Where);
            yield return stage.Stand(4.7f, 0f, 9.6f, stage.Way(0f, -1f));
            yield return stage.Climb(stage.Way(0f, -1f), ShelfTop, 6f);
            yield return stage.Go(4.7f, 7.8f, 3f);
            Assert.Greater(stage.Here.y, ShelfTop, "Over the planter: " + stage.Where);
        }

        /// <summary>What two players share is found by itself: the co-op list is the list of props below the level.</summary>
        [UnityTest]
        public IEnumerator EverythingLooseIsSharedAndNothingFallsThroughTheFloor()
        {
            yield return stage.Load();
            PropItem[] loose = stage.Market.GetComponentsInChildren<PropItem>();
            Assert.Greater(loose.Length, 10);
            CollectionAssert.IsSubsetOf(loose, stage.Game.Level.Props);
            yield return ClimbStage.Wait(3f);
            foreach (PropItem p in loose)
            {
                Assert.Less((p.transform.position - p.Home).magnitude, 0.25f, p.name + " does not stay where it was put");
            }
        }

        /// <summary>From the pavement through a door at a run, and over the pallet with the offers.</summary>
        private IEnumerator InOverTheDisplay(float x)
        {
            yield return stage.Stand(x, 0f, -2f, stage.Way(0f, 1f));
            Ape.ExternalMove = stage.Way(0f, 1f);
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Vault, 3f);
            Assert.AreEqual(TraverseOffer.Vault, Ape.Offer, "Nothing to jump over: " + stage.Where);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Vault, 0.3f);
            Assert.AreEqual(ApeState.Vault, Ape.State, stage.Where);
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 2f);
            Assert.Greater(stage.Here.z, 5.4f, "Behind the display: " + stage.Where);
        }

        private IEnumerator FromTheEast()
        {
            float began = Time.time;
            yield return InOverTheDisplay(9.6f);
            yield return stage.Go(7.4f, 8f, 3f, 0.25f);
            yield return stage.Climb(stage.Way(-1f, 0f), ShelfTop, 5f);
            yield return stage.Go(3.7f, 8f, 3f);
            yield return stage.Take(stage.Way(-1f, 0f), "MarketCrossbar_2");
            yield return stage.Leap(stage.Way(-1f, 0f), 0.35f);
            yield return stage.Land(-3.2f, 8f);
            Assert.Greater(stage.Here.y, ShelfTop, "On the next racks: " + stage.Where);
            Assert.Less(stage.Here.x, -1.3f, stage.Where);
            yield return stage.Go(-4.8f, 8f, 3f);
            yield return OntoTheUpperFloor();
            yield return stage.Go(-7.4f, 14.4f, 5f);
            yield return stage.Go(-0.8f, 14.45f, 4f);
            Assert.Less(stage.Here.y, 0.3f, "Down the stairs: " + stage.Where);
            Debug.Log("[Market] east door, racks, bar, racks, upper floor, stairs: " + (Time.time - began).ToString("0.0") + " s");
        }

        /// <summary>From the last rack a jump at the railing of the upper floor, and over it.</summary>
        private IEnumerator OntoTheUpperFloor()
        {
            Vector3 way = stage.Way(-1f, 0f);
            Ape.ExternalMove = way;
            yield return ClimbStage.Wait(0.08f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Air && Ape.Offer == TraverseOffer.Climb || Ape.State == ApeState.Climb, 1f);
            if (Ape.State != ApeState.Climb)
            {
                Ape.PressTraverse();
            }
            yield return ClimbStage.Until(() => Ape.State == ApeState.Climb || Ape.State == ApeState.Mantle, 0.6f);
            yield return ClimbStage.Up(Ape, () => Ape.State == ApeState.Ground, 5f);
            Ape.ExternalMove = way;
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground && stage.Here.x < -7f, 3f);
            Ape.ExternalMove = Vector3.zero;
            Assert.AreEqual(3.8f, stage.Here.y, 0.2f, "On the upper floor: " + stage.Where);
        }

        private IEnumerator FromTheWest()
        {
            float began = Time.time;
            yield return InOverTheDisplay(-9.6f);
            yield return stage.Go(-5.9f, 8f, 3f, 0.25f);
            yield return stage.Climb(stage.Way(1f, 0f), ShelfTop, 5f);
            yield return stage.Go(-2.2f, 8f, 3f);
            yield return stage.Take(stage.Way(1f, 0f), "MarketCrossbar_2");
            yield return stage.Leap(stage.Way(1f, 0f), 0.3f);
            yield return stage.Holds("MarketCrossbar_1");           // from bar to bar over the produce, and from there back onto the racks
            yield return stage.Leap(stage.Way(0f, 1f), -0.5f);
            yield return stage.Land(5.4f, 8f);
            Assert.Greater(stage.Here.y, ShelfTop, "On the next racks: " + stage.Where);
            Assert.Greater(stage.Here.x, 2.8f, stage.Where);
            yield return stage.Go(8.2f, 9.6f, 4f);
            yield return stage.Go(8.2f, 5.9f, 4f);
            yield return stage.Go(8.35f, 3f, 4f);
            yield return stage.Go(9.9f, 1.8f, 4f);
            yield return stage.Go(9.9f, -2f, 4f);
            Debug.Log("[Market] west door, racks, bar, racks, floor, east door: " + (Time.time - began).ToString("0.0") + " s");
        }

        private static float Reaches(Light bulb, Vector3 at)
        {
            Vector3 to = at - bulb.transform.position;
            bool isOutside = to.magnitude > bulb.range || bulb.type == LightType.Spot && Vector3.Angle(bulb.transform.forward, to) > bulb.spotAngle * 0.5f;
            return isOutside ? 0f : bulb.intensity * Mathf.Pow(1f - Mathf.Pow(to.magnitude / bulb.range, 4f), 2f) / to.sqrMagnitude;
        }

        private PropItem Loose(string name) => stage.Market.Find("Loose/" + name).GetComponent<PropItem>();

        private void Block(float x, float z, float width)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Stack";
            box.transform.SetPositionAndRotation(stage.At(x, 1f, z), stage.Market.rotation);
            box.transform.localScale = new Vector3(1.2f, 2f, width);
            box.transform.SetParent(stage.Market);
            Physics.SyncTransforms();
        }
    }
}
