using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>The home in the save: older saves keep everything, IDs nobody knows survive, and nothing is half bought.</summary>
    public class HomeSaveTests
    {
        private const string Cap = "head.harbor_cap", Hook = "home.tool_rack.hook_test";

        private readonly List<Object> made = new List<Object>();
        private string folder;
        private ProfileStore store;
        private HomeUpgrade rack, ramp;
        private HomeSpot corner;
        private HomeGear blower, toolbox;
        private HomeKeeper keeper;

        /// <summary>Nothing is on its way to the disk any more when a test looks at the file.</summary>
        private string Main
        {
            get
            {
                ProfileStore.FinishWriting();
                return Path.Combine(folder, "profile.json");
            }
        }

        [SetUp]
        public void Make()
        {
            folder = Path.Combine(Application.temporaryCachePath, "HomeSaveTests", System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            rack = Asset<HomeUpgrade>("home.tool_rack");
            Set(rack, "price", p => p.intValue = 60);
            ramp = Asset<HomeUpgrade>("home.cart_ramp");
            Set(ramp, "price", p => p.intValue = 100);
            corner = Asset<HomeSpot>("home.corner");
            Set(corner, "variants", list =>
            {
                list.arraySize = 3;
                for (int i = 0; i < 3; i++)
                {
                    list.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue = "corner." + i;
                }
            });
            blower = Asset<HomeGear>("gear.leaf_blower");
            toolbox = Asset<HomeGear>("gear.toolbox");
            HomeCatalog catalog = Asset<HomeCatalog>(null);
            Fill(catalog, "upgrades", rack, ramp);
            Fill(catalog, "spots", corner);
            Fill(catalog, "gear", blower, toolbox);
            store = Open();
            keeper = new HomeKeeper(catalog, () => store);
        }

        [TearDown]
        public void Remove()
        {
            made.ForEach(Object.DestroyImmediate);
            made.Clear();
            ProfileStore.FinishWriting();
            Directory.Delete(folder, true);
        }

        [Test]
        public void ASaveOfVersion1KeepsEverythingAndGetsAnEmptyHome()
        {
            File.WriteAllText(Main, "{\"version\": 1, \"owned\": [\"" + Cap + "\"], \"equipped\": [{\"slot\": \"Head\", \"item\": \"" + Cap + "\"}]}");
            PlayerProfile old = Open().Current;
            CollectionAssert.AreEqual(new[] { Cap }, old.owned);
            Assert.AreEqual(Cap, old.WornAt(CosmeticSlot.Head));
            Assert.AreEqual(0, old.coins);
            IsEmptyHome(old);
        }

        [Test]
        public void ASaveOfVersion2KeepsEverythingAndGetsAnEmptyHome()
        {
            File.WriteAllText(Main, "{\"version\": 2, \"owned\": [\"" + Cap + "\", \"back.unknown\"], \"equipped\": [{\"slot\": \"Head\", \"item\": \"" + Cap + "\"}, {\"slot\": \"Tail\", \"item\": \"x\"}], \"coins\": 123}");
            PlayerProfile old = Open().Current;
            CollectionAssert.AreEqual(new[] { Cap, "back.unknown" }, old.owned);
            Assert.AreEqual(Cap, old.WornAt(CosmeticSlot.Head));
            Assert.AreEqual("Tail", old.equipped[1].slot);
            Assert.AreEqual(123, old.coins);
            IsEmptyHome(old);
        }

        [Test]
        public void ANewSaveHasRoomForCountersPointsAndABackpack()
        {
            IsEmptyHome(store.Current);
            store.Commit(p =>
            {
                p.counters.Add(new ProfileCounter { id = "stunts", count = 4 });
                p.unlockPoints = 2;
                p.backpackSlots = 3;
            });
            store.Commit(p => p.AddCoins(1));       // goes through a copy
            PlayerProfile again = Open().Current;
            Assert.AreEqual("stunts", again.counters.Single().id);
            Assert.AreEqual(4, again.counters.Single().count);
            Assert.AreEqual(2, again.unlockPoints);
            Assert.AreEqual(3, again.backpackSlots);
        }

        [Test]
        public void ADamagedHomeIsTidiedAndNothingElseIsLost()
        {
            File.WriteAllText(Main, "{\"version\": 3, \"owned\": [\"" + Cap + "\"], \"coins\": 9, \"home\": {\"upgrades\": [\"home.tool_rack\", \"\", \"home.tool_rack\"], \"variants\": [{\"place\": \"\", \"item\": \"a\"}, {\"place\": \"home.corner\", \"item\": \"corner.1\"}]}, \"backpackSlots\": -2}");
            store = Open();
            CollectionAssert.AreEqual(new[] { "home.tool_rack" }, store.Current.home.upgrades);
            Assert.AreEqual("corner.1", HomeKeeper.VariantOf(store.Current.home, corner).Id);
            Assert.IsEmpty(store.Current.home.stored);
            Assert.AreEqual(0, store.Current.backpackSlots);
            Assert.AreEqual(9, store.Current.coins);
        }

        [Test]
        public void IdsOfALaterVersionAreIgnoredAndKept()
        {
            store.Commit(p =>
            {
                p.home.upgrades.Add("home.hot_tub");
                p.home.variants.Add(new PlacedItem("home.corner", "corner.gold"));
                p.home.variants.Add(new PlacedItem("home.moon", "full"));
                p.home.stored.Add(new PlacedItem(Hook, "gear.jetpack"));
            });
            Assert.AreEqual("corner.0", HomeKeeper.VariantOf(keeper.Save, corner).Id);
            Assert.IsNull(keeper.GearOn(keeper.Save, Hook));
            Assert.AreEqual(HomeResult.Done, keeper.Choose(corner, corner.Variants[2]));
            Assert.AreEqual(HomeResult.Done, keeper.Choose(corner, corner.Variants[1]));
            Assert.AreEqual(HomeResult.Done, keeper.Hang(Hook, blower));
            Assert.AreEqual(HomeResult.Done, keeper.Hang(Hook, null));
            HomeSave again = Open().Current.home;
            Assert.IsTrue(again.Has("home.hot_tub"));
            Assert.AreEqual("corner.1", HomeKeeper.VariantOf(again, corner).Id);
            CollectionAssert.AreEquivalent(new[] { "corner.gold", "full", "corner.1" }, again.variants.Select(v => v.item));
            CollectionAssert.AreEqual(new[] { "gear.jetpack" }, again.stored.Select(s => s.item));
        }

        [Test]
        public void AnUpgradeIsPaidOnceAndIsThereTheNextTime()
        {
            store.Commit(p => p.AddCoins(100));
            Assert.AreEqual(HomeResult.Done, keeper.Buy(rack));
            Assert.AreEqual(40, keeper.Coins);
            Assert.AreEqual(HomeResult.Already, keeper.Buy(rack));
            Assert.AreEqual(HomeResult.TooFewCoins, keeper.Buy(ramp));
            Assert.AreEqual(40, keeper.Coins);
            store = Open();
            Assert.IsTrue(keeper.Save.Has(rack.Id));
            Assert.IsFalse(keeper.Save.Has(ramp.Id));
            Assert.AreEqual(40, keeper.Coins);
        }

        [Test]
        public void AFailedWriteTakesNoCoinsAndCanBeTriedAgain()
        {
            store.Commit(p => p.AddCoins(100));
            using (new FileStream(Main + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
            {
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                Assert.AreEqual(HomeResult.NotSaved, keeper.Buy(rack));
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                Assert.AreEqual(HomeResult.NotSaved, keeper.Hang(Hook, blower));
            }
            Assert.AreEqual(100, keeper.Coins);
            Assert.IsFalse(keeper.Save.Has(rack.Id));
            Assert.IsNull(keeper.GearOn(keeper.Save, Hook));
            Assert.AreEqual(HomeResult.Done, keeper.Buy(rack));
        }

        [Test]
        public void VariantAndEquipmentAreThereTheNextTime()
        {
            Assert.AreEqual(HomeResult.Already, keeper.Choose(corner, corner.Variants[0]), "The first one is there from the start");
            keeper.Choose(corner, corner.Variants[2]);
            keeper.Hang(Hook, blower);
            keeper.Hang(Hook + "2", toolbox);
            store = Open();
            Assert.AreEqual("corner.2", HomeKeeper.VariantOf(keeper.Save, corner).Id);
            Assert.AreEqual(blower, keeper.GearOn(keeper.Save, Hook));
            keeper.Hang(Hook, null);
            store = Open();
            Assert.IsNull(keeper.GearOn(keeper.Save, Hook));
            Assert.AreEqual(toolbox, keeper.GearOn(keeper.Save, Hook + "2"));
        }

        [Test]
        public void TheCheckFindsTwiceTheSameIdAndOneTooLongForCoop()
        {
            HomeCatalog catalog = Asset<HomeCatalog>(null);
            HomeUpgrade tooLong = Asset<HomeUpgrade>("home.a_name_that_is_far_too_long_for_it");
            Fill(catalog, "upgrades", rack, rack, tooLong);
            List<Finding> found = new List<Finding>();
            HomeChecks.CheckAssets(new List<ScriptableObject> { catalog, rack, tooLong }, found);
            Assert.AreEqual(2, found.Count);
        }

        private static void IsEmptyHome(PlayerProfile profile)
        {
            Assert.AreEqual(PlayerProfile.CurrentVersion, profile.version);
            Assert.IsEmpty(profile.home.upgrades);
            Assert.IsEmpty(profile.home.variants);
            Assert.IsEmpty(profile.home.stored);
            Assert.IsEmpty(profile.counters);
            Assert.AreEqual(0, profile.unlockPoints);
            Assert.AreEqual(0, profile.backpackSlots);
        }

        private ProfileStore Open()
        {
            ProfileStore opened = new ProfileStore(folder);
            opened.Load();
            return opened;
        }

        private T Asset<T>(string id) where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            made.Add(asset);
            if (id != null)
            {
                Set(asset, "id", p => p.stringValue = id);
            }
            return asset;
        }

        private static void Set(Object on, string field, System.Action<SerializedProperty> how)
        {
            SerializedObject data = new SerializedObject(on);
            how(data.FindProperty(field));
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Fill(Object on, string field, params Object[] with) => Set(on, field, list =>
        {
            list.arraySize = with.Length;
            for (int i = 0; i < with.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = with[i];
            }
        });
    }
}
