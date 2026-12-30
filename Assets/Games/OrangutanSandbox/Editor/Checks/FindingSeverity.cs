namespace OrangutanSandbox.EditorTools
{
    public enum FindingSeverity
    {
        /// <summary>A judgement call for whoever lays out the town.</summary>
        Note,
        /// <summary>Works today, but is likely to go wrong later.</summary>
        Warning,
        /// <summary>Broken. Has to be fixed before the game is played or built.</summary>
        Error,
    }
}
