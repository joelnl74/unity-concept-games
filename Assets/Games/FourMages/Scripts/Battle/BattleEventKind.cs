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
        Won,
        Lost
    }
}
