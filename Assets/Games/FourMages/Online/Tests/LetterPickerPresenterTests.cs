using System;
using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Online.Tests
{
    public sealed class LetterPickerPresenterTests
    {
        private FakeView view;
        private LobbyTexts texts;
        private LetterPickerPresenter presenter;
        private string closedWith;

        [SetUp]
        public void SetUp()
        {
            view = new FakeView();
            texts = ScriptableObject.CreateInstance<LobbyTexts>();
            presenter = new LetterPickerPresenter(view, texts);
            closedWith = null;
            presenter.Closed += (field, text, isReady) => closedWith = $"{field} {text} {isReady}";
        }

        [TearDown]
        public void TearDown()
        {
            presenter.Dispose();
            UnityEngine.Object.DestroyImmediate(texts);
        }

        [Test]
        public void Done_AfterPickingLetters_HandsOverTheCode()
        {
            presenter.Open(LobbyField.Code, string.Empty);
            view.Pick("B6");
            Assert.AreEqual("B6", view.Shown.Text);
            view.Finish();
            Assert.AreEqual("Code B6 True", closedWith);
            Assert.IsFalse(view.IsOpen);
        }

        [Test]
        public void Delete_NothingLeft_ClosesWithoutJoining()
        {
            presenter.Open(LobbyField.Code, "B");
            view.Delete();
            Assert.IsNull(closedWith);
            view.Delete();
            Assert.AreEqual("Code  False", closedWith);
        }

        [Test]
        public void Open_Name_HasASpaceAndNoPaste()
        {
            presenter.Open(LobbyField.Name, "Ash");
            Assert.IsTrue(view.IsOpen);
            Assert.AreEqual("Ash", view.Shown.Text);
            Assert.IsTrue(view.Shown.HasSpace);
            Assert.IsFalse(view.Shown.HasPaste);
        }

        [Test]
        public void LetterRows_HaveEveryLetterAndDigitOnce()
        {
            string all = string.Concat(texts.LetterRows);
            foreach (char letter in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")
            {
                Assert.AreEqual(1, all.Split(letter).Length - 1, letter.ToString());
            }
        }

        [Test]
        public void LetterRows_AreEquallyLong()
        {
            foreach (string row in texts.LetterRows)
            {
                Assert.AreEqual(texts.LetterRows[0].Length, row.Length, row);
            }
        }

        private sealed class FakeView : ILetterPickerView
        {
            public event Action<char> LetterPicked;
            public event Action DeleteRequested;
            public event Action PasteRequested { add { } remove { } }
            public event Action DoneRequested;
            public event Action CloseRequested { add { } remove { } }

            public bool IsOpen { get; private set; }
            public LetterPickerViewModel Shown { get; private set; }

            public void Open() => IsOpen = true;

            public void Close() => IsOpen = false;

            public void Render(in LetterPickerViewModel viewModel) => Shown = viewModel;

            public void Delete() => DeleteRequested?.Invoke();

            public void Finish() => DoneRequested?.Invoke();

            public void Pick(string letters)
            {
                foreach (char letter in letters)
                {
                    LetterPicked?.Invoke(letter);
                }
            }
        }
    }
}
