namespace ConceptGames.FourMages.Online
{
    /// <summary>Exactly what the letter picker shows.</summary>
    public readonly struct LetterPickerViewModel
    {
        public LetterPickerViewModel(string title, string text, string done, string hint, bool hasSpace, bool hasPaste)
        {
            Title = title;
            Text = text;
            Done = done;
            Hint = hint;
            HasSpace = hasSpace;
            HasPaste = hasPaste;
        }

        public string Title { get; }
        public string Text { get; }
        public string Done { get; }

        /// <summary>Which buttons of the controller do what. Empty without a controller.</summary>
        public string Hint { get; }
        public bool HasSpace { get; }
        public bool HasPaste { get; }
    }
}
