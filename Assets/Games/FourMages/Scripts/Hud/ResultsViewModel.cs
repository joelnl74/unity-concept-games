namespace ConceptGames.FourMages
{
    /// <summary>The numbers at the end of a fight.</summary>
    public readonly struct ResultsViewModel
    {
        public ResultsViewModel(BattleScore score, int seconds)
        {
            FinishedByPlayer = score.FinishedByPlayer;
            SetUpByPlayer = score.SetUpByPlayer;
            BetweenAiMages = score.BetweenAiMages;
            Alone = score.Alone;
            MissedMarks = score.MissedMarks;
            Casts = score.PlayerCasts;
            Miscasts = score.PlayerMiscasts;
            Seconds = seconds;
            MostMarks = score.MostMarks;
        }

        public int FinishedByPlayer { get; }
        public int SetUpByPlayer { get; }
        public int BetweenAiMages { get; }
        public int Alone { get; }
        public int MissedMarks { get; }
        public int Casts { get; }
        public int Miscasts { get; }
        public int Seconds { get; }
        public int MostMarks { get; }
    }
}
