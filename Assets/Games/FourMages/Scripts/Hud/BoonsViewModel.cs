using System;

namespace ConceptGames.FourMages
{
    /// <summary>The upgrades this player can choose from now, and who waits for whom.</summary>
    public readonly struct BoonsViewModel : IEquatable<BoonsViewModel>
    {
        private readonly BoonSettings first;
        private readonly BoonSettings second;
        private readonly BoonSettings third;

        /// <param name="ownSlot">The player at this screen. The others choose on their own screens.</param>
        public BoonsViewModel(PartyBoons boons, int ownSlot)
        {
            BoonOffer offer = boons[ownSlot];
            IsOpen = offer.IsOpen;
            CanSwap = offer.IsOpen && offer.CanSwap;
            IsWaiting = boons.IsWaiting(ownSlot, out float secondsLeft);
            SecondsLeft = (int)Math.Ceiling(secondsLeft);
            first = offer.IsOpen ? offer[0] : default;
            second = offer.IsOpen ? offer[1] : default;
            third = offer.IsOpen ? offer[2] : default;
        }

        /// <summary>This player still has to choose.</summary>
        public bool IsOpen { get; }
        public bool CanSwap { get; }

        /// <summary>Somebody has chosen and waits for somebody else. Who waits follows from <see cref="IsOpen"/>.</summary>
        public bool IsWaiting { get; }

        /// <summary>Until the computer chooses for who is late. 0 while nobody waits.</summary>
        public int SecondsLeft { get; }

        public BoonSettings this[int index] => index switch
        {
            0 => first,
            1 => second,
            2 => third,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        public bool Equals(BoonsViewModel other)
        {
            return IsOpen == other.IsOpen && CanSwap == other.CanSwap && IsWaiting == other.IsWaiting && SecondsLeft == other.SecondsLeft &&
                first.title == other.first.title && second.title == other.second.title && third.title == other.third.title;
        }

        public override bool Equals(object obj) => obj is BoonsViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(IsOpen, CanSwap, IsWaiting, SecondsLeft, first.title, second.title, third.title);
    }
}
