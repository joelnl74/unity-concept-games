namespace ConceptGames.FourMages
{
    /// <summary>The numbers at the end of a fight.</summary>
    public readonly struct ResultsViewModel
    {
        /// <param name="slot">Whose numbers these are. Marks that nobody used and the largest combo belong to everybody.</param>
        public ResultsViewModel(BattleScore score, int seconds, int slot)
        {
            FinishedByPlayer = score.FinishedBy(slot);
            SetUpByPlayer = score.SetUpBy(slot);
            BetweenAiMages = score.PartyCombos - FinishedByPlayer - SetUpByPlayer;
            Alone = score.AloneBy(slot);
            MissedMarks = score.MissedMarks;
            Casts = score.CastsBy(slot);
            Miscasts = score.MiscastsBy(slot);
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
