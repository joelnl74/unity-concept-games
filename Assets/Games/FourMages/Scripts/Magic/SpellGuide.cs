using System.Collections.Generic;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Every spell of a mage and how to make it, the secret ones too. For developers: a test room, tools and films
    /// read it. The game itself never shows it to a player.
    /// </summary>
    public static class SpellGuide
    {
        private const int ElementCount = 4;

        /// <summary>In the order of SpellKind.</summary>
        public static readonly IReadOnlyList<SpellGuideEntry> All = Build();

        private static SpellGuideEntry[] Build()
        {
            var entries = new SpellGuideEntry[RecipeRules.SpellCount];
            for (int i = 0; i < ElementCount; i++)
            {
                for (int k = 0; k < ElementCount; k++)
                {
                    Element first = (Element)i;
                    Element second = (Element)k;
                    Add(entries, first);
                    Add(entries, first, second);
                    for (int m = 0; m < ElementCount; m++)
                    {
                        Add(entries, first, second, (Element)m);
                    }
                }
            }
            Element[] steam = { Element.Fire, Element.Water };
            Element[] mud = { Element.Water, Element.Earth };
            AddReaction(entries, SpellKind.StormFog, steam, Twice(Element.Storm));
            AddReaction(entries, SpellKind.Firedamp, steam, Twice(Element.Fire));
            AddReaction(entries, SpellKind.GlassBurst, new[] { Element.Fire, Element.Earth }, Twice(Element.Water));
            AddReaction(entries, SpellKind.BakedClay, mud, Twice(Element.Fire));
            AddReaction(entries, SpellKind.Shatter, mud, Twice(Element.Fire), Twice(Element.Earth));
            AddReaction(entries, SpellKind.StoneHail, new[] { Element.Fire, Element.Water, Element.Storm }, Twice(Element.Earth));
            return entries;
        }

        /// <summary>The shortest way counts, and a strong version is not a spell of its own.</summary>
        private static void Add(SpellGuideEntry[] entries, params Element[] typed)
        {
            SpellRecipe made = typed.Length switch
            {
                1 => new SpellRecipe(RecipeRules.Single(typed[0]), false),
                2 => new SpellRecipe(RecipeRules.Combine(typed[0], typed[1]), false),
                _ => RecipeRules.Typed(typed[0], typed[1], typed[2])
            };
            if (!made.IsCharged && entries[(int)made.Spell].Casts == null)
            {
                entries[(int)made.Spell] = new SpellGuideEntry(made.Spell, typed);
            }
        }

        private static void AddReaction(SpellGuideEntry[] entries, SpellKind made, params Element[][] casts)
        {
            entries[(int)made] = new SpellGuideEntry(made, casts);
        }

        private static Element[] Twice(Element element) => new[] { element, element };
    }
}
