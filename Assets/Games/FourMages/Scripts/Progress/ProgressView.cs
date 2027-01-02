using System;
using UnityEngine.UIElements;

namespace ConceptGames.FourMages
{
    /// <summary>Knows the UXML of the level and the talents, and nothing else.</summary>
    public sealed class ProgressView : IProgressView, IDisposable
    {
        private const string HiddenClass = "is-hidden";
        private const string LearnedClass = "talent--learned";

        private readonly VisualElement root;
        private readonly Label level;
        private readonly Label next;
        private readonly Label choose;
        private readonly Button[] cards = new Button[HeroProgress.TalentsPerClass];
        private readonly Action[] clicks = new Action[HeroProgress.TalentsPerClass];

        public ProgressView(VisualElement screen)
        {
            root = screen.Q("progress");
            level = root.Q<Label>("level");
            next = root.Q<Label>("next");
            choose = root.Q<Label>("choose");
            for (int i = 0; i < cards.Length; i++)
            {
                int path = i;
                cards[i] = root.Q<Button>($"talent{i}");
                clicks[i] = () => Chosen?.Invoke(path);
                cards[i].clicked += clicks[i];
            }
        }

        public event Action<int> Chosen;

        /// <summary>The same as a click. Does nothing for a card that is not there or cannot be chosen.</summary>
        public void Choose(int path)
        {
            if (path < cards.Length && cards[path].enabledSelf)
            {
                Chosen?.Invoke(path);
            }
        }

        public void Render(in ProgressViewModel viewModel)
        {
            root.RemoveFromClassList(HiddenClass);
            level.text = viewModel.Level;
            next.text = viewModel.Next;
            choose.text = viewModel.Choose;
            choose.EnableInClassList(HiddenClass, viewModel.Choose.Length == 0);
            for (int i = 0; i < cards.Length; i++)
            {
                TalentViewModel talent = viewModel.Talents[i];
                cards[i].Q<Label>("title").text = talent.Title;
                cards[i].Q<Label>("text").text = talent.Text;
                cards[i].SetEnabled(talent.CanLearn);
                cards[i].Q("key").EnableInClassList(HiddenClass, !talent.CanLearn);
                cards[i].EnableInClassList(LearnedClass, talent.IsLearned);
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].clicked -= clicks[i];
            }
        }
    }
}
