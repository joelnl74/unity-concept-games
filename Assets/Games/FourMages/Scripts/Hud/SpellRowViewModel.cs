using System;
using System.Collections.Generic;

namespace ConceptGames.FourMages
{
    /// <summary>One spell that you have found, and what you typed for it.</summary>
    public readonly struct SpellRowViewModel
    {
        public SpellRowViewModel(SpellKind spell, IReadOnlyList<IReadOnlyList<Element>> casts)
        {
            Spell = spell;
            Casts = casts ?? Array.Empty<IReadOnlyList<Element>>();
        }

        public SpellKind Spell { get; }

        /// <summary>One row of elements for every cast. More than one: the floor makes the spell.</summary>
        public IReadOnlyList<IReadOnlyList<Element>> Casts { get; }
    }
}
