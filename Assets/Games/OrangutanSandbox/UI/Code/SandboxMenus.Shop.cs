using ConceptGames;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>The counter of a shop. Like the wardrobe it leaves the orangutan in view beside it.</summary>
    public sealed partial class SandboxMenus
    {
        private ShopScreen shop;
        private ShopCounter counter;

        public ShopScreen Shop => shop;

        /// <summary>The orangutan wants to be served here.</summary>
        public void ShowShop(ShopCounter at)
        {
            if (!Bind() || IsOpen || shop == null)
            {
                return;
            }
            remembered.Clear();
            counter = at;
            Show(MenuScreen.Shop);
            if (StopsTime)
            {
                ConceptRuntime.SetPaused(true);
            }
        }

        private void BindShop()
        {
            cards[MenuScreen.Shop] = Find<VisualElement>("shop");
            if (game.HasShops)
            {
                shop = new ShopScreen(cards[MenuScreen.Shop], game, Resume);
            }
        }
    }
}
