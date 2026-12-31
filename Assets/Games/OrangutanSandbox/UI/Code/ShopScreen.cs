using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The counter of a shop: a page to buy and a page to sell, two tiles in a row like the wardrobe. Moving to something to
    /// wear shows it on the orangutan. Coins and goods change hands only with the big button, and in one step.
    /// </summary>
    public sealed class ShopScreen
    {
        private const int Columns = 2, RowsInView = 2;
        private const string TabOn = "wear__tab--on";
        private const string NotSaved = "That could not be saved. Nothing was changed.";
        private const string Gone = "Somebody else just took it. You keep your coins.";
        private const string FullHands = "Your hands are full.";

        private readonly SandboxGame game;
        private readonly PlayerCosmetics cosmetics;
        private readonly List<CosmeticTile> tiles = new();
        private readonly List<ShopEntry> entries = new();
        private readonly Label title, greeting, status;
        private readonly CoinPurse coins;
        private readonly VisualElement grid;
        private readonly ScrollView scroll;
        private readonly Button buyTab, sellTab, confirm, leave;
        private ShopCounter counter;
        private int chosen;
        private bool isTrading;
        private PropItem bought;        // while the counter is open

        public ShopScreen(VisualElement root, SandboxGame game, Action close)
        {
            this.game = game;
            cosmetics = game.Cosmetics;
            title = root.Q<Label>("shopTitle");
            greeting = root.Q<Label>("shopGreeting");
            coins = root.Q<CoinPurse>("shopCoins");
            status = root.Q<Label>("shopStatus");
            grid = root.Q("shopTiles");
            scroll = root.Q<ScrollView>("shopScroll");
            buyTab = root.Q<Button>("shopBuy");
            sellTab = root.Q<Button>("shopSell");
            confirm = root.Q<Button>("shopConfirm");
            leave = root.Q<Button>("shopLeave");
            buyTab.clicked += () => ShowPage(false);
            sellTab.clicked += () => ShowPage(true);
            confirm.clicked += Confirm;
            leave.clicked += close;
        }

        public bool IsSelling { get; private set; }
        public string Status => status.text;
        /// <summary>Where the focus starts: what is shown, or the way out when there is nothing to sell.</summary>
        public VisualElement First => tiles.Count > 0 ? tiles[chosen] : leave;

        private Button Tab => IsSelling ? sellTab : buyTab;

        /// <summary>Whoever comes with something the shop wants sees at once what it pays.</summary>
        public void Open(ShopCounter at)
        {
            counter = at;
            bought = null;
            game.Wallet.Changed -= OnCoinsChanged;
            game.Wallet.Changed += OnCoinsChanged;
            title.text = counter.Shop.DisplayName;
            greeting.text = counter.Shop.Greeting;
            coins.Set(game.Wallet.Coins);
            ShowPage(counter.Shop.WishFor(game.Ape.Carried) != null);
        }

        /// <summary>Shows what is worn and saved, whatever was tried on.</summary>
        public void Close()
        {
            game.Wallet.Changed -= OnCoinsChanged;
            cosmetics.EndPreview();
        }

        public VisualElement Turn()
        {
            ShowPage(!IsSelling);
            return First;
        }

        /// <summary>Where the focus goes from here. Going to a tile chooses it; the mouse only chooses with a click.</summary>
        public VisualElement Move(NavigationMoveEvent.Direction direction, VisualElement focused)
        {
            if (direction == NavigationMoveEvent.Direction.Next || direction == NavigationMoveEvent.Direction.Previous)
            {
                return Turn();
            }
            bool isForward = direction == NavigationMoveEvent.Direction.Right;
            bool isSideways = isForward || direction == NavigationMoveEvent.Direction.Left;
            bool isDown = direction == NavigationMoveEvent.Direction.Down;
            int at = focused is CosmeticTile tile ? tiles.IndexOf(tile) : -1;
            if (focused == buyTab || focused == sellTab)
            {
                if (isSideways)
                {
                    ShowPage(!IsSelling);
                    return Tab;
                }
                return isDown ? First : Bottom;
            }
            if (at < 0)
            {
                if (isSideways)
                {
                    return focused == leave ? Bottom : leave;
                }
                return isDown || tiles.Count == 0 ? Tab : First;
            }
            int next = at + (isSideways ? 1 : Columns) * (isForward || isDown ? 1 : -1);
            if (!isSideways && next >= tiles.Count && at / Columns < (tiles.Count - 1) / Columns)
            {
                next = tiles.Count - 1;     // the last row is not full
            }
            if (next < 0 || next >= tiles.Count)
            {
                return isSideways ? focused : next < 0 ? Tab : Bottom;
            }
            Choose(next);
            return tiles[next];
        }

        private VisualElement Bottom => confirm.enabledSelf ? confirm : leave;

        private void ShowPage(bool sells)
        {
            IsSelling = sells;
            buyTab.EnableInClassList(TabOn, !sells);
            sellTab.EnableInClassList(TabOn, sells);
            chosen = 0;
            Fill();
        }

        private void Fill()
        {
            entries.Clear();
            ShopDefinition shop = counter.Shop;
            if (IsSelling && shop.WishFor(game.Ape.Carried) is { } wish)
            {
                entries.Add(new ShopEntry(wish));
            }
            foreach (ShopGood good in shop.Goods)
            {
                if (!IsSelling)
                {
                    entries.Add(new ShopEntry(good, good.Price));
                }
                else if (good.Outfit != null && cosmetics.Owns(good.Outfit))
                {
                    entries.Add(new ShopEntry(good, shop.ResaleOf(good)));
                }
            }
            tiles.Clear();
            grid.Clear();
            foreach (ShopEntry entry in entries)
            {
                CosmeticTile tile = new() { name = "good" + tiles.Count };
                tile.Fill(entry.Outfit, entry.Title, entry.Icon);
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
            Choose(UnityEngine.Mathf.Clamp(chosen, 0, UnityEngine.Mathf.Max(0, tiles.Count - 1)));
        }

        private void Choose(int index)
        {
            chosen = index;
            cosmetics.EndPreview();
            CosmeticDefinition outfit = tiles.Count > 0 ? entries[chosen].Outfit : null;
            if (outfit != null)
            {
                cosmetics.Preview(outfit.Slot, outfit);
            }
            cosmetics.View.Open(outfit != null ? outfit.Slot : CosmeticSlot.Head);
            if (tiles.Count > 0)
            {
                scroll.ScrollTo(tiles[chosen]);
            }
            Refresh(null);
        }

        /// <summary>What the big button would do now, and why it may not.</summary>
        private void Refresh(string news)
        {
            coins.Show(game.Wallet.Coins);
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].Mark(i == chosen, NoteOf(entries[i]));
            }
            if (tiles.Count == 0)
            {
                Offer("Sell", false, news ?? NothingToSell());
                return;
            }
            ShopEntry entry = entries[chosen];
            if (IsSelling)
            {
                Offer("Sell for " + entry.Price, true, news ?? "");
                return;
            }
            if (entry.Outfit != null && cosmetics.Owns(entry.Outfit))
            {
                bool isWorn = cosmetics.Worn(entry.Outfit.Slot) == entry.Outfit;
                Offer(isWorn ? "Wearing" : "Wear it", !isWorn, news ?? "It is yours.");
                return;
            }
            string buy = "Buy for " + entry.Price;
            int missing = entry.Price - game.Wallet.Coins;
            if (entry.Outfit == null && counter.StockOf(entry.Good.Prop) == null)
            {
                Offer("Sold out", false, news ?? "There will be a new one in a while.");
            }
            else if (missing > 0)
            {
                Offer(buy, false, news ?? (missing == 1 ? "You need 1 more coin." : "You need " + missing + " more coins."));
            }
            else if (entry.Outfit == null && game.Ape.Carried != null)
            {
                Offer(buy, false, news ?? FullHands);
            }
            else
            {
                Offer(buy, true, news ?? "");
            }
        }

        private void Offer(string text, bool isPossible, string why)
        {
            confirm.text = text;
            confirm.SetEnabled(isPossible);
            status.text = why;
        }

        private string NoteOf(in ShopEntry entry)
        {
            if (!IsSelling && entry.Outfit != null && cosmetics.Owns(entry.Outfit))
            {
                return cosmetics.Worn(entry.Outfit.Slot) == entry.Outfit ? "Wearing" : "Yours";
            }
            return entry.Price == 1 ? "1 coin" : entry.Price + " coins";
        }

        private string NothingToSell()
        {
            if (game.Ape.Carried != null)
            {
                return "This shop has no use for what you carry.";
            }
            string names = "";
            for (int i = 0; i < counter.Shop.Wishes.Count; i++)
            {
                names += (i == 0 ? "" : i == counter.Shop.Wishes.Count - 1 ? " or " : ", ") + counter.Shop.Wishes[i].Title.ToLowerInvariant();
            }
            return names == "" ? "This shop buys back what it sold you." : "Carry something in to sell it: " + names + ".";
        }

        private void Confirm()
        {
            if (!confirm.enabledSelf || tiles.Count == 0)
            {
                return;
            }
            ShopEntry entry = entries[chosen];
            isTrading = true;
            string news = IsSelling ? Sell(entry) : Buy(entry);
            isTrading = false;
            Fill();
            Refresh(news);
            KeepFocus();
        }

        /// <summary>Coins came or went while the counter is open: a stunt was paid, or the other player was faster and they are back.</summary>
        private void OnCoinsChanged()
        {
            if (isTrading)
            {
                return;
            }
            bool isGone = bought != null && game.Ape.Carried != bought;
            if (isGone)
            {
                bought = null;
            }
            Refresh(isGone ? Gone : null);
            KeepFocus();
        }

        private void KeepFocus()
        {
            // the thing or the button may be gone
            VisualElement focused = confirm.focusController?.focusedElement as VisualElement;
            if (focused == null || focused is CosmeticTile && !tiles.Contains((CosmeticTile)focused) || focused == confirm && !confirm.enabledSelf)
            {
                First.Focus();
            }
        }

        private string Buy(in ShopEntry entry)
        {
            CosmeticDefinition outfit = entry.Outfit;
            if (outfit != null && cosmetics.Owns(outfit))
            {
                return cosmetics.Wear(outfit.Slot, outfit) ? "It suits you." : NotSaved;
            }
            if (outfit != null)
            {
                if (!cosmetics.Buy(outfit, entry.Price))
                {
                    return NotSaved;
                }
                game.Wallet.Tell();
                counter.Keeper.Thank();
                return "Sold! It is in your backpack now.";
            }
            ShopStock stock = counter.StockOf(entry.Good.Prop);
            if (stock == null)
            {
                return Gone;
            }
            if (game.Ape.Carried != null || !game.MayCarry)
            {
                return FullHands;
            }
            if (!game.Wallet.Pay(entry.Price))
            {
                return NotSaved;
            }
            game.Ape.Receive(stock.Prop);
            game.TellBought(stock.Prop, entry.Price);
            if (game.Ape.Carried != stock.Prop)
            {
                return Gone;        // the other player has it already, and the coins are back
            }
            bought = stock.Prop;
            counter.Keeper.Thank();
            return "Sold! It is in your hand.";
        }

        private string Sell(in ShopEntry entry)
        {
            string thanks = "Thank you! " + entry.Price + (entry.Price == 1 ? " coin" : " coins") + " for you.";
            if (entry.Outfit != null)
            {
                if (!cosmetics.Sell(entry.Outfit, entry.Price))
                {
                    return NotSaved;
                }
                game.Wallet.Tell();
                counter.Keeper.Thank();
                return thanks;
            }
            PropItem prop = game.Ape.Carried;
            if (prop == null || !game.Wallet.Add(entry.Price))
            {
                return NotSaved;
            }
            bought = null;
            game.TellSold(prop, entry.Price);
            game.Ape.Forget(prop);
            if (prop.Belonging != null && game.DecidesWorld)
            {
                prop.Belonging.Owner.Consumed(prop.Belonging);     // its owner gets a new one after a while
            }
            else
            {
                prop.SendHome();
            }
            counter.Keeper.Thank();
            return thanks;
        }
    }
}
