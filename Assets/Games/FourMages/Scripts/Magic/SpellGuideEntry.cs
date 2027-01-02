using System.Collections.Generic;

namespace ConceptGames.FourMages
{
    /// <summary>How to make one spell.</summary>
    public readonly struct SpellGuideEntry
    {
        public SpellGuideEntry(SpellKind spell, params Element[][] casts)
        {
            Spell = spell;
            Casts = casts;
        }

        public SpellKind Spell { get; }

        /// <summary>
        /// One row of elements for every cast, from first to last. Usually one. For a spell that the floor makes, the
        /// casts before the last one put down what it needs, and all of them go to the same place.
        /// </summary>
        public IReadOnlyList<IReadOnlyList<Element>> Casts { get; }

        /// <summary>Players have to find it themselves.</summary>
        public bool IsSecret => HiddenRecipes.IsSecret(Spell);
    }
}
