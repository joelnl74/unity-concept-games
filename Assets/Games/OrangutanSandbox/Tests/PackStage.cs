using System.Linq;
using NUnit.Framework;

namespace OrangutanSandbox.Tests
{
    /// <summary>Puts things where the backpack finds them.</summary>
    public static class PackStage
    {
        /// <summary>So many things hang on the tool rack of the own treehouse. With 0 there is no rack.</summary>
        public static void Rack(SandboxGame game, int count)
        {
            Assert.IsTrue(TestProfiles.IsInUse, "This would change the save of the player");
            game.Cosmetics.Store.Commit(profile =>
            {
                profile.home.stored.Clear();
                profile.home.upgrades.Clear();
                for (int i = 0; i < count; i++)
                {
                    profile.home.Add("home.tool_rack");
                    HomeHook hook = game.Home.Hooks[i];
                    profile.home.stored.Add(new PlacedItem(hook.Id, hook.Gear.Id));
                }
            });
            game.Home.EndPreview();
        }

        /// <summary>One of the town that nobody has.</summary>
        public static PropItem Loose(SandboxGame game, string id) => game.Level.Props.First(p => p.Definition.Id == id && !p.Held && !p.IsShopStock && p.Belonging == null && p.Chain == null);
    }
}
