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
            Battle battle = Play(1, true, out int mostAtOnce, out _);
            Assert.IsTrue(battle.IsOver, "The fight has to end");
            Assert.Greater(battle.Score.FinishedByPlayer, 10);
            Assert.GreaterOrEqual(mostAtOnce, 90);
        }

        [Test]
        public void AiMages_BesideAPlayer_LeaveMostCombosToThePlayer()
        {
            Battle battle = Play(2, true, out _, out _);
            Assert.Greater(battle.Score.FinishedByPlayer, battle.Score.BetweenAiMages);
        }

        [Test]
        public void AiMages_BesideAPlayerWhoDoesNothing_Lose()
        {
            Battle battle = Play(4, null, out _, out _);
            Assert.AreEqual(BattlePhase.Lost, battle.Phase, "The swarm must need the player");
        }

        [Test]
        public void Step_WithTheWholeSwarm_StaysFarBelowOneFrame()
        {
            Play(3, true, out _, out double worstMilliseconds);
            Assert.Less(worstMilliseconds, 8d);
        }

        /// <summary>Leave <paramref name="usesCombos"/> empty for a player who does nothing.</summary>
        private static Battle Play(int seed, bool? usesCombos, out int mostAtOnce, out double worstMilliseconds)
        {
            var settings = new BattleSettings(
                Load<MageConfig>("MageConfig").ToSettings(),
                Load<EnemyConfig>("EnemyConfig").ToSettings(),
                Load<ComboConfig>("ComboConfig").ToSettings(),
                Load<SwarmConfig>("SwarmConfig").ToSettings(),
                Load<SpellBook>("SpellBook").ToSettings());
            AiMageConfig ai = Load<AiMageConfig>("AiMageConfig");
            var battle = new Battle(settings, new[] { 0 }, seed);
            var player = new ScriptedPlayer(ai.ToSettings(), battle.Mages[0], usesCombos ?? false);
            var friends = new AiMage[Battle.PartySize - 1];
            for (int i = 0; i < friends.Length; i++)
            {
                friends[i] = new AiMage(ai.ToSettings(), battle.Mages[i + 1], ai.FavouriteOf(i), seed * 10 + i);
            }
            battle.StartSwarm();
            mostAtOnce = 0;
            worstMilliseconds = 0d;
            var commands = new MageCommand[Battle.PartySize];
            var watch = new Stopwatch();
            for (float time = 0f; time < LongestFightSeconds && !battle.IsOver; time += TestFight.Step)
            {
                watch.Restart();
                commands[0] = usesCombos.HasValue ? player.Think(battle, TestFight.Step) : default;
                for (int i = 0; i < friends.Length; i++)
                {
                    commands[i + 1] = friends[i].Think(battle, TestFight.Step);
                }
                battle.Tick(commands, TestFight.Step);
                mostAtOnce = Mathf.Max(mostAtOnce, battle.Crowd.SkeletonCount);
                // The first steps also compile the code
                worstMilliseconds = time < 5f ? 0d : System.Math.Max(worstMilliseconds, watch.Elapsed.TotalMilliseconds);
            }
            return battle;
        }

        private static T Load<T>(string name) where T : ScriptableObject
        {
            return AssetDatabase.LoadAssetAtPath<T>($"{ConfigFolder}{name}.asset");
        }
    }
}
