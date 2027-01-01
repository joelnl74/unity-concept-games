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
        Lost
    }
}
