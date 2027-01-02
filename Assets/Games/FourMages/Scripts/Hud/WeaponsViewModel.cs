using System;

namespace ConceptGames.FourMages
{
    /// <summary>The weapons you have typed and the magic in them. Only for a warrior.</summary>
    public readonly struct WeaponsViewModel : IEquatable<WeaponsViewModel>
    {
        public WeaponsViewModel(Mage warrior)
        {
            IsWarrior = true;
            Count = warrior.RuneCount;
            First = (WeaponKind)warrior.RuneAt(0);
            Second = (WeaponKind)warrior.RuneAt(1);
            Charge = warrior.Warrior.Charge;
            HasLight = warrior.Warrior.HasLight;
            HitsLeft = HasLight ? warrior.Warrior.LightHitsLeft : warrior.Warrior.HitsLeft;
        }

        /// <summary>False for a mage: then the rest means nothing.</summary>
        public bool IsWarrior { get; }

        /// <summary>0 to 2.</summary>
        public int Count { get; }
        public WeaponKind First { get; }
        public WeaponKind Second { get; }
        public Element? Charge { get; }

        /// <summary>Light instead of an element.</summary>
        public bool HasLight { get; }
        public int HitsLeft { get; }

        /// <summary>The weapon of the move as it is typed now.</summary>
        public WeaponKind Last => Count > 1 ? Second : First;

        /// <summary>The weapon that would change the next one. Empty when nothing is typed.</summary>
        public WeaponKind? BeforeNext => Count > 0 ? Last : (WeaponKind?)null;

        public bool Equals(WeaponsViewModel other)
        {
            return IsWarrior == other.IsWarrior && Count == other.Count && First == other.First && Second == other.Second &&
                Charge == other.Charge && HasLight == other.HasLight && HitsLeft == other.HitsLeft;
        }

        public override bool Equals(object obj) => obj is WeaponsViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(IsWarrior, Count, First, Second, Charge, HitsLeft);
    }
}
