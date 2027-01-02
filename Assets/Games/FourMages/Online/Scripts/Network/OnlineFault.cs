namespace ConceptGames.FourMages.Online
{
    /// <summary>Why a party did not come together, or ended.</summary>
    public enum OnlineFault
    {
        None,
        NotSetUp,
        NoInternet,
        WrongCode,
        Full,
        OtherVersion,
        NoAnswer,
        TooManyTries,
        HostLeft,
        Unknown
    }
}
