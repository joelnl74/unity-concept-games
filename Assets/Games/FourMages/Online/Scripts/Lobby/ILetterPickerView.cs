using System;

namespace ConceptGames.FourMages.Online
{
    /// <summary>What the presenter needs from the letter picker on the screen.</summary>
    public interface ILetterPickerView
    {
        event Action<char> LetterPicked;
        event Action DeleteRequested;
        event Action PasteRequested;
        event Action DoneRequested;
        event Action CloseRequested;

        void Open();
        void Close();
        void Render(in LetterPickerViewModel viewModel);
    }
}
