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
        public void EveryRecipe_Together_ReachesEverySpellThatIsNotHidden()
        {
            var found = new HashSet<SpellKind>();
            for (int i = 0; i < 4; i++)
            {
                found.Add(RecipeRules.Single((Element)i));
                for (int j = 0; j < 4; j++)
                {
                    found.Add(RecipeRules.Combine((Element)i, (Element)j));
                    for (int k = 0; k < 4; k++)
                    {
                        found.Add(RecipeRules.Combine((Element)i, (Element)j, (Element)k).Spell);
                    }
                }
            }
            Assert.AreEqual((int)SpellKind.Pressure, found.Count);
        }

        [Test]
        public void TryGetMark_MixedSpell_LeavesNoMark()
        {
            Assert.IsFalse(RecipeRules.TryGetMark(SpellKind.Steam, out _));
            Assert.IsTrue(RecipeRules.TryGetMark(SpellKind.EarthBig, out Element element));
            Assert.AreEqual(Element.Earth, element);
        }

        [Test]
        public void Combine_ThreeInAnyOrder_GivesTheSameSpell()
        {
            for (int i = 0; i < 64; i++)
            {
                Element a = (Element)(i % 4), b = (Element)(i / 4 % 4), c = (Element)(i / 16);
                SpellRecipe expected = RecipeRules.Combine(a, b, c);
                foreach (SpellRecipe other in new[] { RecipeRules.Combine(b, c, a), RecipeRules.Combine(c, b, a) })
                {
                    Assert.AreEqual(expected.Spell, other.Spell, $"{a} {b} {c}");
                    Assert.AreEqual(expected.IsCharged, other.IsCharged, $"{a} {b} {c}");
                }
            }
        }

        [Test]
        public void TryFinish_MarkOfAnElementAlreadyInTheSpell_AddsNothing()
        {
            Assert.IsFalse(RecipeRules.TryFinish(SpellKind.Steam, Element.Fire, out _));
            Assert.IsFalse(RecipeRules.TryFinish(SpellKind.Meteor, Element.Water, out _));
            Assert.IsTrue(RecipeRules.TryFinish(SpellKind.Firestorm, Element.Water, out SpellRecipe made));
            Assert.AreEqual(SpellKind.Steam, made.Spell);
        }
    }
}
