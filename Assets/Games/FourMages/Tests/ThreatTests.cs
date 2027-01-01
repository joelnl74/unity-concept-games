using System;
using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class ThreatTests
    {
        [Test]
        public void Archer_ShowsALaneFirst_ThenTheArrowHits()
        {
            Battle battle = CreateWith(EnemyKind.Archer, new Vector2(-3.75f, 5f));
            WaitFor(battle, ThreatShape.Lane);
            Assert.AreEqual(1f, LowestHealth(battle), "The warning comes before the hit");
            TestFight.Wait(battle, 1.2f);
            Assert.Less(LowestHealth(battle), 1f);
        }

        [Test]
        public void Archer_WhoseTargetStepsAside_Misses()
        {
            Battle battle = CreateWith(EnemyKind.Archer, new Vector2(-20f, -3f));
            MoveFriendsAway(battle);
            WaitFor(battle, ThreatShape.Lane);
            float before = battle.Mages[0].HealthShare;
            for (int i = 0; i < 60; i++)
            {
                TestFight.Tick(battle, 0, new MageCommand { Move = Vector2.up });
            }
            Assert.AreEqual(before, battle.Mages[0].HealthShare);
        }

        [Test]
        public void Archer_BeatenDuringTheWarning_DoesNotShoot()
        {
            Battle battle = CreateWith(EnemyKind.Archer, new Vector2(-3.75f, 5f));
            WaitFor(battle, ThreatShape.Lane);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 1.5f);
            Assert.AreEqual(1f, LowestHealth(battle));
        }

        [Test]
        public void Bomber_BlowsUp_AndIsGone()
        {
            Battle battle = CreateWith(EnemyKind.Bomber, new Vector2(-3.75f, 2f));
            WaitFor(battle, ThreatShape.Circle);
            TestFight.Wait(battle, 0.6f);
            Assert.Less(LowestHealth(battle), 1f);
            Assert.AreEqual(0, battle.Crowd.SkeletonCount);
        }

        [Test]
        public void Bomber_Beaten_TakesTheEnemiesBesideItAlongAndNoMage()
        {
            Battle battle = CreateWith(EnemyKind.Bomber, new Vector2(-3.75f, 2f));
            battle.Crowd.TrySpawn(new Vector2(-3.75f, 3f), EnemyKind.Skeleton);
            battle.Crowd.Hurt(0, 1000f);
            TestFight.Wait(battle, 0.3f);
            Assert.AreEqual(0, battle.Crowd.SkeletonCount);
            Assert.AreEqual(1f, LowestHealth(battle));
        }

        [Test]
        public void Boss_CallsHelpTwice_AndEverybodyFallsWithIt()
        {
            Battle battle = CreateWith(EnemyKind.Boss, new Vector2(0f, 8f));
            for (int i = 0; i < 2; i++)
            {
                battle.Crowd.Hurt(0, 110f);
                TestFight.Wait(battle, 3f);
            }
            Assert.AreEqual(9, battle.Crowd.SkeletonCount, "The boss and two calls of four");
            battle.Crowd.Hurt(0, 110f);
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(0, battle.Crowd.SkeletonCount);
            Assert.AreEqual(BattlePhase.Won, battle.Phase);
        }

        [Test]
        public void Boss_BesideAMage_SlamsOnlyInFrontOfIt()
        {
            Battle battle = CreateWith(EnemyKind.Boss, new Vector2(-3.75f, 0f));
            WaitFor(battle, ThreatShape.Cone);
            Threat slam = Array.Find(battle.Threats, threat => threat.IsActive && threat.Shape == ThreatShape.Cone);
            Assert.IsTrue(slam.Covers(slam.Place + slam.Direction * 3f, 0f));
            Assert.IsFalse(slam.Covers(slam.Place - slam.Direction * 3f, 0f));
            Assert.IsFalse(slam.Covers(slam.Place + Vector2.Perpendicular(slam.Direction) * 3f, 0f));
        }

        [Test]
        public void Depth_OfEveryShape_IsZeroOutsideAndGrowsInward()
        {
            foreach (ThreatShape shape in (ThreatShape[])Enum.GetValues(typeof(ThreatShape)))
            {
                var threat = new Threat { Shape = shape, Direction = Vector2.up, Reach = 4f, Width = shape == ThreatShape.Cone ? 40f : 1f };
                Assert.AreEqual(0f, threat.DepthAt(new Vector2(6f, 0f), 0.5f));
                float inside = threat.DepthAt(new Vector2(0f, 1.5f), 0.5f);
                float edge = threat.DepthAt(new Vector2(0.9f, 1.5f), 0.5f);
                Assert.Greater(edge, 0f);
                Assert.Greater(inside, edge);
            }
        }

        /// <summary>A fight that is on, with one enemy of this kind.</summary>
        private static Battle CreateWith(EnemyKind kind, Vector2 place)
        {
            var wave = new SwarmWave { total = 1, atOnce = 20, perSecond = 100f };
            RoomSettings room = TestFight.Room(wave);
            room.bossPlace = place;
            room.doors = new[] { place };
            wave.archers = kind == EnemyKind.Archer ? 1 : 0;
            wave.bombers = kind == EnemyKind.Bomber ? 1 : 0;
            wave.bosses = kind == EnemyKind.Boss ? 1 : 0;
            room.waves = new[] { wave };
            Battle battle = TestFight.Create(new[] { room });
            battle.StartSwarm();
            TestFight.Wait(battle, 0.16f);
            Assert.AreEqual(1, battle.Crowd.SkeletonCount);
            return battle;
        }

        private static void WaitFor(Battle battle, ThreatShape shape)
        {
            for (int i = 0; i < 500; i++)
            {
                if (Array.Exists(battle.Threats, threat => threat.IsActive && threat.Shape == shape))
                {
                    return;
                }
                TestFight.Wait(battle, TestFight.Step);
            }
            Assert.Fail("No attack began");
        }

        private static void MoveFriendsAway(Battle battle)
        {
            for (int slot = 1; slot < Battle.PartySize; slot++)
            {
                battle.Mages[slot].Place(new Vector2(19f, slot));
            }
        }

        private static float LowestHealth(Battle battle)
        {
            float lowest = 1f;
            foreach (Mage mage in battle.Mages)
            {
                lowest = Mathf.Min(lowest, mage.HealthShare);
            }
            return lowest;
        }
    }
}
