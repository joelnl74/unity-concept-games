using System;

namespace OrangutanSandbox
{
    /// <summary>
    /// One thing the player has and the place it is in. The place and the kind both have an ID that stays for good, so a list of
    /// these can be written as Placed Items once something is stored here; until then the save knows nothing about it.
    /// </summary>
    public readonly struct BackpackEntry : IEquatable<BackpackEntry>
    {
        public BackpackEntry(string place, PropDefinition kind, bool isUsedUp = false)
        {
            Place = place;
            Kind = kind;
            IsUsedUp = isUsedUp;
        }

        public string Place { get; }
        public PropDefinition Kind { get; }
        /// <summary>Drunk, for something to drink.</summary>
        public bool IsUsedUp { get; }

        public bool Equals(BackpackEntry other) => Place == other.Place && Kind == other.Kind && IsUsedUp == other.IsUsedUp;

        public override bool Equals(object other) => other is BackpackEntry entry && Equals(entry);

        public override int GetHashCode() => HashCode.Combine(Place, Kind, IsUsedUp);
    }
}
