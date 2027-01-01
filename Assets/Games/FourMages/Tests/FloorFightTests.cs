using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>The North Walk with the real numbers, from the landing to the stair down.</summary>
    public sealed class FloorFightTests
    {
        private const string ConfigFolder = "Assets/Games/FourMages/Config/";
        private const float LongestSeconds = 600f;
        private const float StuckSeconds = 25f;

        // Metres from the middle of the floor: through the weight crossing, and past the library and the gallery
        private static readonly Vector2[] ShortRoute = { new Vector2(-7.5f, -10f), new Vector2(16.5f, -10f), new Vector2(31.5f, -6f) };
        private static readonly Vector2[] LongRoute =
        {
            new Vector2(-7.5f, 11f), new Vector2(12.5f, 14.8f), new Vector2(16.5f, 11f), new Vector2(16.5f, -6f), new Vector2(31.5f, -6f)
        };

        [Test]
        public void EverySpawnPlace_OnTheFloor_LeadsToEveryRoom([Values(0.4f, 0.7f)] float radius)
        {
            FloorSettings floor = LoadFloor();
            var field = new PathField(floor.Grid, radius);
            field.Aim(floor.StartPlaces[0]);
            Assert.IsTrue(field.CanReach(floor.Stair), "The stair");
            foreach (FloorEncounter encounter in floor.Encounters)
            {
                foreach (SpawnGroup group in encounter.groups)
                {
                    foreach (Vector2 point in group.points)
                    {
                        Assert.IsTrue(field.CanReach(point), $"{encounter.title}: {group.gate} {point}");
                    }
                }
            }
        }

        [Test]
        public void EveryPlace_WhereAMageCanStand_HasAWayOut()
        {
            FloorSettings floor = LoadFloor();
            var field = new PathField(floor.Grid, 0.4f);
            field.Aim(floor.Stair);
            for (int cell = 0; cell < floor.Grid.Count; cell++)
            {
                // Wherever a push ends, the mage lands somewhere it can walk away from
                Vector2 place = floor.Grid.KeepInside(floor.Grid.MiddleOf(cell), 0.4f, true);
                if (floor.Grid.RoomAt(cell, true) > 0f)
                {
                    Assert.AreNotEqual(Vector2.zero, field.DirectionFrom(place, true), $"Stuck at {place}");
                }
            }
        }

        [Test]
        public void Party_OnEitherRoute_GetsDownTheStair([Values(false, true)] bool takesTheLongWay, [Values(1, 2, 3)] int seed)
        {
            Battle battle = Play(takesTheLongWay, seed, out string story);
            TestContext.WriteLine(story);
            Assert.IsTrue(battle.IsOver, story);
        }

        private static Battle Play(bool takesTheLongWay, int seed, out string story)
        {
            AiMageConfig ai = Load<AiMageConfig>("AiMageConfig");
            FloorSettings floor = LoadFloor();
            var battle = new Battle(LoadSettings(floor), new[] { 0 }, seed);
            var player = new ScriptedPlayer(ai.ToSettings(), battle.Mages[0], true, seed);
            var friends = new AiParty(ai, battle, seed * 10);
            var way = new List<Vector2>(takesTheLongWay ? LongRoute : ShortRoute) { floor.Stair };
            var field = new PathField(floor.Grid, 0.4f);
            var commands = new MageCommand[Battle.PartySize];
            var notes = new List<string>();
            int next = 0;
            float farthestFriend = 0f;
            float fightSeconds = 0f;
            float time = 0f;
            int falls = 0;
            int wasOffered = 0;
            bool isOpen = false;
            BattlePhase phase = battle.Phase;
            for (; time < LongestSeconds && !battle.IsOver; time += TestFight.Step)
            {
                Vector2 self = battle.Mages[0].Position;
                commands[0] = player.Think(battle, TestFight.Step);
                fightSeconds = battle.Phase == BattlePhase.Fighting ? fightSeconds + TestFight.Step : 0f;
                // A player who sees nobody for long goes looking
                if (battle.Phase == BattlePhase.Exploring || fightSeconds > StuckSeconds * 2f)
                {
                    if (next < way.Count - 1 && (way[next] - self).magnitude < 0.6f)
                    {
                        next++;
                    }
                    field.Aim(way[next]);
                    commands[0].Move = field.DirectionFrom(self, true);
                }
                if (battle.Floor.Boons.IsOpen)
                {
                    commands[0].Rune = Element.Fire;
                }
                wasOffered += battle.Floor.Boons.IsOpen && !isOpen ? 1 : 0;
                isOpen = battle.Floor.Boons.IsOpen;
                friends.Think(battle, commands, TestFight.Step);
                battle.Tick(commands, TestFight.Step);
                foreach (BattleEvent happened in battle.Events)
                {
                    falls += happened.Kind == BattleEventKind.MageFell ? 1 : 0;
                }
                for (int i = 1; i < Battle.PartySize && battle.Phase == BattlePhase.Exploring; i++)
                {
                    farthestFriend = Mathf.Max(farthestFriend, (battle.Mages[i].Position - battle.Mages[0].Position).magnitude);
                }
                if (battle.Phase != phase)
                {
                    phase = battle.Phase;
                    notes.Add($"{time:0}s {phase} {battle.Floor.FightTitle} left {battle.EnemiesLeft}");
                }
            }
            notes.Add($"end {time:0}s {battle.Phase} left {battle.EnemiesLeft} falls {falls} farthest friend {farthestFriend:0.0} m");
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                if (!battle.IsOver && enemy.IsAlive)
                {
                    notes.Add($"{enemy.Kind} at {enemy.Position}");
                }
            }
            story = string.Join("; ", notes);
            Assert.AreEqual(takesTheLongWay ? 2 : 1, wasOffered, "Upgrades: " + story);
            return battle;
        }

        private static FloorSettings LoadFloor() => Load<FloorConfig>("NorthWalk").ToSettings();

        private static BattleSettings LoadSettings(FloorSettings floor)
        {
            return new BattleSettings(
                Load<MageConfig>("MageConfig").ToSettings(),
                Load<EnemyConfig>("EnemyConfig").ToSettings(),
                Load<ComboConfig>("ComboConfig").ToSettings(),
                Load<SwarmConfig>("NorthWalkSwarm").ToSettings(),
                Load<SpellBook>("SpellBook").ToSettings(),
                floor);
        }

        private static T Load<T>(string name) where T : ScriptableObject
        {
            return AssetDatabase.LoadAssetAtPath<T>($"{ConfigFolder}{name}.asset");
        }
    }
}
