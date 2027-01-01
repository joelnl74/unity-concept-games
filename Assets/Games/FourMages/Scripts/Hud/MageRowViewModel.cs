using System;

namespace ConceptGames.FourMages
{
    /// <summary>One mage in the list of the party.</summary>
    public readonly struct MageRowViewModel : IEquatable<MageRowViewModel>
    {
        public MageRowViewModel(int healthPercent, bool isDown)
        {
            HealthPercent = healthPercent;
            IsDown = isDown;
        }

        /// <summary>For a fallen mage: how far a friend has helped it up.</summary>
        public int HealthPercent { get; }
        public bool IsDown { get; }

        public bool Equals(MageRowViewModel other) => HealthPercent == other.HealthPercent && IsDown == other.IsDown;

        public override bool Equals(object obj) => obj is MageRowViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(HealthPercent, IsDown);
    }
}
