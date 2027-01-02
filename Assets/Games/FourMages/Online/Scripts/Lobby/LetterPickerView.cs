using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Rows of letters to walk through with a stick, a D-pad, a finger or a mouse.</summary>
    public sealed class LetterPickerView : ILetterPickerView, IDisposable
    {
        private const string HiddenClass = "is-hidden";
        private const string OpenClass = "lobby--typing";

        private readonly VisualElement lobby;
        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label text;
        private readonly Label hint;
        private readonly Button space;
        private readonly Button delete;
        private readonly Button paste;
        private readonly Button done;
        private readonly Button close;
        private readonly Button firstLetter;

        public LetterPickerView(VisualElement root, LobbyTexts texts)
        {
            lobby = root.Q("lobby");
            panel = root.Q("letters");
            title = panel.Q<Label>("lettersTitle");
            text = panel.Q<Label>("lettersText");
            hint = panel.Q<Label>("lettersHint");
            space = ButtonOf("lettersSpace", texts.Space);
            delete = ButtonOf("lettersDelete", texts.Delete);
            paste = ButtonOf("lettersPaste", texts.Paste);
            done = ButtonOf("lettersDone", texts.Done);
            close = ButtonOf("lettersClose", texts.CloseLetters);
            VisualElement rows = panel.Q("lettersRows");
            rows.Clear();
            foreach (string letters in texts.LetterRows)
            {
                rows.Add(RowOf(letters));
            }
            firstLetter = rows.Q<Button>();
            space.clicked += OnSpace;
            delete.clicked += OnDelete;
            paste.clicked += OnPaste;
            done.clicked += OnDone;
            close.clicked += OnClose;
            panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            panel.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
        }

        public event Action<char> LetterPicked;
        public event Action DeleteRequested;
        public event Action PasteRequested;
        public event Action DoneRequested;
        public event Action CloseRequested;

        public void Dispose()
        {
            space.clicked -= OnSpace;
            delete.clicked -= OnDelete;
            paste.clicked -= OnPaste;
            done.clicked -= OnDone;
            close.clicked -= OnClose;
            panel.UnregisterCallback<NavigationCancelEvent>(OnCancel);
            panel.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
        }

        public void Open()
        {
            lobby.AddToClassList(OpenClass);
            panel.RemoveFromClassList(HiddenClass);
            // Only what is on the screen can be selected, and that is from the next update on
            panel.schedule.Execute(firstLetter.Focus);
        }

        public void Close()
        {
            panel.AddToClassList(HiddenClass);
            lobby.RemoveFromClassList(OpenClass);
        }

        public void Render(in LetterPickerViewModel viewModel)
        {
            title.text = viewModel.Title;
            text.text = viewModel.Text;
            done.text = viewModel.Done;
            hint.text = viewModel.Hint;
            space.EnableInClassList(HiddenClass, !viewModel.HasSpace);
            paste.EnableInClassList(HiddenClass, !viewModel.HasPaste);
        }

        private Button ButtonOf(string name, string label)
        {
            var button = panel.Q<Button>(name);
            button.text = label;
            return button;
        }

        private VisualElement RowOf(string letters)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            row.AddToClassList("row--letters");
            foreach (char letter in letters)
            {
                var key = new Button(() => LetterPicked?.Invoke(letter)) { text = letter.ToString() };
                key.AddToClassList("button");
                key.AddToClassList("key");
                row.Add(key);
            }
            return row;
        }

        private void OnSpace() => LetterPicked?.Invoke(' ');

        private void OnDelete() => DeleteRequested?.Invoke();

        private void OnPaste() => PasteRequested?.Invoke();

        private void OnDone() => DoneRequested?.Invoke();

        private void OnClose() => CloseRequested?.Invoke();

        private void OnCancel(NavigationCancelEvent cancelled)
        {
            cancelled.StopPropagation();
            DeleteRequested?.Invoke();
        }

        // The keyboard that Steam shows over the game types like a real one
        private void OnKeyDown(KeyDownEvent pressed)
        {
            if (pressed.keyCode == KeyCode.Backspace)
            {
                DeleteRequested?.Invoke();
            }
            else if (char.IsLetterOrDigit(pressed.character))
            {
                LetterPicked?.Invoke(pressed.character);
            }
        }
    }
}
