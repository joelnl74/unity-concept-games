using System;

namespace ConceptGames.FourMages
{
    /// <summary>One mage in the list of the party.</summary>
    public readonly struct MageRowViewModel : IEquatable<MageRowViewModel>
    {
        public MageRowViewModel(int healthPercent, bool isDown, int revivedPercent, Element? attuned)
        {
            HealthPercent = healthPercent;
            IsDown = isDown;
            RevivedPercent = revivedPercent;
            Attuned = attuned;
        }

        /// <summary>0 for a fallen mage.</summary>
        public int HealthPercent { get; }
        public bool IsDown { get; }

        /// <summary>How far a friend has helped a fallen mage up.</summary>
        public int RevivedPercent { get; }

        /// <summary>The element an AI mage opens with in this wave. Empty for a player.</summary>
        public Element? Attuned { get; }

        public bool Equals(MageRowViewModel other)
        {
            return HealthPercent == other.HealthPercent && IsDown == other.IsDown &&
                RevivedPercent == other.RevivedPercent && Attuned == other.Attuned;
        }

        public override bool Equals(object obj) => obj is MageRowViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(HealthPercent, IsDown, RevivedPercent, Attuned);
    }
}
