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
    }
}
