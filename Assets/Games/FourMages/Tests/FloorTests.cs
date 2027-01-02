using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>Walls, ways around them, and fights that begin when you walk in.</summary>
    public sealed class FloorTests
    {
        private const float Radius = 0.4f;

        // Two rooms with a wall between them and an opening at the top. Cells of half a metre.
        private static readonly string[] TwoRooms = MakeTwoRooms();

        [Test]
        public void KeepInside_AtAWall_LeavesRoomForTheBody()
        {
            var grid = new WalkGrid(TwoRooms, 0.5f);
            Vector2 kept = grid.KeepInside(new Vector2(-0.6f, -3f), Radius, true);
            Assert.AreEqual(-0.5f - Radius, kept.x, 0.01f);
            Assert.AreEqual(-3f, kept.y, 0.01f);
        }

        [TestCase(0.4f)]
        [TestCase(1.2f)]
        public void Push_ToAGoalBehindAWall_StopsAtTheWall(float radius)
        {
            var arena = new Arena(TestFight.Room(), new WalkGrid(TwoRooms, 0.5f));
            Vector2 pushed = arena.Push(new Vector2(-2f, -3f), new Vector2(0.4f, -3f), radius);
            Assert.AreEqual(-0.5f - radius, pushed.x, 0.01f);
        }

        [Test]
        public void Boss_PressedIntoACornerByTwoHeroes_StaysInItsRoom()
        {
            Battle battle = CreateFloor(0, 1);
            var corner = new Vector2(-0.5f, -5.5f);
            battle.Crowd.TrySpawn(corner + new Vector2(-1.3f, 1.3f), EnemyKind.Boss);
            battle.Mages[0].Place(corner + new Vector2(-3.5f, 0.6f));
            battle.Mages[1].Place(corner + new Vector2(-0.6f, 3.5f));
            var commands = new MageCommand[Battle.PartySize];
            int boss = battle.Crowd.FindBoss();
            for (float time = 0f; time < 20f; time += TestFight.Step)
            {
                // They walk through it and back again, each at its own pace
                commands[0].Move = new Vector2(Mathf.Sin(time * 2f) > -0.5f ? 1f : -1f, -0.2f);
                commands[1].Move = new Vector2(0.2f, Mathf.Sin(time * 3f) > -0.5f ? -1f : 1f);
                battle.Tick(commands, TestFight.Step);
                battle.Mages[0].Heal(1f);
                battle.Mages[1].Heal(1f);
                Vector2 place = battle.Crowd.Enemies[boss].Position;
                Assert.Less(place.x, 0f, $"Through the wall after {time} seconds");
                Assert.Greater(place.y, -6f);
            }
        }

        [Test]
        public void KeepInside_ForAMage_StaysOutOfADarkPassage()
        {
            var grid = new WalkGrid(new[] { "000000", "011220", "011220", "000000" }, 1f);
            var place = new Vector2(1.5f, 0f);
            Assert.AreEqual(place, grid.KeepInside(place, Radius, false));
            Assert.Less(grid.KeepInside(place, Radius, true).x, 0f);
        }

        [Test]
        public void IsKerb_OnTheRimOfAPool_IsStillAPlaceToWalk()
        {
            var grid = new WalkGrid(new[] { "1111", "1111", "1111", "1111" }, 1f, new[] { "0000", "0100", "0000", "0000" });
            int rim = grid.CellAt(new Vector2(-0.5f, 0.5f));
            Assert.IsTrue(grid.IsKerb(rim));
            Assert.Greater(grid.RoomAt(rim, true), 0f);
            Assert.IsFalse(grid.IsKerb(grid.CellAt(new Vector2(0.5f, 0.5f))));
        }

        [Test]
        public void Arena_WithAWallBetween_StopsSightAndSpells()
        {
            var arena = new Arena(TestFight.Room(), new WalkGrid(TwoRooms, 0.5f));
            Assert.IsFalse(arena.CanSee(new Vector2(-5f, -3f), new Vector2(5f, -3f)));
            Assert.IsTrue(arena.CanSee(new Vector2(-5f, -3f), new Vector2(-2f, 3f)));
            Assert.AreEqual(4.5f, arena.SpellReachOf(new Vector2(-5f, -3f), Vector2.right, 12f), 0.3f);
        }

        [Test]
        public void PathField_ToTheOtherRoom_LeadsThroughTheOpening()
        {
            var grid = new WalkGrid(TwoRooms, 0.5f);
            var field = new PathField(grid, Radius);
            var goal = new Vector2(5f, -4f);
            field.Aim(goal);
            var place = new Vector2(-5f, -4f);
            for (int i = 0; i < 400 && (goal - place).magnitude > 0.3f; i++)
            {
                place = grid.KeepInside(place + field.DirectionFrom(place, true) * 0.1f, Radius, true);
            }
            Assert.Less((goal - place).magnitude, 0.3f);
        }

        [Test]
        public void Floor_WhenAPlayerWalksIn_BeginsTheFightOnceAndOpensTheStair()
        {
            Battle battle = CreateFloor();
            Assert.AreEqual(BattlePhase.Exploring, battle.Phase);
            Assert.IsFalse(battle.Floor.IsStairOpen);
            battle.Mages[0].Place(new Vector2(5f, 0f));
            TestFight.Wait(battle, 1.5f);
            Assert.AreEqual(BattlePhase.Fighting, battle.Phase);
            Assert.AreEqual(3, battle.EnemiesLeft);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(BattlePhase.Exploring, battle.Phase);
            Assert.IsTrue(battle.Floor.IsStairOpen);
            battle.Mages[0].Place(new Vector2(5f, -4f));
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(BattlePhase.Won, battle.Phase);
        }

        [Test]
        public void Floor_WithTwoPlayers_BeginsForEitherButNotForAFriend()
        {
            Battle battle = CreateFloor(0, 2);
            battle.Mages[1].Place(new Vector2(5f, 0f));
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(BattlePhase.Exploring, battle.Phase);
            battle.Mages[2].Place(new Vector2(5f, 0f));
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(BattlePhase.Fighting, battle.Phase);
        }

        [Test]
        public void Stair_WithAFloorBelow_TakesThePartyAndItsUpgradesAlong()
        {
            FloorSettings top = MakeFloor(new SpawnGroup { points = new[] { new Vector2(5f, 4f) }, skeletons = 1 });
            top.Boons = new BoonSettings[BoonOffer.Choices];
            FloorSettings below = MakeFloor(new SpawnGroup { points = new[] { new Vector2(5f, 4f) }, skeletons = 2 });
            Battle battle = TestFight.Create(new[] { top, below }, new[] { 0 });
            BoonOffer boons = battle.Floor.Boons;
            battle.Mages[0].Place(new Vector2(5f, 0f));
            TestFight.Wait(battle, 0.5f);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 0.1f);
            battle.Mages[0].Place(new Vector2(5f, -4f));
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(BattlePhase.Travelling, battle.Phase);
            TestFight.Wait(battle, 0.3f);
            Assert.AreEqual(BattlePhase.Exploring, battle.Phase);
            Assert.AreEqual(1, battle.RoomNumber);
            Assert.AreSame(boons, battle.Floor.Boons);
            Assert.AreEqual(0, battle.Floor.Begun);
            Assert.Less((battle.Mages[0].Position - below.StartPlaces[0]).magnitude, 0.5f);
        }

        [Test]
        public void Stair_WithTwoPlayers_WaitsUntilBothAreThere()
        {
            Battle battle = CreateClearedFloor(0, 2);
            battle.Mages[0].Place(new Vector2(5f, -4f));
            TestFight.Wait(battle, 1f);
            Assert.AreEqual(BattlePhase.Exploring, battle.Phase);
            Assert.IsTrue(battle.Stair.IsWaiting);
            Assert.AreEqual(1, battle.Stair.Here);
            Assert.AreEqual(2, battle.Stair.People);
            Assert.IsTrue(battle.IsAwaitedAtStair(battle.Mages[2], out _));
            Assert.IsFalse(battle.IsAwaitedAtStair(battle.Mages[0], out _));
            battle.Mages[2].Place(new Vector2(5f, -4f));
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(BattlePhase.Won, battle.Phase);
        }

        [Test]
        public void Stair_WhenTheOtherPlayerNeverComes_GoesAfterTheWait()
        {
            Battle battle = CreateClearedFloor(0, 2);
            battle.Mages[0].Place(new Vector2(5f, -4f));
            TestFight.Wait(battle, TestFight.GatherSeconds - 0.5f);
            Assert.AreEqual(BattlePhase.Exploring, battle.Phase);
            TestFight.Wait(battle, 1f);
            Assert.AreEqual(BattlePhase.Won, battle.Phase);
        }

        [Test]
        public void Stair_WhenThePlayerStepsAway_StartsTheWaitAgain()
        {
            Battle battle = CreateClearedFloor(0, 2);
            battle.Mages[0].Place(new Vector2(5f, -4f));
            TestFight.Wait(battle, TestFight.GatherSeconds - 0.5f);
            battle.Mages[0].Place(new Vector2(5f, 0f));
            TestFight.Wait(battle, 0.1f);
            Assert.IsFalse(battle.Stair.IsWaiting);
            battle.Mages[0].Place(new Vector2(5f, -4f));
            TestFight.Wait(battle, 1f);
            Assert.AreEqual(BattlePhase.Exploring, battle.Phase);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Stair_WhenTheOtherPlayerFellOrLeft_DoesNotWait(bool isDown)
        {
            Battle battle = CreateClearedFloor(0, 2);
            if (isDown)
            {
                battle.Mages[2].TryHurt(1000f);
            }
            else
            {
                battle.SetPeople(1);
            }
            battle.Mages[0].Place(new Vector2(5f, -4f));
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(BattlePhase.Won, battle.Phase);
        }

        [Test]
        public void Boss_WhenItFalls_TakesEverybodyAlongAndNobodyElseComes()
        {
            var hall = new SpawnGroup { points = new[] { new Vector2(5f, 2f) }, bosses = 1 };
            var gate = new SpawnGroup { points = new[] { new Vector2(8f, 4f) }, skeletons = 9 };
            Battle battle = TestFight.Create(MakeFloor(hall, gate), new[] { 0 });
            battle.Mages[0].Place(new Vector2(2f, -4f));
            TestFight.Wait(battle, 0.5f);
            int boss = battle.Crowd.FindBoss();
            Assert.GreaterOrEqual(boss, 0);
            battle.Floor.Call(3);
            Assert.AreEqual(13, battle.EnemiesLeft);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(0, battle.EnemiesLeft);
            Assert.IsTrue(battle.Floor.IsStairOpen);
        }

        [Test]
        public void Weight_WhenASpellHitsTheChain_FallsOnTheEnemiesBelow()
        {
            Battle battle = CreateFloor();
            battle.Crowd.TrySpawn(new Vector2(-5f, 2f), EnemyKind.Skeleton);
            battle.Weight.Tick(new[] { new BattleEvent { Kind = BattleEventKind.Burst, To = new Vector2(-5f, 2f), Radius = 1f } }, TestFight.Step);
            Assert.IsFalse(battle.Weight.IsUp);
            TestFight.Wait(battle, 1f);
            Assert.AreEqual(0, battle.Crowd.SkeletonCount);
        }

        [Test]
        public void Friend_WhenThePlayerFalls_StaysCloseInsteadOfWalkingToTheMiddle()
        {
            FloorSettings floor = MakeFloor();
            floor.Grid = new WalkGrid(System.Array.ConvertAll(new int[120], row => new string(WalkGrid.Everybody, 120)), 0.5f);
            floor.StartPlaces = new[] { new Vector2(-25f, -25f), new Vector2(-24f, -25f), new Vector2(-22f, -25f), new Vector2(-20f, -25f) };
            Battle battle = TestFight.Create(floor, new[] { 0 });
            battle.Mages[0].TryHurt(1000f);
            Assert.IsTrue(battle.Mages[0].IsDown);
            AiMageConfig config = ScriptableObject.CreateInstance<AiMageConfig>();
            var steering = new AiMageSteering(config.ToSettings(), battle.Mages[3]);
            Object.DestroyImmediate(config);
            for (int i = 0; i < 500; i++)
            {
                battle.Mages[3].Move(new MageCommand { Move = steering.Steer(battle, TestFight.Step) }, battle.Arena, TestFight.Step);
            }
            Assert.Less((battle.Mages[3].Position - battle.Mages[0].Position).magnitude, 12f);
        }

        [Test]
        public void Friend_WhoHelps_StaysInReachAndStepsOutOfARedArea()
        {
            FloorSettings floor = MakeFloor();
            floor.Grid = new WalkGrid(System.Array.ConvertAll(new int[60], row => new string(WalkGrid.Everybody, 60)), 0.5f);
            floor.StartPlaces = new[] { Vector2.zero, new Vector2(9f, 9f), new Vector2(-9f, 9f), new Vector2(1f, 0f) };
            Battle battle = TestFight.Create(floor, new[] { 0 });
            battle.Mages[0].TryHurt(1000f);
            AiMageConfig config = ScriptableObject.CreateInstance<AiMageConfig>();
            var steering = new AiMageSteering(config.ToSettings(), battle.Mages[3]);
            Object.DestroyImmediate(config);
            Walk(battle, steering, 1f);
            Assert.Less((battle.Mages[3].Position - battle.Mages[0].Position).magnitude, 1.5f, "In reach");

            battle.Threats[0] = new Threat
            {
                IsActive = true, Shape = ThreatShape.Circle, Place = new Vector2(1.5f, 0f), Reach = 1.5f, TotalSeconds = 2f, RemainingSeconds = 1.5f
            };
            Walk(battle, steering, 1f);
            Assert.IsFalse(battle.Threats[0].Covers(battle.Mages[3].Position, 0f), "Out of the red");

            battle.Threats[0] = default;
            Walk(battle, steering, 1.5f);
            Assert.Less((battle.Mages[3].Position - battle.Mages[0].Position).magnitude, 1.5f, "Back again");
        }

        private static void Walk(Battle battle, AiMageSteering steering, float seconds)
        {
            for (float passed = 0f; passed < seconds; passed += TestFight.Step)
            {
                battle.Mages[3].Move(new MageCommand { Move = steering.Steer(battle, TestFight.Step) }, battle.Arena, TestFight.Step);
            }
        }

        [TestCase(0, true)]
        [TestCase(1, false)]
        public void Upgrades_ForAWeapon_OnlyComeWhenAPersonPlaysTheWarrior(int player, bool isOffered)
        {
            FloorSettings floor = MakeFloor();
            floor.Boons = System.Array.ConvertAll(new[] { BoonKind.ThirstyBlade, BoonKind.Health, BoonKind.WalkingSpeed }, kind => new BoonSettings { kind = kind });
            Battle battle = TestFight.CreateWithWarrior(floor, player);
            TestFight.Tick(battle, player, default);

            battle.Floor.Boons.Open(false);

            Assert.AreEqual(isOffered, battle.Floor.Boons.IsOpen, "Without the weapon there are too few to choose from");
        }

        /// <summary>The fight of the only floor is won, and its stair is open.</summary>
        private static Battle CreateClearedFloor(params int[] players)
        {
            Battle battle = CreateFloor(players);
            battle.Mages[0].Place(new Vector2(5f, 0f));
            TestFight.Wait(battle, 1f);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 0.1f);
            Assert.IsTrue(battle.Floor.IsStairOpen);
            return battle;
        }

        private static Battle CreateFloor(params int[] players)
        {
            FloorSettings floor = MakeFloor(new SpawnGroup { points = new[] { new Vector2(5f, 4f) }, skeletons = 3 });
            return TestFight.Create(floor, players.Length == 0 ? new[] { 0 } : players);
        }

        private static FloorSettings MakeFloor(params SpawnGroup[] groups)
        {
            return new FloorSettings
            {
                Grid = new WalkGrid(TwoRooms, 0.5f),
                StartPlaces = new[] { new Vector2(-5f, -4f), new Vector2(-6f, -4f), new Vector2(-4f, -4f), new Vector2(-3f, -4f) },
                Stair = new Vector2(5f, -4f),
                StairReach = 1f,
                SpawnPerSecond = 5f,
                Areas = new FloorArea[0],
                Encounters = new[]
                {
                    new FloorEncounter { title = "Hall", zone = new Rect(1f, -5f, 9f, 10f), groups = groups, guardsTheStair = true }
                },
                Weight = new WeightSettings
                {
                    isThere = true, place = new Vector2(-5f, 2f), radius = 1.5f, fallSeconds = 0.5f, enemyDamage = 5000f, liftSeconds = 10f
                }
            };
        }

        private static string[] MakeTwoRooms()
        {
            const int Width = 40;
            const int Height = 24;
            var rows = new string[Height];
            for (int y = 0; y < Height; y++)
            {
                bool isOpening = y >= 2 && y < 7;
                var row = new char[Width];
                for (int x = 0; x < Width; x++)
                {
                    bool isEdge = x == 0 || y == 0 || x == Width - 1 || y == Height - 1;
                    bool isMiddle = x == Width / 2 - 1 || x == Width / 2;
                    row[x] = isEdge || (isMiddle && !isOpening) ? WalkGrid.Wall : WalkGrid.Everybody;
                }
                rows[y] = new string(row);
            }
            return rows;
        }
    }
}
