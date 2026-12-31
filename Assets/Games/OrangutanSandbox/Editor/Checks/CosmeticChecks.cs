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
                if (!item.IsBuiltIn && item.WearablePrefab == null && !string.IsNullOrWhiteSpace(item.Id) && item.Icon != null)
                {
                    found.Add(Finding.On(item, nameof(CosmeticDefinition), FindingSeverity.Error, "Wearable Prefab", "it has no model, so putting it on shows nothing.", "set the prefab, or the name of the part if it belongs to the body's own model."));
                }
                if (item.WearablePrefab != null && item.WearablePrefab.GetComponentInChildren<Collider>(true) != null
                    || item.OtherPieces.Any(p => p.Prefab != null && p.Prefab.GetComponentInChildren<Collider>(true) != null))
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
                foreach (CosmeticSlot slot in items.Select(i => i.Slot).Distinct().Where(s => catalog.Items.Any(i => i != null && i.Slot == s) && !catalog.Slots.Any(t => t.Slot == s)))
                {
                    found.Add(Finding.On(catalog, nameof(CosmeticCatalog), FindingSeverity.Error, "Slots", "there is no tab for " + slot + ", so what is worn there cannot be chosen.", "add one to the list."));
                }
                foreach (CosmeticDefinition item in items.Where(i => !catalog.Items.Contains(i)))
                {
                    found.Add(Finding.On(item, nameof(CosmeticDefinition), FindingSeverity.Warning, "", "it is not in " + catalog.name + ", so nobody can wear it.", "add it at the end of the list there."));
                }
            }
        }

        /// <summary>The places in the open scenes. Whatever is in the catalog can be got somewhere: found, earned, or there from the start.</summary>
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
            CosmeticObjective[] objectives = Object.FindObjectsByType<CosmeticObjective>(FindObjectsInactive.Include);
            ShopCounter[] counters = Object.FindObjectsByType<ShopCounter>(FindObjectsInactive.Include);
            foreach (PlayerCosmetics player in Object.FindObjectsByType<PlayerCosmetics>(FindObjectsInactive.Include))
            {
                foreach (CosmeticDefinition item in player.Catalog.Items.Where(i => i != null && !player.Catalog.IsStarter(i)))
                {
                    if (!places.Any(p => p.Item == item) && !objectives.Any(o => o.Item == item) && !counters.Any(c => c.Shop != null && c.Shop.Sells(item)))
                    {
                        found.Add(Finding.On(player, FindingSeverity.Warning, "Catalog", item.DisplayName + " cannot be found, earned or bought anywhere in this scene.", "place a CosmeticPickup or an objective for it, or sell it in a shop."));
                    }
                }
            }
        }
    }
}
