using System.Collections.Generic;
using NUnit.Framework;

namespace ConceptGames.FourMages.Tests
{
    public sealed class RecipeRulesTests
    {
        [Test]
        public void Combine_EitherOrder_GivesTheSameSpell()
        {
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    Assert.AreEqual(
                        RecipeRules.Combine((Element)i, (Element)j), RecipeRules.Combine((Element)j, (Element)i));
                }
            }
        }

        [Test]
        public void EveryRecipe_Together_ReachesEverySpell()
        {
            var found = new HashSet<SpellKind>();
            for (int i = 0; i < 4; i++)
            {
                found.Add(RecipeRules.Single((Element)i));
                for (int j = 0; j < 4; j++)
                {
                    found.Add(RecipeRules.Combine((Element)i, (Element)j));
                }
            }
            Assert.AreEqual(RecipeRules.SpellCount, found.Count);
        }

        [Test]
        public void TryGetMark_MixedSpell_LeavesNoMark()
        {
            Assert.IsFalse(RecipeRules.TryGetMark(SpellKind.Steam, out _));
            Assert.IsTrue(RecipeRules.TryGetMark(SpellKind.EarthBig, out Element element));
            Assert.AreEqual(Element.Earth, element);
        }
    }
}
