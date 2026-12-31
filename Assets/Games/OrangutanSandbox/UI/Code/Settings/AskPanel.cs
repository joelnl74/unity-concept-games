using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// A question on top of a card: waiting for a key, a key that is taken, or "are you sure". Always one column of buttons
    /// with the focus on the first, so the first answer is the one that changes nothing. UI/Question.uxml.
    /// </summary>
    public sealed class AskPanel
    {
        private readonly VisualElement root;
        private readonly Label title;
        private readonly Label text;
        private readonly VisualElement time;
        private readonly VisualElement timeLeft;
        private readonly Button[] buttons;
        private readonly Action[] actions;
        private float seconds;
        private float left;

        public AskPanel(VisualElement root)
        {
            this.root = root;
            title = root.Q<Label>("askTitle");
            text = root.Q<Label>("askText");
            time = root.Q("askTime");
            timeLeft = root.Q("askTimeLeft");
            buttons = new[] { root.Q<Button>("askFirst"), root.Q<Button>("askSecond"), root.Q<Button>("askThird") };
            actions = new Action[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].clicked += () => actions[index]?.Invoke();
            }
            buttons[0].RegisterCallback<PointerEnterEvent>(_ => IsPointerOnFirst = true);
            buttons[0].RegisterCallback<PointerLeaveEvent>(_ => IsPointerOnFirst = false);
            Close();
        }

        public VisualElement Root => root;
        public bool IsOpen { get; private set; }
        public VisualElement First => buttons[0];
        public string Title => title.text;
        public string Text => text.text;

        /// <summary>While the page waits for a mouse button, a click on "Cancel" has to mean cancel.</summary>
        public bool IsPointerOnFirst { get; private set; }

        /// <summary>The time for an answer is over.</summary>
        public event Action TimeUp;

        public void Open(string title, string text, float seconds, params (string Label, Action Do)[] answers)
        {
            IsOpen = true;
            IsPointerOnFirst = false;
            this.title.text = title;
            this.text.text = text;
            this.seconds = left = seconds;
            time.style.display = seconds > 0f ? DisplayStyle.Flex : DisplayStyle.None;
            timeLeft.style.width = Length.Percent(100f);
            for (int i = 0; i < buttons.Length; i++)
            {
                bool isUsed = i < answers.Length;
                buttons[i].style.display = isUsed ? DisplayStyle.Flex : DisplayStyle.None;
                buttons[i].text = isUsed ? answers[i].Label : "";
                actions[i] = isUsed ? answers[i].Do : null;
            }
            root.style.display = DisplayStyle.Flex;
        }

        public void Close()
        {
            IsOpen = false;
            seconds = 0f;
            root.style.display = DisplayStyle.None;
        }

        public void Tick(float by)
        {
            if (!IsOpen || seconds <= 0f)
            {
                return;
            }
            left -= by;
            timeLeft.style.width = Length.Percent(Mathf.Clamp01(left / seconds) * 100f);
            if (left <= 0f)
            {
                seconds = 0f;
                TimeUp?.Invoke();
            }
        }
    }
}
