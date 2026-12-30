using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace CleanTheFlue
{
    /// <summary>
    /// Full-screen talent tree. Three branches - Brushwork, Business, Machinery - with one row of level nodes per upgrade.
    /// Some levels are gated behind levels in other branches. Keys and controller: the row in focus is the chosen one and
    /// submit buys. The mouse chooses with a click, so passing over a row on the way to Buy changes nothing.
    /// </summary>
    public class TalentScreen
    {
        private const float RefreshInterval = 0.1f;

        // rows by place on the screen: one array for each branch, from the top
        private static readonly UpgradeId[][] Branches =
        {
            new[] { UpgradeId.Brush, UpgradeId.Bristles },
            new[] { UpgradeId.Sack, UpgradeId.Merchant },
            new[] { UpgradeId.Rotary }
        };

        private readonly GameBootstrap game;
        private readonly MenuFocus menu;
        private readonly TalentRow[] rows;
        private readonly Label coins, detailName, detailBody, detailNeeds, detailCost;
        private readonly Button buy, close;
        private UpgradeId selected = UpgradeId.Brush;
        private float untilRefresh;

        public TalentScreen(VisualElement screen, GameBootstrap game)
        {
            this.game = game;
            coins = screen.Q<Label>("talentCoins");
            detailName = screen.Q<Label>("detailName");
            detailBody = screen.Q<Label>("detailBody");
            detailNeeds = screen.Q<Label>("detailNeeds");
            detailCost = screen.Q<Label>("detailCost");
            buy = screen.Q<Button>("buy");
            buy.clicked += Buy;
            close = screen.Q<Button>("closeTalents");
            close.clicked += Close;
            rows = new TalentRow[game.Upgrades.Defs.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i] = new TalentRow(screen.Q("talent" + i), game, (UpgradeId)i);
                row.Item.RegisterCallback<ClickEvent>(_ => Select(row.Id));
                row.Item.RegisterCallback<NavigationSubmitEvent>(_ =>
                {
                    Select(row.Id);
                    Buy();
                });
            }
            menu = new MenuFocus(screen, ConceptServices.Ensure().PressBack, Next);
            menu.Moved += OnMoved;
        }

        public bool IsOpen => menu.IsOpen;

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            Refresh();
            menu.Open(rows[(int)selected].Item);
            game.Audio.Play("click", 0.6f);
        }

        public void Close() => menu.Close();

        public void Tick()
        {
            untilRefresh -= Time.unscaledDeltaTime;
            if (IsOpen && untilRefresh <= 0f)
            {
                Refresh();
            }
        }

        private void Buy()
        {
            game.BuyUpgrade(selected);
            Refresh();
        }

        private void OnMoved(VisualElement item)
        {
            foreach (var row in rows)
            {
                if (row.Item == item)
                {
                    Select(row.Id);
                }
            }
        }

        private void Select(UpgradeId id)
        {
            if (selected != id)
            {
                game.Audio.Play("click", 0.5f);
            }
            selected = id;
            Refresh();
        }

        private void Refresh()
        {
            untilRefresh = RefreshInterval;
            var upgrades = game.Upgrades;
            coins.text = "$" + game.Economy.Coins.ToString("N0");
            foreach (var row in rows)
            {
                row.Refresh(row.Id == selected);
            }
            var def = upgrades.Def(selected);
            bool isMaxed = upgrades.IsMaxed(selected);
            int level = upgrades.Level(selected), price = upgrades.NextCost(selected);
            bool canPay = game.Economy.Coins >= price;
            detailName.text = def.Name + "   Lv " + level + " / " + upgrades.MaxLevel(selected);
            detailBody.text = def.Blurb + ".\n" + (isMaxed
                ? "Maxed out: " + def.Format(upgrades.Value(selected))
                : "Now " + def.Format(upgrades.Value(selected)) + "   >   next " + def.Format(upgrades.NextValue(selected)));
            detailNeeds.text = isMaxed ? "" : upgrades.MissingText(selected, level + 1);
            detailCost.text = isMaxed ? "MAX" : "$" + price;
            detailCost.EnableInClassList("cg-dim", isMaxed);
            detailCost.EnableInClassList("cg-bad", !isMaxed && !canPay);
            buy.EnableInClassList("cg-button--off", isMaxed || upgrades.IsLocked(selected) || !canPay);
        }

        private VisualElement Next(VisualElement from, NavigationMoveEvent.Direction direction)
        {
            var chosen = rows[(int)selected].Item;
            if (from == buy || from == close)
            {
                var other = from == buy ? close : buy;
                return direction switch
                {
                    NavigationMoveEvent.Direction.Up => chosen,
                    NavigationMoveEvent.Direction.Down => rows[(int)Branches[0][0]].Item,
                    NavigationMoveEvent.Direction.Left or NavigationMoveEvent.Direction.Right => other,
                    _ => null
                };
            }
            for (int branch = 0; branch < Branches.Length; branch++)
            {
                for (int place = 0; place < Branches[branch].Length; place++)
                {
                    if (rows[(int)Branches[branch][place]].Item == from)
                    {
                        return NextOfRow(branch, place, direction);
                    }
                }
            }
            return null;
        }

        private VisualElement NextOfRow(int branch, int place, NavigationMoveEvent.Direction direction)
        {
            switch (direction)
            {
                case NavigationMoveEvent.Direction.Up:
                    return place > 0 ? rows[(int)Branches[branch][place - 1]].Item : close;
                case NavigationMoveEvent.Direction.Down:
                    return place < Branches[branch].Length - 1 ? rows[(int)Branches[branch][place + 1]].Item : buy;
                case NavigationMoveEvent.Direction.Left:
                case NavigationMoveEvent.Direction.Right:
                    int step = direction == NavigationMoveEvent.Direction.Right ? 1 : Branches.Length - 1;
                    var there = Branches[(branch + step) % Branches.Length];
                    return rows[(int)there[Mathf.Min(place, there.Length - 1)]].Item;
                default:
                    return null;
            }
        }
    }
}
