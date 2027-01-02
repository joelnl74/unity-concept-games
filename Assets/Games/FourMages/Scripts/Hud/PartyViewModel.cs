using System;

namespace ConceptGames.FourMages
{
    /// <summary>The four mages in the list of the party, in the order of their slots.</summary>
    public readonly struct PartyViewModel : IEquatable<PartyViewModel>
    {
        private readonly MageRowViewModel first;
        private readonly MageRowViewModel second;
        private readonly MageRowViewModel third;
        private readonly MageRowViewModel fourth;

        public PartyViewModel(
            in MageRowViewModel first, in MageRowViewModel second, in MageRowViewModel third, in MageRowViewModel fourth)
        {
            this.first = first;
            this.second = second;
            this.third = third;
            this.fourth = fourth;
        }

        public MageRowViewModel this[int slot] => slot switch
        {
            0 => first,
            1 => second,
            2 => third,
            3 => fourth,
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };

        public bool Equals(PartyViewModel other)
        {
            return first.Equals(other.first) && second.Equals(other.second) && third.Equals(other.third) &&
                fourth.Equals(other.fourth);
        }

        public override bool Equals(object obj) => obj is PartyViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(first, second, third, fourth);
    }
}
