using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class ScoreTests
    {
        private static readonly Vector2 Target = new Vector2(0f, 5f);

        [Test]
        public void Combo_CountsForBothOfThem_AndOnceForTheParty()
        {
            Battle battle = TestFight.CreateWithWarrior(Talent.LongMarks, Target);
            TestFight.Cast(battle, 1, Target, Element.Fire);
            TestFight.Cast(battle, 2, Target, Element.Storm);
            Assert.AreEqual(1, battle.Score.SetUpBy(1));
            Assert.AreEqual(0, battle.Score.FinishedBy(1));
            Assert.AreEqual(1, battle.Score.FinishedBy(2));
            Assert.AreEqual(1, battle.Score.PartyCombos);
            Assert.AreEqual(1, new ResultsViewModel(battle.Score, 0, 3).BetweenAiMages);
        }
    }
}
