using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace ConceptGames.FourMages
{
    /// <summary>Knows the UXML of the page with the spells that you have found, and nothing else.</summary>
    public sealed class SpellsPageView : IDisposable
    {
        private const string HiddenClass = "is-hidden";
        private const string RowClass = "spell";
        private const string NameClass = "spell__name";
        private const string ShapeClass = "spell__shape";
        private const string ThenClass = "spell__then";
        private const string EmptyClass = "spell__empty";

        private readonly HudTexts texts;
        private readonly SpellBook spells;
        private readonly LookConfig look;
        private readonly VisualElement root;
        private readonly VisualElement list;
        private readonly Label count;
        private readonly Button back;

        public SpellsPageView(VisualElement screen, HudTexts texts, SpellBook spells, LookConfig look)
        {
            this.texts = texts;
            this.spells = spells;
            this.look = look;
            root = screen.Q("spells");
            list = root.Q("spellList");
            count = root.Q<Label>("spellCount");
            back = root.Q<Button>("spellsBack");
            root.Q<Label>("spellsTitle").text = texts.SpellsTitle;
            ShowBackButton(null);
            back.clicked += OnBackClicked;
        }

        public event Action BackRequested;

        public void Render(in SpellsPageViewModel viewModel)
        {
            count.text = string.Format(texts.SpellsCount, viewModel.Rows.Count, viewModel.Total);
            list.Clear();
            foreach (SpellRowViewModel row in viewModel.Rows)
            {
                list.Add(MakeRow(row));
            }
            // After the found ones: a gap between two names would tell what belongs there
            for (int i = 0; i < viewModel.EmptyCount; i++)
            {
                list.Add(MakeEmptyPlace());
            }
            root.RemoveFromClassList(HiddenClass);
        }

        /// <param name="button">What goes back on the controller in use. Null for mouse and keyboard.</param>
        public void ShowBackButton(string button) =>
            back.text = button == null ? texts.SpellsBack : string.Format(texts.SpellsBackPad, button);

        public void Hide() => root.AddToClassList(HiddenClass);

        public void Dispose() => back.clicked -= OnBackClicked;

        private VisualElement MakeRow(in SpellRowViewModel row)
        {
            var made = new VisualElement();
            made.AddToClassList(RowClass);
            AddLabel(made, spells.NameOf(row.Spell), NameClass);
            for (int i = 0; i < row.Casts.Count; i++)
            {
                if (i > 0)
                {
                    AddLabel(made, texts.SpellsThen, ThenClass);
                }
                AddShapes(made, row.Casts[i]);
            }
            return made;
        }

        private VisualElement MakeEmptyPlace()
        {
            var made = new VisualElement();
            made.AddToClassList(RowClass);
            AddLabel(made, texts.SpellsEmpty, EmptyClass);
            return made;
        }

        private void AddShapes(VisualElement row, IReadOnlyList<Element> elements)
        {
            foreach (Element element in elements)
            {
                var shape = new VisualElement();
                shape.AddToClassList(ShapeClass);
                shape.style.backgroundImage = new StyleBackground(look.ShapeOf(element));
                row.Add(shape);
            }
        }

        private static void AddLabel(VisualElement row, string text, string style)
        {
            var label = new Label(text);
            label.AddToClassList(style);
            row.Add(label);
        }

        private void OnBackClicked() => BackRequested?.Invoke();
    }
}
