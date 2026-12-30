namespace OrangutanSandbox.Coop
{
    /// <summary>How far a window has come. Told to the other one, because a window that loads cannot answer for a while.</summary>
    public enum PlayerPhase : byte { Room, Loading, Town }
}
