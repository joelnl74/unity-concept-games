namespace ConceptGames.FourMages
{
    /// <summary>
    /// What nobody tells the players: one element around another makes a spell of its own (fire, water, fire), and
    /// a strong spell of one element changes what lies on the floor. Every other order stays what it was.
    /// </summary>
    public static class HiddenRecipes
    {
        /// <summary>Spells that can be typed.</summary>
        public const int Count = 12;

        /// <summary>Together with what the floor makes of a spell.</summary>
        public const int SecretCount = 18;

        private const SpellKind First = SpellKind.Pressure;
        private const SpellKind FirstReaction = SpellKind.StormFog;
        private const int InnerCount = 3;

        /// <summary>Somebody can type it, but no list shows it.</summary>
        public static bool IsHidden(SpellKind spell) => spell >= First && spell < FirstReaction;

        public static bool IsReaction(SpellKind spell) => spell >= FirstReaction;

        /// <summary>Hidden, or made on the floor.</summary>
        public static bool IsSecret(SpellKind spell) => spell >= First;

        /// <summary>From 0, for everything that is secret.</summary>
        public static int IndexOf(SpellKind spell) => spell - First;

        public static SpellKind Of(Element outside, Element inside)
        {
            int inner = inside < outside ? (int)inside : (int)inside - 1;
            return First + (int)outside * InnerCount + inner;
        }

        public static Element OutsideOf(SpellKind hidden) => (Element)(IndexOf(hidden) / InnerCount);

        public static Element InsideOf(SpellKind hidden)
        {
            int inner = IndexOf(hidden) % InnerCount;
            return (Element)(inner < (int)OutsideOf(hidden) ? inner : inner + 1);
        }

        /// <summary>What these elements make for somebody who does not know, or while the hidden spell rests.</summary>
        public static SpellRecipe PlainOf(SpellKind hidden) => new SpellRecipe(RecipeRules.Combine(OutsideOf(hidden), InsideOf(hidden)), true);

        /// <summary>What a strong spell of one element makes of something that lies where it lands.</summary>
        public static bool TryReact(ZoneKind lying, Element element, out SpellKind made)
        {
            SpellKind? found = (lying, element) switch
            {
                (ZoneKind.Steam, Element.Storm) => SpellKind.StormFog,
                (ZoneKind.Steam, Element.Fire) => SpellKind.Firedamp,
                (ZoneKind.Magma, Element.Water) => SpellKind.GlassBurst,
                (ZoneKind.Mud, Element.Fire) => SpellKind.BakedClay,
                (ZoneKind.BakedClay, Element.Earth) => SpellKind.Shatter,
                (ZoneKind.Storm, Element.Earth) => SpellKind.StoneHail,
                _ => null
            };
            made = found ?? default;
            return found.HasValue;
        }
    }
}
