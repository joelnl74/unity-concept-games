using System;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The one set of recipes. A mage who types elements and mages who finish each other's spells both use it:
    /// a mark simply counts as one more element. So there is nothing extra to learn for the party combo.
    /// </summary>
    public static class RecipeRules
    {
        public const int SpellCount = 40;
        public const int LongestRecipe = 3;

        private static readonly Element[][] Parts = BuildParts();

        public static SpellKind Single(Element element) => SpellKind.FireSmall + (int)element;

        /// <summary>The order of the two elements never matters.</summary>
        public static SpellKind Combine(Element first, Element second)
        {
            if (first == second)
            {
                return SpellKind.FireBig + (int)first;
            }
            Element low = first < second ? first : second;
            Element high = first < second ? second : first;
            return (low, high) switch
            {
                (Element.Fire, Element.Water) => SpellKind.Steam,
                (Element.Fire, Element.Storm) => SpellKind.Blast,
                (Element.Fire, Element.Earth) => SpellKind.Magma,
                (Element.Water, Element.Storm) => SpellKind.ChainLightning,
                (Element.Water, Element.Earth) => SpellKind.Mud,
                (Element.Storm, Element.Earth) => SpellKind.Lodestone,
                _ => throw new ArgumentOutOfRangeException(nameof(first))
            };
        }

        /// <summary>Three the same is a huge spell, three different ones a new spell, and a pair with one doubled is that pair, charged.</summary>
        public static SpellRecipe Combine(Element first, Element second, Element third)
        {
            if (first == second && second == third)
            {
                return new SpellRecipe(SpellKind.Firestorm + (int)first, false);
            }
            if (first == second || second == third)
            {
                return new SpellRecipe(Combine(first, third), true);
            }
            if (first == third)
            {
                return new SpellRecipe(Combine(first, second), true);
            }
            // Three different ones: the element that is missing tells which spell it is
            int missing = 6 - (int)first - (int)second - (int)third;
            return new SpellRecipe((Element)missing switch
            {
                Element.Earth => SpellKind.Thunderstorm,
                Element.Storm => SpellKind.Geyser,
                Element.Water => SpellKind.Meteor,
                _ => SpellKind.Maelstrom
            }, false);
        }

        /// <summary>The same in the order in which a mage typed them. Only here does the order count.</summary>
        public static SpellRecipe Typed(Element first, Element second, Element third)
        {
            return first == third && first != second
                ? new SpellRecipe(HiddenRecipes.Of(first, second), false)
                : Combine(first, second, third);
        }

        /// <summary>
        /// What a spell makes of a mark. One element makes the pair, a doubled element the charged pair, and a
        /// mixed pair the spell of three. False when the mark adds nothing new.
        /// </summary>
        public static bool TryFinish(SpellKind spell, Element mark, out SpellRecipe made)
        {
            Element[] parts = Parts[(int)spell];
            made = default;
            if (parts.Length == LongestRecipe || Array.IndexOf(parts, mark) >= 0)
            {
                return false;
            }
            if (parts.Length == 2)
            {
                made = Combine(parts[0], parts[1], mark);
                return true;
            }
            made = new SpellRecipe(Combine(parts[0], mark), spell >= SpellKind.FireBig);
            return true;
        }

        /// <summary>Only spells of one element leave a mark. A mixed spell is already finished.</summary>
        public static bool TryGetMark(SpellKind spell, out Element element)
        {
            element = Parts[(int)spell][0];
            return Parts[(int)spell].Length == 1;
        }

        /// <summary>How often the one element of this spell was typed, 1 to 3. 1 for a mixed spell.</summary>
        public static int TierOf(SpellKind spell)
        {
            if (Parts[(int)spell].Length > 1 || spell < SpellKind.FireBig)
            {
                return 1;
            }
            return spell >= SpellKind.Firestorm ? 3 : 2;
        }

        /// <summary>The different elements a spell is made of, for its colours on screen. Read it, never write to it.</summary>
        public static Element[] ElementsOf(SpellKind spell) => Parts[(int)spell];

        private static Element[][] BuildParts()
        {
            var parts = new Element[SpellCount][];
            for (int i = 0; i < 4; i++)
            {
                var only = new[] { (Element)i };
                parts[(int)SpellKind.FireSmall + i] = only;
                parts[(int)SpellKind.FireBig + i] = only;
                parts[(int)SpellKind.Firestorm + i] = only;
            }
            parts[(int)SpellKind.Steam] = new[] { Element.Fire, Element.Water };
            parts[(int)SpellKind.Blast] = new[] { Element.Fire, Element.Storm };
            parts[(int)SpellKind.Magma] = new[] { Element.Fire, Element.Earth };
            parts[(int)SpellKind.ChainLightning] = new[] { Element.Water, Element.Storm };
            parts[(int)SpellKind.Mud] = new[] { Element.Water, Element.Earth };
            parts[(int)SpellKind.Lodestone] = new[] { Element.Storm, Element.Earth };
            parts[(int)SpellKind.Thunderstorm] = new[] { Element.Storm, Element.Water, Element.Fire };
            parts[(int)SpellKind.Geyser] = new[] { Element.Water, Element.Earth, Element.Fire };
            parts[(int)SpellKind.Meteor] = new[] { Element.Fire, Element.Earth, Element.Storm };
            parts[(int)SpellKind.Maelstrom] = new[] { Element.Storm, Element.Water, Element.Earth };
            for (SpellKind spell = SpellKind.Pressure; HiddenRecipes.IsHidden(spell); spell++)
            {
                parts[(int)spell] = new[] { HiddenRecipes.OutsideOf(spell), HiddenRecipes.InsideOf(spell) };
            }
            parts[(int)SpellKind.StormFog] = new[] { Element.Storm, Element.Water, Element.Fire };
            parts[(int)SpellKind.Firedamp] = new[] { Element.Fire, Element.Water };
            parts[(int)SpellKind.GlassBurst] = new[] { Element.Water, Element.Fire, Element.Earth };
            parts[(int)SpellKind.BakedClay] = new[] { Element.Earth, Element.Fire, Element.Water };
            parts[(int)SpellKind.Shatter] = new[] { Element.Earth, Element.Fire };
            parts[(int)SpellKind.StoneHail] = new[] { Element.Earth, Element.Storm, Element.Water };
            return parts;
        }
    }
}
