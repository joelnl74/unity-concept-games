namespace ConceptGames.FourMages
{
    /// <summary>
    /// Every spell in the slice: one element, the same element two or three times, a mixed pair, or three
    /// different elements. Then the hidden ones, and what a spell makes of something that lies on the floor.
    /// New ones go at the end, because the assets store the number.
    /// </summary>
    public enum SpellKind
    {
        FireSmall,
        WaterSmall,
        StormSmall,
        EarthSmall,
        FireBig,
        WaterBig,
        StormBig,
        EarthBig,
        Steam,
        Blast,
        Magma,
        ChainLightning,
        Mud,
        Lodestone,
        Firestorm,
        TidalWave,
        Tempest,
        Earthquake,
        Thunderstorm,
        Geyser,
        Meteor,
        Maelstrom,

        // Hidden: one element around another. HiddenRecipes counts on this order
        Pressure,
        FireWhirl,
        Volcano,
        Fog,
        EchoLightning,
        Mudslide,
        BallLightning,
        StormMantle,
        RailShard,
        BuriedEmber,
        Sinkhole,
        Faultline,

        // Nobody can type these: a spell lands in something that lies on the floor
        StormFog,
        Firedamp,
        GlassBurst,
        BakedClay,
        Shatter,
        StoneHail
    }
}
