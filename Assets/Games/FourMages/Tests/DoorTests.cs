using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>A fight that shuts the doors of its room: who is waited for, and where everybody is afterwards.</summary>
    public sealed class DoorTests
    {
        private const float Radius = 0.4f;
        private const float Moment = 0.1f;

        // The left and the right room of FloorTests, and the opening between them
        private static readonly Rect Opening = new Rect(-0.5f, 2.5f, 1f, 2.5f);
        private static readonly Vector2 Outside = new Vector2(-5f, -4f);
        private static readonly Vector2 Doorway = new Vector2(0f, 3.5f);
        private static readonly Vector2 BossPlace = new Vector2(7f, -2f);

        [Test]
        public void ClosedRoom_IsStillAFloorToWalkOn()
        {
            ClosedRoom room = MakeRoom();
            foreach (Vector2 place in new[] { new Vector2(5f, 0f), new Vector2(2f, 3.5f), Outside })
            {
                Assert.AreEqual(place, room.Grid.KeepInside(place, Radius, true), $"{place}");
            }
            Assert.IsTrue(room.Grid.StopsShots(Doorway));
        }

        [Test]
        public void IsInside_InTheRoomTheDoorwayAndOutside_IsTrueInTheRoomOnly()
        {
            ClosedRoom room = MakeRoom();
            Assert.IsTrue(room.IsInside(new Vector2(5f, 0f)));
            Assert.IsFalse(room.IsInside(Doorway));
            Assert.IsFalse(room.IsInside(Outside));
        }

        [Test]
        public void Doors_WhenTheWholePartyIsInside_ShutAtOnce()
        {
            Battle battle = CreateFight(0, 1);
            PlaceEverybody(battle, new Vector2(4f, -4f));
            bool hasTold = false;
            for (float time = 0f; time < Moment; time += TestFight.Step)
            {
                TestFight.Wait(battle, TestFight.Step);
                hasTold |= HasHappened(battle, BattleEventKind.DoorsShut);
            }
            Assert.IsTrue(battle.Doors.AreShut);
            Assert.IsTrue(hasTold);
        }

        [Test]
        public void Doors_WithAPlayerOutside_WaitAndThenSetThatPlayerDownInside()
        {
            Battle battle = CreateFight(0, 1);
            PlaceEverybody(battle, new Vector2(4f, -4f));
            battle.Mages[1].Place(Outside);
            TestFight.Wait(battle, TestFight.GatherSeconds - 0.5f);
            Assert.IsFalse(battle.Doors.AreShut);
            Assert.IsTrue(battle.Doors.IsWaiting);
            Assert.AreEqual(1, battle.Doors.Here);
            Assert.AreEqual(2, battle.Doors.People);
            TestFight.Wait(battle, 1f);
            Assert.IsTrue(battle.Doors.AreShut);
            AssertInside(battle, battle.Mages[1].Position, "The player who stayed away");
        }

        [Test]
        public void Doors_WhenTheySetAPlayerDown_KeepThatPlayerSafeForAMoment()
        {
            Battle battle = CreateFight(0, 1);
            PlaceEverybody(battle, new Vector2(4f, -4f));
            Mage late = battle.Mages[1];
            late.Place(Outside);
            for (float time = 0f; time < TestFight.GatherSeconds + 1f && !battle.Doors.AreShut; time += TestFight.Step)
            {
                TestFight.Wait(battle, TestFight.Step);
            }
            Assert.IsTrue(battle.Doors.AreShut);
            float health = late.Health;
            for (float time = 0f; time < TestFight.SetDownSafeSeconds - 0.5f; time += TestFight.Step)
            {
                Assert.IsFalse(late.TryHurt(1f), $"Hit {time} seconds after the doors shut");
                TestFight.Wait(battle, TestFight.Step);
            }
            Assert.AreEqual(health, late.Health);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 1f);
            Assert.IsTrue(late.TryHurt(1f), "It is over after a moment");
        }

        [Test]
        public void Doors_WhenTheyShut_KeepNobodySafeWhoWalkedIn()
        {
            Battle battle = CreateFight(0, 1);
            PlaceEverybody(battle, new Vector2(4f, -4f));
            for (float time = 0f; time < 1f && !battle.Doors.AreShut; time += TestFight.Step)
            {
                TestFight.Wait(battle, TestFight.Step);
            }
            Assert.IsTrue(battle.Doors.AreShut);
            Assert.IsTrue(battle.Mages[0].TryHurt(1f));
        }

        [Test]
        public void Doors_WithAFriendOutside_WaitOnlyAMoment()
        {
            Battle battle = CreateFight(0);
            PlaceEverybody(battle, new Vector2(4f, -4f));
            battle.Mages[2].Place(Outside);
            TestFight.Wait(battle, TestFight.FriendGatherSeconds - 0.5f);
            Assert.IsFalse(battle.Doors.AreShut);
            Assert.IsFalse(battle.Doors.IsWaiting, "Players are not told to wait for a friend of the computer");
            TestFight.Wait(battle, 1f);
            Assert.IsTrue(battle.Doors.AreShut);
            AssertInside(battle, battle.Mages[2].Position, "The friend");
        }

        [Test]
        public void Doors_WithAFallenPlayerOutside_ShutAndThePlayerLiesInside()
        {
            Battle battle = CreateFight(0, 1);
            PlaceEverybody(battle, new Vector2(4f, -4f));
            battle.Mages[1].Place(Outside);
            battle.Mages[1].TryHurt(1000f);
            TestFight.Wait(battle, Moment);
            Assert.IsTrue(battle.Doors.AreShut);
            Assert.IsTrue(battle.Mages[1].IsDown);
            AssertInside(battle, battle.Mages[1].Position, "The fallen player");
        }

        [Test]
        public void Doors_WithAPlayerInTheDoorway_NeverShutOnThem()
        {
            Battle battle = CreateFight(0, 1);
            PlaceEverybody(battle, new Vector2(4f, -4f));
            battle.Mages[1].Place(Doorway + Vector2.left * 0.3f);
            TestFight.Wait(battle, Moment);
            Assert.IsFalse(battle.Doors.AreShut);
            TestFight.Wait(battle, TestFight.GatherSeconds);
            Assert.IsTrue(battle.Doors.AreShut);
            AssertInside(battle, battle.Mages[1].Position, "From the doorway");
            Assert.Less(Mathf.Abs(battle.Mages[1].Position.y - Doorway.y), 1f, "Straight on, not somewhere else");
        }

        [Test]
        public void Doors_WithAnEnemyOfAnotherFightOutside_WaitForItAndThenBringItIn()
        {
            Battle battle = CreateFight(0);
            battle.Crowd.TrySpawn(new Vector2(-9f, -5f), EnemyKind.Archer);
            int archer = battle.Crowd.FindNearest(new Vector2(-9f, -5f), 1f);
            PlaceEverybody(battle, new Vector2(4f, -4f));
            TestFight.Wait(battle, TestFight.FriendGatherSeconds + 0.5f);
            Assert.IsFalse(battle.Doors.AreShut);
            TestFight.Wait(battle, TestFight.GatherSeconds);
            Assert.IsTrue(battle.Doors.AreShut);
            AssertInside(battle, battle.Crowd.Enemies[archer].Position, "The archer");
        }

        [Test]
        public void Doors_WhenMoreEnemiesComeOutsideLater_LetThemInAtTheDoor()
        {
            var late = new SpawnGroup { points = new[] { new Vector2(-8f, -4f) }, skeletons = 2, delay = 1f };
            Battle battle = CreateFight(new[] { BossGroup(), late }, 0);
            PlaceEverybody(battle, new Vector2(4f, -4f));
            TestFight.Wait(battle, 2f);
            Assert.AreEqual(3, battle.Crowd.SkeletonCount);
            AssertEverybodyInside(battle);
        }

        [Test]
        public void Boss_BeforeTheDoorsShut_DoesNotFollowAPlayerOut()
        {
            Battle battle = CreateFight(0, 1);
            PlaceEverybody(battle, Outside);
            battle.Mages[0].Place(new Vector2(2f, 3.5f));
            TestFight.Wait(battle, Moment);
            int boss = battle.Crowd.FindBoss();
            battle.Crowd.Enemies[boss].Position = new Vector2(1.9f, 3.7f);
            for (float time = 0f; time < TestFight.GatherSeconds - 0.5f; time += TestFight.Step)
            {
                battle.Mages[0].Place(new Vector2(-3f, 3.7f));
                battle.Mages[0].Heal(1f);
                TestFight.Wait(battle, TestFight.Step);
                Assert.IsFalse(battle.Doors.AreShut);
                AssertInside(battle, battle.Crowd.Enemies[boss].Position, $"The boss after {time} seconds");
            }
        }

        [Test]
        public void Doors_WhileShut_StopHeroesEnemiesAndSpells()
        {
            Battle battle = CreateShutFight(0);
            battle.Mages[0].Place(new Vector2(2f, 3.7f));
            battle.Crowd.TrySpawn(new Vector2(2f, 3f), EnemyKind.Skeleton);
            int skeleton = battle.Crowd.FindNearest(new Vector2(2f, 3f), 0.1f);
            for (int i = 0; i < 100; i++)
            {
                battle.Mages[0].Move(new MageCommand { Move = Vector2.left, Dodge = i % 30 == 0 }, battle.Arena, TestFight.Step);
                battle.Crowd.PushAway(skeleton, new Vector2(4f, 3f), 20f);
                TestFight.Wait(battle, TestFight.Step);
            }
            AssertInside(battle, battle.Mages[0].Position, "The hero");
            AssertInside(battle, battle.Crowd.Enemies[skeleton].Position, "The skeleton");
            Assert.Less(battle.Arena.SpellReachOf(new Vector2(3f, 3.7f), Vector2.left, 12f), 3f);
        }

        [Test]
        public void Doors_WhenTheBossFalls_OpenAndEverybodyWalksOut()
        {
            Battle battle = CreateShutFight(0);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, TestFight.Step);
            Assert.IsFalse(battle.Doors.AreShut);
            Assert.IsTrue(HasHappened(battle, BattleEventKind.DoorsOpened));
            TestFight.Wait(battle, Moment);
            battle.Mages[1].Place(Outside);
            TestFight.Wait(battle, Moment);
            Assert.AreNotEqual(Vector2.zero, battle.Paths.DirectionTo(1, battle.Mages[2].Position, Radius, true), "A way out");
        }

        [Test]
        public void Doors_WhenSomebodyLeavesAndAnotherComesBack_StayShut()
        {
            Battle battle = CreateShutFight(0, 1);
            battle.SetPeople(1);
            TestFight.Wait(battle, 1f);
            Assert.IsTrue(battle.Doors.AreShut);
            battle.SetPeople(3);
            TestFight.Wait(battle, 1f);
            Assert.IsTrue(battle.Doors.AreShut);
            AssertEverybodyInside(battle);
        }

        [Test]
        public void Doors_OfAFightWithoutThem_NeverShut()
        {
            FloorSettings floor = FloorTests.MakeFloor(BossGroup());
            Battle battle = TestFight.Create(floor, new[] { 0 });
            PlaceEverybody(battle, new Vector2(4f, -4f));
            TestFight.Wait(battle, 1f);
            Assert.AreEqual(BattlePhase.Fighting, battle.Phase);
            Assert.IsFalse(battle.Doors.AreShut);
        }

        [Test]
        public void Doors_WhereverEverybodyStands_LeaveNobodyOutsideOrInAWall()
        {
            var random = new System.Random(7);
            for (int run = 0; run < 60; run++)
            {
                Battle battle = CreateFight(0, 1);
                for (int i = 0; i < 12; i++)
                {
                    battle.Crowd.TrySpawn(AnyPlace(random), EnemyKind.Skeleton);
                }
                foreach (Mage mage in battle.Mages)
                {
                    mage.Place(battle.Arena.KeepInside(AnyPlace(random), Radius, true));
                }
                battle.Mages[0].Place(new Vector2(4f, -4f));
                for (float time = 0f; time < TestFight.GatherSeconds + 0.5f; time += TestFight.Step)
                {
                    foreach (Mage mage in battle.Mages)
                    {
                        mage.StandUp(1f);
                    }
                    TestFight.Wait(battle, TestFight.Step);
                }
                Assert.IsTrue(battle.Doors.AreShut, $"Run {run}, {battle.Phase}");
                AssertEverybodyInside(battle);
            }
        }

        private static Vector2 AnyPlace(System.Random random)
        {
            return new Vector2((float)random.NextDouble() * 19f - 9.5f, (float)random.NextDouble() * 11f - 5.5f);
        }

        private static ClosedRoom MakeRoom()
        {
            var door = new DoorSettings { opening = Opening, inward = Vector2.right };
            return new ClosedRoom(new WalkGrid(FloorTests.MakeTwoRooms(), 0.5f), new[] { door }, new Vector2(5f, 0f));
        }

        private static SpawnGroup BossGroup() => new SpawnGroup { points = new[] { BossPlace }, bosses = 1 };

        internal static Battle CreateFight(params int[] players) => CreateFight(new[] { BossGroup() }, players);

        private static Battle CreateFight(SpawnGroup[] groups, params int[] players)
        {
            FloorSettings floor = FloorTests.MakeFloor(groups);
            floor.ClosedRooms = new[] { MakeRoom() };
            return TestFight.Create(floor, players);
        }

        private static Battle CreateShutFight(params int[] players)
        {
            Battle battle = CreateFight(players);
            PlaceEverybody(battle, new Vector2(4f, -4f));
            TestFight.Wait(battle, Moment);
            Assert.IsTrue(battle.Doors.AreShut);
            return battle;
        }

        internal static void PlaceEverybody(Battle battle, Vector2 place)
        {
            foreach (Mage mage in battle.Mages)
            {
                mage.Place(place + Vector2.right * (mage.Slot * 0.9f));
            }
        }

        private static bool HasHappened(Battle battle, BattleEventKind kind)
        {
            foreach (BattleEvent happened in battle.Events)
            {
                if (happened.Kind == kind)
                {
                    return true;
                }
            }
            return false;
        }

        private static void AssertEverybodyInside(Battle battle)
        {
            foreach (Mage mage in battle.Mages)
            {
                AssertInside(battle, mage.Position, $"Hero {mage.Slot}");
            }
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                if (enemy.IsAlive)
                {
                    AssertInside(battle, enemy.Position, $"{enemy.Kind}");
                }
            }
        }

        private static void AssertInside(Battle battle, Vector2 place, string who)
        {
            Assert.IsTrue(battle.Floor != null && MakeRoom().IsInside(place), $"{who} at {place}");
        }
    }
}
