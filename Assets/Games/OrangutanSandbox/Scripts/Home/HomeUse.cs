namespace OrangutanSandbox
{
    /// <summary>What the Interact key does at the treehouse.</summary>
    public enum HomeUse
    {
        None,
        /// <summary>Opens the page at the board.</summary>
        Plan,
        /// <summary>Hangs up what is carried.</summary>
        HangUp,
        /// <summary>Takes something off the rack.</summary>
        TakeDown,
        /// <summary>It is the home of the other player: only looking.</summary>
        Visit
    }
}
