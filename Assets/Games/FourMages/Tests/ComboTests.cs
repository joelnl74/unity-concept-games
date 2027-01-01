using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class ComboTests
    {
        private static readonly Vector2 Target = new Vector2(0f, 5f);

        [Test]
        public void SecondElement_FromAFriend_MakesTheComboTwiceAsStrong()
        {
            Battle battle = TestFight.Create(Target);
            TestFight.Cast(battle, 1, Target, Element.Fire);
            float before = battle.Crowd.Enemies[0].Health;
            TestFight.Cast(battle, 0, Target, Element.Storm);

            Assert.AreEqual(1, battle.Score.FinishedByPlayer);
            Assert.AreEqual(TestFight.SpellDamage * 3f, before - battle.Crowd.Enemies[0].Health, 0.01f);
            Assert.IsFalse(battle.Crowd.Enemies[0].Mark.IsActive, "The combo uses the mark up");
        }

        [Test]
        public void SecondElement_FromTheSameMage_MakesAWeakerCombo()
        {
            Battle battle = TestFight.Create(Target);
            TestFight.Cast(battle, 0, Target, Element.Fire);
            float before = battle.Crowd.Enemies[0].Health;
            TestFight.Cast(battle, 0, Target, Element.Storm);

            Assert.AreEqual(0, battle.Score.PartyCombos);
            Assert.AreEqual(1, battle.Score.Alone);
            Assert.AreEqual(TestFight.SpellDamage * (1f + TestFight.AlonePower), before - battle.Crowd.Enemies[0].Health, 0.01f);
        }

        [Test]
        public void SameElement_OnAMark_OnlyRenewsIt()
        {
            Battle battle = TestFight.Create(Target);
            TestFight.Cast(battle, 1, Target, Element.Water);
            TestFight.Cast(battle, 0, Target, Element.Water);

            Assert.AreEqual(0, battle.Score.PartyCombos);
            Assert.AreEqual(0, battle.Crowd.Enemies[0].Mark.OwnerSlot);
        }

        [Test]
        public void Mark_AfterItsTime_IsGoneAndCountsAsMissed()
        {
            Battle battle = TestFight.Create(Target);
            TestFight.Cast(battle, 1, Target, Element.Fire);
            TestFight.Wait(battle, TestFight.MarkSeconds);
            TestFight.Cast(battle, 0, Target, Element.Storm);

            Assert.AreEqual(0, battle.Score.PartyCombos);
            Assert.AreEqual(1, battle.Score.MissedMarks);
        }

        [Test]
        public void Burst_OnAnOwnAndAFriendsMark_FinishesTheFriends()
        {
            Battle battle = TestFight.Create(Target, Target + new Vector2(0.9f, 0f));
            TestFight.Cast(battle, 0, new Vector2(-0.9f, 5f), Element.Fire);
            TestFight.Cast(battle, 1, new Vector2(1.9f, 5f), Element.Water);
            Assume.That(battle.Crowd.Enemies[0].Mark.OwnerSlot, Is.EqualTo(0));
            Assume.That(battle.Crowd.Enemies[1].Mark.OwnerSlot, Is.EqualTo(1));
            TestFight.Cast(battle, 0, Target, Element.Storm);

            Assert.AreEqual(1, battle.Score.FinishedByPlayer);
        }

        [Test]
        public void ChainLightning_BetweenEnemies_JumpsFartherToAWetOne()
        {
            var far = new Vector2(3f, 5f);
            Battle battle = TestFight.Create(Target, far);
            TestFight.Cast(battle, 0, Target, Element.Water, Element.Storm);
            float dry = battle.Crowd.Enemies[1].Health;
            TestFight.Cast(battle, 1, far, Element.Water);
            float wet = battle.Crowd.Enemies[1].Health;
            TestFight.Cast(battle, 0, Target, Element.Water, Element.Storm);

            Assert.AreEqual(1000f, dry, "Three metres is too far for a dry enemy");
            Assert.Less(battle.Crowd.Enemies[1].Health, wet);
        }

        [Test]
        public void DoubledElement_OnAFriendsMark_MakesAStrongPair()
        {
            Battle battle = TestFight.Create(Target);
            TestFight.Cast(battle, 1, Target, Element.Fire);
            float before = battle.Crowd.Enemies[0].Health;
            TestFight.Cast(battle, 0, Target, Element.Storm, Element.Storm);

            Assert.AreEqual(SpellKind.Blast, battle.LatestPartyCombo.Spell);
            Assert.AreEqual(TestFight.SpellDamage * (1f + 1.5f * 2f), before - battle.Crowd.Enemies[0].Health, 0.01f);
        }

        [Test]
        public void MixedPair_OnAThirdElement_MakesTheSpellOfThree()
        {
            Battle battle = TestFight.Create(Target);
            TestFight.Cast(battle, 1, Target, Element.Earth);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water);

            Assert.AreEqual(SpellKind.Geyser, battle.LatestPartyCombo.Spell);
            Assert.AreEqual(1, battle.Score.FinishedByPlayer);
        }

        [Test]
        public void TwoMarksOfAFriend_InOneHit_MakeOneStrongerCombo()
        {
            Battle battle = TestFight.Create(Target, Target + new Vector2(0.9f, 0f));
            TestFight.Cast(battle, 1, Target, Element.Fire);
            float before = battle.Crowd.Enemies[0].Health;
            TestFight.Cast(battle, 0, Target, Element.Storm);

            Assert.AreEqual(1, battle.Score.FinishedByPlayer);
            Assert.AreEqual(2, battle.LatestPartyCombo.Marks);
            Assert.AreEqual(TestFight.SpellDamage * (1f + 2f * 1.1f), before - battle.Crowd.Enemies[0].Health, 0.01f);
        }

        [Test]
        public void Foresee_StormTypedAtAFriendsFire_IsTheComboThatFollows()
        {
            Battle battle = TestFight.Create(Target);
            TestFight.Cast(battle, 1, Target, Element.Fire);
            Assert.IsFalse(battle.TryForesee(battle.Mages[0], out _, out _), "Nothing is typed yet");
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Target, Rune = Element.Storm });

            Assert.IsTrue(battle.TryForesee(battle.Mages[0], out int enemyIndex, out SpellRecipe made));
            Assert.AreEqual(0, enemyIndex);
            Assert.AreEqual(SpellKind.Blast, made.Spell);
        }

        [Test]
        public void Meteor_AfterTheCast_LandsWhenItsTimeIsUp()
        {
            Battle battle = TestFight.Create(Target);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Storm, Element.Earth);
            Assert.AreEqual(1000f, battle.Crowd.Enemies[0].Health, "It is still on its way down");
            TestFight.Wait(battle, 0.7f);
            Assert.Less(battle.Crowd.Enemies[0].Health, 1000f);
        }
    }
}
