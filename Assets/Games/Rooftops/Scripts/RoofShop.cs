using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace CleanTheFlue.Rooftops
{
    /// <summary>
    /// The upgrades. A button that cannot be used now stays in reach of a controller and says why, so the player can read
    /// what it would take.
    /// </summary>
    public sealed class RoofShop
    {
        private const float RefreshInterval = 0.1f;
        private const string OffClass = "cg-button--off";

        private sealed class Row
        {
            public RoofUpgrade Id;
            public Label Level, Info, Blurb;
            public Button Buy;
        }

        private readonly RooftopsGame game;
        private readonly MenuFocus menu;
        private readonly Label coins;
        private readonly Row[] rows;
        private float untilRefresh;

        public RoofShop(VisualElement screen, VisualTreeAsset rowTemplate, RooftopsGame game)
        {
            this.game = game;
            coins = screen.Q<Label>("shopCoins");
            var list = screen.Q<ScrollView>("upgrades");
            var defs = game.Upgrades.Defs;
            rows = new Row[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var id = defs[i].Id;
                var e = rowTemplate.Instantiate();
                e.Q<Label>("name").text = defs[i].Name;
                var row = rows[i] = new Row
                {
                    Id = id,
                    Level = e.Q<Label>("level"),
                    Info = e.Q<Label>("info"),
                    Blurb = e.Q<Label>("blurb"),
                    Buy = e.Q<Button>("buy")
                };
                row.Buy.name = "buy" + i;
                row.Buy.clicked += () =>
                {
                    game.TryBuyUpgrade(id);
                    Refresh();
                };
                list.Add(e);
            }
            screen.Q<Button>("closeShop").clicked += Close;
            menu = new MenuFocus(screen, ConceptServices.Ensure().PressBack);
        }

        public bool IsOpen => menu.IsOpen;

        public void Open()
        {
            Refresh();
            menu.Open();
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

        private void Refresh()
        {
            untilRefresh = RefreshInterval;
            var upgrades = game.Upgrades;
            coins.text = "$" + game.Economy.Coins;
            foreach (var row in rows)
            {
                var def = upgrades.Def(row.Id);
                bool isMaxed = upgrades.IsMaxed(row.Id), isLocked = upgrades.IsLocked(row.Id);
                int price = upgrades.NextCost(row.Id);
                string now = def.Format(upgrades.Value(row.Id));
                row.Level.text = "Lv " + upgrades.Level(row.Id) + "/" + upgrades.MaxLevel(row.Id);
                row.Info.text = isMaxed ? now : now + "  >  " + def.Format(upgrades.NextValue(row.Id));
                row.Blurb.text = isLocked ? upgrades.MissingText(row.Id) : def.Blurb;
                row.Blurb.EnableInClassList("cg-bad", isLocked);
                row.Blurb.EnableInClassList("cg-dim", !isLocked);
                row.Buy.text = isMaxed ? "MAX" : isLocked ? "LOCKED" : "$" + price;
                row.Buy.EnableInClassList(OffClass, isMaxed || isLocked || game.Economy.Coins < price);
            }
        }
    }
}
