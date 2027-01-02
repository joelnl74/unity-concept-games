using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>Somebody who is new to the mage gets the elements one by one on the first floor.</summary>
    public sealed class OpenElementsTests
    {
        private static readonly Vector2 Aim = new Vector2(0f, 5f);

        [Test]
        public void Type_AClosedElement_DoesNothing()
        {
            Battle battle = CreateBattle(true, 1);
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Aim, Rune = Element.Water });
            Assert.AreEqual(0, battle.Mages[0].RuneCount);
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Aim, Rune = Element.Fire });
            Assert.AreEqual(1, battle.Mages[0].RuneCount);
        }

        [Test]
        public void OpenElements_AfterAFight_IsOneMore()
        {
            Battle battle = CreateBattle(true, 1);
            Assert.AreEqual(1, battle.OpenElementsOf(battle.Mages[0]));
            WinTheFight(battle);
            Assert.AreEqual(2, battle.OpenElementsOf(battle.Mages[0]));
        }

        [TestCase(false, 1, TestName = "OpenElements_WhoHadThemBefore_AreAllOpen")]
        [TestCase(true, 4, TestName = "OpenElements_OnALaterFloor_AreAllOpen")]
        public void OpenElements_Otherwise_AreAllOpen(bool isNew, int onThisFloor)
        {
            Battle battle = CreateBattle(isNew, onThisFloor);
            Assert.AreEqual(FloorRun.ElementCount, battle.OpenElementsOf(battle.Mages[0]));
        }

        [Test]
        public void OpenElements_OfAFriendOfTheComputer_AreAllOpen()
        {
            Battle battle = CreateBattle(true, 1);
            Assert.AreEqual(FloorRun.ElementCount, battle.OpenElementsOf(battle.Mages[1]));
        }

        [Test]
        public void OpenElements_OfAWarrior_AreNotAskedFor()
        {
            FloorSettings floor = MakeFloor(1);
            Battle battle = TestFight.CreateWithWarrior(floor, 0);
            foreach (Mage mage in battle.Mages)
            {
                Assert.AreEqual(FloorRun.ElementCount, battle.OpenElementsOf(mage));
            }
        }

        [Test]
        public void Save_WithoutARun_IsNewForThatClassOnly()
        {
            var levels = ScriptableObject.CreateInstance<ProgressConfig>();
            try
            {
                var save = new ProgressSave();
                Assert.IsTrue(save.Of(HeroClass.Mage, levels).IsNew);
                save.Add(HeroClass.Warrior, 1000);
                Assert.IsTrue(save.Of(HeroClass.Mage, levels).IsNew, "A warrior never typed an element");
                save.Add(HeroClass.Mage, levels.ExperienceFor(0, 0.67f));
                Assert.IsTrue(save.Of(HeroClass.Mage, levels).IsNew, "Lost after two fights, so the last element was never there");
                save.Add(HeroClass.Mage, levels.ExperienceFor(0, 1f));
                Assert.IsFalse(ProgressSave.FromText(save.ToText()).Of(HeroClass.Mage, levels).IsNew);
            }
            finally
            {
                Object.DestroyImmediate(levels);
            }
        }

        [Test]
        public void OpenElements_SecondFightBeginsBeforeTheFirstIsOver_IsNoReward()
        {
            FloorSettings floor = MakeFloor(1);
            FloorEncounter first = floor.Encounters[0];
            floor.Encounters = new[] { first, new FloorEncounter { title = "Yard", zone = new Rect(-9f, -5f, 8f, 10f), groups = first.groups } };
            Battle battle = TestFight.Create(floor, new[] { 0 }, new HeroProgress(1, 0, true));
            TestFight.Wait(battle, 0.5f);
            battle.Mages[0].Place(new Vector2(5f, 0f));
            TestFight.Wait(battle, 0.5f);
            Assert.AreEqual(2, battle.Floor.Begun);
            Assert.AreEqual(1, battle.OpenElementsOf(battle.Mages[0]));

            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(3, battle.OpenElementsOf(battle.Mages[0]));
        }

        private static void WinTheFight(Battle battle)
        {
            battle.Mages[0].Place(new Vector2(5f, 0f));
            TestFight.Wait(battle, 1f);
            Assert.AreEqual(1, battle.OpenElementsOf(battle.Mages[0]), "Not before it is won");
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 0.1f);
        }

        private static FloorSettings MakeFloor(int openElements)
        {
            FloorSettings floor = FloorTests.MakeFloor(new SpawnGroup { points = new[] { new Vector2(5f, 4f) }, skeletons = 2 });
            floor.OpenElements = openElements;
            return floor;
        }

        private static Battle CreateBattle(bool isNew, int openElements)
        {
            return TestFight.Create(MakeFloor(openElements), new[] { 0 }, new HeroProgress(1, 0, isNew));
        }
    }
}
