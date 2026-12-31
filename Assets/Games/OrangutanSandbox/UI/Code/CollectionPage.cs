using System.Collections.Generic;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>What was found, bought, built and achieved, and how much there still is. What is missing shows its outline.</summary>
    public sealed class CollectionPage : BackpackPage
    {
        private const string TabOn = "wear__tab--on";

        private readonly SandboxGame game;
        private readonly TileGrid grid;
        private readonly PhotoShelf photos;     // null where nobody takes pictures
        private readonly VisualElement row;
        private readonly Label text;
        private readonly List<Button> tabs = new();
        private List<CollectionGroup> groups = new();
        private int page;
        private bool isPhotoGone;

        public CollectionPage(VisualElement root, SandboxGame game, PhotoShelf photos) : base(root)
        {
            this.game = game;
            this.photos = photos;
            if (photos != null)
            {
                photos.Removed += () => isPhotoGone = true;
            }
            row = root.Q("collectionTabs");
            text = root.Q<Label>("collectionText");
            grid = new TileGrid(root.Q<ScrollView>("collectionScroll"), root.Q("collectionTiles"), "thing");
            grid.Chosen += OnChosen;
        }

        public PhotoShelf Photos => photos;
        public override Button Main => photos != null && photos.IsOpen && Group.Things.Count > 0 ? photos.Delete : null;

        public IReadOnlyList<CollectionGroup> Groups => groups;
        public CollectionGroup Group => groups[page];
        public string Text => text.text;
        public override VisualElement Top => tabs[page];
        public override VisualElement Current => grid.Current;

        public override void Open()
        {
            ReadGroups();
            page = page < groups.Count ? page : 0;
            MakeTabs();
            ShowPage(page);
            game.Cosmetics.View.Open();
        }

        public override void Close() => photos?.Hide();

        public override void Tick()
        {
            if (isPhotoGone)
            {
                isPhotoGone = false;
                int index = grid.Index;
                ReadGroups();
                tabs[page].Q<Label>(className: "pack__sub-count").text = Group.Count;
                ShowPage(page);
                grid.Choose(index);
            }
            if (photos != null && photos.IsOpen)
            {
                photos.Tick(grid);
            }
        }

        public override VisualElement Move(NavigationMoveEvent.Direction direction, VisualElement focused)
        {
            if (focused is CosmeticTile tile)
            {
                VisualElement next = grid.Move(direction, tile);
                return next ?? (direction == NavigationMoveEvent.Direction.Up ? tabs[page] : null);
            }
            if (direction == NavigationMoveEvent.Direction.Up)
            {
                return null;
            }
            if (direction == NavigationMoveEvent.Direction.Down)
            {
                return grid.Current;
            }
            ShowPage((page + (direction == NavigationMoveEvent.Direction.Right ? 1 : -1) + tabs.Count) % tabs.Count);
            return tabs[page];
        }

        private void ReadGroups()
        {
            groups = CollectionBook.Read(game);
            if (photos != null)
            {
                groups.Add(photos.Read());
            }
        }

        private void OnChosen(int index)
        {
            text.text = Group.Things[index].Text;
            if (photos != null && photos.IsOpen)
            {
                photos.Choose(index);
            }
        }

        private void MakeTabs()
        {
            row.Clear();
            tabs.Clear();
            for (int i = 0; i < groups.Count; i++)
            {
                int index = i;
                Button tab = new() { name = "collectionTab" + i };
                tab.AddToClassList("menu-item");
                tab.AddToClassList("tab");
                tab.AddToClassList("wear__tab");
                tab.AddToClassList("pack__sub");
                tab.Add(LabelOf(groups[i].Title, "pack__sub-name"));
                tab.Add(LabelOf(groups[i].Count, "pack__sub-count"));
                tab.clicked += () => ShowPage(index);
                tabs.Add(tab);
                row.Add(tab);
            }
        }

        private static Label LabelOf(string words, string look)
        {
            Label label = new(words) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(look);
            return label;
        }

        private void ShowPage(int index)
        {
            page = index;
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].EnableInClassList(TabOn, i == page);
            }
            grid.Clear();
            foreach (CollectionThing thing in Group.Things)
            {
                CosmeticTile tile = grid.Add();
                tile.Fill(null, thing.Title, thing.Icon);
                tile.Note = thing.Note;
                tile.Figure = thing.Figure;
                tile.IsUnknown = !thing.IsFound && thing.Figure == null;
            }
            if (photos != null && Group.Title == PhotoShelf.Title)
            {
                photos.Show();
                text.text = PhotoShelf.EmptyText;
            }
            else
            {
                photos?.Hide();
            }
            grid.Choose(0);
        }
    }
}
