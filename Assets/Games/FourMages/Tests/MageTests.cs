using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class MageTests
    {
        private static readonly SwarmWave[] OneSkeleton = { new SwarmWave { total = 1, atOnce = 1, perSecond = 10f } };

        [Test]
        public void Type_FourthElement_PushesTheFirstOneOut()
        {
            Battle battle = TestFight.Create();
            TestFight.Tick(battle, 0, new MageCommand { Rune = Element.Fire });
            TestFight.Tick(battle, 0, new MageCommand { Rune = Element.Water });
            TestFight.Tick(battle, 0, new MageCommand { Rune = Element.Storm });
            TestFight.Tick(battle, 0, new MageCommand { Rune = Element.Earth });

            Assert.IsTrue(battle.Mages[0].TryGetSpell(out SpellRecipe recipe));
            Assert.AreEqual(SpellKind.Maelstrom, recipe.Spell);
        }

        [Test]
        public void Cast_NothingTyped_CountsAsAMiscast()
        {
            Battle battle = TestFight.Create();
            TestFight.Tick(battle, 0, new MageCommand { CastForward = true });

            Assert.AreEqual(1, battle.Score.PlayerMiscasts);
            Assert.AreEqual(0, battle.Score.PlayerCasts);
        }

        [Test]
        public void FallenMage_WithAFriendBesideIt_GetsUpAfterThreeSeconds()
        {
            Battle battle = TestFight.Create(OneSkeleton);
            Mage mage = battle.Mages[1];
            Assert.IsTrue(mage.TryHurt(1000f));
            Assert.IsTrue(mage.IsDown);

            // Two and a half metres apart at the start: walk over first
            for (int i = 0; i < 25; i++)
            {
                TestFight.Tick(battle, 0, new MageCommand { Move = Vector2.right });
            }
            Assert.IsTrue(mage.IsDown);
            TestFight.Wait(battle, 3.1f);
            Assert.IsFalse(mage.IsDown);
            Assert.AreEqual(50f, mage.Health, 0.01f);
        }

        [Test]
        public void Swarm_EverybodyDown_IsLost()
        {
            Battle battle = TestFight.Create(OneSkeleton);
            battle.StartSwarm();
            foreach (Mage mage in battle.Mages)
            {
                mage.TryHurt(1000f);
            }
            TestFight.Wait(battle, 0.1f);

            Assert.AreEqual(BattlePhase.Lost, battle.Phase);
        }

        [Test]
        public void Skeleton_ReachingAMage_WarnsBeforeItHits()
        {
            Battle battle = TestFight.Create(OneSkeleton);
            battle.StartSwarm();
            bool hasWarned = false;
            for (int i = 0; i < 1000 && battle.Phase != BattlePhase.Lost; i++)
            {
                TestFight.Wait(battle, TestFight.Step);
                hasWarned |= battle.Crowd.Enemies[0].WarningSeconds > 0f;
                if (!hasWarned)
                {
                    Assert.AreEqual(100f, battle.Mages[1].Health);
                }
            }
            Assert.IsTrue(hasWarned);
            Assert.AreEqual(BattlePhase.Lost, battle.Phase);
        }

        [Test]
        public void Steam_AroundTheParty_HidesIt()
        {
            Battle battle = TestFight.Create(OneSkeleton);
            TestFight.Tick(battle, 0, new MageCommand { Rune = Element.Fire });
            TestFight.Tick(battle, 0, new MageCommand { Rune = Element.Water });
            TestFight.Tick(battle, 0, new MageCommand { CastAround = true });

            Assert.IsTrue(battle.Mages[0].IsHidden);
            Assert.IsFalse(battle.Mages[3].IsHidden);
        }
    }
}
