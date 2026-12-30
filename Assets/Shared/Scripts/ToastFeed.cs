using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames
{
    public enum ToastKind { Info, Good, Warning, Reward, Unlock }

    /// <summary>
    /// Stacked event toasts (newest on top, up to four at once) plus a history log the pause menu shows. Call
    /// <c>ConceptServices.Toasts.Show("text", ToastKind.Good)</c> from any game. The toasts are authored in Services.uxml
    /// and used in turn.
    /// </summary>
    public sealed class ToastFeed
    {
        public readonly struct Entry
        {
            public Entry(float time, string text, ToastKind kind)
            {
                Time = time;
                Text = text;
                Kind = kind;
            }

            public float Time { get; }
            public string Text { get; }
            public ToastKind Kind { get; }
        }

        private sealed class Slot
        {
            public VisualElement Root;
            public Label Sign, Text;
            public string KindClass;
        }

        private sealed class Item
        {
            public Slot Slot;
            public float Age, Life, Y;
            public bool IsPlaced;
        }

        private const int HistoryLength = 60;
        private const float Gap = 8f, FadeIn = 0.18f, FadeOut = 0.35f, DropFrom = 30f, Follow = 14f;

        private readonly VisualElement stack;
        private readonly Stack<Slot> free = new();
        private readonly List<Item> live = new();       // newest last
        private readonly List<Entry> history = new();
        private bool isCompact;

        public ToastFeed(VisualElement stack)
        {
            this.stack = stack;
            foreach (var e in stack.Children())
            {
                e.style.display = DisplayStyle.None;
                free.Push(new Slot { Root = e, Sign = e.Q<Label>(className: "cg-kind"), Text = e.Q<Label>(className: "toast__text") });
            }
        }

        public IReadOnlyList<Entry> History => history;
        public int Count => live.Count;

        /// <summary>On while a menu fills the screen: only the newest toast, above the heading of the menu.</summary>
        public bool IsCompact
        {
            get => isCompact;
            set
            {
                isCompact = value;
                stack.EnableInClassList("toasts--compact", value);
            }
        }

        public static string SignOf(ToastKind kind) => kind switch
        {
            ToastKind.Good => "+",
            ToastKind.Warning => "!",
            ToastKind.Reward => "$",
            ToastKind.Unlock => "*",
            _ => "i"
        };

        public static string ClassOf(ToastKind kind) => kind switch
        {
            ToastKind.Good => "cg-kind--good",
            ToastKind.Warning => "cg-kind--warning",
            ToastKind.Reward => "cg-kind--reward",
            ToastKind.Unlock => "cg-kind--unlock",
            _ => "cg-kind--info"
        };

        public void Show(string text, ToastKind kind = ToastKind.Info, float seconds = 3f)
        {
            history.Add(new Entry(Time.unscaledTime, text, kind));
            if (history.Count > HistoryLength)
            {
                history.RemoveAt(0);
            }
            if (live.Count > 0 && live[live.Count - 1].Slot.Text.text == text)
            {
                var top = live[live.Count - 1];
                top.Age = Mathf.Min(top.Age, FadeIn);       // the same again: just keep it up longer
                top.Life = seconds;
                return;
            }
            if (free.Count == 0)
            {
                Remove(0);
            }
            var slot = free.Pop();
            slot.Text.text = text;
            slot.Sign.text = SignOf(kind);
            if (slot.KindClass != null)
            {
                slot.Root.RemoveFromClassList(slot.KindClass);
            }
            slot.KindClass = ClassOf(kind);
            slot.Root.AddToClassList(slot.KindClass);
            slot.Root.style.opacity = 0f;
            slot.Root.style.display = DisplayStyle.Flex;
            live.Add(new Item { Slot = slot, Life = seconds });
        }

        /// <summary>Takes everything off the screen. The history stays.</summary>
        public void Clear()
        {
            while (live.Count > 0)
            {
                Remove(0);
            }
        }

        public void Tick(float seconds)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                live[i].Age += seconds;
                if (live[i].Age >= live[i].Life + FadeOut)
                {
                    Remove(i);
                }
            }
            // newest at the top, older ones slide down
            float y = 0f;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var item = live[i];
                float height = item.Slot.Root.layout.height;
                if (float.IsNaN(height) || height <= 0f)
                {
                    continue;       // shown since the last frame, laid out in the next
                }
                item.Y = Mathf.Lerp(item.IsPlaced ? item.Y : y - DropFrom, y, 1f - Mathf.Exp(-Follow * seconds));
                item.IsPlaced = true;
                item.Slot.Root.style.top = item.Y;
                bool isHidden = isCompact && i < live.Count - 1;
                item.Slot.Root.style.opacity = isHidden ? 0f : Mathf.Clamp01(item.Age / FadeIn) * Mathf.Clamp01(1f - (item.Age - item.Life) / FadeOut);
                y += height + Gap;
            }
        }

        private void Remove(int index)
        {
            var slot = live[index].Slot;
            live.RemoveAt(index);
            slot.Root.style.display = DisplayStyle.None;
            free.Push(slot);
        }
    }
}
