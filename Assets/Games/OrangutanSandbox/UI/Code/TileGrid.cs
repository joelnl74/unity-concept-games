using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// Tiles two in a row in a list that scrolls. Going to a tile chooses it, and one is always chosen while there are any.
    /// </summary>
    public sealed class TileGrid
    {
        private const int Columns = 2;
        private const float RimHeight = 16f;        // px: outline and margin of the last row; that alone is not worth a bar

        private readonly List<CosmeticTile> tiles = new();
        private readonly ScrollView scroll;
        private readonly VisualElement grid;
        private readonly string prefix;
        private int chosen;

        /// <summary>"prefix" starts the names of the tiles: item0, item1.</summary>
        public TileGrid(ScrollView scroll, VisualElement grid, string prefix)
        {
            this.scroll = scroll;
            this.grid = grid;
            this.prefix = prefix;
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(OnLaidOut);
            scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(OnLaidOut);
        }

        /// <summary>Another tile was chosen: its number.</summary>
        public event Action<int> Chosen;

        public IReadOnlyList<CosmeticTile> Tiles => tiles;
        public int Index => chosen;

        /// <summary>Null when there are none.</summary>
        public CosmeticTile Current => tiles.Count > 0 ? tiles[chosen] : null;

        public void Clear()
        {
            tiles.Clear();
            grid.Clear();
            chosen = 0;
        }

        public CosmeticTile Add()
        {
            CosmeticTile tile = new() { name = prefix + tiles.Count };
            tile.Clicked += Choose;
            tile.Submitted += Choose;
            tiles.Add(tile);
            grid.Add(tile);
            return tile;
        }

        public void Choose(int index)
        {
            chosen = Math.Max(0, Math.Min(index, tiles.Count - 1));
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].IsChosen = i == chosen;
            }
            if (tiles.Count > 0)
            {
                scroll.ScrollTo(tiles[chosen]);
                Chosen?.Invoke(chosen);
            }
        }

        /// <summary>Where the focus goes from this tile. Null when it leaves the grid at the top or the bottom.</summary>
        public VisualElement Move(NavigationMoveEvent.Direction direction, CosmeticTile from)
        {
            int at = tiles.IndexOf(from);
            bool isForward = direction == NavigationMoveEvent.Direction.Right || direction == NavigationMoveEvent.Direction.Down;
            bool isSideways = direction == NavigationMoveEvent.Direction.Right || direction == NavigationMoveEvent.Direction.Left;
            int next = at + (isSideways ? 1 : Columns) * (isForward ? 1 : -1);
            if (!isSideways && next >= tiles.Count && at / Columns < (tiles.Count - 1) / Columns)
            {
                next = tiles.Count - 1;     // the last row is not full
            }
            if (next < 0 || next >= tiles.Count)
            {
                return isSideways ? from : null;
            }
            Choose(next);
            return tiles[next];
        }

        private void Choose(CosmeticTile tile) => Choose(tiles.IndexOf(tile));

        /// <summary>A page that has just opened, or got other text, has its size only now.</summary>
        private void OnLaidOut(GeometryChangedEvent change)
        {
            bool isCut = scroll.contentContainer.layout.height > scroll.contentViewport.layout.height + RimHeight;
            scroll.verticalScrollerVisibility = isCut ? ScrollerVisibility.AlwaysVisible : ScrollerVisibility.Hidden;
            if (Current != null)
            {
                scroll.ScrollTo(Current);
            }
        }
    }
}
