using ConceptGames;
using UnityEngine.UIElements;

namespace CleanTheFlue
{
    /// <summary>One upgrade in the shop at the side of the screen. For the mouse and the number keys; a controller buys in the talents.</summary>
    public sealed class ShopCard
    {
        private const string OffClass = "shop-card--off";

        private readonly GameBootstrap game;
        private readonly UpgradeId id;
        private readonly Button button;
        private readonly Label cost, blurb, info, level;

        public ShopCard(VisualElement root, GameBootstrap game, UpgradeId id)
        {
            this.game = game;
            this.id = id;
            button = root.Q<Button>("buy");
            button.clicked += () => game.BuyUpgrade(id);
            root.Q<KeyHint>("key").Action = "Shortcuts/Buy" + ((int)id + 1);
            root.Q<Label>("name").text = game.Upgrades.Def(id).Name;
            cost = root.Q<Label>("cost");
            blurb = root.Q<Label>("blurb");
            info = root.Q<Label>("info");
            level = root.Q<Label>("level");
        }

        public void Refresh()
        {
            var upgrades = game.Upgrades;
            var def = upgrades.Def(id);
            bool isMaxed = upgrades.IsMaxed(id), isLocked = upgrades.IsLocked(id), isOff = isMaxed || isLocked;
            int price = upgrades.NextCost(id);
            button.EnableInClassList(OffClass, isOff);
            cost.text = isMaxed ? "MAX" : isLocked ? "LOCKED" : "$" + price;
            cost.EnableInClassList("cg-dim", isOff);
            cost.EnableInClassList("cg-bad", !isOff && game.Economy.Coins < price);
            level.text = "Lv " + upgrades.Level(id) + "/" + upgrades.MaxLevel(id);
            blurb.style.display = isLocked ? DisplayStyle.None : DisplayStyle.Flex;
            blurb.text = def.Blurb;
            info.text = isLocked ? upgrades.MissingText(id, upgrades.Level(id) + 1)
                : isMaxed ? def.Format(upgrades.Value(id))
                : def.Format(upgrades.Value(id)) + "  >  " + def.Format(upgrades.NextValue(id));
        }
    }
}
