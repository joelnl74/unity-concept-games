using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class WarriorTests
    {
        private static readonly Vector2 Front = Vector2.up;

        /// <summary>The warrior at a known place, looking up, and the mages out of the way.</summary>
        private static Battle Yard(params Vector2[] dummies)
        {
            Battle battle = TestFight.CreateWithWarrior(dummies);
            battle.Mages[0].Place(Vector2.zero);
            for (int i = 1; i < Battle.PartySize; i++)
            {
                battle.Mages[i].Place(new Vector2(-15f, -10f - i));
            }
            return battle;
        }

        private static void Do(Battle battle, bool isAround, params WeaponKind[] weapons)
        {
            foreach (WeaponKind weapon in weapons)
            {
                TestFight.Tick(battle, 0, new MageCommand { AimPoint = Front * 5f, Rune = (Element)weapon });
            }
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Front * 5f, CastForward = !isAround, CastAround = isAround });
        }

        private static float Lost(Battle battle, int index) => 1000f - battle.Crowd.Enemies[index].Health;

        private static void Charge(Battle battle, params Element[] elements)
        {
            battle.Mages[1].Place(new Vector2(-5f, 0f));
            TestFight.Cast(battle, 1, new Vector2(5f, 0f), elements);
        }

        [Test]
        public void Sword_TowardTheAim_HitsInFrontAndNotBehind()
        {
            Battle battle = Yard(new Vector2(0f, 2f), new Vector2(0f, -2f));
            Do(battle, false, WeaponKind.Sword);
            Assert.AreEqual(20f, Lost(battle, 0), 0.01f);
            Assert.AreEqual(0f, Lost(battle, 1));
        }

        [Test]
        public void Sword_Around_HitsBoth()
        {
            Battle battle = Yard(new Vector2(0f, 2f), new Vector2(0f, -2f));
            Do(battle, true, WeaponKind.Sword);
            Assert.AreEqual(15f, Lost(battle, 0), 0.01f);
            Assert.AreEqual(15f, Lost(battle, 1), 0.01f);
        }

        [Test]
        public void Click_WithoutAButton_IsAPlainSweep()
        {
            Battle battle = Yard(new Vector2(0f, 2f));
            Do(battle, false);
            Assert.AreEqual(20f, Lost(battle, 0), 0.01f);
        }

        [Test]
        public void TwiceTheSame_IsHeavy()
        {
            Battle battle = Yard(new Vector2(0f, 2f));
            Do(battle, false, WeaponKind.Sword, WeaponKind.Sword);
            Assert.AreEqual(30f, Lost(battle, 0), 0.01f);
        }

        [Test]
        public void ThirdButton_PushesTheFirstOneOut()
        {
            Battle battle = Yard(new Vector2(0f, 2f));
            Do(battle, false, WeaponKind.Hammer, WeaponKind.Sword, WeaponKind.Sword);
            Assert.AreEqual(30f, Lost(battle, 0), 0.01f);
        }

        [TestCase(WeaponKind.Sword, true)]
        [TestCase(WeaponKind.Hammer, false)]
        public void Hit_OnAnEnemyAboutToAttack_OnlyTheHammerStopsIt(WeaponKind weapon, bool isStillAttacking)
        {
            Battle battle = Yard();
            battle.Crowd.TrySpawn(new Vector2(0f, 1f), EnemyKind.Skeleton);
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Front * 5f });
            Assert.Greater(battle.Crowd.Enemies[0].WarningSeconds, 0f);
            Do(battle, false, weapon);
            Assert.AreEqual(isStillAttacking, battle.Crowd.Enemies[0].WarningSeconds > 0f);
        }

        [Test]
        public void Chain_TowardTheAim_BringsAnEnemyClose()
        {
            Battle battle = Yard();
            battle.Crowd.TrySpawn(new Vector2(0f, 5f), EnemyKind.Skeleton);
            Do(battle, false, WeaponKind.Chain);
            TestFight.Wait(battle, 0.6f);
            Assert.Less(battle.Crowd.Enemies[0].Position.y, 2.2f);
        }

        [Test]
        public void ChainFirst_PullsThemIntoTheHammer()
        {
            Battle battle = Yard();
            battle.Crowd.TrySpawn(new Vector2(0f, -3.4f), EnemyKind.Skeleton);
            Do(battle, true, WeaponKind.Chain, WeaponKind.Hammer);
            TestFight.Wait(battle, 0.3f);
            Assert.AreEqual(20f, Lost(battle, 0), 0.01f);
        }

        [TestCase(5f, 20f)]
        [TestCase(-5f, 100f)]
        public void Shield_TowardTheAim_StopsOnlyWhatComesFromTheFront(float from, float expected)
        {
            Battle battle = Yard();
            Do(battle, false, WeaponKind.Shield);
            float before = battle.Mages[0].Health;
            battle.Mages[0].TryHurt(50f, new Vector2(0f, from));
            Assert.AreEqual(50f * expected / 100f, before - battle.Mages[0].Health, 0.01f);
        }

        [Test]
        public void Shield_AfterItsTime_IsDown()
        {
            Battle battle = Yard();
            Do(battle, false, WeaponKind.Shield);
            Assert.IsTrue(battle.Mages[0].IsGuarding);
            TestFight.Wait(battle, 1.3f);
            Assert.IsFalse(battle.Mages[0].IsGuarding);
        }

        [Test]
        public void FriendsSpell_FlyingPast_ChargesTheWeaponAndFliesOn()
        {
            Battle battle = Yard(new Vector2(5f, 0f));
            Charge(battle, Element.Fire);
            Assert.AreEqual(Element.Fire, battle.Mages[0].Warrior.Charge);
            Assert.AreEqual(2, battle.Mages[0].Warrior.HitsLeft);
            Assert.AreEqual(TestFight.SpellDamage, Lost(battle, 0), 0.01f);
        }

        [Test]
        public void FriendsSpell_TypedTwice_LastsTwiceAsLong()
        {
            Battle battle = Yard();
            Charge(battle, Element.Water, Element.Water);
            Assert.AreEqual(4, battle.Mages[0].Warrior.HitsLeft);
        }

        [Test]
        public void MixedSpell_FlyingPast_ChargesNothing()
        {
            Battle battle = Yard();
            Charge(battle, Element.Water, Element.Earth);
            Assert.IsFalse(battle.Mages[0].Warrior.IsCharged);
        }

        [Test]
        public void Charge_WithoutHits_RunsOut()
        {
            Battle battle = Yard();
            Charge(battle, Element.Fire);
            TestFight.Wait(battle, 8f);
            Assert.IsFalse(battle.Mages[0].Warrior.IsCharged);
        }

        [Test]
        public void ChargedSwing_ThatHitsNobody_KeepsItsCharge()
        {
            Battle battle = Yard();
            Charge(battle, Element.Fire);
            Do(battle, false, WeaponKind.Sword);
            Assert.AreEqual(2, battle.Mages[0].Warrior.HitsLeft);
        }

        [Test]
        public void ChargedSwing_OnTwoMarks_MakesOneComboWithTheFriend()
        {
            Battle battle = Yard(new Vector2(-0.6f, 2f), new Vector2(0.6f, 2f));
            battle.Crowd.SetMark(0, Element.Water, 2, 20f);
            battle.Crowd.SetMark(1, Element.Water, 2, 20f);
            Charge(battle, Element.Fire);
            Do(battle, false, WeaponKind.Sword);
            BattleEvent combo = battle.Events.Single(each => each.Kind == BattleEventKind.Combo);
            Assert.AreEqual(SpellKind.Steam, combo.Spell);
            Assert.AreEqual(0, combo.Slot);
            Assert.AreEqual(2, combo.SetterSlot);
            Assert.AreEqual(2, combo.Marks);
            Assert.AreEqual(1, battle.Mages[0].Warrior.HitsLeft);
        }

        [Test]
        public void PlainSwing_OnAMark_LeavesItForTheMages()
        {
            Battle battle = Yard(new Vector2(0f, 2f));
            battle.Crowd.SetMark(0, Element.Water, 2, 20f);
            Do(battle, false, WeaponKind.Sword);
            Assert.IsTrue(battle.Crowd.Enemies[0].Mark.IsActive);
        }

        [Test]
        public void Chain_OnAFriendsMark_TakesItsElement()
        {
            Battle battle = Yard(new Vector2(0f, 4f));
            battle.Crowd.SetMark(0, Element.Storm, 2, 20f);
            Do(battle, false, WeaponKind.Chain);
            Assert.AreEqual(Element.Storm, battle.Mages[0].Warrior.Charge);
            Assert.IsFalse(battle.Crowd.Enemies[0].Mark.IsActive);
        }

        [Test]
        public void Shield_AgainstAFriendsSpell_SendsItToTheAimAndItStaysTheirs()
        {
            Battle battle = Yard(new Vector2(0f, 5f));
            battle.Mages[1].Place(new Vector2(-5f, 1.5f));
            TestFight.Tick(battle, 1, new MageCommand { AimPoint = Vector2.zero, Rune = Element.Fire });
            Do(battle, false, WeaponKind.Shield);
            var commands = new MageCommand[Battle.PartySize];
            commands[0].AimPoint = Front * 5f;
            commands[1] = new MageCommand { AimPoint = Vector2.zero, CastForward = true };
            battle.Tick(commands, TestFight.Step);
            commands[1].CastForward = false;
            for (int i = 0; i < 40; i++)
            {
                battle.Tick(commands, TestFight.Step);
            }
            Assert.AreEqual(TestFight.SpellDamage * 1.5f, Lost(battle, 0), 0.01f);
            Assert.AreEqual(1, battle.Crowd.Enemies[0].Mark.OwnerSlot);
        }

        [Test]
        public void Shield_AgainstAStormSpell_SplitsIt()
        {
            Battle battle = Yard();
            battle.Mages[1].Place(new Vector2(-5f, 1.5f));
            TestFight.Tick(battle, 1, new MageCommand { AimPoint = Vector2.zero, Rune = Element.Storm });
            Do(battle, false, WeaponKind.Shield);
            var commands = new MageCommand[Battle.PartySize];
            commands[0].AimPoint = Front * 15f;
            commands[1] = new MageCommand { AimPoint = Vector2.zero, CastForward = true };
            battle.Tick(commands, TestFight.Step);
            commands[1].CastForward = false;
            for (int i = 0; i < 16; i++)
            {
                battle.Tick(commands, TestFight.Step);
            }
            Assert.AreEqual(5, battle.Flights.Count(each => each.IsActive));
        }

        [Test]
        public void RaisedShield_DrawsAWalkerAwayFromAMage()
        {
            Battle battle = Yard();
            battle.Mages[1].Place(new Vector2(0f, 6f));
            battle.Crowd.TrySpawn(new Vector2(0f, 4f), EnemyKind.Skeleton);
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Front * 5f });
            Assert.AreEqual(1, battle.Crowd.Enemies[0].TargetSlot);
            Do(battle, false, WeaponKind.Shield);
            Assert.AreEqual(0, battle.Crowd.Enemies[0].TargetSlot);
        }

        [Test]
        public void Arrow_IntoTheShield_FliesBackToTheArcher()
        {
            Battle battle = Yard();
            battle.Crowd.TrySpawn(new Vector2(0f, 7f), EnemyKind.Archer);
            var commands = new MageCommand[Battle.PartySize];
            bool isReturned = false;
            for (int i = 0; i < 100; i++)
            {
                commands[0] = new MageCommand { AimPoint = Front * 7f, Rune = (Element)WeaponKind.Shield, CastForward = i % 20 == 0 };
                battle.Tick(commands, TestFight.Step);
                isReturned |= battle.Arrows.Any(each => each.IsReturned);
            }
            Assert.IsTrue(isReturned);
            Assert.AreEqual(0, battle.Crowd.SkeletonCount);
            Assert.AreEqual(100f, battle.Mages[0].Health);
        }
    }
}
