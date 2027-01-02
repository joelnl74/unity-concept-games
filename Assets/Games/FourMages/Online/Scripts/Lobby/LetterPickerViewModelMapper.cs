namespace ConceptGames.FourMages.Online
{
    /// <summary>From the typed text to what the letter picker shows.</summary>
    public static class LetterPickerViewModelMapper
    {
        /// <param name="padButtons">As PadButtons names them, or null without a controller.</param>
        public static LetterPickerViewModel Map(TypedText typed, LobbyTexts texts, string[] padButtons)
        {
            bool isCode = typed.Field == LobbyField.Code;
            string hint = padButtons == null ? string.Empty : string.Format(texts.LettersHint, padButtons[0], padButtons[1]);
            return new LetterPickerViewModel(isCode ? texts.CodeTitle : texts.NameLabel, typed.Text, isCode ? texts.Join : texts.Done,
                hint, !isCode, isCode);
        }
    }
}
