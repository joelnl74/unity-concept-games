using System;

namespace ConceptGames.FourMages
{
    /// <summary>The elements you have typed and the spell they make.</summary>
    public readonly struct RunesViewModel : IEquatable<RunesViewModel>
    {
        public RunesViewModel(int count, Element first, Element second, SpellKind spell)
        {
            Count = count;
            First = first;
            Second = second;
            Spell = spell;
        }

        public int Count { get; }
        public Element First { get; }
        public Element Second { get; }

        /// <summary>Means nothing while Count is 0.</summary>
        public SpellKind Spell { get; }

        public bool Equals(RunesViewModel other)
        {
            return Count == other.Count && First == other.First && Second == other.Second && Spell == other.Spell;
        }

        public override bool Equals(object obj) => obj is RunesViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Count, First, Second, Spell);
    }
}
