using System;

namespace ConceptGames.FourMages
{
    /// <summary>The meter for the big spell of the party.</summary>
    public readonly struct TeamUpViewModel : IEquatable<TeamUpViewModel>
    {
        public TeamUpViewModel(TeamUp teamUp, int castCount, int ownSlot)
        {
            FilledPercent = teamUp.Steps > 0 ? 100 * teamUp.Filled / teamUp.Steps : 0;
            Exists = teamUp.Steps > 0;
            IsFull = teamUp.IsFull;
            IsOpen = teamUp.IsOpen;
            HasJoined = teamUp.IsOpen && teamUp.HasJoined(ownSlot);
            CastCount = castCount;
        }

        public bool Exists { get; }
        public int FilledPercent { get; }
        public bool IsFull { get; }

        /// <summary>The circle is on the floor.</summary>
        public bool IsOpen { get; }
        public bool HasJoined { get; }

        /// <summary>Goes up with every one, so that a new one can be announced.</summary>
        public int CastCount { get; }

        public bool Equals(TeamUpViewModel other)
        {
            return Exists == other.Exists && FilledPercent == other.FilledPercent && IsFull == other.IsFull && IsOpen == other.IsOpen &&
                HasJoined == other.HasJoined && CastCount == other.CastCount;
        }

        public override bool Equals(object obj) => obj is TeamUpViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Exists, FilledPercent, IsFull, IsOpen, HasJoined, CastCount);
    }
}
