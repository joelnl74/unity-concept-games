using System.Collections.Generic;
using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The page at the board of the treehouse: a tab with what can be built and one for each spot whose look can be chosen, two
    /// tiles in a row like the wardrobe. Moving to a tile shows it on the real treehouse; only the big button pays or keeps it. It
    /// is part of the home prefab and has its own document, so a scene without a home knows nothing about it.
    /// </summary>
    public sealed class HomePage : MonoBehaviour
    {
        private const int Columns = 2;
        private const float RimHeight = 16f;   // px: outline and margin of the last row
        private const string Item = "menu-item", TabOn = "wear__tab--on";
        private const string BuildTab = "Build", BuiltNote = "Built", InUseNote = "In use", UseText = "Use this", AgainText = "Try again";
        private const string BuiltText = "Built! Go and try it.", ChosenText = "Saved", NotSaved = "That could not be saved. Nothing was changed.";

        [SerializeField] private UIDocument document;
        [SerializeField] private TreehouseHome home;

        private readonly List<CosmeticTile> tiles = new();
        private readonly List<Button> tabs = new();
        private SandboxGame game;
        private IActionLabels labels;
        private VisualElement root, safe, overlay, grid;
        private ScrollView scroll;
        private Label status;
        private CoinPurse coins;
        private Button confirm, leave;
        private int chosen, page, closedFrame = -10;

        public bool IsOpen { get; private set; }
        public string Status => status.text;
        /// <summary>The tile whose thing is shown.</summary>
        public CosmeticTile Chosen => tiles[chosen];

        /// <summary>Null on the tab with what can be built.</summary>
        private HomeSpotPlace Spot => page == 0 ? null : home.Spots[page - 1];
        private HomeVariant Variant => Spot.Spot.Variants[chosen];
        private HomeUpgradePlace Upgrade => home.Upgrades[chosen];

        public void Open(SandboxGame owner)
        {
            game = owner;
            if (IsOpen || !Bind())
            {
                return;
            }
            IsOpen = true;
            overlay.style.display = DisplayStyle.Flex;
            labels = game.Hud.Labels;
            labels.Changed += RefreshKeys;
            game.Options.Changed += ApplyOptions;
            if (game.LocalPlayer != null)
            {
                game.LocalPlayer.PageTurned += OnPageTurned;
            }
            ApplyOptions();
            RefreshKeys();
            if (game.Menus.StopsTime)
            {
                ConceptRuntime.SetPaused(true);
            }
            coins.Set(home.Keeper.Coins);
            ShowPage(0);
            Chosen.Focus();
        }

        /// <summary>Whatever was only looked at is gone again.</summary>
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }
            IsOpen = false;
            closedFrame = Time.frameCount;
            labels.Changed -= RefreshKeys;
            game.Options.Changed -= ApplyOptions;
            if (game.LocalPlayer != null)
            {
                game.LocalPlayer.PageTurned -= OnPageTurned;
            }
            root.focusController?.focusedElement?.Blur();
            overlay.style.display = DisplayStyle.None;
            home.View.Close();
            home.EndPreview();
            if (game.Menus.StopsTime)
            {
                ConceptRuntime.SetPaused(false);
            }
        }

        /// <summary>
        /// The Back key. True when it belonged to this page. Escape can arrive twice, from the input code and as UI Toolkit's
        /// cancel event; the second one must not open the pause menu.
        /// </summary>
        public bool TakeBack()
        {
            bool isMine = IsOpen || Time.frameCount - closedFrame <= 1;
            Close();
            return isMine;
        }

        private void Start() => Bind();

        private void OnDisable() => Close();

        /// <summary>UIDocument makes its tree when it is enabled and again when the UXML changes, so look before each use.</summary>
        private bool Bind()
        {
            VisualElement now = document.rootVisualElement;
            if (now == root)
            {
                return root != null;
            }
            root = now;
            if (root == null)
            {
                return false;
            }
            overlay = Find<VisualElement>("homeOverlay");
            safe = Find<VisualElement>("homeSafe");
            grid = Find<VisualElement>("homeTiles");
            scroll = Find<ScrollView>("homeScroll");
            coins = Find<CoinPurse>("homeCoins");
            status = Find<Label>("homeStatus");
            confirm = Find<Button>("homeConfirm");
            leave = Find<Button>("homeLeave");
            confirm.clicked += Confirm;
            leave.clicked += Close;
            MakeTabs(Find<VisualElement>("homeTabs"));
            overlay.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
            overlay.RegisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            overlay.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            overlay.RegisterCallback<FocusOutEvent>(OnFocusOut);
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(OnTilesLaidOut);
            scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(OnTilesLaidOut);
            overlay.style.display = IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            return true;
        }

        /// <summary>
        /// The bar only shows when a tile is really cut off, as with large text; the rim of a tile alone is not worth one. A page
        /// that has just opened, or got other text, has its size only now, so this also keeps the chosen tile in view.
        /// </summary>
        private void OnTilesLaidOut(GeometryChangedEvent change)
        {
            bool isCut = scroll.contentContainer.layout.height > scroll.contentViewport.layout.height + RimHeight;
            scroll.verticalScrollerVisibility = isCut ? ScrollerVisibility.AlwaysVisible : ScrollerVisibility.Hidden;
            if (IsOpen && tiles.Count > 0 && scroll.contentContainer.Contains(Chosen))
            {
                scroll.ScrollTo(Chosen);
            }
        }

        private T Find<T>(string part) where T : VisualElement
        {
            return root.Q<T>(part) ?? throw new MissingReferenceException("Home.uxml needs a " + typeof(T).Name + " named \"" + part + "\" (UIDocument on " + name + ").");
        }

        private void MakeTabs(VisualElement row)
        {
            row.Clear();
            tabs.Clear();
            for (int i = 0; i <= home.Spots.Count; i++)
            {
                int index = i;
                Button tab = new() { name = "homeTab" + i, text = i == 0 ? BuildTab : home.Spots[i - 1].Spot.DisplayName };
                tab.AddToClassList(Item);
                tab.AddToClassList("tab");
                tab.AddToClassList("wear__tab");
                tab.clicked += () => ShowPage(index);
                tabs.Add(tab);
                row.Add(tab);
            }
        }

        private void ShowPage(int next)
        {
            page = next;
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].EnableInClassList(TabOn, i == page);
            }
            tiles.Clear();
            grid.Clear();
            int start = 0;
            if (Spot == null)
            {
                foreach (HomeUpgradePlace place in home.Upgrades)
                {
                    AddTile(place.Upgrade.DisplayName, place.Upgrade.Icon);
                }
            }
            else
            {
                foreach (HomeVariant variant in Spot.Spot.Variants)
                {
                    AddTile(variant.DisplayName, variant.Icon);
                }
                start = Spot.Spot.IndexOf(HomeKeeper.VariantOf(home.Shown, Spot.Spot).Id);
            }
            Choose(start);
        }

        private void AddTile(string title, Texture2D icon)
        {
            CosmeticTile tile = new() { name = "homeTile" + tiles.Count };
            tile.Fill(null, title, icon);
            tile.Clicked += clicked => Choose(tiles.IndexOf(clicked));
            tile.Submitted += submitted =>
            {
                Choose(tiles.IndexOf(submitted));
                Confirm();
            };
            tiles.Add(tile);
            grid.Add(tile);
        }

        private void Choose(int index)
        {
            chosen = index;
            home.EndPreview();
            if (Spot == null)
            {
                home.Preview(Upgrade);
                home.View.Show(game, Upgrade.View);
            }
            else
            {
                home.Preview(Spot, Variant);
                home.View.Show(game, Spot.View);
            }
            scroll.ScrollTo(Chosen);
            Refresh(null);
        }

        /// <summary>What the big button would do now, and why it may not.</summary>
        private void Refresh(string news)
        {
            coins.Show(home.Keeper.Coins);
            HomeSave save = home.Shown;
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].Mark(i == chosen, Spot == null ? NoteOf(home.Upgrades[i].Upgrade, save)
                    : HomeKeeper.VariantOf(save, Spot.Spot) == Spot.Spot.Variants[i] ? InUseNote : "");
            }
            if (Spot != null)
            {
                bool isInUse = HomeKeeper.VariantOf(save, Spot.Spot) == Variant;
                Offer(isInUse ? InUseNote : UseText, !isInUse, news ?? Spot.Spot.Text);
                return;
            }
            HomeUpgrade upgrade = Upgrade.Upgrade;
            int missing = upgrade.Price - home.Keeper.Coins;
            if (save.Has(upgrade.Id))
            {
                Offer(BuiltNote, false, news ?? upgrade.Text);
            }
            else if (missing > 0)
            {
                Offer("Build for " + upgrade.Price, false, news ?? upgrade.Text + (missing == 1 ? " You need 1 more coin." : " You need " + missing + " more coins."));
            }
            else
            {
                Offer("Build for " + upgrade.Price, true, news ?? upgrade.Text);
            }
        }

        private static string NoteOf(HomeUpgrade upgrade, HomeSave save) => save.Has(upgrade.Id) ? BuiltNote : upgrade.Price == 1 ? "1 coin" : upgrade.Price + " coins";

        private void Offer(string text, bool isPossible, string why)
        {
            confirm.text = text;
            confirm.SetEnabled(isPossible);
            status.text = why;
        }

        private void Confirm()
        {
            if (!confirm.enabledSelf)
            {
                return;
            }
            bool isBuilding = Spot == null;
            HomeResult result = isBuilding ? home.Buy(Upgrade.Upgrade) : home.Choose(Spot.Spot, Variant);
            Choose(chosen);
            Refresh(result == HomeResult.Done ? isBuilding ? BuiltText : ChosenText : result == HomeResult.NotSaved ? NotSaved : null);
            if (result == HomeResult.NotSaved)
            {
                confirm.text = AgainText;
            }
            if (!confirm.enabledSelf && root.focusController?.focusedElement == confirm)
            {
                Chosen.Focus();     // a button that is off cannot keep the focus
            }
        }

        // ------------------------------------------------------------------ moving about
        private VisualElement Bottom => confirm.enabledSelf ? confirm : leave;

        private VisualElement Turn(int direction)
        {
            ShowPage((page + direction + tabs.Count) % tabs.Count);
            return Chosen;
        }

        private void OnPageTurned(int direction) => Turn(direction).Focus();

        private void OnMove(NavigationMoveEvent e)
        {
            e.StopPropagation();
            root.focusController.IgnoreEvent(e);
            Next(e.direction, root.focusController.focusedElement as VisualElement).Focus();
        }

        /// <summary>Where the focus goes from here. Going to a tile chooses it; the mouse only chooses with a click.</summary>
        private VisualElement Next(NavigationMoveEvent.Direction direction, VisualElement focused)
        {
            if (direction == NavigationMoveEvent.Direction.Next || direction == NavigationMoveEvent.Direction.Previous)
            {
                return Turn(direction == NavigationMoveEvent.Direction.Next ? 1 : -1);
            }
            bool isForward = direction == NavigationMoveEvent.Direction.Right;
            bool isSideways = isForward || direction == NavigationMoveEvent.Direction.Left;
            bool isDown = direction == NavigationMoveEvent.Direction.Down;
            if (focused is Button tab && tabs.Contains(tab))
            {
                if (isSideways)
                {
                    Turn(isForward ? 1 : -1);
                    return tabs[page];
                }
                return isDown ? Chosen : Bottom;
            }
            int at = focused is CosmeticTile tile ? tiles.IndexOf(tile) : -1;
            if (at < 0)
            {
                if (isSideways)
                {
                    return focused == leave ? Bottom : leave;
                }
                return isDown ? tabs[page] : Chosen;
            }
            int next = at + (isSideways ? 1 : Columns) * (isForward || isDown ? 1 : -1);
            if (!isSideways && next >= tiles.Count && at / Columns < (tiles.Count - 1) / Columns)
            {
                next = tiles.Count - 1;     // the last row is not full
            }
            if (next < 0 || next >= tiles.Count)
            {
                return isSideways ? focused : next < 0 ? tabs[page] : Bottom;
            }
            Choose(next);
            return tiles[next];
        }

        private void OnCancel(NavigationCancelEvent e)
        {
            e.StopPropagation();
            TakeBack();
        }

        /// <summary>The mouse moves the same focus as the keys, so only one thing is ever marked.</summary>
        private void OnPointerMove(PointerMoveEvent e)
        {
            if (e.deltaPosition.sqrMagnitude <= 0f)
            {
                return;
            }
            VisualElement over = e.target as VisualElement;
            while (over != null && over != overlay && !over.ClassListContains(Item))
            {
                over = over.parent;
            }
            if (over != null && over != overlay && root.focusController.focusedElement != over)
            {
                over.Focus();
            }
        }

        /// <summary>A click next to a button must not leave a controller without a focus.</summary>
        private void OnFocusOut(FocusOutEvent e)
        {
            if (!IsOpen || e.relatedTarget != null)
            {
                return;
            }
            overlay.schedule.Execute(() =>
            {
                if (IsOpen && root.focusController != null && root.focusController.focusedElement == null)
                {
                    Chosen.Focus();
                }
            });
        }

        private void ApplyOptions() => game.Options.ApplyTo(root, safe);

        private void RefreshKeys() => root.Query<KeyChip>().ForEach(chip => chip.Refresh(labels));
    }
}
