using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>The hint on screen has to say what the cast then really does.</summary>
    public sealed class ForecastTests
    {
        private static readonly Vector2 Marked = new Vector2(0f, 6f);

        [Test]
        public void Foresee_WithAnotherEnemyInTheWay_SeesNoCombo()
        {
            Battle battle = CreateWithDirectFire(OnTheWay(0.4f), Marked);
            TestFight.Cast(battle, 1, Marked, Element.Water);
            bool isMarked = battle.Crowd.Enemies[1].Mark.IsActive;
            Type(battle, Marked, Element.Fire);
            bool isForeseen = battle.TryForesee(battle.Mages[0], out _, out _);
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Marked, CastForward = true });
            TestFight.Wait(battle, 0.5f);

            Assert.IsTrue(isMarked, "The water flies over and marks the one behind");
            Assert.IsFalse(isForeseen);
            Assert.AreEqual(0, battle.Score.PartyCombos);
        }

        [Test]
        public void Foresee_WithAFreeLine_SeesTheComboThatFollows()
        {
            Battle battle = CreateWithDirectFire(Marked);
            TestFight.Cast(battle, 1, Marked, Element.Water);
            // Aimed past the enemy: a spell that does not fly over still stops on it
            Vector2 beyond = OnTheWay(2f);
            Type(battle, beyond, Element.Fire);
            bool isForeseen = battle.TryForesee(battle.Mages[0], out int enemy, out SpellRecipe made);
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = beyond, CastForward = true });
            TestFight.Wait(battle, 0.5f);

            Assert.IsTrue(isForeseen);
            Assert.AreEqual(0, enemy);
            Assert.AreEqual(SpellKind.Steam, made.Spell);
            Assert.AreEqual(1, battle.Score.FinishedByPlayer);
        }

        [Test]
        public void Foresee_BeyondTheRange_SeesNoCombo()
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)RecipeRules.Single(Element.Fire)].Range = 3f;
            Battle battle = TestFight.Create(spells, new SwarmWave[0], Marked);
            TestFight.Cast(battle, 1, Marked, Element.Water);
            Type(battle, Marked, Element.Fire);

            Assert.IsTrue(battle.Crowd.Enemies[0].Mark.IsActive);
            Assert.IsFalse(battle.TryForesee(battle.Mages[0], out _, out _));
        }

        /// <summary>A point on the line from your mage to the marked enemy. 1 is the enemy itself.</summary>
        private static Vector2 OnTheWay(float share)
        {
            return Vector2.LerpUnclamped(TestFight.Create().Mages[0].Position, Marked, share);
        }

        private static Battle CreateWithDirectFire(params Vector2[] dummies)
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)RecipeRules.Single(Element.Fire)].FliesOver = false;
            return TestFight.Create(spells, new SwarmWave[0], dummies);
        }

        private static void Type(Battle battle, Vector2 at, Element element)
        {
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = at, Rune = element });
        }
    }
}
