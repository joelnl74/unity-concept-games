using ConceptGames;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>The card for something found, and the backpack. Both leave the orangutan in view beside them.</summary>
    public sealed partial class SandboxMenus
    {
        private const string Clear = "overlay--clear";

        private BackpackScreen backpack;
        private bool isBackpackDirect;      // opened with its own key, so closing it goes back to the game
        private FoundScreen found;

        /// <summary>Null in a scene with nothing to own.</summary>
        public BackpackScreen Backpack => backpack;

        /// <summary>The key of the backpack: opens it from the game or the pause menu, and goes back to where that was.</summary>
        public void ToggleBackpack()
        {
            if (!Bind() || backpack == null)
            {
                return;
            }
            if (Screen == MenuScreen.Backpack)
            {
                Back();
            }
            else if (Screen == MenuScreen.None)
            {
                remembered.Clear();
                isBackpackDirect = true;
                Show(MenuScreen.Backpack);
                if (StopsTime)
                {
                    ConceptRuntime.SetPaused(true);
                }
            }
            else if (Screen == MenuScreen.Pause && !leaving.IsOpen)
            {
                ShowBackpack();
            }
        }

        private void ShowBackpack()
        {
            isBackpackDirect = false;
            Show(MenuScreen.Backpack);
        }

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
            cards[MenuScreen.Backpack] = Find<VisualElement>("backpack");
            Button open = Find<Button>("openBackpack");
            PlayerCosmetics cosmetics = game.Cosmetics;
            open.style.display = cosmetics != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (cosmetics == null)
            {
                return;
            }
            open.clicked += ShowBackpack;
            found = new FoundScreen(cards[MenuScreen.Found], cosmetics, Resume);
            backpack?.Close();       // the one on the page before
            backpack = new BackpackScreen(cards[MenuScreen.Backpack], game, Back);
            backpack.Turned += () => ShowHelp(Screen);
        }

        private void LeaveCosmetics(MenuScreen now, MenuScreen next)
        {
            if (now == next || now != MenuScreen.Found && now != MenuScreen.Backpack && now != MenuScreen.Shop)
            {
                return;
            }
            if (now == MenuScreen.Backpack)
            {
                backpack.Close();
            }
            else if (now == MenuScreen.Shop)
            {
                shop.Close();
            }
            game.Cosmetics.View.Close(next == MenuScreen.None);
        }

        private void EnterCosmetics(MenuScreen next)
        {
            bool isBeside = next == MenuScreen.Found || next == MenuScreen.Backpack || next == MenuScreen.Shop;
            overlay.EnableInClassList(Clear, isBeside);
            if (!isBeside)
            {
                return;
            }
            if (next == MenuScreen.Backpack)
            {
                backpack.Open();
                remembered[next] = backpack.First;
                return;     // its pages open the view for what they show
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
