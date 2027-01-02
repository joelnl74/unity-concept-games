using System;
using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>The upgrade of each element: it changes what your magic does.</summary>
    public sealed class ElementBoonTests
    {
        private static readonly Vector2 Target = new Vector2(0f, 5f);

        [TestCase(true)]
        [TestCase(false)]
        public void BurningSteps_ADodge_LeavesFireWhereItBegan(bool hasBoon)
        {
            Battle battle = TestFight.Create();
            if (hasBoon)
            {
                battle.Mages[0].Improve(new BoonSettings { kind = BoonKind.BurningSteps, share = 0.5f, amount = 20f, reach = 1.2f });
            }
            Vector2 start = battle.Mages[0].Position;
            TestFight.Tick(battle, 0, new MageCommand { Move = Vector2.up, AimPoint = Target, Dodge = true });
            TestFight.Wait(battle, 0.3f);

            SpellZone fire = Find(battle, ZoneKind.Magma);
            Assert.AreEqual(hasBoon, fire.IsActive);
            if (hasBoon)
            {
                Assert.Less((fire.Position - start).magnitude, 0.3f);
                Assert.AreEqual(20f, fire.DamagePerSecond, 0.01f);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void KindSteam_HealsAFriendWhoStandsInIt(bool hasBoon)
        {
            Battle battle = TestFight.Create(Target);
            if (hasBoon)
            {
                battle.Mages[0].Improve(new BoonSettings { kind = BoonKind.KindSteam, share = 0.1f });
            }
            battle.Mages[1].TryHurt(50f);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water);
            battle.Mages[1].Place(Find(battle, ZoneKind.Steam).Position);
            float before = battle.Mages[1].HealthShare;
            TestFight.Wait(battle, 1f);

            Assert.AreEqual(hasBoon ? before + 0.1f : before, battle.Mages[1].HealthShare, 0.02f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LastSpark_AMarkedEnemyFalls_LightningStrikesTheNext(bool hasBoon)
        {
            Battle battle = CreateWithEnemies(Target, Target + new Vector2(3f, 0f));
            if (hasBoon)
            {
                battle.Mages[0].Improve(new BoonSettings { kind = BoonKind.LastSpark, share = 1f, amount = 2f, reach = 4f });
            }
            battle.Crowd.SetMark(0, Element.Storm, 0, 5f);
            float before = battle.Crowd.Enemies[1].Health;
            battle.Crowd.Hurt(0, 100000f);
            TestFight.Wait(battle, 0.1f);

            Assert.AreEqual(hasBoon, battle.Crowd.Enemies[1].Health < before);
        }

        [Test]
        public void LastSpark_MarkOfAFriendWithoutIt_DoesNothing()
        {
            Battle battle = CreateWithEnemies(Target, Target + new Vector2(3f, 0f));
            battle.Mages[0].Improve(new BoonSettings { kind = BoonKind.LastSpark, share = 1f, amount = 2f, reach = 4f });
            battle.Crowd.SetMark(0, Element.Storm, 1, 5f);
            float before = battle.Crowd.Enemies[1].Health;
            battle.Crowd.Hurt(0, 100000f);
            TestFight.Wait(battle, 0.1f);

            Assert.AreEqual(before, battle.Crowd.Enemies[1].Health);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GatheringStone_BringsEnemiesTogether(bool hasBoon)
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)SpellKind.EarthSmall].Push = 7f;
            spells[(int)SpellKind.EarthSmall].Radius = 3f;
            Battle battle = TestFight.Create(spells, new SwarmWave[0], Target + Vector2.left * 1.5f, Target + Vector2.right * 1.5f);
            if (hasBoon)
            {
                battle.Mages[0].Improve(new BoonSettings { kind = BoonKind.GatheringStone, share = 0.6f });
            }
            float before = Apart(battle);
            TestFight.Cast(battle, 0, Target, Element.Earth);

            Assert.AreEqual(hasBoon, Apart(battle) < before - 0.5f);
            Assert.AreEqual(!hasBoon, Apart(battle) > before + 0.5f);
        }

        private static float Apart(Battle battle) => (battle.Crowd.Enemies[0].Position - battle.Crowd.Enemies[1].Position).magnitude;

        private static Battle CreateWithEnemies(params Vector2[] places)
        {
            Battle battle = TestFight.Create();
            foreach (Vector2 place in places)
            {
                Assert.IsTrue(battle.Crowd.TrySpawn(place, EnemyKind.Skeleton));
            }
            return battle;
        }

        private static SpellZone Find(Battle battle, ZoneKind kind) => Array.Find(battle.Zones, zone => zone.IsActive && zone.Kind == kind);
    }
}
