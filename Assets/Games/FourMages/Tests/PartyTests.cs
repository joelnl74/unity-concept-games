using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class PartyTests
    {
        [Test]
        public void Party_WithAWarrior_GivesEveryPlaceItsOwnClassAndNumbers()
        {
            var mage = new HeroSettings(HeroClass.Mage, new MageSettings { Health = 100f, Radius = 0.4f, Speed = 5f });
            var warrior = new HeroSettings(HeroClass.Warrior, new MageSettings { Health = 180f, Radius = 0.4f, Speed = 4f });
            Battle battle = TestFight.Create(new[] { mage, warrior, mage, mage });
            Assert.AreEqual(HeroClass.Warrior, battle.Mages[1].Class);
            Assert.AreEqual(180f, battle.Mages[1].Health);
            Assert.AreEqual(HeroClass.Mage, battle.Mages[0].Class);
            Assert.AreEqual(100f, battle.Mages[0].Health);
            Vector2 mageStart = battle.Mages[0].Position;
            Vector2 warriorStart = battle.Mages[1].Position;
            var commands = new MageCommand[Battle.PartySize];
            commands[0].Move = commands[1].Move = Vector2.down;
            battle.Tick(commands, TestFight.Step);
            Assert.Greater((battle.Mages[0].Position - mageStart).magnitude, (battle.Mages[1].Position - warriorStart).magnitude);
        }

        [Test]
        public void GiveRoomTo_InACorner_DoesNotPushThroughAThinWall()
        {
            // From the top: a strip behind the wall, the wall, and the room
            var grid = new WalkGrid(new[] { "11111111", "00000000", "00000000", "11111111", "11111111", "11111111", "11111111" }, 0.5f);
            var arena = new Arena(TestFight.Room(), grid);
            var hero = new HeroSettings(HeroClass.Mage, new MageSettings { Health = 100f, Radius = 0.4f, FriendRoom = 1.1f });
            var player = new Mage(0, true, hero, new Vector2(0f, -0.16f));
            var friend = new Mage(1, false, hero, new Vector2(0f, -0.15f));

            friend.GiveRoomTo(player, arena);

            Assert.Less(friend.Position.y, 0f);
        }

        [Test]
        public void GiveRoomTo_InTheSameSpot_MovesOnlyTheOnesOfTheComputer()
        {
            var hero = new HeroSettings(HeroClass.Mage, new MageSettings { Health = 100f, Radius = 0.4f, FriendRoom = 1.1f });
            var arena = new Arena(TestFight.Room(), null);
            var player = new Mage(0, true, hero, Vector2.zero);
            var friend = new Mage(1, false, hero, new Vector2(0.2f, 0f));
            player.GiveRoomTo(friend, arena);
            friend.GiveRoomTo(player, arena);
            Assert.AreEqual(Vector2.zero, player.Position);
            Assert.AreEqual(1.1f, friend.Position.x, 0.01f);
        }
    }
}
