using System.Collections.Generic;

namespace OrangutanSandbox
{
    /// <summary>
    /// Where the things of the player at this machine are: in the hand, and on the tool rack of their own treehouse, also while
    /// they visit somebody else's. Another place for things is another few lines here; the page shows whatever it finds.
    /// </summary>
    public static class BackpackContents
    {
        /// <summary>The place that is not in the save: what is held is put back when the game ends.</summary>
        public const string Hand = "player.hand";

        /// <summary>Asked in every frame while the page is open, so it fills the list it is given.</summary>
        public static void Find(SandboxGame game, List<BackpackEntry> found)
        {
            found.Clear();
            PropItem held = game.Ape.Carried;
            if (held != null)
            {
                found.Add(new BackpackEntry(Hand, held.Definition, held.Drink != null && held.Drink.IsEmpty));
            }
            if (game.Home == null)
            {
                return;
            }
            IReadOnlyList<HomeHook> hooks = game.Home.Hooks;
            for (int i = 0; i < hooks.Count; i++)
            {
                HomeGear gear = GearOn(game.Home, hooks[i]);
                if (gear != null)
                {
                    found.Add(new BackpackEntry(hooks[i].Id, gear.Prop));
                }
            }
        }

        /// <summary>What hangs there in the own save. The same answer as Home Keeper, without memory for the question.</summary>
        private static HomeGear GearOn(TreehouseHome home, HomeHook hook)
        {
            List<PlacedItem> stored = home.Keeper.Save.stored;
            for (int i = stored.Count - 1; i >= 0; i--)
            {
                if (stored[i].place == hook.Id && home.Catalog.FindGear(stored[i].item) is { } gear)
                {
                    return gear;
                }
            }
            return null;
        }
    }
}
