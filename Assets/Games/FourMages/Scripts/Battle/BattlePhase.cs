namespace ConceptGames.FourMages
{
    /// <summary>Where the fight is.</summary>
    public enum BattlePhase
    {
        Practice,
        Resting,
        Fighting,

        /// <summary>The room is empty and its exits are open.</summary>
        Leaving,

        /// <summary>On the way through an exit.</summary>
        Travelling,

        /// <summary>On a dungeon floor while nobody attacks: walk where you like.</summary>
        Exploring,
        Won,
        Lost
    }
}
