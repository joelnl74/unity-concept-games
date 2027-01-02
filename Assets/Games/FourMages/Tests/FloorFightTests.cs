using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>The dungeon with the real numbers, from the first landing to the way out behind the boss.</summary>
    public sealed class FloorFightTests
    {
        private const string ConfigFolder = "Assets/Games/FourMages/Config/";
        private const float LongestSeconds = 1200f;
        private const float StuckSeconds = 25f;
        private const float MageRadius = 0.4f;

        private static readonly string[] Floors = { "NorthWalk", "Ossuary", "DrownedWorks" };

        // Metres from the middle of each floor, from its start to its stairs: the dangerous way and the long one
        private static readonly Vector2[][] ShortRoutes =
        {
            new[]
            {
                new Vector2(-33.5f, -18f), new Vector2(-7.5f, -18f), new Vector2(-7.5f, -10f), new Vector2(16.5f, -10f),
                new Vector2(16.5f, -6f), new Vector2(31.5f, -6f)
            },
            new[]
            {
                new Vector2(-31.5f, 11f), new Vector2(-11.5f, 11f), new Vector2(-11.5f, 5f), new Vector2(-5.5f, 5f),
                new Vector2(-5.5f, -13f), new Vector2(15.5f, -15f), new Vector2(24.5f, -15f)
            },
            new[]
            {
                new Vector2(-40.5f, -6f), new Vector2(-18.5f, -6f), new Vector2(-15.5f, -10f), new Vector2(-3.5f, -10f),
                new Vector2(4.5f, -6f), new Vector2(30.5f, -6f), new Vector2(30.5f, 12f), new Vector2(33.5f, 12f)
            }
        };
        private static readonly Vector2[][] LongRoutes =
        {
            new[]
            {
                new Vector2(-33.5f, -18f), new Vector2(-7.5f, -18f), new Vector2(-7.5f, 11f), new Vector2(16.5f, 11f),
                new Vector2(16.5f, -6f), new Vector2(31.5f, -6f)
            },
            new[]
            {
                new Vector2(-31.5f, 11f), new Vector2(-5.5f, 13f), new Vector2(9.5f, 13f), new Vector2(31.5f, 13f),
                new Vector2(31.5f, -9f), new Vector2(24.5f, -9f)
            },
            new[]
            {
                new Vector2(-40.5f, -6f), new Vector2(-18.5f, -6f), new Vector2(-15.5f, 0f), new Vector2(-3.5f, 1f),
                new Vector2(-3.5f, 21f), new Vector2(18.5f, 21f), new Vector2(33.5f, 21f)
            }
        };

        [Test]
        public void EverySpawnPlace_OnTheFloor_LeadsToEveryRoom([ValueSource(nameof(Floors))] string floorName, [Values(0.4f, 0.7f)] float radius)
        {
            FloorSettings floor = LoadFloor(floorName);
            var field = new PathField(floor.Grid, radius);
            field.Aim(floor.StartPlaces[0]);
            Assert.IsTrue(field.CanReach(floor.Stair), "The stair");
            foreach (FloorEncounter encounter in floor.Encounters)
            {
                for (int set = 0; set < encounter.SetCount; set++)
                {
                    foreach (SpawnGroup group in encounter.GroupsOf(set))
                    {
                        foreach (Vector2 point in group.points)
                        {
                            Assert.IsTrue(field.CanReach(point), $"{encounter.title}, way {set}: {group.gate} {point}");
                        }
                    }
                }
            }
        }

        [TestCase("NorthWalk", 1)]
        [TestCase("Ossuary", FloorRun.ElementCount)]
        [TestCase("DrownedWorks", FloorRun.ElementCount)]
        public void OpenElements_OfANewMage_GrowOnTheFirstFloorOnly(string floorName, int atTheStart)
        {
            FloorSettings floor = LoadFloor(floorName);
            Assert.AreEqual(atTheStart, floor.OpenElements);
            Assert.GreaterOrEqual(floor.OpenElements + floor.Encounters.Length, FloorRun.ElementCount);
        }

        [Test]
        public void EveryFight_InAnotherWay_HasNoMoreEnemiesAndTheSameBoss([ValueSource(nameof(Floors))] string floorName)
        {
            foreach (FloorEncounter encounter in LoadFloor(floorName).Encounters)
            {
                Assert.AreEqual(3, encounter.SetCount, encounter.title);
                for (int set = 1; set < encounter.SetCount; set++)
                {
                    Assert.LessOrEqual(CountEnemies(encounter.GroupsOf(set)), CountEnemies(encounter.groups), $"{encounter.title}, way {set}");
                    Assert.AreEqual(CountBosses(encounter.groups), CountBosses(encounter.GroupsOf(set)), encounter.title);
                }
            }
        }

        [Test]
        public void BossRoom_WithItsDoorsShut_HoldsTheWholeFightAndTheStair([Values(0.05f, 0.4f)] float radius)
        {
            FloorSettings floor = LoadFloor("DrownedWorks");
            int boss = floor.Encounters.Length - 1;
            ClosedRoom room = floor.ClosedRoomOf(boss);
            Assert.IsNotNull(room, "The boss shuts its doors");
            var field = new PathField(room.Grid, radius);
            field.Aim(floor.Encounters[boss].zone.center);
            for (int set = 0; set < floor.Encounters[boss].SetCount; set++)
            {
                foreach (SpawnGroup group in floor.Encounters[boss].GroupsOf(set))
                {
                    foreach (Vector2 point in group.points)
                    {
                        Assert.IsTrue(room.IsInside(point) && field.CanReach(point), $"Way {set}: {point}");
                    }
                }
            }
            Assert.IsTrue(room.IsInside(floor.Stair) && field.CanReach(floor.Stair), "The stair");
            Assert.IsFalse(room.IsInside(floor.StartPlaces[0]), "The start");
            Assert.IsFalse(field.CanReach(floor.StartPlaces[0]), "A gap in a door");
            foreach (DoorSettings door in room.Doors)
            {
                Assert.IsFalse(room.IsInside(door.opening.center - door.inward), $"Outside the door at {door.opening}");
                Assert.IsTrue(room.IsInside(door.opening.center + door.inward), $"Inside the door at {door.opening}");
                Assert.IsTrue(floor.Grid.RoomAt(floor.Grid.CellAt(door.opening.center), true) > 0f, "Open before the fight");
            }
        }

        private static int CountEnemies(SpawnGroup[] groups)
        {
            int count = 0;
            foreach (SpawnGroup group in groups)
            {
                count += group.skeletons + group.runners + group.brutes + group.archers + group.bombers;
            }
            return count;
        }

        private static int CountBosses(SpawnGroup[] groups)
        {
            int count = 0;
            foreach (SpawnGroup group in groups)
            {
                count += group.bosses;
            }
            return count;
        }

        [Test]
        public void EveryPlace_WhereAMageCanStand_HasAWayOut([ValueSource(nameof(Floors))] string floorName)
        {
            FloorSettings floor = LoadFloor(floorName);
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
        public void Stair_WithoutMeetingItsGuards_CannotBeReached([ValueSource(nameof(Floors))] string floorName)
        {
            FloorSettings floor = LoadFloor(floorName);
            WalkGrid grid = floor.Grid;
            int start = grid.FindNearest(floor.StartPlaces[0], MageRadius, true);
            var seen = new HashSet<int> { start };
            var open = new Queue<int>(seen);
            while (open.Count > 0)
            {
                int cell = open.Dequeue();
                Vector2 place = grid.MiddleOf(cell);
                Assert.Greater((place - floor.Stair).magnitude, floor.StairReach, "Somebody can walk round the guards, to a stair that stays closed");
                foreach (int side in new[] { cell - 1, cell + 1, cell - grid.Width, cell + grid.Width })
                {
                    if (grid.RoomAt(side, true) >= MageRadius && !IsWithTheGuards(floor, grid.MiddleOf(side)) && seen.Add(side))
                    {
                        open.Enqueue(side);
                    }
                }
            }
        }

        [Test]
        public void Party_OnEitherRoute_GetsThroughAllFloors([Values(false, true)] bool takesTheLongWay, [Values(1, 2)] int seed)
        {
            Battle battle = Play(takesTheLongWay, seed, out string story);
            TestContext.WriteLine(story);
            Assert.AreEqual(BattlePhase.Won, battle.Phase, story);
        }

        private static Battle Play(bool takesTheLongWay, int seed, out string story)
        {
            AiMageConfig ai = Load<AiMageConfig>("AiMageConfig");
            FloorSettings[] floors = System.Array.ConvertAll(Floors, LoadFloor);
            var battle = new Battle(LoadSettings(floors), new[] { 0 }, seed);
            var player = new ScriptedPlayer(ai.ToSettings(), battle.Mages[0], true, seed);
            var friends = new AiParty(ai, battle, seed * 10);
            Vector2[][] routes = takesTheLongWay ? LongRoutes : ShortRoutes;
            List<Vector2> way = null;
            PathField field = null;
            int shownFloor = -1;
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
                if (battle.RoomNumber != shownFloor)
                {
                    shownFloor = battle.RoomNumber;
                    way = new List<Vector2>(routes[shownFloor]) { floors[shownFloor].Stair };
                    field = new PathField(floors[shownFloor].Grid, 0.4f);
                    next = 0;
                }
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
                    notes.Add($"{time:0}s floor {battle.RoomNumber + 1} {phase} {battle.Floor.FightTitle} left {battle.EnemiesLeft}");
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
            Assert.GreaterOrEqual(wasOffered, battle.Phase == BattlePhase.Won ? 3 : 0, "Upgrades: " + story);
            return battle;
        }

        private static bool IsWithTheGuards(FloorSettings floor, Vector2 place)
        {
            return System.Array.Exists(floor.Encounters, each => each.guardsTheStair && each.zone.Contains(place));
        }

        private static FloorSettings LoadFloor(string name) => Load<FloorConfig>(name).ToSettings();

        private static BattleSettings LoadSettings(FloorSettings[] floors)
        {
            return new BattleSettings(
                Load<MageConfig>("MageConfig").ToSettings(),
                Load<EnemyConfig>("EnemyConfig").ToSettings(),
                Load<ComboConfig>("ComboConfig").ToSettings(),
                Load<SwarmConfig>("NorthWalkSwarm").ToSettings(),
                Load<SpellBook>("SpellBook").ToSettings(),
                floors);
        }

        private static T Load<T>(string name) where T : ScriptableObject
        {
            return AssetDatabase.LoadAssetAtPath<T>($"{ConfigFolder}{name}.asset");
        }
    }
}
