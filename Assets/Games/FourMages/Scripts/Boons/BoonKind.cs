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
        ThirstyBlade,

        /// <summary>Fire: a dodge leaves burning ground where it began.</summary>
        BurningSteps,

        /// <summary>Water: steam also heals who stands in it.</summary>
        KindSteam,

        /// <summary>Storm: an enemy with this hero's storm mark that falls sends lightning on.</summary>
        LastSpark,

        /// <summary>Earth: stones pull enemies together instead of pushing them away.</summary>
        GatheringStone
    }
}
