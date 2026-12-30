using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Collections;
using UnityEditor;

namespace Orangutan.Playtest.Tests
{
    // When a window counts as gone, and what may be said about clothes. Nothing here needs a network.
    public sealed class PartnerWatchTests
    {
        private const float Frame = 1f / 60f;
        private const float Late = 2.5f, Gone = 8f, Loading = 60f;

        private static PartnerWatch InTheTown()
        {
            var watch = new PartnerWatch(Late, Gone, Loading);
            watch.Begin();
            watch.Hear(PlayerPhase.Town);
            return watch;
        }

        private static void Wait(PartnerWatch watch, float seconds, PlayerPhase own = PlayerPhase.Town)
        {
            for (float passed = 0f; passed < seconds; passed += Frame)
            {
                watch.Tick(Frame, own);
            }
        }

        [Test]
        public void ASilentPartnerIsFirstLateAndThenGone()
        {
            var watch = InTheTown();
            Wait(watch, Late - 0.2f);
            Assert.IsFalse(watch.IsLate);
            Wait(watch, 0.4f);
            Assert.IsTrue(watch.IsLate);
            Assert.IsFalse(watch.IsGone);
            Wait(watch, Gone - Late);
            Assert.IsTrue(watch.IsGone);
        }

        [Test]
        public void ASignOfLifeStartsTheWaitingAnew()
        {
            var watch = InTheTown();
            Wait(watch, Gone - 0.5f);
            watch.Hear(PlayerPhase.Town);
            Assert.IsFalse(watch.IsLate);
            Wait(watch, Late - 0.2f);
            Assert.IsFalse(watch.IsLate || watch.IsGone);
        }

        [Test]
        public void WhoLoadsMayBeSilentForLong()
        {
            var theirs = InTheTown();
            theirs.Hear(PlayerPhase.Loading);
            Wait(theirs, Loading - 1f);
            Assert.IsFalse(theirs.IsLate || theirs.IsGone, "the other one loads");
            Wait(theirs, 2f);
            Assert.IsTrue(theirs.IsGone, "but not for ever");

            var own = InTheTown();
            Wait(own, Loading - 1f, PlayerPhase.Loading);
            Assert.IsFalse(own.IsLate || own.IsGone, "this window loads");

            var apart = InTheTown();
            apart.Hear(PlayerPhase.Room);
            Wait(apart, Loading - 1f);
            Assert.IsFalse(apart.IsLate || apart.IsGone, "the other one is about to load");
        }

        [Test]
        public void ATimeInWhichThisWindowStoodStillDoesNotCount()
        {
            var watch = InTheTown();
            watch.Tick(30f, PlayerPhase.Town);
            Assert.IsFalse(watch.IsLate || watch.IsGone);
        }

        [Test]
        public void ASilentPlaceMayBeTakenByWhoeverKnocks()
        {
            var watch = new PartnerWatch(Late, Gone, Loading);
            Assert.IsFalse(watch.MayBeReplaced, "nobody is there");
            watch.Begin();
            Wait(watch, Late + 1f);
            Assert.IsFalse(watch.MayBeReplaced, "they may still load");
            Wait(watch, Gone);
            Assert.IsTrue(watch.MayBeReplaced);
            watch.Hear(PlayerPhase.Town);
            Assert.IsFalse(watch.MayBeReplaced);
            Wait(watch, Late + 0.2f);
            Assert.IsTrue(watch.MayBeReplaced);
            watch.End();
            Assert.IsFalse(watch.MayBeReplaced || watch.IsLate);
        }

        [Test]
        public void TheSavedLimitsAreSafe()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:CoopConfig"))
            {
                var config = AssetDatabase.LoadAssetAtPath<CoopConfig>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.Greater(config.LateAfter, config.SignInterval * 3f, "one or two lost signs are nothing");
                Assert.Greater(config.GoneAfter, config.LateAfter * 2f);
                Assert.GreaterOrEqual(config.LoadingLimit, 30f);
            }
        }

        [Test]
        public void EveryItemToWearCanBeNamedInAnOutfit()
        {
            int seen = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:CosmeticDefinition"))
            {
                var item = AssetDatabase.LoadAssetAtPath<CosmeticDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var outfit = new Outfit();
                Assert.IsFalse(outfit.IsKnown);
                outfit[item.Slot] = new FixedString32Bytes(item.Id);
                Assert.IsTrue(outfit.IsKnown);
                Assert.AreEqual(item.Id, outfit[item.Slot].ToString(), item.name);
                Assert.IsFalse(outfit.Equals(new Outfit()));
                seen++;
            }
            Assert.Greater(seen, 5);
        }
    }
}
