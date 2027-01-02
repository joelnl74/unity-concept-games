using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class ProgressTests
    {
        private static readonly Vector2 Target = new Vector2(0f, 5f);
        private ProgressConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<ProgressConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Experience_OfAWholeRun_IsEveryFloor_AndAHalfOneCountsForItsFights()
        {
            Assert.AreEqual(500, config.ExperienceFor(3, 0f));
            Assert.AreEqual(100 + 38, config.ExperienceFor(1, 0.5f));
            Assert.AreEqual(0, config.ExperienceFor(0, 0f));
        }

        [TestCase(0, 1)]
        [TestCase(99, 1)]
        [TestCase(100, 2)]
        [TestCase(275, 3)]
        [TestCase(525, 4)]
        [TestCase(99999, 4)]
        public void Level_GrowsWithExperience_AndStops(int experience, int level) => Assert.AreEqual(level, config.LevelOf(experience));

        [Test]
        public void Progress_FromOutside_IsNeverMoreThanItsLevelAllows()
        {
            HeroProgress clean = new HeroProgress(99, -1).Clamped(HeroClass.Mage);
            Assert.AreEqual(HeroProgress.MostLevels, clean.Level);
            Assert.IsTrue(clean.Has(Talent.LongMarks));
            Assert.IsFalse(clean.Has(Talent.Paladin), "That is for the other class");
            Assert.AreEqual(0, new HeroProgress(1, 63).Clamped(HeroClass.Warrior).Talents);
        }

        [Test]
        public void Party_AiFriends_GetTheLowestLevelOfThePlayers()
        {
            var players = new[] { new HeroProgress(4, 7), new HeroProgress(2, 0), default, default };
            HeroProgress[] party = HeroProgress.FillParty(players, new[] { true, true, false, false }, new HeroClass[4]);
            Assert.AreEqual(4, party[0].Level);
            Assert.AreEqual(2, party[2].Level);
            Assert.AreEqual(0, party[2].Talents);
        }

        [Test]
        public void Save_ComesBackTheSame_AndBrokenTextBeginsAnew()
        {
            var save = new ProgressSave();
            save.Add(HeroClass.Warrior, 300);
            save.Learn(HeroClass.Warrior, Talent.Priest);
            ProgressSave loaded = ProgressSave.FromText(save.ToText());
            Assert.AreEqual(300, loaded.ExperienceOf(HeroClass.Warrior));
            Assert.IsTrue(loaded.Of(HeroClass.Warrior, config).Has(Talent.Priest));
            Assert.AreEqual(0, ProgressSave.FromText("{ broken").ExperienceOf(HeroClass.Warrior));
        }

        [Test]
        public void LongMarks_StayLonger()
        {
            Battle battle = TestFight.CreateWithWarrior(Talent.LongMarks, Target);
            TestFight.Cast(battle, 1, Target, Element.Fire);
            TestFight.Wait(battle, TestFight.MarkSeconds);
            Assert.IsTrue(battle.Crowd.Enemies[0].Mark.IsActive);
        }

        [Test]
        public void StoneRing_StopsArrows_ForAWhile()
        {
            Battle battle = TestFight.CreateWithWarrior(Talent.StoneRing, Target);
            TestFight.Tick(battle, 1, new MageCommand { Rune = Element.Earth, AimPoint = Target });
            TestFight.Tick(battle, 1, new MageCommand { CastAround = true, AimPoint = Target });
            Assert.IsTrue(System.Array.Exists(battle.Zones, zone => zone.IsActive && zone.Kind == ZoneKind.StoneRing));
            TestFight.Wait(battle, TestFight.Talents.ringSeconds + 0.1f);
            Assert.IsFalse(System.Array.Exists(battle.Zones, zone => zone.IsActive && zone.Kind == ZoneKind.StoneRing));
        }

        [Test]
        public void StrongBond_FillsTheMeterFaster()
        {
            Battle battle = TestFight.CreateWithWarrior(Talent.StrongBond, Target);
            for (int i = 0; i < 2; i++)
            {
                TestFight.Cast(battle, 2, Target, Element.Fire);
                TestFight.Cast(battle, 1, Target, Element.Storm);
            }
            Assert.AreEqual(2, battle.Score.PartyCombos);
            Assert.AreEqual(3, battle.TeamUp.Filled);
        }

        [Test]
        public void WeaponMaster_KeepsMagicLonger()
        {
            Battle battle = TestFight.CreateWithWarrior(Talent.WeaponMaster, Target);
            battle.Mages[0].Warrior.Fill(SpellKind.FireSmall, 1);
            Assert.AreEqual(4, battle.Mages[0].Warrior.HitsLeft);
        }

        [Test]
        public void Paladin_BlockedHit_GivesLightThatHealsTheFriendOfTheMark()
        {
            var near = new Vector2(-3.75f, -1.5f);
            Battle battle = TestFight.CreateWithWarrior(Talent.Paladin, near);
            Mage warrior = battle.Mages[0];
            Vector2 front = near - warrior.Position;
            TestFight.Cast(battle, 1, near, Element.Fire);
            battle.Mages[1].TryHurt(50f);
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = near, Rune = (Element)(int)WeaponKind.Shield });
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = near, CastForward = true });
            warrior.TryHurt(10f, warrior.Position + front);
            Assert.IsTrue(warrior.Warrior.HasLight);

            TestFight.Wait(battle, 0.5f);
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = near, Rune = (Element)(int)WeaponKind.Hammer });
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = near, CastAround = true });
            TestFight.Wait(battle, 0.5f);
            Assert.IsFalse(battle.Crowd.Enemies[0].Mark.IsActive);
            Assert.AreEqual(54f, battle.Mages[1].Health, 0.01f);
        }

        [Test]
        public void Priest_Hammer_LeavesACircleThatHeals()
        {
            Battle battle = TestFight.CreateWithWarrior(Talent.Priest, Target);
            Mage warrior = battle.Mages[0];
            warrior.TryHurt(50f);
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Target, Rune = (Element)(int)WeaponKind.Hammer });
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Target, CastAround = true });
            TestFight.Wait(battle, 2f);
            Assert.Greater(warrior.Health, 53f);
        }
    }
}
