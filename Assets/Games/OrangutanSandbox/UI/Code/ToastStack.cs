using System.Collections.Generic;
using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>Short messages at the top, newest first, and the log of everything said since the game started.</summary>
    public sealed class ToastStack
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
            public HudPart Part;
            public Label Icon;
            public Label Text;
            public string KindClass;
        }

        private struct Live
        {
            public Entry Entry;
            public float Age;
            public float Life;
        }

        private const int HistoryLength = 60;
        private const float FadeIn = 0.15f, FadeOut = 0.35f;

        private readonly List<Entry> history = new();
        private readonly List<Live> live = new();
        private Slot[] slots = new Slot[0];
        private float clock;

        public IReadOnlyList<Entry> History => history;
        public int Count => live.Count;
        /// <summary>A card lies where they are shown. They wait behind it, and their time with them, so nothing is missed.</summary>
        public bool IsCovered { get; set; }

        public static string SignOf(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Good: return "+";
                case ToastKind.Warning: return "!";
                case ToastKind.Reward: return "$";
                case ToastKind.Unlock: return "*";
                default: return "i";
            }
        }

        public static string ClassOf(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Good: return "osb-kind--good";
                case ToastKind.Warning: return "osb-kind--warning";
                case ToastKind.Reward: return "osb-kind--reward";
                case ToastKind.Unlock: return "osb-kind--unlock";
                default: return "osb-kind--info";
            }
        }

        /// <summary>Takes the authored slots of a HUD: every child of "stack", first one on top.</summary>
        public void Bind(VisualElement stack)
        {
            slots = new Slot[stack.childCount];
            for (int i = 0; i < slots.Length; i++)
            {
                var e = stack[i];
                slots[i] = new Slot { Part = new HudPart(e), Icon = e.Q<Label>(className: "osb-kind"), Text = e.Q<Label>(className: "toast__text") };
            }
            Fill();
        }

        /// <summary>Only for the log: it is on screen in another place already.</summary>
        public void Note(string text, ToastKind kind) => Log(text, kind);

        private Entry Log(string text, ToastKind kind)
        {
            var entry = new Entry(clock, text, kind);
            history.Add(entry);
            if (history.Count > HistoryLength)
            {
                history.RemoveAt(0);
            }
            return entry;
        }

        public void Show(string text, ToastKind kind, float seconds)
        {
            var entry = Log(text, kind);
            if (live.Count > 0 && live[0].Entry.Text == text)
            {
                live[0] = new Live { Entry = entry, Age = FadeIn, Life = seconds };     // the same again: just keep it up longer
                return;
            }
            live.Insert(0, new Live { Entry = entry, Life = seconds });
            while (live.Count > slots.Length)
            {
                live.RemoveAt(live.Count - 1);
            }
            Fill();
        }

        public void Tick(float seconds)
        {
            clock += seconds;
            if (live.Count == 0)
            {
                return;
            }
            if (IsCovered)
            {
                Fade();
                return;
            }
            bool removed = false;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var toast = live[i];
                toast.Age += seconds;
                live[i] = toast;
                if (toast.Age >= toast.Life + FadeOut)
                {
                    live.RemoveAt(i);
                    removed = true;
                }
            }
            if (removed)
            {
                Fill();
            }
            Fade();
        }

        private void Fill()
        {
            for (int i = 0; i < slots.Length && i < live.Count; i++)
            {
                var slot = slots[i];
                var entry = live[i].Entry;
                slot.Text.text = entry.Text;
                slot.Icon.text = SignOf(entry.Kind);
                if (slot.KindClass != null)
                {
                    slot.Icon.RemoveFromClassList(slot.KindClass);
                }
                slot.KindClass = ClassOf(entry.Kind);
                slot.Icon.AddToClassList(slot.KindClass);
            }
            Fade();
        }

        private void Fade()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].Part.Show(i < live.Count && !IsCovered ? Mathf.Min((live[i].Age + 0.01f) / FadeIn, 1f - (live[i].Age - live[i].Life) / FadeOut) : 0f);
            }
        }
    }
}
