namespace ConceptGames.FourMages
{
    /// <summary>What a spell leaves on the floor.</summary>
    public enum ZoneKind
    {
        None,
        Steam,
        Magma,
        Mud,
        Storm,
        Boil,

        /// <summary>No arrow comes through.</summary>
        StoneRing,

        /// <summary>Heals whoever stands in it.</summary>
        HealingCircle
    }
}
