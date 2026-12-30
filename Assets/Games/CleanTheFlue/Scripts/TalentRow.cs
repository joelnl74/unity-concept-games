using ConceptGames;
using UnityEngine.UIElements;

namespace CleanTheFlue
{
    /// <summary>One upgrade in the talent tree: a node for each level, joined by lines.</summary>
    public sealed class TalentRow
    {
        private const int Levels = 3;
        private const string SelectedClass = "talent--selected", Owned = "talent__node--owned", Next = "talent__node--next",
            CanBuy = "talent__node--can", LinkOn = "talent__link--on";

        private readonly GameBootstrap game;
        private readonly VisualElement[] nodes = new VisualElement[Levels];
        private readonly VisualElement[] links = new VisualElement[Levels];
        private readonly Label[] costs = new Label[Levels];

        public TalentRow(VisualElement root, GameBootstrap game, UpgradeId id)
        {
            this.game = game;
            Id = id;
            Item = root.Q("row");
            root.Q<Label>("name").text = game.Upgrades.Def(id).Name;
            for (int i = 0; i < Levels; i++)
            {
                nodes[i] = root.Q("node" + (i + 1));
                links[i] = root.Q("link" + (i + 1));        // none before the first node
                costs[i] = nodes[i].Q<Label>("cost");
            }
        }

        public UpgradeId Id { get; }
        public VisualElement Item { get; }

        public void Refresh(bool isSelected)
        {
            Item.EnableInClassList(SelectedClass, isSelected);
            var upgrades = game.Upgrades;
            int have = upgrades.Level(Id);
            for (int i = 0; i < Levels; i++)
            {
                bool isOwned = i < have, isGated = !upgrades.RequirementsMet(Id, i + 1), isNext = i == have && !isGated;
                int price = upgrades.Def(Id).Costs[i];
                nodes[i].EnableInClassList(Owned, isOwned);
                nodes[i].EnableInClassList(Next, isNext);
                nodes[i].EnableInClassList(CanBuy, isNext && game.Economy.Coins >= price);
                links[i]?.EnableInClassList(LinkOn, isOwned);
                costs[i].text = isOwned ? "owned" : i == have && isGated ? "locked" : "$" + price;
            }
        }
    }
}
