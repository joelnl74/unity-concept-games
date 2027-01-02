namespace ConceptGames.FourMages
{
    /// <summary>What an upgrade for this run does for the hero who chose it.</summary>
    public enum BoonKind
    {
        WalkingSpeed,
        CastingSpeed,
        Health,
        DodgeWait,
        PartyPower,
        PartySize,
        ReviveTime,

        /// <summary>Small spells fire three times, large ones take longer.</summary>
        RapidFire,

        /// <summary>More damage beside a friend, less alone.</summary>
        CloseFriends,

        /// <summary>Magic stays in a weapon longer.</summary>
        ThirstyBlade
    }
}
