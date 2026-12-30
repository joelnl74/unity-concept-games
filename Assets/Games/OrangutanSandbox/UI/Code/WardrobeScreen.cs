using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The wardrobe: a tab for each place on the body, and there nothing and everything that is owned, two in a row. Moving to
    /// a tile shows it on the orangutan, Equip keeps it. Only what was confirmed is saved, so going back always ends with what
    /// was worn before.
    /// </summary>
    public sealed class WardrobeScreen
    {
        private const int Columns = 2, RowsInView = 2;
        private const string EquipText = "Equip", TakeOffText = "Take off", WornText = "Equipped", AgainText = "Try again";
        private const string Saved = "Saved", NotSaved = "That could not be saved. Nothing was changed.";

        private readonly PlayerCosmetics cosmetics;
        private const string TabOn = "wear__tab--on";
        private const string CountText = "{0} of {1} found";

        private readonly List<CosmeticTile> tiles = new();
        private readonly List<Button> tabs = new();
        private readonly VisualElement grid;
        private readonly ScrollView scroll;
        private readonly Label count;
        private readonly Label source;
        private readonly Label status;
        private readonly Button equip;
        private readonly Button back;
        private CosmeticSlot slot;
        private int chosen, page;

        public WardrobeScreen(VisualElement root, PlayerCosmetics cosmetics, Action close)
        {
            this.cosmetics = cosmetics;
            grid = root.Q("wardrobeTiles");
            scroll = root.Q<ScrollView>("wardrobeScroll");
            source = root.Q<Label>("wardrobeSource");
            status = root.Q<Label>("wardrobeStatus");
            equip = root.Q<Button>("wardrobeEquip");
            back = root.Q<Button>("wardrobeBack");
            count = root.Q<Label>("wardrobeCount");
            MakeTabs(root.Q("wardrobeTabs"));
            equip.clicked += Confirm;
            back.clicked += close;
        }

        /// <summary>The tile that is shown on the orangutan. The focus starts here.</summary>
        public CosmeticTile Chosen => tiles[chosen];

        public string Status => status.text;
        public CosmeticSlot Slot => slot;

        /// <summary>Starts with what was found last, once, and otherwise with what is worn.</summary>
        public void Open()
        {
            CosmeticDefinition newest = cosmetics.Newest;
            cosmetics.SeenNewest();
            for (int i = 0; newest != null && i < tabs.Count; i++)
            {
                if (cosmetics.Catalog.Slots[i].Slot == newest.Slot)
                {
                    page = i;
                }
            }
            ShowPage(newest);
        }

        /// <summary>The next or previous place on the body. What was only tried on goes back. Returns where the focus goes.</summary>
        public VisualElement Turn(int direction)
        {
            page = (page + direction + tabs.Count) % tabs.Count;
            ShowPage(null);
            return Chosen;
        }

        /// <summary>Shows what is worn and saved, whatever was tried on.</summary>
        public void Close() => cosmetics.EndPreview();

        /// <summary>Where the focus goes from here. Going to a tile chooses it; the mouse only chooses with a click.</summary>
        public VisualElement Move(NavigationMoveEvent.Direction direction, VisualElement focused)
        {
            if (direction == NavigationMoveEvent.Direction.Next || direction == NavigationMoveEvent.Direction.Previous)
            {
                return Turn(direction == NavigationMoveEvent.Direction.Next ? 1 : -1);
            }
            int at = focused is CosmeticTile tile ? tiles.IndexOf(tile) : -1;
            bool isForward = direction == NavigationMoveEvent.Direction.Right;
            bool isSideways = isForward || direction == NavigationMoveEvent.Direction.Left;
            if (focused is Button tab && tabs.Contains(tab))
            {
                if (isSideways)
                {
                    Turn(isForward ? 1 : -1);
                    return tabs[page];
                }
                return direction == NavigationMoveEvent.Direction.Down ? Chosen : equip;
            }
            if (at < 0)
            {
                if (isSideways)
                {
                    return focused == equip ? back : equip;
                }
                return direction == NavigationMoveEvent.Direction.Down ? tabs[page] : Chosen;
            }
            int next = at + (isSideways ? 1 : Columns) * (isForward || direction == NavigationMoveEvent.Direction.Down ? 1 : -1);
            if (!isSideways && next >= tiles.Count && at / Columns < (tiles.Count - 1) / Columns)
            {
                next = tiles.Count - 1;     // the last row is not full
            }
            if (next < 0 || next >= tiles.Count)
            {
                return isSideways ? focused : next < 0 ? tabs[page] : equip;
            }
            Choose(next);
            return tiles[next];
        }

        private void MakeTabs(VisualElement row)
        {
            row.Clear();
            for (int i = 0; i < cosmetics.Catalog.Slots.Count; i++)
            {
                int index = i;
                Button tab = new() { name = "wardrobeTab" + i, text = cosmetics.Catalog.Slots[i].Title };
                tab.AddToClassList("menu-item");
                tab.AddToClassList("tab");
                tab.AddToClassList("wear__tab");
                tab.clicked += () =>
                {
                    page = index;
                    ShowPage(null);
                };
                tabs.Add(tab);
                row.Add(tab);
            }
        }

        /// <summary>Starts with this item, or with what is worn there.</summary>
        private void ShowPage(CosmeticDefinition first)
        {
            cosmetics.EndPreview();
            slot = cosmetics.Catalog.Slots[page].Slot;
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].EnableInClassList(TabOn, i == page);
            }
            Fill();
            cosmetics.View.Open(slot);
            CosmeticDefinition start = first != null && first.Slot == slot ? first : cosmetics.Worn(slot);
            Choose(tiles.FindIndex(tile => tile.Item == start));
        }

        private void Fill()
        {
            int all = 0;
            foreach (CosmeticDefinition item in cosmetics.Catalog.Items)
            {
                all += item != null && item.Slot == slot ? 1 : 0;
            }
            int last = cosmetics.Owned.Count + 1;
            tiles.Clear();
            grid.Clear();
            for (int i = 0; i < last; i++)
            {
                CosmeticDefinition item = i == 0 ? null : cosmetics.Owned[i - 1];
                if (item != null && item.Slot != slot)
                {
                    continue;
                }
                CosmeticTile tile = new() { name = "tile" + tiles.Count };
                if (item == null)
                {
                    tile.Fill(null, cosmetics.Catalog.BareName, cosmetics.Catalog.BareIconOf(slot));
                }
                else
                {
                    tile.Fill(item, item.DisplayName, item.Icon);
                }
                tile.Clicked += clicked => Choose(tiles.IndexOf(clicked));
                tile.Submitted += submitted =>
                {
                    Choose(tiles.IndexOf(submitted));
                    Confirm();
                };
                tiles.Add(tile);
                grid.Add(tile);
            }
            count.text = string.Format(CountText, tiles.Count - 1, all);
            scroll.verticalScrollerVisibility = tiles.Count > Columns * RowsInView ? ScrollerVisibility.Auto : ScrollerVisibility.Hidden;
        }

        private void Choose(int index)
        {
            chosen = index < 0 ? 0 : index;
            cosmetics.Preview(slot, Chosen.Item);
            status.text = "";
            source.text = Chosen.Item != null ? Chosen.Item.SourceText : cosmetics.Catalog.BareTextOf(slot);
            scroll.ScrollTo(Chosen);
            Refresh();
        }

        private void Refresh()
        {
            CosmeticDefinition worn = cosmetics.Worn(slot);
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].Mark(i == chosen, tiles[i].Item == worn);
            }
            equip.text = Chosen.Item == worn ? WornText : Chosen.Item != null ? EquipText : TakeOffText;
        }

        private void Confirm()
        {
            if (Chosen.Item == cosmetics.Worn(slot))
            {
                return;
            }
            bool isSaved = cosmetics.Wear(slot, Chosen.Item);
            Refresh();
            status.text = isSaved ? Saved : NotSaved;
            if (!isSaved)
            {
                equip.text = AgainText;
            }
        }
    }
}
