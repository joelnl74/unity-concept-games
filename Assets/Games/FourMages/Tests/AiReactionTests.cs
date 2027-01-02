using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class AiReactionTests
    {
        private static readonly Vector2 Target = new Vector2(0f, 5f);

        [Test]
        public void TryPlan_SteamWithEnemies_OnlyAfterAPlayerHasShownIt()
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)SpellKind.Steam].Zone = ZoneKind.Steam;
            spells[(int)SpellKind.Steam].ZoneSeconds = 10f;
            Battle battle = TestFight.Create(spells, new SwarmWave[0], Target, Target + Vector2.right * 0.5f);
            var settings = new AiMageSettings { ReactionCrowd = 2, ReactionSeconds = 1f, CastRange = 20f };
            var reaction = new AiReaction(settings, battle.Mages[1]);

            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water);
            Assert.IsFalse(reaction.TryPlan(battle, Element.Storm), "Nobody has shown it yet");

            TestFight.Cast(battle, 0, Target, Element.Storm, Element.Storm);
            Assert.IsTrue(battle.HasShown(SpellKind.StormFog));
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water);
            Assert.IsTrue(reaction.TryPlan(battle, Element.Storm));
            Assert.AreEqual(0f, (reaction.Place - Target).magnitude, 0.5f);
            Assert.IsFalse(reaction.TryPlan(battle, Element.Earth), "Earth does nothing to steam");

            settings.ReactionCrowd = 3;
            Assert.IsFalse(new AiReaction(settings, battle.Mages[1]).TryPlan(battle, Element.Storm), "Too few enemies");
        }
    }
}
