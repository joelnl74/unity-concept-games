using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class AiWarriorTests
    {
        private static readonly Vector2 FarAway = new Vector2(-15f, -15f);

        [Test]
        public void Think_WithAnEnemyInSight_WalksUpAndHits()
        {
            Battle battle = TestFight.CreateWithWarrior(new Vector2(5f, 0f));
            Mage warrior = battle.Mages[0];
            warrior.Place(Vector2.zero);
            float health = battle.Crowd.Enemies[0].Health;

            Play(battle, 200);

            Assert.Less((battle.Crowd.Enemies[0].Position - warrior.Position).magnitude, 2.5f);
            Assert.Less(battle.Crowd.Enemies[0].Health, health);
        }

        [Test]
        public void Think_AnEnemyBesideAFriend_GoesBeforeACloserOne()
        {
            Battle battle = Open(new Vector2(0f, 3f));
            battle.Crowd.TrySpawn(new Vector2(-2f, 0f), EnemyKind.Skeleton);
            battle.Crowd.TrySpawn(new Vector2(0f, 4f), EnemyKind.Skeleton);

            MageCommand command = Brain(battle).Think(battle, TestFight.Step);

            Assert.Greater(command.AimPoint.y, 3f);
        }

        [Test]
        public void Think_AnEnemyFarFromThePlayer_IsLeftAlone()
        {
            Battle battle = Open(FarAway);
            battle.Mages[0].IsHuman = false;
            battle.Mages[1].IsHuman = true;
            for (int i = 0; i < 6; i++)
            {
                battle.Crowd.TrySpawn(new Vector2(4f, 0f), EnemyKind.Skeleton);
            }

            MageCommand command = Brain(battle).Think(battle, TestFight.Step);

            Assert.AreNotEqual(new Vector2(4f, 0f), command.AimPoint);
            Assert.Less(command.Move.x, 0.5f, "It stays with the player");
        }

        [Test]
        public void Think_WithOnlyAnArcherLeftFarOff_GoesForIt()
        {
            Battle battle = Open(new Vector2(-1f, 0f));
            battle.Mages[0].IsHuman = false;
            battle.Mages[1].IsHuman = true;
            battle.Crowd.TrySpawn(new Vector2(9f, 0f), EnemyKind.Archer);

            MageCommand command = Brain(battle).Think(battle, TestFight.Step);

            Assert.Greater(command.Move.x, 0.9f);
        }

        [Test]
        public void Think_WhenAFriendIsSurrounded_RaisesTheShield()
        {
            Battle battle = Open(new Vector2(0f, 3f));
            battle.Crowd.TrySpawn(new Vector2(-0.9f, 3.5f), EnemyKind.Skeleton);
            battle.Crowd.TrySpawn(new Vector2(0.9f, 3.5f), EnemyKind.Skeleton);

            Assert.IsTrue(PlayUntilItGuards(battle, 60));
        }

        [Test]
        public void Think_WithOneEnemyAndNobodyInTrouble_KeepsTheShieldDown()
        {
            Battle battle = Open(FarAway);
            battle.Crowd.TrySpawn(new Vector2(3f, 0f), EnemyKind.Skeleton);

            Assert.IsFalse(PlayUntilItGuards(battle, 40));
        }

        [Test]
        public void Think_WithAFreshMarkOfAFriendFarOff_DoesNotThrowTheChainAtIt()
        {
            Battle battle = Open(FarAway);
            battle.Crowd.TrySpawn(new Vector2(4f, 0f), EnemyKind.Skeleton);
            battle.Crowd.SetMark(0, Element.Fire, 1, 5f);
            AiFriend brain = Brain(battle);
            for (int i = 0; i < 200 && battle.Crowd.Enemies[0].Mark.IsActive; i++)
            {
                TestFight.Tick(battle, 0, brain.Think(battle, TestFight.Step));
                foreach (BattleEvent happened in battle.Events)
                {
                    Assert.IsFalse(happened.Kind == BattleEventKind.WeaponSwung && happened.Weapon == WeaponKind.Chain);
                }
            }
        }

        [Test]
        public void Think_WhenItsEnemyIsMarkedMeanwhile_TakesAnotherWeapon()
        {
            Battle battle = TestFight.CreateWithWarrior(new Vector2(4f, 0f));
            Mage warrior = battle.Mages[0];
            warrior.Place(Vector2.zero);
            AiFriend brain = Brain(battle);
            while (warrior.RuneCount == 0)
            {
                TestFight.Tick(battle, 0, brain.Think(battle, TestFight.Step));
            }
            for (int i = 0; i < 150; i++)
            {
                battle.Crowd.SetMark(0, Element.Fire, 1, 5f);
                TestFight.Tick(battle, 0, brain.Think(battle, TestFight.Step));
                foreach (BattleEvent happened in battle.Events)
                {
                    if (happened.Kind == BattleEventKind.WeaponSwung)
                    {
                        Assert.AreNotEqual(WeaponKind.Chain, happened.Weapon);
                        return;
                    }
                }
            }
            Assert.Fail("It stands beside its enemy and does nothing");
        }

        [Test]
        public void TryFindMarkToFinish_WithAWarriorCloser_IsStillUpToTheMage()
        {
            Battle battle = Open(FarAway);
            battle.Mages[1].Place(new Vector2(0f, 4f));
            battle.SetPeople(1 << 3);
            battle.Crowd.TrySpawn(new Vector2(1f, 0f), EnemyKind.Skeleton);
            battle.Crowd.SetMark(0, Element.Fire, 3, battle.MarkSeconds - 1f);
            var targeting = new AiMageTargeting(ScriptableObject.CreateInstance<AiMageConfig>().ToSettings(), battle.Mages[1]);

            Assert.IsTrue(targeting.TryFindMarkToFinish(battle, Element.Water, out _, out _));
        }

        [Test]
        public void Think_AfterAFall_BeginsAMoveFromTheStart()
        {
            Battle battle = TestFight.CreateWithWarrior(new Vector2(1f, 0f));
            Mage warrior = battle.Mages[0];
            warrior.Place(Vector2.zero);
            AiFriend brain = Brain(battle);
            while (warrior.RuneCount == 0)
            {
                TestFight.Tick(battle, 0, brain.Think(battle, TestFight.Step));
            }
            warrior.TryHurt(10000f);
            brain.Think(battle, TestFight.Step);
            warrior.StandUp(1f);
            for (int i = 0; i < 100; i++)
            {
                MageCommand command = brain.Think(battle, TestFight.Step);
                if (command.CastForward || command.CastAround)
                {
                    Assert.Greater(warrior.RuneCount, 0, "It hits with a weapon it has typed");
                    return;
                }
                TestFight.Tick(battle, 0, command);
            }
            Assert.Fail("It never hits again");
        }

        [Test]
        public void Think_AWarrior_DoesNotSayThatItOpensWithAnElement()
        {
            Battle battle = Open(FarAway);
            Assert.IsNull(Brain(battle).Think(battle, TestFight.Step).Attuned);
        }

        /// <summary>A warrior in the middle and one friend. The others are out of the way.</summary>
        private static Battle Open(Vector2 friend)
        {
            Battle battle = TestFight.CreateWithWarrior();
            battle.Mages[0].Place(Vector2.zero);
            battle.Mages[1].Place(friend);
            battle.Mages[2].Place(FarAway);
            battle.Mages[3].Place(FarAway + Vector2.right * 3f);
            battle.SetPeople(0);
            return battle;
        }

        private static AiFriend Brain(Battle battle)
        {
            AiMageSettings settings = ScriptableObject.CreateInstance<AiMageConfig>().ToSettings();
            return new AiFriend(settings, battle.Mages[0], default, new WarriorHelp(settings), 1);
        }

        private static void Play(Battle battle, int steps)
        {
            AiFriend brain = Brain(battle);
            for (int i = 0; i < steps; i++)
            {
                TestFight.Tick(battle, 0, brain.Think(battle, TestFight.Step));
            }
        }

        private static bool PlayUntilItGuards(Battle battle, int steps)
        {
            AiFriend brain = Brain(battle);
            for (int i = 0; i < steps; i++)
            {
                TestFight.Tick(battle, 0, brain.Think(battle, TestFight.Step));
                if (battle.Mages[0].IsGuarding)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
