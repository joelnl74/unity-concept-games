using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Lets somebody without a keyboard fill in a text of the lobby.</summary>
    public sealed class LetterPickerPresenter : IDisposable
    {
        private readonly TypedText typed = new TypedText();
        private readonly ILetterPickerView view;
        private readonly LobbyTexts texts;

        public LetterPickerPresenter(ILetterPickerView view, LobbyTexts texts)
        {
            this.view = view;
            this.texts = texts;
            typed.Changed += OnChanged;
            view.LetterPicked += typed.Add;
            view.DeleteRequested += OnDeleteRequested;
            view.PasteRequested += OnPasteRequested;
            view.DoneRequested += OnDoneRequested;
            view.CloseRequested += OnCloseRequested;
        }

        /// <summary>The picker closed. True when the player said that the text is ready, false when they went back.</summary>
        public event Action<LobbyField, string, bool> Closed;

        public void Dispose()
        {
            typed.Changed -= OnChanged;
            view.LetterPicked -= typed.Add;
            view.DeleteRequested -= OnDeleteRequested;
            view.PasteRequested -= OnPasteRequested;
            view.DoneRequested -= OnDoneRequested;
            view.CloseRequested -= OnCloseRequested;
        }

        public void Open(LobbyField field, string text)
        {
            typed.Begin(field, text);
            view.Open();
        }

        private void OnChanged()
        {
            Gamepad pad = Gamepad.current;
            view.Render(LetterPickerViewModelMapper.Map(typed, texts, pad == null ? null : PadButtons.NamesOf(pad)));
        }

        // One button for both: the last press leaves the picker
        private void OnDeleteRequested()
        {
            if (!typed.TryDeleteLast())
            {
                Close(false);
            }
        }

        private void OnPasteRequested() => typed.Paste(GUIUtility.systemCopyBuffer);

        private void OnDoneRequested() => Close(true);

        private void OnCloseRequested() => Close(false);

        private void Close(bool isReady)
        {
            view.Close();
            Closed?.Invoke(typed.Field, typed.Text, isReady);
        }
    }
}
