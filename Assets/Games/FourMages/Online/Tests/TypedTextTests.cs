using NUnit.Framework;

namespace ConceptGames.FourMages.Online.Tests
{
    public sealed class TypedTextTests
    {
        [Test]
        public void Add_Code_IsAllCapitalsWithoutSpaces()
        {
            TypedText typed = Typed(LobbyField.Code, "ab 7c");
            Assert.AreEqual("AB7C", typed.Text);
        }

        [Test]
        public void Add_Name_StartsEachWordWithACapital()
        {
            TypedText typed = Typed(LobbyField.Name, " RED MAGE");
            Assert.AreEqual("Red Mage", typed.Text);
        }

        [Test]
        public void Add_TextIsFull_StaysTheSame()
        {
            Assert.AreEqual(TypedText.LongestCode, Typed(LobbyField.Code, new string('B', 30)).Text.Length);
            Assert.AreEqual(PartyRoom.LongestName, Typed(LobbyField.Name, new string('B', 30)).Text.Length);
        }

        [Test]
        public void TryDeleteLast_TakesLettersUntilNothingIsLeft()
        {
            TypedText typed = Typed(LobbyField.Code, "AB");
            Assert.IsTrue(typed.TryDeleteLast());
            Assert.AreEqual("A", typed.Text);
            Assert.IsTrue(typed.TryDeleteLast());
            Assert.IsFalse(typed.TryDeleteLast());
        }

        [Test]
        public void Paste_CodeWithSpacesAround_TakesOnlyTheCode()
        {
            TypedText typed = Typed(LobbyField.Code, "X");
            typed.Paste("  bcd6f7\n");
            Assert.AreEqual("BCD6F7", typed.Text);
        }

        [Test]
        public void Paste_NothingUsable_KeepsTheText()
        {
            TypedText typed = Typed(LobbyField.Code, "AB");
            typed.Paste(" \n");
            typed.Paste(null);
            Assert.AreEqual("AB", typed.Text);
        }

        private static TypedText Typed(LobbyField field, string letters)
        {
            var typed = new TypedText();
            typed.Begin(field, string.Empty);
            foreach (char letter in letters)
            {
                typed.Add(letter);
            }
            return typed;
        }
    }
}
