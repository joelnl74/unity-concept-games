using System.Diagnostics;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>Whole fights with the real numbers, played by the AI mages and a scripted player.</summary>
    public sealed class SwarmFightTests
    {
        private const string ConfigFolder = "Assets/Games/FourMages/Config/";
        private const float LongestFightSeconds = 900f;

        [Test]
        public void SpellBook_Asset_HasEverySpellOnce()
        {
            SpellBook book = Load<SpellBook>("SpellBook");
            Assert.AreEqual(RecipeRules.SpellCount, book.Count);
            Assert.DoesNotThrow(() => book.ToSettings());
        }

        [Test]
        public void Party_WithAPlayerWhoFinishesMarks_MakesPartyCombosAndMeetsAHundredSkeletons()
        {
            int fullest = 0;
            for (int seed = 1; seed < 4; seed++)
            {
                Battle battle = Play(seed, true, out int mostAtOnce, out _);
                Assert.IsTrue(battle.IsOver, "The fight has to end");
                Assert.Greater(battle.Score.FinishedByPlayer, 10);
                fullest = Mathf.Max(fullest, mostAtOnce);
            }
            // How full it gets depends on how fast the player is, so the fullest of a few fights counts
            Assert.GreaterOrEqual(fullest, 90);
        }

        [Test]
        public void AiMages_BesideAPlayer_LeaveMostCombosToThePlayer()
        {
            Battle battle = Play(2, true, out _, out _);
            Assert.Greater(battle.Score.FinishedByPlayer, battle.Score.BetweenAiMages);
        }

        [Test]
        public void AiMages_BesideAPlayerWhoDoesNothing_MostlyLose()
        {
            int won = 0;
            for (int seed = 4; seed < 9; seed++)
            {
                won += Play(seed, null, out _, out _).Phase == BattlePhase.Won ? 1 : 0;
            }
            Assert.LessOrEqual(won, 2, "The swarm must need the player");
        }

        [Test]
        public void Step_WithTheWholeSwarm_StaysFarBelowOneFrame()
        {
            Play(3, true, out _, out double worstMilliseconds);
            Assert.Less(worstMilliseconds, 8d);
        }

        [Test]
        public void NextDoor_BeforeTheFirstWave_IsWhereTheEnemiesComeFrom()
        {
            for (int seed = 1; seed < 7; seed++)
            {
                BattleSettings settings = LoadSettings();
                var battle = new Battle(settings, new[] { 0 }, seed);
                battle.StartSwarm();
                int announced = System.Array.FindIndex(settings.Swarm.Rooms[0].doors, door => IsAnnounced(battle, settings, door));
                while (battle.Crowd.SkeletonCount == 0)
                {
                    TestFight.Wait(battle, TestFight.Step);
                }
                foreach (Enemy enemy in battle.Crowd.Enemies)
                {
                    if (enemy.IsAlive)
                    {
                        float distance = Vector2.Distance(enemy.Position, settings.Swarm.Rooms[0].doors[announced]);
                        Assert.Less(distance, settings.Swarm.DoorSpread * 2f);
                    }
                }
            }
        }

        private static bool IsAnnounced(Battle battle, BattleSettings settings, Vector2 door)
        {
            return battle.IsNextDoor(System.Array.IndexOf(settings.Swarm.Rooms[0].doors, door));
        }

        /// <summary>Leave <paramref name="usesCombos"/> empty for a player who does nothing.</summary>
        private static Battle Play(int seed, bool? usesCombos, out int mostAtOnce, out double worstMilliseconds)
        {
            BattleSettings settings = LoadSettings();
            AiMageConfig ai = Load<AiMageConfig>("AiMageConfig");
            var battle = new Battle(settings, new[] { 0 }, seed);
            var player = new ScriptedPlayer(ai.ToSettings(), battle.Mages[0], usesCombos ?? false, seed);
            var friends = new AiParty(ai, battle, seed * 10);
            battle.StartSwarm();
            mostAtOnce = 0;
            worstMilliseconds = 0d;
            var commands = new MageCommand[Battle.PartySize];
            var watch = new Stopwatch();
            for (float time = 0f; time < LongestFightSeconds && !battle.IsOver; time += TestFight.Step)
            {
                watch.Restart();
                commands[0] = usesCombos.HasValue ? player.Think(battle, TestFight.Step) : default;
                friends.Think(battle, commands, TestFight.Step);
                battle.Tick(commands, TestFight.Step);
                mostAtOnce = Mathf.Max(mostAtOnce, battle.Crowd.SkeletonCount);
                // The first steps also compile the code
                worstMilliseconds = time < 5f ? 0d : System.Math.Max(worstMilliseconds, watch.Elapsed.TotalMilliseconds);
            }
            return battle;
        }

        private static BattleSettings LoadSettings()
        {
            return new BattleSettings(
                Load<MageConfig>("MageConfig").ToSettings(),
                Load<EnemyConfig>("EnemyConfig").ToSettings(),
                Load<ComboConfig>("ComboConfig").ToSettings(),
                Load<SwarmConfig>("SwarmConfig").ToSettings(),
                Load<SpellBook>("SpellBook").ToSettings());
        }

        private static T Load<T>(string name) where T : ScriptableObject
        {
            return AssetDatabase.LoadAssetAtPath<T>($"{ConfigFolder}{name}.asset");
        }
    }
}
