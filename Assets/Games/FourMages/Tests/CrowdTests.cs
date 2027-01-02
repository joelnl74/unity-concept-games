using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>What a whole group does to one mage, and what a spell does to a whole group.</summary>
    public sealed class CrowdTests
    {
        private static readonly SwarmWave[] Eight = { new SwarmWave { total = 8, atOnce = 8, perSecond = 50f } };

        [Test]
        public void Attackers_OnOneMage_AreNeverMoreThanTheLimitButDoHit()
        {
            Battle battle = TestFight.Create(Eight);
            battle.StartSwarm();
            int most = 0;
            for (int i = 0; i < 1500 && !battle.IsOver; i++)
            {
                TestFight.Wait(battle, TestFight.Step);
                for (int slot = 0; slot < Battle.PartySize; slot++)
                {
                    most = Mathf.Max(most, CountAttackers(battle, slot));
                }
            }

            Assert.AreEqual(TestFight.AttackersPerMage, most);
            Assert.AreEqual(BattlePhase.Lost, battle.Phase, "Nobody fights back, so they have to win");
        }

        [Test]
        public void Maelstrom_WithLightning_PullsAsHardAsWithout()
        {
            float withLightning = MeanDistanceAfterMaelstrom(100);
            float without = MeanDistanceAfterMaelstrom(0);

            Assert.AreEqual(without, withLightning, 0.05f);
        }

        private static float MeanDistanceAfterMaelstrom(int jumps)
        {
            SpellSettings[] spells = TestFight.Spells();
            ref SpellSettings maelstrom = ref spells[(int)SpellKind.Maelstrom];
            maelstrom.Radius = 20f;
            maelstrom.Push = -3f;
            maelstrom.ChainJumps = jumps;
            maelstrom.ChainRange = 20f;
            maelstrom.Damage = 0f;
            Battle battle = TestFight.Create(spells, Eight);
            battle.StartSwarm();
            TestFight.Wait(battle, 0.5f);
            var centre = new Vector2(0f, 2f);
            TestFight.Cast(battle, 0, centre, Element.Water, Element.Storm, Element.Earth);
            return MeanDistance(battle, centre);
        }

        private static int CountAttackers(Battle battle, int slot)
        {
            int count = 0;
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                count += enemy.IsAlive && enemy.WarningSeconds > 0f && enemy.TargetSlot == slot ? 1 : 0;
            }
            return count;
        }

        private static float MeanDistance(Battle battle, Vector2 centre)
        {
            float sum = 0f;
            int count = 0;
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                if (enemy.IsAlive)
                {
                    sum += (enemy.Position - centre).magnitude;
                    count++;
                }
            }
            return sum / count;
        }
    }
}
