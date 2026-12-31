using ConceptGames;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>The card for something found, and the wardrobe. Both leave the orangutan in view beside them.</summary>
    public sealed partial class SandboxMenus
    {
        private const string Clear = "overlay--clear";

        private WardrobeScreen wardrobe;
        private FoundScreen found;

        public WardrobeScreen Wardrobe => wardrobe;

        /// <summary>Something was found and is owned now. Asks whether to wear it.</summary>
        public void ShowFound(CosmeticDefinition item)
        {
            if (!Bind() || IsOpen)
            {
                return;
            }
            remembered.Clear();
            found.Fill(item);
            Show(MenuScreen.Found);
            if (StopsTime)
            {
                ConceptRuntime.SetPaused(true);
            }
        }

        private void BindCosmetics()
        {
            cards[MenuScreen.Found] = Find<VisualElement>("found");
            cards[MenuScreen.Wardrobe] = Find<VisualElement>("wardrobe");
            Button open = Find<Button>("openWardrobe");
            PlayerCosmetics cosmetics = game.Cosmetics;
            open.style.display = cosmetics != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (cosmetics == null)
            {
                return;
            }
            open.clicked += () => Show(MenuScreen.Wardrobe);
            found = new FoundScreen(cards[MenuScreen.Found], cosmetics, Resume);
            wardrobe = new WardrobeScreen(cards[MenuScreen.Wardrobe], cosmetics, () => Show(MenuScreen.Pause));
        }

        private void LeaveCosmetics(MenuScreen now, MenuScreen next)
        {
            if (now == next || now != MenuScreen.Found && now != MenuScreen.Wardrobe && now != MenuScreen.Shop)
            {
                return;
            }
            if (now == MenuScreen.Wardrobe)
            {
                wardrobe.Close();
            }
            else if (now == MenuScreen.Shop)
            {
                shop.Close();
            }
            game.Cosmetics.View.Close(next == MenuScreen.None);
        }

        private void EnterCosmetics(MenuScreen next)
        {
            bool isBeside = next == MenuScreen.Found || next == MenuScreen.Wardrobe || next == MenuScreen.Shop;
            overlay.EnableInClassList(Clear, isBeside);
            if (!isBeside)
            {
                return;
            }
            if (next == MenuScreen.Wardrobe)
            {
                wardrobe.Open();
                remembered[next] = wardrobe.Chosen;
                return;     // the wardrobe opens the view for the place it shows
            }
            if (next == MenuScreen.Shop)
            {
                shop.Open(counter);
                remembered[next] = shop.First;
                return;
            }
            game.Cosmetics.View.Open(found.Item.Slot);
        }
    }
}
