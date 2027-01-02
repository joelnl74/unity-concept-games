using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>Choosing an upgrade, swapping the three, and what it does.</summary>
    public sealed class BoonTests
    {
        private const float LockSeconds = 0.5f;
        private const float WaitSeconds = 2f;

        [Test]
        public void Open_RightAfterAFight_DoesNotTakeTheLastKey()
        {
            BoonOffer offer = CreateOffer(6);
            offer.Open(HeroClass.Mage, false);
            Assert.IsFalse(offer.TryTake(0, out _));
            offer.Tick(LockSeconds + 0.1f);
            Assert.IsTrue(offer.TryTake(0, out _));
            Assert.IsFalse(offer.IsOpen);
        }

        [Test]
        public void Swap_Once_ShowsThreeOthers()
        {
            BoonOffer offer = CreateOffer(6);
            offer.Open(HeroClass.Mage, true);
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
            offer.Open(HeroClass.Mage, false);
            offer.Tick(LockSeconds + 0.1f);
            offer.TryTake(1, out BoonSettings taken);
            offer.Open(HeroClass.Mage, true);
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

            run.Reward(mages);
            Assert.IsTrue(run.Boons.IsOpen);
            run.Boons.Tick(mages, 1f);
            Assert.IsTrue(run.Boons[0].TryTake(0, out _));
            run.Reward(mages);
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

        [TestCase(HeroClass.Mage, false)]
        [TestCase(HeroClass.Warrior, true)]
        public void Open_AnUpgradeForAWeapon_IsOnlyForAWarrior(HeroClass hero, bool isOffered)
        {
            BoonSettings[] boons = CreateBoons(BoonOffer.Choices);
            boons[0].user = BoonUser.Warrior;
            var offer = new BoonOffer(boons, LockSeconds, new Random(3));

            offer.Open(hero, false);

            Assert.AreEqual(isOffered, offer.IsOpen, "Without the weapon there are too few to choose from");
        }

        [Test]
        public void Choose_OnePlayer_GetsItAloneAndTheFriendsGetTheirOwn()
        {
            Battle battle = CreateBattle(0);
            BoonKind wanted = battle.Floor.Boons[0][1].kind;
            Choose(battle, 0, Element.Water);

            Assert.IsFalse(battle.Floor.Boons.IsOpen, "The computer does not keep anybody waiting");
            Assert.AreEqual(wanted == BoonKind.PartyPower ? 1.2f : 1f, battle.Mages[0].Boons.PartyPower, 0.001f);
            Assert.AreEqual(wanted == BoonKind.PartySize ? 1.2f : 1f, battle.Mages[0].Boons.PartySize, 0.001f);
            Assert.AreEqual(wanted == BoonKind.ReviveTime ? 1.25f : 1f, battle.Mages[0].Boons.HelpSpeed, 0.001f);
        }

        [Test]
        public void Choose_TheOtherPlayerIsLate_WaitsAndThenTheComputerChooses()
        {
            Battle battle = CreateBattle(0, 1);
            TestFight.Wait(battle, WaitSeconds * 2f);
            Assert.IsFalse(battle.Floor.Boons.IsWaiting(0, out _), "Both still read, so nobody is in a hurry");
            Assert.IsTrue(battle.Floor.Boons[0].IsOpen);

            Choose(battle, 0, Element.Fire);
            TestFight.Wait(battle, WaitSeconds * 0.5f);
            Assert.IsTrue(battle.Floor.Boons.IsWaiting(0, out float secondsLeft));
            Assert.AreEqual(WaitSeconds * 0.5f, secondsLeft, 0.1f);
            Assert.IsTrue(battle.Floor.Boons.IsWaiting(1, out _), "The late one sees it too");
            Assert.IsTrue(battle.Floor.Boons[1].IsOpen);
            Assert.IsFalse(battle.Floor.Boons[0].IsOpen);

            TestFight.Wait(battle, WaitSeconds * 0.6f);
            Assert.IsFalse(battle.Floor.Boons.IsOpen);
        }

        [Test]
        public void Choose_OneRunsThroughTheNextFightMeanwhile_ItBeginsAfterwards()
        {
            Battle battle = CreateBattle(0, 1);
            Rect zone = FloorTests.MakeFloor().Encounters[0].zone;
            Vector2 start = battle.Mages[0].Position;
            Choose(battle, 0, Element.Fire);

            battle.Mages[0].Place(zone.center);
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(0, battle.Floor.Begun, "Not while a friend reads");
            battle.Mages[0].Place(start);
            TestFight.Wait(battle, 0.1f);

            Choose(battle, 1, Element.Fire);
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(1, battle.Floor.Begun, "Else the party stands before a closed stair");
        }

        [TestCase(0, TestName = "NoticeFight_GuardsThenAnother_TheGuardsCome")]
        [TestCase(1, TestName = "NoticeFight_AnotherThenTheGuards_TheGuardsCome")]
        public void NoticeFight_TwoFights_TheGuardsCome(int firstZone)
        {
            var settings = new FloorSettings
            {
                Encounters = new[]
                {
                    new FloorEncounter { zone = new Rect(0f, 0f, 2f, 2f), groups = new SpawnGroup[0], guardsTheStair = true },
                    new FloorEncounter { zone = new Rect(5f, 0f, 2f, 2f), groups = new SpawnGroup[0] }
                },
                Boons = CreateBoons(6)
            };
            var run = new FloorRun(settings, null, new Random(3));
            var mages = new[] { new Mage(0, true, new HeroSettings(HeroClass.Mage, new MageSettings { Health = 100f }), default) };
            mages[0].Place(settings.Encounters[firstZone].zone.center);
            run.NoticeFight(mages);
            mages[0].Place(settings.Encounters[1 - firstZone].zone.center);
            run.NoticeFight(mages);
            mages[0].Place(new Vector2(20f, 20f));

            Assert.IsTrue(run.TryBegin(mages));
            Assert.AreEqual(0, run.Current);
            Assert.IsFalse(run.TryBegin(mages), "The other one waits for somebody to walk in");
        }

        [Test]
        public void Choose_Alone_HasAllTheTimeInTheWorld()
        {
            Battle battle = CreateBattle(0);
            TestFight.Wait(battle, WaitSeconds * 5f);
            Assert.IsTrue(battle.Floor.Boons[0].IsOpen);
            Assert.IsFalse(battle.Floor.Boons.IsWaiting(0, out _));
        }

        [Test]
        public void Choose_APlayerDropsOutAndReturns_StillChooses()
        {
            Battle battle = CreateBattle(0, 1);
            battle.SetPeople(1);
            TestFight.Wait(battle, WaitSeconds * 0.8f);
            Assert.IsTrue(battle.Floor.Boons[1].IsOpen);

            battle.SetPeople(3);
            TestFight.Wait(battle, WaitSeconds * 2f);
            Assert.IsTrue(battle.Floor.Boons[1].IsOpen, "Back, and nobody waits");
            TestFight.Tick(battle, 1, new MageCommand { Rune = Element.Fire });
            Assert.IsFalse(battle.Floor.Boons[1].IsOpen);
        }

        [Test]
        public void Choose_APlayerDropsOut_TheComputerChoosesAfterTheWait()
        {
            Battle battle = CreateBattle(0, 1);
            battle.SetPeople(1);
            TestFight.Wait(battle, WaitSeconds + 0.1f);
            Assert.IsFalse(battle.Floor.Boons[1].IsOpen);
            Assert.IsTrue(battle.Floor.Boons[0].IsOpen, "The other one still has all the time");
        }

        [Test]
        public void Choose_WhoWaitedLeaves_TheNextOneWaitsTheFullTime()
        {
            Battle battle = CreateBattle(0, 1, 2);
            Choose(battle, 0, Element.Fire);
            TestFight.Wait(battle, WaitSeconds * 0.9f);
            battle.SetPeople(6);
            TestFight.Wait(battle, 0.1f);
            TestFight.Tick(battle, 1, new MageCommand { Rune = Element.Fire });
            TestFight.Wait(battle, WaitSeconds * 0.5f);
            Assert.IsTrue(battle.Floor.Boons[2].IsOpen);
        }

        [Test]
        public void Choose_Friends_GetWhatTheComputerTookForThem()
        {
            FloorSettings floor = FloorTests.MakeFloor();
            floor.Boons = new BoonSettings[BoonOffer.Choices];
            for (int i = 0; i < floor.Boons.Length; i++)
            {
                floor.Boons[i] = new BoonSettings { kind = BoonKind.PartyPower, share = 0.2f };
            }
            floor.BoonWaitSeconds = WaitSeconds;
            Battle battle = TestFight.Create(floor, new[] { 0 });
            battle.Floor.Boons.Open(battle.Mages, false);
            TestFight.Wait(battle, 0.1f);

            Assert.AreEqual(1f, battle.Mages[0].Boons.PartyPower, 0.001f, "The player still reads");
            for (int i = 1; i < Battle.PartySize; i++)
            {
                Assert.AreEqual(1.2f, battle.Mages[i].Boons.PartyPower, 0.001f);
            }
        }

        [Test]
        public void Choose_WhileDown_StillWorks()
        {
            Battle battle = CreateBattle(0);
            battle.Mages[0].TryHurt(10000f);
            Assert.IsTrue(battle.Mages[0].IsDown);
            TestFight.Wait(battle, LockSeconds + 0.1f);
            TestFight.Tick(battle, 0, new MageCommand { Rune = Element.Fire });
            Assert.IsFalse(battle.Floor.Boons[0].IsOpen);
        }

        [Test]
        public void HelpingHands_OfOneFriend_GetTheFallenUpSooner()
        {
            Assert.Less(SecondsToGetUp(0.4f), SecondsToGetUp(0f) * 0.7f);
        }

        [Test]
        public void StrongBond_OnlyHelpsTheOneWhoFinishes()
        {
            Assert.Greater(ComboDamage(0), ComboDamage(3) + 1f);
        }

        private static float ComboDamage(int strongSlot)
        {
            var target = new Vector2(0f, 5f);
            Battle battle = TestFight.Create(target);
            battle.Mages[strongSlot].Improve(new BoonSettings { kind = BoonKind.PartyPower, share = 0.5f });
            TestFight.Cast(battle, 2, target, Element.Water);
            TestFight.Cast(battle, 0, target, Element.Fire);
            return 1000f - battle.Crowd.Enemies[0].Health;
        }

        private static float SecondsToGetUp(float share)
        {
            Battle battle = TestFight.Create();
            battle.Mages[1].Improve(new BoonSettings { kind = BoonKind.ReviveTime, share = share });
            battle.Mages[0].TryHurt(10000f);
            battle.Mages[1].Place(battle.Mages[0].Position);
            float seconds = 0f;
            for (; battle.Mages[0].IsDown && seconds < 10f; seconds += TestFight.Step)
            {
                battle.Tick(new MageCommand[Battle.PartySize], TestFight.Step);
            }
            return seconds;
        }

        private static void Choose(Battle battle, int slot, Element key)
        {
            TestFight.Wait(battle, LockSeconds + 0.1f);
            TestFight.Tick(battle, slot, new MageCommand { Rune = key });
        }

        /// <summary>A floor without enemies, on which everybody may choose.</summary>
        private static Battle CreateBattle(params int[] players)
        {
            FloorSettings floor = FloorTests.MakeFloor();
            floor.Boons = CreateBoons(7);
            floor.BoonLockSeconds = LockSeconds;
            floor.BoonWaitSeconds = WaitSeconds;
            Battle battle = TestFight.Create(floor, players);
            battle.Floor.Boons.Open(battle.Mages, false);
            return battle;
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
