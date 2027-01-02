namespace ConceptGames.FourMages.Online
{
    /// <summary>One of the four places of a party.</summary>
    public struct PartySeat
    {
        /// <summary>Null: the computer plays this character.</summary>
        public ulong? Player;
        public string Name;

        /// <summary>What the player chose, or what the host gave the computer.</summary>
        public HeroClass Hero;

        /// <summary>Level and talents of this player with this class.</summary>
        public HeroProgress Progress;
    }
}
