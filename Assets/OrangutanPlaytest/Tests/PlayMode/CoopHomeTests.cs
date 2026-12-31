using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Orangutan.Playtest.Tests
{
    /// <summary>
    /// The treehouse in a shared town. One process holds one town, so this is the window of the host; what the guest does with the
    /// lines is asked for here, and showing them without touching the own save is in HomeTests.
    /// </summary>
    public sealed class CoopHomeTests : CoopTownFixture
    {
        private static TreehouseHome Home => TreehouseHome.Placed;

        [UnityTest]
        public IEnumerator TheHostTellsWhatIsBuiltChosenAndStoredAndNothingElse()
        {
            yield return OpenTown();
            if (Home == null)       // until it is placed in the town
            {
                GameObject made = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Games/OrangutanSandbox/Prefabs/Locations/Treehouse/TreehouseHome.prefab"), Town.Level.transform);
                made.transform.position = Town.Level.transform.Find("TreehouseLine").position;
            }
            CoopHome shared = Object.FindAnyObjectByType<CoopHome>();
            Assert.IsTrue(shared != null && shared.IsSpawned, "It is not part of the shared town");
            yield return WaitFor(() => shared.Told.variants.Count > 0);
            CollectionAssert.IsEmpty(shared.Told.upgrades);
            HomeUpgrade rack = Home.Catalog.Upgrades[0];
            HomeSpot corner = Home.Catalog.Spots[1];
            Town.Cosmetics.Store.Commit(p =>
            {
                p.AddCoins(rack.Price);
                p.home.Add("home.from_a_later_version");
            });
            Home.Preview(Home.Spots[1], corner.Variants[2]);
            yield return null;
            Assert.AreEqual(corner.Variants[0], HomeKeeper.VariantOf(shared.Told, corner), "Something was told that is only tried out");
            Assert.AreEqual(HomeResult.Done, Home.Keeper.Hang(Home.Hooks[1].Id, Home.Hooks[1].Gear));
            Assert.AreEqual(HomeResult.Done, Home.Buy(rack));
            Assert.AreEqual(HomeResult.Done, Home.Choose(corner, corner.Variants[1]));
            yield return null;
            yield return null;
            HomeSave told = shared.Told;
            CollectionAssert.AreEqual(new[] { rack.Id }, told.upgrades);
            Assert.AreEqual(corner.Variants[1], HomeKeeper.VariantOf(told, corner));
            Assert.AreEqual(Home.Hooks[1].Gear, Home.Keeper.GearOn(told, Home.Hooks[1].Id));
            Assert.IsFalse(Home.IsVisit, "The host is at home");
        }

        [Test]
        public void EveryIdOfTheHomeFitsIntoALine()
        {
            HomeCatalog catalog = AssetDatabase.LoadAssetAtPath<HomeCatalog>("Assets/Games/OrangutanSandbox/Config/Home/HomeCatalog.asset");
            List<HomeLine> lines = catalog.Spots.SelectMany(s => s.Variants.Select(v => new HomeLine { Place = s.Id, Item = v.Id })).ToList();
            lines.AddRange(catalog.Upgrades.Select(u => new HomeLine { Item = u.Id }));
            HomeSave read = CoopHome.Read(lines);
            CollectionAssert.AreEqual(catalog.Upgrades.Select(u => u.Id), read.upgrades);
            CollectionAssert.AreEqual(catalog.Spots.SelectMany(s => s.Variants).Select(v => v.Id), read.variants.Select(v => v.item));
        }
    }
}
