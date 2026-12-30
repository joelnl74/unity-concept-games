using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The wardrobe: nothing and everything that is owned, two in a row. Moving to a tile shows it on the orangutan, Equip
    /// keeps it. Only what was confirmed is saved, so going back always ends with what was worn before.
    /// </summary>
    public sealed class WardrobeScreen
    {
        private const int Columns = 2, RowsInView = 2;
        private const string EquipText = "Equip", TakeOffText = "Take off", WornText = "Equipped", AgainText = "Try again";
        private const string Saved = "Saved", NotSaved = "That could not be saved. Nothing was changed.";

        private readonly PlayerCosmetics cosmetics;
        private readonly CosmeticSlot slot = CosmeticSlot.Head;
        private readonly List<CosmeticTile> tiles = new();
        private readonly VisualElement grid;
        private readonly ScrollView scroll;
        private readonly Label source;
        private readonly Label status;
        private readonly Button equip;
        private readonly Button back;
        private int chosen;

        public WardrobeScreen(VisualElement root, PlayerCosmetics cosmetics, Action close)
        {
            this.cosmetics = cosmetics;
            grid = root.Q("wardrobeTiles");
            scroll = root.Q<ScrollView>("wardrobeScroll");
            source = root.Q<Label>("wardrobeSource");
            status = root.Q<Label>("wardrobeStatus");
            equip = root.Q<Button>("wardrobeEquip");
            back = root.Q<Button>("wardrobeBack");
            root.Q<Label>("wardrobeSlot").text = slot.ToString();
            equip.clicked += Confirm;
            back.clicked += close;
        }

        /// <summary>The tile that is shown on the orangutan. The focus starts here.</summary>
        public CosmeticTile Chosen => tiles[chosen];

        public string Status => status.text;

        /// <summary>Starts with what was found last, once, and otherwise with what is worn.</summary>
        public void Open()
        {
            Fill();
            CosmeticDefinition first = cosmetics.Newest != null && cosmetics.Newest.Slot == slot ? cosmetics.Newest : cosmetics.Worn(slot);
            cosmetics.SeenNewest();
            Choose(tiles.FindIndex(tile => tile.Item == first));
        }

        /// <summary>Shows what is worn and saved, whatever was tried on.</summary>
        public void Close() => cosmetics.EndPreview();

        /// <summary>Where the focus goes from here. Going to a tile chooses it; the mouse only chooses with a click.</summary>
        public VisualElement Move(NavigationMoveEvent.Direction direction, VisualElement focused)
        {
            int at = focused is CosmeticTile tile ? tiles.IndexOf(tile) : -1;
            bool isForward = direction == NavigationMoveEvent.Direction.Right || direction == NavigationMoveEvent.Direction.Next;
            bool isSideways = isForward || direction == NavigationMoveEvent.Direction.Left || direction == NavigationMoveEvent.Direction.Previous;
            if (at < 0)
            {
                if (isSideways)
                {
                    return focused == equip ? back : equip;
                }
                return Chosen;
            }
            int next = at + (isSideways ? 1 : Columns) * (isForward || direction == NavigationMoveEvent.Direction.Down ? 1 : -1);
            if (!isSideways && next >= tiles.Count && at / Columns < (tiles.Count - 1) / Columns)
            {
                next = tiles.Count - 1;     // the last row is not full
            }
            if (next < 0 || next >= tiles.Count)
            {
                return isSideways ? focused : equip;
            }
            Choose(next);
            return tiles[next];
        }

        private void Fill()
        {
            int count = cosmetics.Owned.Count + 1;
            tiles.Clear();
            grid.Clear();
            for (int i = 0; i < count; i++)
            {
                CosmeticDefinition item = i == 0 ? null : cosmetics.Owned[i - 1];
                if (item != null && item.Slot != slot)
                {
                    continue;
                }
                CosmeticTile tile = new() { name = "tile" + tiles.Count };
                if (item == null)
                {
                    tile.Fill(null, cosmetics.Catalog.BareName, cosmetics.Catalog.BareIcon);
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
            scroll.verticalScrollerVisibility = tiles.Count > Columns * RowsInView ? ScrollerVisibility.Auto : ScrollerVisibility.Hidden;
        }

        private void Choose(int index)
        {
            chosen = index < 0 ? 0 : index;
            cosmetics.Preview(slot, Chosen.Item);
            status.text = "";
            source.text = Chosen.Item != null ? Chosen.Item.SourceText : cosmetics.Catalog.BareText;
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
