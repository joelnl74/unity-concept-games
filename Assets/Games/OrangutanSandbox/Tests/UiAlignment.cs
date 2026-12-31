using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Measures whether what belongs together lines up: items in a column share both edges, items in a row share top, bottom
    /// and gaps, everything in one card has the same left and right edge, and sign and words share the middle of their plate.
    /// </summary>
    public sealed class UiAlignment
    {
        private static readonly string[] Items = { "menu-item", "cg-item" };

        private readonly float pixel;
        private readonly List<string> bad = new();

        /// <summary>One pixel of the window, in units of the panel, which is always 1080 high.</summary>
        public UiAlignment(int windowHeight) => pixel = Mathf.Max(1f, 1080f / windowHeight) + 0.05f;

        public IReadOnlyList<string> Problems => bad;

        public void Check(VisualElement root)
        {
            var items = root.Query().Where(e => Items.Any(e.ClassListContains) && UiScreen.IsShown(e)).ToList();
            foreach (var group in items.GroupBy(e => e.parent))
            {
                CheckGroup(group.Key, group.ToList());
            }
            foreach (var card in items.GroupBy(CardOf).Where(c => c.Key != null))
            {
                CheckCard(card.Key, card.GroupBy(e => e.parent).ToList());
            }
            var plates = root.Query(className: "osb-plate").Where(UiScreen.IsShown).ToList();
            foreach (var plate in plates)
            {
                CheckPlate(plate);
            }
        }

        public void Add(string problem) => bad.Add(problem);

        public void Same(string what, params (string Name, float At)[] all)
        {
            float least = all.Min(a => a.At), most = all.Max(a => a.At);
            if (most - least > pixel)
            {
                bad.Add(what + " differs by " + (most - least).ToString("0.0") + ": " + string.Join(", ", all.Select(a => a.Name + " " + a.At.ToString("0.0")).Distinct().Take(8)));
            }
        }

        public void Inside(Rect outer, string name, Rect box)
        {
            if (box.xMin < outer.xMin - pixel || box.xMax > outer.xMax + pixel || box.yMin < outer.yMin - pixel || box.yMax > outer.yMax + pixel)
            {
                bad.Add(name + " " + box + " leaves the safe area " + outer);
            }
        }

        public void Apart(IReadOnlyList<(string Name, Rect Box)> blocks)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                for (int k = i + 1; k < blocks.Count; k++)
                {
                    Rect a = blocks[i].Box, b = blocks[k].Box;
                    if (Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > pixel && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > pixel)
                    {
                        bad.Add(blocks[i].Name + " " + a + " covers " + blocks[k].Name + " " + b);
                    }
                }
            }
        }

        /// <summary>The outline one sees. A tile has air around its plate.</summary>
        private static Rect Box(VisualElement e) => (e.Q(className: "tile__plate") ?? e).worldBound;

        private static string Name(VisualElement e) => e is Button { name: "" or null } button ? button.text : e.name;

        private static VisualElement CardOf(VisualElement e)
        {
            for (e = e.parent; e != null; e = e.parent)
            {
                if (e.ClassListContains("ask__card") || e.ClassListContains("wear") || e.ClassListContains("card") || e.name == "card")
                {
                    return e;
                }
            }
            return null;
        }

        private void CheckGroup(VisualElement parent, List<VisualElement> items)
        {
            if (items.Count < 2)
            {
                return;
            }
            string who = UiScreen.Path(parent);
            bool isRow = parent.resolvedStyle.flexDirection == FlexDirection.Row;
            if (!isRow)
            {
                Same(who + ": left edges in the column", items.Select(e => (Name(e), Box(e).xMin)).ToArray());
                Same(who + ": right edges in the column", items.Select(e => (Name(e), Box(e).xMax)).ToArray());
                return;
            }
            float height = Box(items[0]).height;
            int columns = items.TakeWhile(e => Mathf.Abs(Box(e).center.y - Box(items[0]).center.y) < height * 0.5f).Count();
            for (int from = 0; from < items.Count; from += columns)
            {
                var row = items.Skip(from).Take(columns).ToList();
                Same(who + ": tops in the row", row.Select(e => (Name(e), Box(e).yMin)).ToArray());
                Same(who + ": bottoms in the row", row.Select(e => (Name(e), Box(e).yMax)).ToArray());
                Same(who + ": left edges below each other", row.Select((e, i) => (Name(e), Box(e).xMin - Box(items[i]).xMin)).ToArray());
            }
            var gaps = new List<(string, float)>();
            for (int i = 1; i < columns; i++)
            {
                gaps.Add(("before " + Name(items[i]), Box(items[i]).xMin - Box(items[i - 1]).xMax));
            }
            for (int i = columns; i < items.Count; i += columns)
            {
                gaps.Add(("above " + Name(items[i]), Box(items[i]).yMin - Box(items[i - columns]).yMax));
            }
            if (gaps.Count > 0)
            {
                Same(who + ": gaps", gaps.ToArray());
            }
        }

        private void CheckCard(VisualElement card, List<IGrouping<VisualElement, VisualElement>> groups)
        {
            string who = UiScreen.Path(card);
            Same(who + ": left edges in the card", groups.Select(g => (Name(g.First()), g.Min(e => Box(e).xMin))).ToArray());
            // a last tile alone in its row does not reach the other side
            var full = groups.Where(g => g.Count() > 1 || g.First() is not CosmeticTile).ToList();
            if (full.Count > 0)
            {
                Same(who + ": right edges in the card", full.Select(g => (Name(g.First()), g.Max(e => Box(e).xMax))).ToArray());
            }
        }

        private void CheckPlate(VisualElement plate)
        {
            if (plate.resolvedStyle.flexDirection != FlexDirection.Row)
            {
                return;
            }
            var parts = plate.Query().Where(e => e != plate && UiScreen.IsShown(e) && e.resolvedStyle.position == Position.Relative
                && (e.parent == plate || e.parent.ClassListContains("help__part")) && !e.ClassListContains("help__part")).ToList();
            if (parts.Count > 0)
            {
                Same(UiScreen.Path(plate) + ": middle of the plate", parts.Select(e => (Name(e), e.worldBound.center.y)).Append(("plate", plate.worldBound.center.y)).ToArray());
            }
        }
    }
}
