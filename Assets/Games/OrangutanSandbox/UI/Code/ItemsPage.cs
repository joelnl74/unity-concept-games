using System.Collections.Generic;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>What the player has with them and at home, with one line about what each thing is good for.</summary>
    public sealed class ItemsPage : BackpackPage
    {
        private const string InHand = "In your hand", InHandEmpty = "In your hand, empty", OnRack = "On your tool rack";

        private readonly SandboxGame game;
        private readonly TileGrid grid;
        private readonly Label text, empty;
        private readonly VisualElement scroll;
        private readonly List<BackpackEntry> entries = new(), now = new();

        public ItemsPage(VisualElement root, SandboxGame game) : base(root)
        {
            this.game = game;
            scroll = root.Q("itemsScroll");
            text = root.Q<Label>("itemsText");
            empty = root.Q<Label>("itemsEmpty");
            grid = new TileGrid(root.Q<ScrollView>("itemsScroll"), root.Q("itemsTiles"), "item");
            grid.Chosen += index => text.text = entries[index].Kind.Use;
        }

        public IReadOnlyList<BackpackEntry> Entries => entries;
        public string Text => text.text;
        public override VisualElement Top => grid.Current;
        public override VisualElement Current => grid.Current;

        public override void Open()
        {
            BackpackContents.Find(game, now);
            Fill();
            game.Cosmetics.View.Open();
        }

        /// <summary>In a shared town things come and go while this is open.</summary>
        public override void Tick()
        {
            BackpackContents.Find(game, now);
            bool isSame = now.Count == entries.Count;
            for (int i = 0; isSame && i < now.Count; i++)
            {
                isSame = now[i].Equals(entries[i]);
            }
            if (!isSame)
            {
                Fill();
            }
        }

        public override VisualElement Move(NavigationMoveEvent.Direction direction, VisualElement focused) => grid.Move(direction, (CosmeticTile)focused);

        private void Fill()
        {
            entries.Clear();
            entries.AddRange(now);
            grid.Clear();
            foreach (BackpackEntry entry in entries)
            {
                CosmeticTile tile = grid.Add();
                tile.Fill(null, entry.Kind.DisplayName, entry.Kind.Icon);
                tile.Note = entry.Place != BackpackContents.Hand ? OnRack : entry.IsUsedUp ? InHandEmpty : InHand;
            }
            bool isEmpty = entries.Count == 0;
            scroll.style.display = text.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;
            empty.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;
            grid.Choose(0);
        }
    }
}
