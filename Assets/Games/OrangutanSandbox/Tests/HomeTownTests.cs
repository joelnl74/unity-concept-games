using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The home where it stands in the town, among the things of others that want the same key. The home itself is played in HomeTests.</summary>
    public class HomeTownTests
    {
        private const float Around = 18f;           // from the trunk to the farthest thing that belongs to the treehouse, m
        private const float ArmsLength = 0.8f;      // what is put down lands this far in front of the feet, m
        private const float Step = 0.1f;            // between two places that are tried, m
        private const float Beside = 0.35f;         // a point on the way counts as reached from here, m
        private const float LegSeconds = 12f;

        private CosmeticStage stage;

        private SandboxGame Game => stage.Game;
        private OrangutanController Ape => stage.Ape;
        private TreehouseHome Home => TreehouseHome.Placed;
        private DeliveryObjective Bench => CosmeticObjective.Placed.OfType<DeliveryObjective>().Single(o => o.Item.Id == "back.trail_pack");
        /// <summary>Round the foot of the stairs, which is between the board and the workbench.</summary>
        private Vector3 Yard => Home.transform.TransformPoint(-7.4f, -4.2f, -8.6f);
        private StandingArea BoardArea => Home.transform.Find("Board").GetComponentInChildren<StandingArea>();

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new CosmeticStage();
            yield return stage.Open();
            Time.captureFramerate = 60;
            Ape.ExternalInput = true;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            stage.Close();
            yield return null;
        }

        /// <summary>Wherever he stands, the key can only mean one of them. With everything built.</summary>
        [UnityTest]
        public IEnumerator NoTwoAreasOfTheInteractKeyOverlap()
        {
            foreach (HomeUpgrade upgrade in Home.Catalog.Upgrades)
            {
                Assert.IsTrue(Game.Wallet.Add(upgrade.Price));
                Assert.AreEqual(HomeResult.Done, Home.Buy(upgrade));
            }
            yield return null;
            List<(string name, Vector3 at, System.Func<Vector3, bool> holds)> areas = Areas();
            Debug.Log("[Home] " + string.Join(", ", areas.Select(a => a.name + " " + a.at.ToString("0.0"))));
            Assert.GreaterOrEqual(areas.Count, 3, "The board, the rack and the workbench at least");
            List<string> shared = new List<string>();
            for (int a = 0; a < areas.Count; a++)
            {
                for (int b = a + 1; b < areas.Count; b++)
                {
                    int both = Shared(areas[a].holds, areas[b].holds, areas[a].at, out Vector3 where);
                    if (both > 0)
                    {
                        shared.Add(areas[a].name + " and " + areas[b].name + " share " + (both * Step * Step).ToString("0.00") + " m2, one place is " + where.ToString("0.0"));
                    }
                }
            }
            Assert.IsEmpty(shared, string.Join("\n", shared));
        }

        /// <summary>Nothing of the town stands where he reads the board or in front of the rack.</summary>
        [UnityTest]
        public IEnumerator BoardAndRackAreFreeInFront()
        {
            Assert.IsTrue(Game.Wallet.Add(Home.Catalog.Upgrades[0].Price));
            Assert.AreEqual(HomeResult.Done, Home.Buy(Home.Catalog.Upgrades[0]));
            yield return new WaitForFixedUpdate();
            foreach (StandingArea area in Home.GetComponentsInChildren<StandingArea>())
            {
                Transform own = area.transform;
                Collider[] there = Physics.OverlapBox(own.TransformPoint(new Vector3(0f, 1.2f, -0.75f)), new Vector3(1f, 0.7f, 0.7f), own.rotation, Layers.World, QueryTriggerInteraction.Ignore);
                CollectionAssert.IsEmpty(there.Where(c => !c.transform.IsChildOf(own.parent)).Select(c => c.name), own.parent.name);
            }
        }

        /// <summary>From the roof of the Outfitter into the hand, on foot past the board, which can be read on the way, to the workbench, and there it is earned.</summary>
        [UnityTest]
        public IEnumerator TheToolboxIsCarriedPastTheBoardAndEarnsThePack()
        {
            PropItem box = Game.Level.Props.Single(p => p.Type == "Toolbox" && !p.IsShopStock);
            yield return stage.StandAt(box.transform.position + new Vector3(0f, 0.1f, -1.1f), 0f);
            Ape.PressInteract();
            Assert.AreSame(box, Ape.Carried);
            Transform board = BoardArea.transform, bench = Bench.transform;
            Vector3 read = board.TransformPoint(0f, 0f, -0.7f), front = bench.position + bench.forward * 1.6f;
            Ape.Teleport(board.TransformPoint(0f, 0.3f, -4f));
            yield return StyleCapture.Wait(0.5f);
            yield return Walk(read);
            Assert.IsTrue(BoardArea.Holds(Ape.transform.position));
            Assert.AreEqual(HomeUse.Plan, Game.HomeOffer.Use, "So far from the workbench the board opens with the toolbox in the hand too");
            Ape.PressInteract();
            Assert.IsTrue(Home.Page.IsOpen);
            Home.Page.Close();
            yield return CosmeticStage.Settle(0.3f);
            Assert.AreSame(box, Ape.Carried);
            yield return Walk(Yard);
            yield return Walk(front);
            yield return Walk(front - bench.forward * 0.2f);
            Assert.IsFalse(BoardArea.Holds(Ape.transform.position), "The board begins at the workbench");
            StyleCapture.Shot("home_town_bench");
            DeliveryObjective quest = Bench;
            Assert.AreEqual(0, quest.Delivered, "Still in the hand");
            Ape.PressInteract();
            Assert.IsNull(Ape.Carried);
            Assert.IsFalse(Home.Page.IsOpen);
            yield return InputStage.Until(() => stage.Cosmetics.Owns(quest.Item), 6f);
            Assert.IsTrue(stage.Cosmetics.Owns(quest.Item), "The toolbox is at " + box.Centre + ", the bench wants it at " + quest.Zone);
            yield return InputStage.Until(() => Game.Menus.Screen == MenuScreen.Found, 3f);
            Game.Menus.Resume();
            yield return StyleCapture.Wait(0.5f);
            yield return Walk(front + bench.forward * 0.6f);
            yield return Walk(Yard);
            yield return Walk(read);
            Assert.AreEqual(HomeUse.Plan, Game.HomeOffer.Use);
            Ape.PressInteract();
            Assert.IsTrue(Home.Page.IsOpen, "The board stays shut");
        }

        // ------------------------------------------------------------------ helpers
        private List<(string, Vector3, System.Func<Vector3, bool>)> Areas()
        {
            List<(string, Vector3, System.Func<Vector3, bool>)> areas = new List<(string, Vector3, System.Func<Vector3, bool>)>();
            foreach (StandingArea area in Object.FindObjectsByType<StandingArea>().Where(a => IsNear(a.transform.position)))
            {
                areas.Add((area.transform.parent.name, area.transform.position, area.Holds));
            }
            foreach (DeliveryObjective place in CosmeticObjective.Placed.OfType<DeliveryObjective>().Where(o => IsNear(o.Zone)))
            {
                SerializedObject saved = new SerializedObject(place);
                Transform zone = (Transform)saved.FindProperty("zone").objectReferenceValue;
                Bounds box = new Bounds(Vector3.zero, saved.FindProperty("zoneSize").vector3Value);
                Vector3 floor = new Vector3(zone.position.x, place.transform.position.y, zone.position.z);
                areas.Add((place.name, floor, feet => IsAtBox(zone, box, feet)));
            }
            foreach (CosmeticPickup find in CosmeticPickup.Placed.Where(p => IsNear(p.Point)))
            {
                float range = stage.Cosmetics.Config.Range;
                areas.Add((find.PlacementId, find.transform.position, feet => (find.Point - feet - (Ape.Centre - Ape.transform.position)).magnitude < range));
            }
            foreach (ShopCounter counter in ShopCounter.Placed)
            {
                Assert.IsFalse(IsNear(counter.transform.position), counter.name + " has to be compared here too");
            }
            return areas;
        }

        private bool IsNear(Vector3 point) => Flat(point - Home.transform.position).magnitude < Around;

        /// <summary>From here something put down can land in the box.</summary>
        private static bool IsAtBox(Transform zone, Bounds box, Vector3 feet)
        {
            Vector3 local = Quaternion.Inverse(zone.rotation) * (feet - zone.position);
            bool isLevel = Mathf.Abs(local.y) < 1.5f;
            local.y = 0f;
            return isLevel && box.SqrDistance(local) < ArmsLength * ArmsLength;
        }

        /// <summary>How many of the places on the floor of the first belong to both.</summary>
        private static int Shared(System.Func<Vector3, bool> first, System.Func<Vector3, bool> second, Vector3 middle, out Vector3 where)
        {
            const float Reach = 4f;
            int both = 0;
            where = default;
            for (float x = -Reach; x <= Reach; x += Step)
            {
                for (float z = -Reach; z <= Reach; z += Step)
                {
                    Vector3 feet = middle + new Vector3(x, 0f, z);
                    if (first(feet) && second(feet))
                    {
                        both++;
                        where = feet;
                    }
                }
            }
            return both;
        }

        private IEnumerator Walk(Vector3 to)
        {
            for (float end = Time.time + LegSeconds; Flat(to - Ape.transform.position).magnitude > Beside && Time.time < end;)
            {
                Vector3 way = Flat(to - Ape.transform.position);
                Ape.ExternalMove = way.normalized * Mathf.Clamp(way.magnitude, 0.35f, 0.6f);
                yield return null;
            }
            Ape.ExternalMove = Vector3.zero;
            Assert.LessOrEqual(Flat(to - Ape.transform.position).magnitude, Beside, "He is stuck at " + Ape.transform.position + " on the way to " + to);
            yield return StyleCapture.Wait(0.5f);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
