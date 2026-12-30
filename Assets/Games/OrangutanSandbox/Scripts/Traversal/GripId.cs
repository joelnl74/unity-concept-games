using System;

namespace OrangutanSandbox
{
    /// <summary>
    /// Stable identity of a hold or climb surface: the placement ID of the thing it is on, and its own ID on that thing.
    /// The same in every session and on every machine, so it can be a save key and break ties. Unlike an instance ID.
    /// </summary>
    public readonly struct GripId : IEquatable<GripId>, IComparable<GripId>
    {
        private const ulong FnvOffset = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        public readonly ulong Value;

        public GripId(ulong value)
        {
            Value = value;
        }

        public bool IsNone => Value == 0UL;

        public static GripId From(string placementId, string contactId)
        {
            ulong hash = Add(FnvOffset, placementId);
            hash = (hash ^ '/') * FnvPrime;
            return new GripId(Add(hash, contactId));
        }

        public bool Equals(GripId other)
        {
            return Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return obj is GripId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value.GetHashCode();
        }

        public int CompareTo(GripId other)
        {
            return Value.CompareTo(other.Value);
        }

        public override string ToString()
        {
            return Value.ToString("x16");
        }

        public static bool operator ==(GripId a, GripId b)
        {
            return a.Value == b.Value;
        }

        public static bool operator !=(GripId a, GripId b)
        {
            return a.Value != b.Value;
        }

        // string.GetHashCode differs per run, so this has its own
        private static ulong Add(ulong hash, string text)
        {
            foreach (char letter in text)
            {
                hash = (hash ^ letter) * FnvPrime;
            }
            return hash;
        }
    }
}
