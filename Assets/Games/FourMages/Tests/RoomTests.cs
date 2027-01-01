using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class RoomTests
    {
        private static readonly Vector2 WestExit = new Vector2(-19f, 0f);
        private static readonly Vector2 EastExit = new Vector2(19f, 0f);

        [Test]
        public void EmptyRoom_WithExits_WaitsForThePlayerToChoose()
        {
            Battle battle = CreateLevel();
            Assert.AreEqual(BattlePhase.Leaving, battle.Phase);
            TestFight.Wait(battle, 3f);
            Assert.AreEqual(0, battle.RoomNumber);
        }

        [TestCase(-1f, 1)]
        [TestCase(1f, 2)]
        public void Player_WhoWalksToAnExit_GetsTheRoomBehindIt(float side, int room)
        {
            Battle battle = CreateLevel();
            WalkToExit(battle, side < 0f ? WestExit : EastExit);
            Assert.AreEqual(room, battle.RoomNumber);
            Assert.AreEqual(BattlePhase.Resting, battle.Phase);
            foreach (Mage mage in battle.Mages)
            {
                Assert.Less(Vector2.Distance(mage.Position, battle.Room.entrance), 6f);
            }
        }

        [Test]
        public void Friend_AtAnExit_DoesNotDecide()
        {
            Battle battle = CreateLevel();
            for (int i = 0; i < 300; i++)
            {
                TestFight.Tick(battle, 1, new MageCommand { Move = (WestExit - battle.Mages[1].Position).normalized });
            }
            Assert.AreEqual(0, battle.RoomNumber);
        }

        [Test]
        public void NextRoom_LeavesSpellsOfTheLastOneBehind()
        {
            Battle battle = CreateLevel();
            TestFight.Cast(battle, 0, Vector2.zero, Element.Fire, Element.Water);
            Assert.IsTrue(System.Array.Exists(battle.Zones, zone => zone.IsActive));
            WalkToExit(battle, WestExit);
            Assert.IsFalse(System.Array.Exists(battle.Zones, zone => zone.IsActive));
        }

        [Test]
        public void LastRoom_WhenItIsEmpty_IsWon()
        {
            Battle battle = CreateLevel();
            WalkToExit(battle, WestExit);
            TestFight.Wait(battle, 1f);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 1f);
            Assert.AreEqual(BattlePhase.Won, battle.Phase);
        }

        [Test]
        public void Arena_WithAStoneInTheWay_KeepsABodyOutOfItAndLeadsAround()
        {
            var room = new RoomSettings
            {
                halfSize = new Vector2(10f, 10f),
                obstacles = new[] { new RoomObstacle { place = Vector2.zero, radius = 1f } }
            };
            var arena = new Arena(room);
            Assert.AreEqual(1.5f, arena.KeepInside(new Vector2(0.1f, 0f), 0.5f).magnitude, 0.01f);
            Assert.AreEqual(4f, arena.ReachOf(new Vector2(-5f, 0f), Vector2.right, 10f), 0.3f);

            Vector2 place = new Vector2(-5f, 0.01f);
            for (int i = 0; i < 400 && place.x < 5f; i++)
            {
                Vector2 step = arena.WalkAround(place, (new Vector2(5.5f, 0f) - place).normalized, 0.5f) * 0.1f;
                place = arena.KeepInside(place + step, 0.5f);
            }
            Assert.GreaterOrEqual(place.x, 5f);
        }

        private static Battle CreateLevel()
        {
            var one = new SwarmWave { total = 1, atOnce = 1, perSecond = 10f };
            RoomSettings start = TestFight.Room(one);
            start.exits = new[] { new RoomExit { place = WestExit, room = 1 }, new RoomExit { place = EastExit, room = 2 } };
            Battle battle = TestFight.Create(new[] { start, TestFight.Room(one), TestFight.Room(one) });
            battle.StartSwarm();
            TestFight.Wait(battle, 0.5f);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 0.1f);
            return battle;
        }

        private static void WalkToExit(Battle battle, Vector2 exit)
        {
            for (int i = 0; i < 500 && battle.RoomNumber == 0; i++)
            {
                TestFight.Tick(battle, 0, new MageCommand { Move = (exit - battle.Mages[0].Position).normalized });
            }
        }
    }
}
