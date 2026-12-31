using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>The save of what is owned and worn: nothing gets lost when writing fails, the file is broken, old, newer or locked.</summary>
    public class ProfileStoreTests
    {
        private const string Cap = "head.harbor_cap";
        private const string Other = "head.from_a_later_version";

        private string folder;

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
        public void MakeFolder()
        {
            folder = Path.Combine(Application.temporaryCachePath, "ProfileStoreTests", System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void RemoveFolder()
        {
            ProfileStore.FinishWriting();
            Directory.Delete(folder, true);
        }

        [Test]
        public void ANewProfileIsEmptyAndWritesNothing()
        {
            ProfileStore store = Open();
            Assert.IsEmpty(store.Current.owned);
            Assert.IsNull(store.Current.WornAt(CosmeticSlot.Head));
            Assert.IsFalse(File.Exists(Main));
        }

        [Test]
        public void WhatIsCommittedIsThereTheNextTime()
        {
            ProfileStore store = Open();
            Assert.IsTrue(store.Commit(p => p.Add(Cap)));
            Assert.IsTrue(store.Commit(p => p.Wear(CosmeticSlot.Head, Cap)));
            PlayerProfile again = Open().Current;
            CollectionAssert.AreEqual(new[] { Cap }, again.owned);
            Assert.AreEqual(Cap, again.WornAt(CosmeticSlot.Head));
            Assert.AreEqual(PlayerProfile.CurrentVersion, again.version);
            Assert.IsFalse(File.Exists(Main + ".tmp"), "The new file was left behind");
        }

        [Test]
        public void APlaceLeftBareOnPurposeIsNotTheSameAsOneNeverChosen()
        {
            Open().Commit(p => p.Wear(CosmeticSlot.Eyes, PlayerProfile.Nothing));
            PlayerProfile again = Open().Current;
            Assert.AreEqual(PlayerProfile.Nothing, again.WornAt(CosmeticSlot.Eyes));
            Assert.IsNull(again.WornAt(CosmeticSlot.Back));
        }

        [Test]
        public void AFileThatIsHeldForAMomentDoesNotStopSaving()
        {
            ProfileStore store = Open();
            store.Commit(p => p.Add(Cap));
            FileStream held = new FileStream(Main + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None);
            System.Threading.Tasks.Task.Delay(20).ContinueWith(_ => held.Dispose());
            Assert.IsTrue(store.Commit(p => p.Add(Other)));
            CollectionAssert.AreEqual(new[] { Cap, Other }, Open().Current.owned);
        }

        [Test]
        public void AddingTwiceOwnsItOnce()
        {
            ProfileStore store = Open();
            store.Commit(p => p.Add(Cap));
            store.Commit(p => p.Add(Cap));
            Assert.AreEqual(1, Open().Current.owned.Count);
        }

        [Test]
        public void AFailedSaveChangesNothingAndCanBeTriedAgain()
        {
            ProfileStore store = Open();
            store.Commit(p => p.Add(Cap));
            string before = File.ReadAllText(Main);
            using (new FileStream(Main + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
            {
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                Assert.IsFalse(store.Commit(p => p.Wear(CosmeticSlot.Head, Cap)));
            }
            Assert.IsNull(store.Current.WornAt(CosmeticSlot.Head), "It shows something that is not saved");
            Assert.AreEqual(before, File.ReadAllText(Main));
            Assert.IsTrue(store.Commit(p => p.Wear(CosmeticSlot.Head, Cap)));
            Assert.AreEqual(Cap, Open().Current.WornAt(CosmeticSlot.Head));
        }

        [Test]
        public void ManyChangesInARowAreAllOnTheDisk()
        {
            ProfileStore store = Open();
            for (int i = 0; i < 200; i++)
            {
                Assert.IsTrue(store.Commit(p => p.AddCoins(1)));
            }
            Assert.AreEqual(200, store.Current.coins);
            Assert.AreEqual(200, Open().Current.coins);
            Assert.IsFalse(File.Exists(Main + ".tmp"), "The new file was left behind");
        }

        /// <summary>The new file could be opened, and then the old one cannot be replaced: that shows only beside the game.</summary>
        [Test]
        public void WhenTheDiskFailsLaterTheChangeStaysAndIsTriedAgain()
        {
            ProfileStore store = Open();
            store.Commit(p => p.Add(Cap));
            using (new FileStream(Main, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                Assert.IsTrue(store.Commit(p => p.AddCoins(30)));
                ProfileStore.FinishWriting();
                Assert.IsTrue(store.IsBehind);
                Assert.AreEqual(30, store.Current.coins);
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                Assert.IsFalse(store.Commit(p => p.Add(Other)), "One more change that is not safe");
                Assert.IsFalse(store.Commit(p => p.Add(Other), false));
                Assert.IsFalse(store.Current.Owns(Other));
            }
            store.TryAgain();
            ProfileStore.FinishWriting();
            Assert.IsFalse(store.IsBehind);
            Assert.IsTrue(store.Commit(p => p.Add(Other)));
            PlayerProfile again = Open().Current;
            CollectionAssert.AreEqual(new[] { Cap, Other }, again.owned);
            Assert.AreEqual(30, again.coins);
        }

        [Test]
        public void TakenCoinsAreKeptForEachTrail()
        {
            ProfileStore store = Open();
            store.Commit(p =>
            {
                p.MarkCoin("cafe.wall", 0, true);
                p.MarkCoin("cafe.wall", 4, true);
                p.MarkCoin("golf.beam", 1, true);
            });
            store.Commit(p => p.MarkCoin("golf.beam", 1, false));
            PlayerProfile again = Open().Current;
            Assert.IsTrue(again.HasTaken("cafe.wall", 0));
            Assert.IsFalse(again.HasTaken("cafe.wall", 1));
            Assert.IsTrue(again.HasTaken("cafe.wall", 4));
            Assert.AreEqual(1, again.loose.Count, "A trail that is whole again needs no line");
        }

        [TestCase("")]
        [TestCase("this is not a save")]
        [TestCase("{\"version\": 1, \"owned\": [\"head.har")]
        public void ABrokenSaveIsSetAsideAndTheBackupIsUsed(string broken)
        {
            ProfileStore store = Open();
            store.Commit(p => p.Add(Cap));
            store.Commit(p => p.Wear(CosmeticSlot.Head, Cap));
            File.WriteAllText(Main, broken);
            LogAssert.Expect(LogType.Warning, new Regex("backup is used"));
            store = Open();
            Assert.IsTrue(store.Current.Owns(Cap), "The backup has the cap");
            Assert.AreEqual(broken, File.ReadAllText(Main + ".broken"));
            Assert.IsTrue(store.Commit(p => p.Wear(CosmeticSlot.Head, Cap)));
            Assert.AreEqual(Cap, Open().Current.WornAt(CosmeticSlot.Head));
        }

        [Test]
        public void ABrokenSaveWithoutABackupStartsNew()
        {
            File.WriteAllText(Main, "{");
            ProfileStore store = Open();
            Assert.IsEmpty(store.Current.owned);
            Assert.IsTrue(File.Exists(Main + ".broken"));
            Assert.IsTrue(store.Commit(p => p.Add(Cap)));
            Assert.IsTrue(Open().Current.Owns(Cap));
        }

        [Test]
        public void AnOldSaveWithoutPlacesWearsNothing()
        {
            File.WriteAllText(Main, "{\"owned\": [\"" + Cap + "\", \"" + Cap + "\", \"\"]}");
            PlayerProfile old = Open().Current;
            CollectionAssert.AreEqual(new[] { Cap }, old.owned);
            Assert.IsNull(old.WornAt(CosmeticSlot.Head));
            Assert.AreEqual(PlayerProfile.CurrentVersion, old.version);
        }

        [Test]
        public void ASaveOfVersion3HasFoundNothingYetAndKeepsWhatIsFoundThen()
        {
            File.WriteAllText(Main, "{\"version\": 3, \"owned\": [\"" + Cap + "\"], \"coins\": 12}");
            ProfileStore store = Open();
            Assert.AreEqual(12, store.Current.coins);
            Assert.IsEmpty(store.Current.found);
            Assert.IsEmpty(store.Current.loose);
            Assert.IsTrue(store.Commit(p => p.AddFound("docks.west.end")));
            store.Commit(p => p.AddFound("docks.west.end"));
            CollectionAssert.AreEqual(new[] { "docks.west.end" }, Open().Current.found);
        }

        [Test]
        public void ThingsOfALaterVersionSurvive()
        {
            string later = "{\"version\": 7, \"owned\": [\"" + Other + "\"], \"equipped\": [{\"slot\": \"Tail\", \"item\": \"" + Other + "\"}], \"stickers\": [1, 2]}";
            File.WriteAllText(Main, later);
            ProfileStore store = Open();
            Assert.IsTrue(store.Commit(p => p.Add(Cap)));
            Assert.AreEqual(later, File.ReadAllText(Main + ".newer"), "What only the later version knows was thrown away");
            PlayerProfile now = Open().Current;
            CollectionAssert.AreEquivalent(new[] { Other, Cap }, now.owned);
            Assert.AreEqual("Tail", now.equipped[0].slot);
        }

        [Test]
        public void ASaveThatCannotBeReadIsNeverWrittenOver()
        {
            Open().Commit(p => p.Add(Cap));
            ProfileStore store;
            using (new FileStream(Main, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                LogAssert.Expect(LogType.Warning, new Regex("cannot be read"));
                store = Open();
                LogAssert.Expect(LogType.Warning, new Regex("cannot be read"));
                Assert.IsFalse(store.Commit(p => p.Wear(CosmeticSlot.Head, Cap)));
            }
            Assert.IsTrue(store.Commit(p => p.Wear(CosmeticSlot.Head, Cap)), "It is free again");
            Assert.IsTrue(Open().Current.Owns(Cap));
        }

        [Test]
        public void TwoPlayersHaveTheirOwn()
        {
            ProfileStore first = new ProfileStore(Path.Combine(folder, "1")), second = new ProfileStore(Path.Combine(folder, "2"));
            first.Load();
            second.Load();
            first.Commit(p => p.Add(Cap));
            Assert.IsFalse(second.Current.Owns(Cap));
            second.Load();
            Assert.IsFalse(second.Current.Owns(Cap));
        }

        private ProfileStore Open()
        {
            ProfileStore store = new ProfileStore(folder);
            store.Load();
            return store;
        }
    }
}
