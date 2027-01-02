namespace ConceptGames.FourMages
{
    /// <summary>What can happen in a fight that the screen or the sound wants to show.</summary>
    public enum BattleEventKind
    {
        Cast,
        Miscast,
        Burst,
        ChainJump,
        Combo,
        EnemyDied,
        MageHurt,
        MageFell,
        MageRevived,
        WaveStarted,

        /// <summary>An attack with a place on the floor came down.</summary>
        ThreatLanded,
        ArrowShot,
        RoomCleared,
        RoomEntered,
        ChestOpened,
        BoonTaken,
        Won,
        Lost,

        /// <summary>A warrior starts a move.</summary>
        WeaponSwung,
        WeaponLanded,
        WeaponCharged,
        SpellRedirected,

        /// <summary>A shield took most of a hit, or all of an arrow.</summary>
        Blocked,

        /// <summary>The meter for the big spell of the party is full.</summary>
        TeamUpReady,
        TeamUpOpened,
        TeamUpJoined,
        TeamUpCast,

        /// <summary>A spell went in a straight line through everybody.</summary>
        LineShot,

        /// <summary>A spell changed what lay on the floor.</summary>
        Reaction,

        /// <summary>Nobody gets into or out of the room of this fight any more.</summary>
        DoorsShut,
        DoorsOpened
    }
}
