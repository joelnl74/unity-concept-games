using System;
using System.Text;

namespace ConceptGames.FourMages.Online
{
    /// <summary>A name or a code that is put together letter by letter, without a keyboard.</summary>
    public sealed class TypedText
    {
        /// <summary>Letters. The service promises six to twelve.</summary>
        public const int LongestCode = 12;

        public event Action Changed;

        public LobbyField Field { get; private set; }
        public string Text { get; private set; } = string.Empty;

        private int Longest => Field == LobbyField.Code ? LongestCode : PartyRoom.LongestName;

        public void Begin(LobbyField field, string text)
        {
            Field = field;
            Text = text ?? string.Empty;
            Changed?.Invoke();
        }

        /// <summary>A code is all capitals. In a name only the first letter of each word is one.</summary>
        public void Add(char letter)
        {
            if (Text.Length >= Longest || !IsAllowed(letter))
            {
                return;
            }
            bool isCapital = Field == LobbyField.Code || Text.Length == 0 || Text[Text.Length - 1] == ' ';
            Text += isCapital ? char.ToUpperInvariant(letter) : char.ToLowerInvariant(letter);
            Changed?.Invoke();
        }

        /// <summary>False when there was nothing left to take away.</summary>
        public bool TryDeleteLast()
        {
            if (Text.Length == 0)
            {
                return false;
            }
            Text = Text.Substring(0, Text.Length - 1);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Puts the copied text in place of what is there. Keeps what is there when nothing of it can be used.</summary>
        public void Paste(string copied)
        {
            var usable = new StringBuilder(Longest);
            foreach (char letter in copied ?? string.Empty)
            {
                if (usable.Length < Longest && char.IsLetterOrDigit(letter))
                {
                    usable.Append(char.ToUpperInvariant(letter));
                }
            }
            if (usable.Length == 0)
            {
                return;
            }
            Text = usable.ToString();
            Changed?.Invoke();
        }

        private bool IsAllowed(char letter)
        {
            return char.IsLetterOrDigit(letter) || (letter == ' ' && Field == LobbyField.Name && Text.Length > 0);
        }
    }
}
