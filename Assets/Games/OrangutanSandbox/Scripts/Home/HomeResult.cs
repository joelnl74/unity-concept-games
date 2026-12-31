namespace OrangutanSandbox
{
    /// <summary>What became of a wish for the home. Only Done has changed anything.</summary>
    public enum HomeResult
    {
        Done,
        /// <summary>It is like that already.</summary>
        Already,
        TooFewCoins,
        /// <summary>The save could not be written. The same can be tried again.</summary>
        NotSaved
    }
}
