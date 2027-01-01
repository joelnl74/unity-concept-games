using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>Choosing an upgrade, swapping the three, and what it does.</summary>
    public sealed class BoonTests
    {
        private const float LockSeconds = 0.5f;

        [Test]
        public void Open_RightAfterAFight_DoesNotTakeTheLastKey()
        {
            BoonOffer offer = CreateOffer(6);
            offer.Open(false);
            Assert.IsFalse(offer.TryTake(0, out _));
            offer.Tick(LockSeconds + 0.1f);
            Assert.IsTrue(offer.TryTake(0, out _));
            Assert.IsFalse(offer.IsOpen);
        }

        [Test]
        public void Swap_Once_ShowsThreeOthers()
        {
            BoonOffer offer = CreateOffer(6);
            offer.Open(true);
            offer.Tick(LockSeconds + 0.1f);
            BoonKind[] before = { offer[0].kind, offer[1].kind, offer[2].kind };
            offer.Swap();
            for (int i = 0; i < BoonOffer.Choices; i++)
            {
                CollectionAssert.DoesNotContain(before, offer[i].kind);
            }
            Assert.IsFalse(offer.CanSwap);
        }

        [Test]
        public void Open_AfterTakingOne_NeverShowsItAgain()
        {
            BoonOffer offer = CreateOffer(4);
            offer.Open(false);
            offer.Tick(LockSeconds + 0.1f);
            offer.TryTake(1, out BoonSettings taken);
            offer.Open(true);
            for (int i = 0; i < BoonOffer.Choices; i++)
            {
                Assert.AreNotEqual(taken.kind, offer[i].kind);
            }
            Assert.IsFalse(offer.CanSwap, "There are no others left");
        }

        [Test]
        public void Reward_AfterRunningOnIntoTheNextFight_IsStillGivenOnce()
        {
            var settings = new FloorSettings
            {
                Encounters = new[]
                {
                    new FloorEncounter { zone = new Rect(0f, 0f, 2f, 2f), groups = new SpawnGroup[0], offersBoon = true },
                    new FloorEncounter { zone = new Rect(5f, 0f, 2f, 2f), groups = new SpawnGroup[0] }
                },
                Boons = CreateBoons(6)
            };
            var run = new FloorRun(settings, null, new Random(3));
            var mages = new[] { new Mage(0, true, new HeroSettings(HeroClass.Mage, new MageSettings { Health = 100f }), default) };
            mages[0].Place(new Vector2(1f, 1f));
            Assert.IsTrue(run.TryBegin(mages));
            mages[0].Place(new Vector2(6f, 1f));
            Assert.IsTrue(run.TryBegin(mages));

            run.Reward();
            Assert.IsTrue(run.Boons.IsOpen);
            run.Boons.Tick(1f);
            Assert.IsTrue(run.Boons.TryTake(0, out _));
            run.Reward();
            Assert.IsFalse(run.Boons.IsOpen);
        }

        [Test]
        public void Improve_MoreHealth_RaisesItForTheMage()
        {
            var mage = new Mage(0, true, new HeroSettings(HeroClass.Mage, new MageSettings { Health = 100f }), default);
            mage.Improve(new BoonSettings { kind = BoonKind.Health, share = 0.25f });
            Assert.AreEqual(125f, mage.Health, 0.01f);
            Assert.AreEqual(1f, mage.HealthShare, 0.001f);
        }

        private static BoonOffer CreateOffer(int count)
        {
            return new BoonOffer(CreateBoons(count), LockSeconds, new Random(3));
        }

        private static BoonSettings[] CreateBoons(int count)
        {
            var boons = new BoonSettings[count];
            for (int i = 0; i < count; i++)
            {
                boons[i] = new BoonSettings { kind = (BoonKind)i, share = 0.2f };
            }
            return boons;
        }
    }
}
