namespace ConceptGames.FourMages
{
    /// <summary>What you read about your level after a run.</summary>
    public readonly struct ProgressViewModel
    {
        public ProgressViewModel(string level, string next, string choose, TalentViewModel[] talents)
        {
            Level = level;
            Next = next;
            Choose = choose;
            Talents = talents;
        }

        public string Level { get; }
        public string Next { get; }

        /// <summary>Empty when there is nothing to choose.</summary>
        public string Choose { get; }
        public TalentViewModel[] Talents { get; }
    }
}
