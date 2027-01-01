namespace ConceptGames.FourMages
{
    /// <summary>The numbers of the weapons, as the rules use them.</summary>
    public struct WarriorSettings
    {
        /// <summary>In the order of <see cref="WeaponKind"/>. The shield itself does nothing toward the aim.</summary>
        public WeaponMoveSettings[] Forward;
        public WeaponMoveSettings[] Around;
        public GuardSettings Guard;
        public ChargeSettings Charge;
        public MixSettings Mix;
    }
}
