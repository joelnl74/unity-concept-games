using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Everything that can be worn, in the order of the wardrobe.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Cosmetic Catalog", fileName = "CosmeticCatalog")]
    public sealed class CosmeticCatalog : ScriptableObject
    {
        [SerializeField, Tooltip("All items. Add new ones at the end.")]
        private CosmeticDefinition[] items = { };
        [SerializeField, Tooltip("The picture for wearing nothing.")]
        private Texture2D bareIcon;
        [SerializeField, Tooltip("The name for wearing nothing.")]
        private string bareName = "None";
        [SerializeField, Tooltip("Shown below it in the wardrobe.")]
        private string bareText = "Just the fur";

        public IReadOnlyList<CosmeticDefinition> Items => items;
        public Texture2D BareIcon => bareIcon;
        public string BareName => bareName;
        public string BareText => bareText;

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
    }
}
