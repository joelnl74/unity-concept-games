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
        HealingCircle,
        FireWhirl,
        Mudslide,
        BallLightning,
        StormMantle,

        /// <summary>Waits under the floor for somebody to step on it.</summary>
        BuriedEmber,
        Sinkhole,

        /// <summary>Steam full of lightning. Hides like steam.</summary>
        StormFog,

        /// <summary>Mud that was burnt hard: it holds on to feet.</summary>
        BakedClay
    }
}
