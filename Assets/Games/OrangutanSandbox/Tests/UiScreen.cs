using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>Reads what is on screen from the visual tree: which texts, how large, how clear, and whether anything is cut off.</summary>
    public static class UiScreen
    {
        public struct Line { public string Name, Text; public float Size, Contrast; public Rect Box; }

        public static bool IsShown(VisualElement e)
        {
            for (; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < 0.05f || e.resolvedStyle.visibility == Visibility.Hidden) return false;
            return true;
        }

        public static string Path(VisualElement e)
        {
            string path = "";
            for (; e != null && path.Length < 90; e = e.parent)
                if (!string.IsNullOrEmpty(e.name) && !e.name.StartsWith("unity-")) path = e.name + (path == "" ? "" : "/" + path);
            return path;
        }

        /// <summary>Everything wrong with the texts and buttons that are on screen now. Sizes are at 1920x1080.</summary>
        public static List<string> Problems(VisualElement root, Rect safe, List<Line> lines = null)
        {
            var bad = new List<string>();
            foreach (var t in root.Query<TextElement>().ToList().Where(t => !string.IsNullOrWhiteSpace(t.text) && IsShown(t)))
            {
                var box = t.worldBound;
                var scroll = t.GetFirstAncestorOfType<ScrollView>();
                var limit = scroll != null ? scroll.contentViewport.worldBound : safe;
                if (scroll != null && !Holds(safe, limit)) bad.Add(Path(scroll) + " " + limit + " leaves " + safe);
                if (scroll != null && !limit.Overlaps(box)) continue;       // further down in the list
                if (scroll != null) { limit.yMin -= box.height; limit.yMax += box.height; }
                string who = Path(t) + " \"" + t.text + "\"";
                float size = t.resolvedStyle.fontSize, contrast = Contrast(t);
                lines?.Add(new Line { Name = Path(t), Text = t.text, Size = size, Contrast = contrast, Box = box });
                if (size < 26f) bad.Add(who + " is only " + size + " px");
                if (contrast < (size >= 32f || size >= 25f && t.resolvedStyle.unityFontStyleAndWeight == FontStyle.Bold ? 3f : 4.5f)) bad.Add(who + " has a contrast of only " + contrast.ToString("0.0"));
                if (!Holds(limit, box)) bad.Add(who + " " + box + " leaves " + limit);
                bool wraps = t.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                var room = t.contentRect.size;
                // text that wraps must have room for its lines and for its longest word
                var needs = wraps
                    ? new Vector2(Natural(t, t.text.Split(' ').OrderByDescending(w => w.Length).First()).x, t.MeasureTextSize(t.text, room.x + 1.5f, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined).y)
                    : Natural(t, t.text);
                if (needs.x > room.x + 1.5f || needs.y > room.y + 1.5f) bad.Add(who + " needs " + needs + " and has " + room);
            }
            foreach (var e in root.Query(className: "menu-item").ToList().Where(IsShown))
                if (e.layout.height < 48f) bad.Add(Path(e) + " is only " + e.layout.height + " px high");
            return bad;
        }

        static Vector2 Natural(TextElement t, string text) => t.MeasureTextSize(text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);

        static bool Holds(Rect outer, Rect inner) => inner.xMin >= outer.xMin - 1.5f && inner.xMax <= outer.xMax + 1.5f && inner.yMin >= outer.yMin - 1.5f && inner.yMax <= outer.yMax + 1.5f;

        /// <summary>Text against what is behind it. A plate that lets the world through counts at its worst, over white or over black.</summary>
        public static float Contrast(VisualElement e)
        {
            var front = e.resolvedStyle.color;
            var plates = new List<Color>();
            for (var p = e; p != null; p = p.parent)
            {
                var c = p.resolvedStyle.backgroundColor;
                if (c.a > 0f) plates.Add(c);
                if (c.a >= 0.999f) break;
            }
            float Over(Color world)
            {
                var back = world;
                for (int i = plates.Count - 1; i >= 0; i--) back = Color.Lerp(back, plates[i], plates[i].a);
                float a = Luminance(front), b = Luminance(back);
                return (Mathf.Max(a, b) + 0.05f) / (Mathf.Min(a, b) + 0.05f);
            }
            return Mathf.Min(Over(Color.white), Over(Color.black));
        }

        static float Luminance(Color c)
        {
            float L(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * L(c.r) + 0.7152f * L(c.g) + 0.0722f * L(c.b);
        }
    }
}
