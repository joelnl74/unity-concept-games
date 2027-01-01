using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class WarriorHelpTests
    {
        private static AiMageSettings Settings() => new AiMageSettings
        {
            HelpWaitSeconds = 6f,
            HelpDistance = 9f,
            HelpEnemyDistance = 3f,
            HelpBehind = 1.5f
        };

        [Test]
        public void AWarriorAmongEnemies_GetsOneSpellAtATime()
        {
            Battle battle = TestFight.CreateWithWarrior(new Vector2(1f, 0f));
            battle.Mages[0].Place(Vector2.zero);
            battle.Mages[1].Place(new Vector2(-4f, 0f));
            var help = new WarriorHelp(Settings());

            Assert.IsTrue(help.TryPromise(battle, battle.Mages[1], out Mage warrior));
            Assert.AreSame(battle.Mages[0], warrior);
            Assert.IsFalse(help.TryPromise(battle, battle.Mages[1], out _));
            help.Tick(6.1f);
            Assert.IsTrue(help.TryPromise(battle, battle.Mages[1], out _));
        }

        [Test]
        public void AChargedWarrior_OrOneWithoutEnemies_GetsNothing()
        {
            Battle battle = TestFight.CreateWithWarrior(new Vector2(1f, 0f));
            battle.Mages[0].Place(Vector2.zero);
            battle.Mages[0].Warrior.Fill(RecipeRules.Single(Element.Fire), 2);
            Assert.IsFalse(new WarriorHelp(Settings()).TryPromise(battle, battle.Mages[1], out _));

            Battle quiet = TestFight.CreateWithWarrior(new Vector2(6f, 0f));
            quiet.Mages[0].Place(Vector2.zero);
            Assert.IsFalse(new WarriorHelp(Settings()).TryPromise(quiet, quiet.Mages[1], out _));
        }
    }
}
