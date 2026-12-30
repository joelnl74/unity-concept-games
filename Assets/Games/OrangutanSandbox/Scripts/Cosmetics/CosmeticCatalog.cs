using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Everything that can be worn, in the order of the wardrobe, and what every player has from the start.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Cosmetic Catalog", fileName = "CosmeticCatalog")]
    public sealed class CosmeticCatalog : ScriptableObject
    {
        [SerializeField, Tooltip("All items. Add new ones at the end.")]
        private CosmeticDefinition[] items = { };
        [SerializeField, Tooltip("Items from the list above that every player owns and wears from the start, at most one for each place. They are never written into the save as found.")]
        private CosmeticDefinition[] starters = { };
        [SerializeField, Tooltip("The tabs of the wardrobe, in their order.")]
        private CosmeticSlotInfo[] slots = { };
        [SerializeField, Tooltip("The picture for wearing nothing, for a place without one of its own.")]
        private Texture2D bareIcon;
        [SerializeField, Tooltip("The name for wearing nothing.")]
        private string bareName = "None";
        [SerializeField, Tooltip("Shown below it in the wardrobe, for a place without a text of its own.")]
        private string bareText = "Just the fur";

        public IReadOnlyList<CosmeticDefinition> Items => items;
        public IReadOnlyList<CosmeticDefinition> Starters => starters;
        public IReadOnlyList<CosmeticSlotInfo> Slots => slots;
        public string BareName => bareName;

        /// <summary>Null for an ID this version of the game does not know.</summary>
        public CosmeticDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            foreach (CosmeticDefinition item in items)
            {
                if (item != null && item.Id == id)
                {
                    return item;
                }
            }
            return null;
        }

        public bool IsStarter(CosmeticDefinition item) => item != null && Array.IndexOf(starters, item) >= 0;

        /// <summary>What is worn there before the player chose anything. Null for nothing.</summary>
        public CosmeticDefinition StarterAt(CosmeticSlot slot)
        {
            foreach (CosmeticDefinition item in starters)
            {
                if (item != null && item.Slot == slot)
                {
                    return item;
                }
            }
            return null;
        }

        public Texture2D BareIconOf(CosmeticSlot slot)
        {
            CosmeticSlotInfo info = InfoOf(slot);
            return info != null && info.BareIcon != null ? info.BareIcon : bareIcon;
        }

        public string BareTextOf(CosmeticSlot slot)
        {
            CosmeticSlotInfo info = InfoOf(slot);
            return info != null && !string.IsNullOrEmpty(info.BareText) ? info.BareText : bareText;
        }

        private CosmeticSlotInfo InfoOf(CosmeticSlot slot)
        {
            foreach (CosmeticSlotInfo info in slots)
            {
                if (info.Slot == slot)
                {
                    return info;
                }
            }
            return null;
        }
    }
}
