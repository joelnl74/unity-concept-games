using System;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The backpack: everything that belongs to the player at this machine in one window. The coins stand on top of every
    /// page. It opens with what was found last, once, and otherwise where it was closed.
    /// </summary>
    public sealed class BackpackScreen
    {
        private const string TabOn = "wear__tab--on", Alone = "pack__foot--alone";

        private readonly SandboxGame game;
        private readonly BackpackPage[] pages;      // in the order of BackpackTab
        private readonly Button[] tabs;
        private readonly CoinPurse coins;
        private readonly VisualElement foot;
        private readonly Button back;
        private bool isOpen;
        private Button main;        // of the page that is shown now

        public BackpackScreen(VisualElement root, SandboxGame game, Action close)
        {
            this.game = game;
            foot = root.Q("packFoot");
            back = root.Q<Button>("packBack");
            back.clicked += close;
            coins = root.Q<CoinPurse>("packCoins");
            coins.style.display = game.Wallet != null ? DisplayStyle.Flex : DisplayStyle.None;
            Wardrobe = new WardrobeScreen(root.Q("clothesPage"), root.Q<Button>("wardrobeEquip"), game.Cosmetics);
            Items = new ItemsPage(root.Q("itemsPage"), game);
            Collection = new CollectionPage(root.Q("collectionPage"), game, game.Photos != null ? new PhotoShelf(root, game.Photos.Album) : null);
            pages = new BackpackPage[] { Items, Wardrobe, Collection };
            tabs = new[] { root.Q<Button>("packItems"), root.Q<Button>("packClothes"), root.Q<Button>("packCollection") };
            for (int i = 0; i < tabs.Length; i++)
            {
                BackpackTab tab = (BackpackTab)i;
                tabs[i].clicked += () => Turn(tab);
            }
        }

        /// <summary>Another page is shown.</summary>
        public event Action Turned;

        public BackpackTab Tab { get; private set; }
        /// <summary>Whether the page has something to confirm. The others only show things.</summary>
        public bool CanSelect => Page.Main != null;
        public ItemsPage Items { get; }
        public WardrobeScreen Wardrobe { get; }
        public CollectionPage Collection { get; }

        /// <summary>Where the focus starts.</summary>
        public VisualElement First => Page.Current ?? back;

        private BackpackPage Page => pages[(int)Tab];
        private VisualElement TabButton => tabs[(int)Tab];
        private VisualElement Bottom => Page.Main ?? back;

        public void Open()
        {
            isOpen = true;
            if (game.Wallet != null)
            {
                game.Wallet.Changed -= OnCoinsChanged;
                game.Wallet.Changed += OnCoinsChanged;
                coins.Set(game.Wallet.Coins);
            }
            Turn(game.Cosmetics.Newest != null ? BackpackTab.Clothes : Tab);
        }

        /// <summary>Whatever was only tried on is gone again.</summary>
        public void Close()
        {
            if (!isOpen)
            {
                return;
            }
            isOpen = false;
            Page.Close();
            if (game.Wallet != null)
            {
                game.Wallet.Changed -= OnCoinsChanged;
            }
        }

        public void Tick()
        {
            if (!isOpen)
            {
                return;
            }
            VisualElement before = Page.Current;
            Page.Tick();
            if (Page.Current != before)      // what had the focus may be gone
            {
                First.Focus();
            }
            if (Page.Main != main)
            {
                ShowFoot();
                Turned?.Invoke();
            }
        }

        private void ShowFoot()
        {
            main = Page.Main;
            foot.EnableInClassList(Alone, main == null);
        }

        public void Turn(BackpackTab tab)
        {
            Page.Close();
            Tab = tab;
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Root.style.display = i == (int)tab ? DisplayStyle.Flex : DisplayStyle.None;
                tabs[i].EnableInClassList(TabOn, i == (int)tab);
                if (pages[i].Main != null)
                {
                    pages[i].Main.style.display = i == (int)tab ? DisplayStyle.Flex : DisplayStyle.None;
                }
            }
            Page.Open();
            ShowFoot();
            Turned?.Invoke();
        }

        /// <summary>The next or previous page. Returns where the focus goes.</summary>
        public VisualElement Turn(int direction)
        {
            Turn((BackpackTab)(((int)Tab + direction + pages.Length) % pages.Length));
            return First;
        }

        /// <summary>Where the focus goes from here. Going to a tile chooses it; the mouse only chooses with a click.</summary>
        public VisualElement Move(NavigationMoveEvent.Direction direction, VisualElement focused)
        {
            if (direction == NavigationMoveEvent.Direction.Next || direction == NavigationMoveEvent.Direction.Previous)
            {
                return Turn(direction == NavigationMoveEvent.Direction.Next ? 1 : -1);
            }
            bool isForward = direction == NavigationMoveEvent.Direction.Right;
            bool isSideways = isForward || direction == NavigationMoveEvent.Direction.Left;
            bool isDown = direction == NavigationMoveEvent.Direction.Down;
            if (focused is Button && Array.IndexOf(tabs, focused) >= 0)
            {
                if (isSideways)
                {
                    Turn(isForward ? 1 : -1);
                    return TabButton;
                }
                return isDown ? Page.Top ?? Bottom : Bottom;
            }
            if (focused == back || focused != null && focused == Page.Main)
            {
                if (isSideways)
                {
                    return focused == back ? Bottom : back;
                }
                return isDown ? TabButton : Page.Current ?? TabButton;
            }
            if (focused == null || !Page.Root.Contains(focused))
            {
                return First;
            }
            return Page.Move(direction, focused) ?? (isDown ? Bottom : TabButton);
        }

        private void OnCoinsChanged() => coins.Show(game.Wallet.Coins, game.Wallet.Reason);
    }
}
