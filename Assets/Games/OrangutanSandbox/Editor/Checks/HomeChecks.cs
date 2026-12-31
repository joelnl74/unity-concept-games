using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>The treehouse as a home: IDs that go into saves are filled in, unique and short enough to be told in co-op, and everything that can be bought or chosen is placed.</summary>
    public static class HomeChecks
    {
        /// <summary>Longest ID in bytes. HomeLine of the shared game has no room for more.</summary>
        public const int LongestId = 29;

        public static void CheckAssets(List<ScriptableObject> configs, List<Finding> found)
        {
            foreach (HomeCatalog catalog in configs.OfType<HomeCatalog>())
            {
                CheckIds(catalog, "Upgrades", catalog.Upgrades.Where(u => u != null).Select(u => u.Id), found);
                CheckIds(catalog, "Spots", catalog.Spots.Where(s => s != null).Select(s => s.Id), found);
                CheckIds(catalog, "Gear", catalog.Gear.Where(g => g != null).Select(g => g.Id), found);
                foreach (HomeSpot spot in catalog.Spots.Where(s => s != null))
                {
                    CheckIds(spot, "Variants", spot.Variants.Select(v => v.Id), found);
                    if (spot.Variants.Count == 0)
                    {
                        found.Add(Finding.On(spot, nameof(HomeSpot), FindingSeverity.Error, "Variants", "there is nothing to choose.", "add at least one."));
                    }
                }
                foreach (HomeUpgrade upgrade in configs.OfType<HomeUpgrade>().Where(u => !catalog.Upgrades.Contains(u)))
                {
                    found.Add(Finding.On(upgrade, nameof(HomeUpgrade), FindingSeverity.Warning, "", "it is not in " + catalog.name + ", so nobody can build it.", "add it at the end of the list there."));
                }
            }
        }

        /// <summary>The homes in the open scenes.</summary>
        public static void CheckPlaces(List<Finding> found)
        {
            foreach (TreehouseHome home in Object.FindObjectsByType<TreehouseHome>(FindObjectsInactive.Include))
            {
                foreach (HomeUpgrade upgrade in home.Catalog.Upgrades.Where(u => !home.Upgrades.Any(p => p.Upgrade == u && p.Built != null)))
                {
                    found.Add(Finding.On(home, FindingSeverity.Error, "Upgrades", upgrade.DisplayName + " can be bought but is not placed.", "place its model in the prefab and add it to the list."));
                }
                foreach (HomeSpot spot in home.Catalog.Spots.Where(s => !home.Spots.Any(p => p.Spot == s && p.Looks.Count == s.Variants.Count)))
                {
                    found.Add(Finding.On(home, FindingSeverity.Error, "Spots", spot.DisplayName + " does not have one model for each variant.", "place them in the order of the variants."));
                }
                List<Finding> hooks = new List<Finding>();
                CheckIds(home.Catalog, "Hooks", home.Hooks.Select(h => h.Id), hooks);
                found.AddRange(hooks);
            }
        }

        private static void CheckIds(ScriptableObject owner, string field, IEnumerable<string> ids, List<Finding> found)
        {
            foreach (IGrouping<string, string> same in ids.GroupBy(id => id ?? ""))
            {
                if (string.IsNullOrWhiteSpace(same.Key) || same.Count() > 1)
                {
                    found.Add(Finding.On(owner, owner.GetType().Name, FindingSeverity.Error, field, "\"" + same.Key + "\" does not name one thing.", "give every one an ID of its own."));
                }
                else if (Encoding.UTF8.GetByteCount(same.Key) > LongestId)
                {
                    found.Add(Finding.On(owner, owner.GetType().Name, FindingSeverity.Error, field, "\"" + same.Key + "\" is longer than " + LongestId + " letters, too long for co-op.", "use a shorter ID, if no save can have it yet."));
                }
            }
        }
    }
}
