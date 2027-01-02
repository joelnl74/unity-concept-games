namespace ConceptGames.FourMages
{
    /// <summary>A move as it was typed: the last button is the weapon, the first one changes it.</summary>
    public readonly struct WeaponMove
    {
        public WeaponMove(WeaponKind weapon, WeaponKind? first, bool isAround, in WeaponMoveSettings settings)
        {
            Weapon = weapon;
            First = first;
            IsAround = isAround;
            Settings = settings;
        }

        public WeaponKind Weapon { get; }

        /// <summary>Empty when only one button was pressed.</summary>
        public WeaponKind? First { get; }
        public bool IsAround { get; }
        public WeaponMoveSettings Settings { get; }
        public bool IsHeavy => First == Weapon;
    }
}
