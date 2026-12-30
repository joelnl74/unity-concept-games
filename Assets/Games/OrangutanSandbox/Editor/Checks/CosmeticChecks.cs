using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>Things to find and wear: IDs that go into saves are filled in and unique, and whatever lies in the town can be kept.</summary>
    public static class CosmeticChecks
    {
        /// <summary>The catalog and every definition in the configs folder.</summary>
        public static void CheckAssets(List<ScriptableObject> configs, List<Finding> found)
        {
            List<CosmeticDefinition> items = configs.OfType<CosmeticDefinition>().ToList();
            foreach (CosmeticDefinition item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id))
                {
                    found.Add(Finding.On(item, nameof(CosmeticDefinition), FindingSeverity.Error, "Id", "it has no ID, so it cannot be saved.", "give it one such as head.harbor_cap."));
                }
                if (item.WearablePrefab != null && item.WearablePrefab.GetComponentInChildren<Collider>(true) != null)
                {
                    found.Add(Finding.On(item, nameof(CosmeticDefinition), FindingSeverity.Error, "Wearable Prefab", "it has a collider, which would push the orangutan around.", "remove the collider from the prefab."));
                }
            }
            foreach (IGrouping<string, CosmeticDefinition> same in items.GroupBy(i => i.Id).Where(g => g.Count() > 1))
            {
                found.Add(Finding.On(same.Last(), nameof(CosmeticDefinition), FindingSeverity.Error, "Id", "\"" + same.Key + "\" is used by " + same.Count() + " items.", "give the newer one another ID."));
            }
            foreach (CosmeticCatalog catalog in configs.OfType<CosmeticCatalog>())
            {
                foreach (CosmeticDefinition item in items.Where(i => !catalog.Items.Contains(i)))
                {
                    found.Add(Finding.On(item, nameof(CosmeticDefinition), FindingSeverity.Warning, "", "it is not in " + catalog.name + ", so nobody can wear it.", "add it at the end of the list there."));
                }
            }
        }

        /// <summary>The places in the open scenes.</summary>
        public static void CheckPlaces(List<Finding> found)
        {
            CosmeticPickup[] places = Object.FindObjectsByType<CosmeticPickup>(FindObjectsInactive.Include);
            foreach (IGrouping<string, CosmeticPickup> same in places.GroupBy(p => p.PlacementId).Where(g => g.Count() > 1 || string.IsNullOrWhiteSpace(g.Key)))
            {
                foreach (CosmeticPickup place in same.Skip(string.IsNullOrWhiteSpace(same.Key) ? 0 : 1))
                {
                    found.Add(Finding.On(place, FindingSeverity.Error, "Placement Id", "\"" + same.Key + "\" does not name one place.", "give every place an ID of its own, such as marina.shed.crate_02."));
                }
            }
        }
    }
}
