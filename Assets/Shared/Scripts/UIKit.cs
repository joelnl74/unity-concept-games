using System;
using UnityEngine;
using UnityEngine.UI;

namespace ConceptGames
{
    /// <summary>
    /// Builds uGUI widgets in code with one shared look, so every concept game's menus match the hub.
    /// Positions are from the parent's top-left corner unless an anchor says otherwise.
    /// </summary>
    public static class UIKit
    {
        public static readonly Color PanelBg = new Color(0.07f, 0.06f, 0.08f, 0.88f);
        public static readonly Color PanelSolid = new Color(0.09f, 0.08f, 0.1f, 0.97f);
        public static readonly Color Card = new Color(0.16f, 0.13f, 0.12f, 0.95f);
        public static readonly Color CardOff = new Color(0.11f, 0.1f, 0.1f, 0.9f);
        public static readonly Color Gold = new Color(1f, 0.79f, 0.36f);
        public static readonly Color Cream = new Color(0.97f, 0.93f, 0.85f);
        public static readonly Color Dim = new Color(0.68f, 0.64f, 0.58f);
        public static readonly Color Good = new Color(0.56f, 0.86f, 0.46f);
        public static readonly Color Bad = new Color(1f, 0.5f, 0.38f);
        public static readonly Color Info = new Color(0.55f, 0.75f, 1f);
        public static readonly Color ButtonWarm = new Color(0.75f, 0.45f, 0.18f);
        public static readonly Color ButtonCool = new Color(0.25f, 0.27f, 0.32f);
        public static readonly Color ButtonGreen = new Color(0.32f, 0.5f, 0.24f);

        static Font font;
        static Sprite round;

        public static Font Font
        {
            get
            {
                if (font != null) return font;
                try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { font = null; }
                if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { font = null; } }
                return font;
            }
        }

        /// <summary>Rounded rectangle, 9-sliced.</summary>
        public static Sprite Round
        {
            get
            {
                if (round != null) return round;
                var tex = Resources.Load<Texture2D>("ConceptShared/ui_round");
                if (tex == null) tex = Texture2D.whiteTexture;
                round = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
                return round;
            }
        }

        public static Canvas Canvas(string name, Transform parent, int sortingOrder)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static RectTransform Stretch(RectTransform rt, Transform parent)
        {
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        /// <summary>Empty full-screen layer (optionally dimming what's behind and blocking clicks).</summary>
        public static RectTransform Layer(string name, Transform parent, Color? dim = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = Stretch(go.GetComponent<RectTransform>(), parent);
            if (dim.HasValue)
            {
                var img = go.AddComponent<Image>();
                img.color = dim.Value;
            }
            return rt;
        }

        public static RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos,
            Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Place(rt, anchor, pivot, pos, size);
            var img = go.GetComponent<Image>();
            img.sprite = Round;
            img.type = Image.Type.Sliced;
            img.color = color;
            return rt;
        }

        /// <summary>Panel positioned from the parent's top-left corner.</summary>
        public static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            return Panel(name, parent, new Vector2(0, 1), new Vector2(0, 1), pos, size, color);
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color, Vector2 pos,
            Vector2 box, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Place(rt, new Vector2(0, 1), new Vector2(0, 1), pos, box);
            var t = go.GetComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.6f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        public static Button Button(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color color,
            Action onClick, int fontSize = 24)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Place(rt, new Vector2(0, 1), new Vector2(0, 1), pos, size);
            var img = go.GetComponent<Image>();
            img.sprite = Round;
            img.type = Image.Type.Sliced;
            img.color = color;
            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.2f, 1.15f, 1.1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            b.colors = colors;
            Label("Label", rt, label, fontSize, Cream, Vector2.zero, size, TextAnchor.MiddleCenter, true);
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        public static void SetButtonText(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        public static RectTransform Bar(string name, Transform parent, Vector2 pos, Vector2 size, Color fillColor,
            out RectTransform fill)
        {
            var bg = Box(name, parent, pos, size, new Color(0, 0, 0, 0.55f));
            bg.GetComponent<Image>().pixelsPerUnitMultiplier = 3f;
            var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            f.transform.SetParent(bg, false);
            fill = f.GetComponent<RectTransform>();
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = new Vector2(2, 2);
            fill.offsetMax = new Vector2(-2, -2);
            var img = f.GetComponent<Image>();
            img.sprite = Round;
            img.type = Image.Type.Sliced;
            img.color = fillColor;
            img.pixelsPerUnitMultiplier = 3f;
            img.raycastTarget = false;
            return bg;
        }

        public static void SetBar(RectTransform fill, float value)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        }

        /// <summary>Horizontal 0..1 slider with a label on the left and the value on the right.</summary>
        public static Slider Slider(string name, Transform parent, string label, Vector2 pos, float width, float value,
            Action<float> onChange)
        {
            var row = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            Place(row, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(width, 44));
            Label("Label", row, label, 22, Cream, Vector2.zero, new Vector2(200, 44));
            var valueText = Label("Value", row, Mathf.RoundToInt(value * 100) + "%", 20, Dim, new Vector2(width - 70, 0),
                new Vector2(70, 44), TextAnchor.MiddleRight);

            float trackX = 210, trackW = width - 290;
            var track = Box("Track", row, new Vector2(trackX, -16), new Vector2(trackW, 12), new Color(0, 0, 0, 0.6f));
            track.GetComponent<Image>().pixelsPerUnitMultiplier = 4f;
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(track, false);
            fillArea.anchorMin = Vector2.zero; fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = Vector2.zero; fillArea.offsetMax = Vector2.zero;
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea, false);
            var fillImg = fill.GetComponent<Image>();
            fillImg.sprite = Round; fillImg.type = Image.Type.Sliced; fillImg.color = Gold; fillImg.pixelsPerUnitMultiplier = 4f;
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.sizeDelta = Vector2.zero;

            var handleArea = new GameObject("Handle Area", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(track, false);
            handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(10, 0); handleArea.offsetMax = new Vector2(-10, 0);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea, false);
            var hImg = handle.GetComponent<Image>();
            hImg.sprite = Round; hImg.type = Image.Type.Sliced; hImg.color = Cream; hImg.pixelsPerUnitMultiplier = 2f;
            var hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(22, 26);

            var s = row.gameObject.AddComponent<Slider>();
            s.fillRect = fillRt;
            s.handleRect = hRt;
            s.targetGraphic = hImg;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1;
            s.value = value;
            s.onValueChanged.AddListener(v =>
            {
                valueText.text = Mathf.RoundToInt(v * 100) + "%";
                onChange?.Invoke(v);
            });
            return s;
        }
    }
}
