namespace ConceptGames.FourMages
{
    /// <summary>One talent as it is on screen.</summary>
    public readonly struct TalentViewModel
    {
        public TalentViewModel(string title, string text, bool canLearn, bool isLearned)
        {
            Title = title;
            Text = text;
            CanLearn = canLearn;
            IsLearned = isLearned;
        }

        public string Title { get; }
        public string Text { get; }
        public bool CanLearn { get; }
        public bool IsLearned { get; }
    }
}
