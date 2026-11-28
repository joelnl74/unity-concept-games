using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ConceptGames
{
    public enum ToastKind { Info, Good, Warning, Reward, Unlock }

    /// <summary>
    /// Stacked event toasts (newest on top, up to four at once) plus a history log the pause and debug
    /// menus can show. Call <c>ConceptServices.Toasts.Show("text", ToastKind.Good)</c> from any game.
    /// </summary>
    public class ToastFeed : MonoBehaviour
    {
        public struct Entry { public float Time; public string Text; public ToastKind Kind; }

        const int MaxVisible = 4;
        const float Height = 58f, Gap = 8f, Width = 760f;
        RectTransform root;
        readonly List<Item> live = new List<Item>();
        readonly List<Entry> history = new List<Entry>();
        public IReadOnlyList<Entry> History => history;

        class Item
        {
            public RectTransform Rt;
            public CanvasGroup Group;
            public float Age, Life;
            public float Y;
        }

        public void Init(Transform canvas)
        {
            root = UIKit.Layer("Toasts", canvas);
            root.GetComponent<RectTransform>().SetAsLastSibling();
        }

        public static Color ColourOf(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Good: return UIKit.Good;
                case ToastKind.Warning: return UIKit.Bad;
                case ToastKind.Reward: return UIKit.Gold;
                case ToastKind.Unlock: return new Color(0.78f, 0.6f, 1f);
                default: return UIKit.Info;
            }
        }

        static string GlyphOf(ToastKind kind)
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

        public void Show(string text, ToastKind kind = ToastKind.Info, float seconds = 3f)
        {
            history.Add(new Entry { Time = UnityEngine.Time.unscaledTime, Text = text, Kind = kind });
            if (history.Count > 60) history.RemoveAt(0);

            // collapse an identical message that's already showing
            if (live.Count > 0)
            {
                var top = live[live.Count - 1];
                var label = top.Rt.Find("Text").GetComponent<Text>();
                if (label.text == text) { top.Age = 0f; top.Life = seconds; return; }
            }

            var col = ColourOf(kind);
            var rt = UIKit.Panel("Toast", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -118),
                new Vector2(Width, Height), new Color(0.06f, 0.05f, 0.07f, 0.92f));
            rt.GetComponent<Image>().raycastTarget = false;
            var stripe = UIKit.Box("Stripe", rt, new Vector2(0, 0), new Vector2(10, Height), col);
            stripe.GetComponent<Image>().raycastTarget = false;
            var icon = UIKit.Box("Icon", rt, new Vector2(22, -11), new Vector2(36, 36), col);
            icon.GetComponent<Image>().raycastTarget = false;
            UIKit.Label("Glyph", icon, GlyphOf(kind), 24, new Color(0.08f, 0.06f, 0.05f), Vector2.zero, new Vector2(36, 36), TextAnchor.MiddleCenter, true);
            var t = UIKit.Label("Text", rt, text, 23, UIKit.Cream, new Vector2(72, 0), new Vector2(Width - 90, Height), TextAnchor.MiddleLeft, true);
            t.name = "Text";
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;
            live.Add(new Item { Rt = rt, Group = group, Life = seconds, Y = 0f });
            while (live.Count > MaxVisible)
            {
                Destroy(live[0].Rt.gameObject);
                live.RemoveAt(0);
            }
        }

        void Update()
        {
            float dt = UnityEngine.Time.unscaledDeltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var it = live[i];
                it.Age += dt;
                if (it.Age >= it.Life + 0.35f)
                {
                    Destroy(it.Rt.gameObject);
                    live.RemoveAt(i);
                    continue;
                }
                // newest at the top, older ones slide down
                int slot = live.Count - 1 - i;
                float targetY = -118f - slot * (Height + Gap);
                it.Y = Mathf.Lerp(it.Y == 0f ? targetY + 30f : it.Y, targetY, 1f - Mathf.Exp(-14f * dt));
                float fadeIn = Mathf.Clamp01(it.Age / 0.18f);
                float fadeOut = 1f - Mathf.Clamp01((it.Age - it.Life) / 0.35f);
                it.Group.alpha = fadeIn * fadeOut;
                it.Rt.anchoredPosition = new Vector2(0f, it.Y);
            }
        }
    }
}
