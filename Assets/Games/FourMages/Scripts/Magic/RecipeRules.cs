using System;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The one set of recipes. A mage who types two elements and two mages who finish each other's spells
    /// both use it, so there is nothing extra to learn for the party combo.
    /// </summary>
    public static class RecipeRules
    {
        public const int SpellCount = 14;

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

        /// <summary>Only spells of one element leave a mark. A mixed spell is already finished.</summary>
        public static bool TryGetMark(SpellKind spell, out Element element)
        {
            bool isPure = spell < SpellKind.Steam;
            element = isPure ? (Element)((int)spell % 4) : default;
            return isPure;
        }

        /// <summary>The two elements a spell is made of, for its colours on screen.</summary>
        public static (Element First, Element Second) Parts(SpellKind spell)
        {
            return spell switch
            {
                SpellKind.Steam => (Element.Fire, Element.Water),
                SpellKind.Blast => (Element.Fire, Element.Storm),
                SpellKind.Magma => (Element.Fire, Element.Earth),
                SpellKind.ChainLightning => (Element.Water, Element.Storm),
                SpellKind.Mud => (Element.Water, Element.Earth),
                SpellKind.Lodestone => (Element.Storm, Element.Earth),
                _ => ((Element)((int)spell % 4), (Element)((int)spell % 4))
            };
        }
    }
}
