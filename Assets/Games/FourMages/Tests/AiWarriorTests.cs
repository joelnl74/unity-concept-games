using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class AiWarriorTests
    {
        [Test]
        public void AWarriorWithoutAPlayer_WalksUpAndHits()
        {
            Battle battle = TestFight.CreateWithWarrior(new Vector2(5f, 0f));
            Mage warrior = battle.Mages[0];
            warrior.Place(Vector2.zero);
            float health = battle.Crowd.Enemies[0].Health;
            AiMageSettings settings = ScriptableObject.CreateInstance<AiMageConfig>().ToSettings();
            var brain = new AiMage(settings, warrior, default, new WarriorHelp(settings), 1);

            for (int i = 0; i < 200; i++)
            {
                TestFight.Tick(battle, 0, brain.Think(battle, TestFight.Step));
            }

            Assert.Less((battle.Crowd.Enemies[0].Position - warrior.Position).magnitude, 2.5f);
            Assert.Less(battle.Crowd.Enemies[0].Health, health);
        }
    }
}
