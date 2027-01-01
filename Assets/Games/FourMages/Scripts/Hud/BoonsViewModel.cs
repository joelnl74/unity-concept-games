using System;

namespace ConceptGames.FourMages
{
    /// <summary>The upgrades you can choose from now.</summary>
    public readonly struct BoonsViewModel : IEquatable<BoonsViewModel>
    {
        private readonly BoonSettings first;
        private readonly BoonSettings second;
        private readonly BoonSettings third;

        public BoonsViewModel(BoonOffer offer)
        {
            IsOpen = true;
            CanSwap = offer.CanSwap;
            first = offer[0];
            second = offer[1];
            third = offer[2];
        }

        public bool IsOpen { get; }
        public bool CanSwap { get; }

        public BoonSettings this[int index] => index switch
        {
            0 => first,
            1 => second,
            2 => third,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        public bool Equals(BoonsViewModel other)
        {
            return IsOpen == other.IsOpen && CanSwap == other.CanSwap && first.kind == other.first.kind &&
                second.kind == other.second.kind && third.kind == other.third.kind;
        }

        public override bool Equals(object obj) => obj is BoonsViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(IsOpen, CanSwap, first.kind, second.kind, third.kind);
    }
}
