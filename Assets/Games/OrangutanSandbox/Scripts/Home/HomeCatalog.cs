using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Everything the treehouse can have in this version of the game. What is not in here is ignored in a save, and kept.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Home Catalog", fileName = "HomeCatalog")]
    public sealed class HomeCatalog : ScriptableObject
    {
        [SerializeField, Tooltip("In the order of the page.")]
        private HomeUpgrade[] upgrades = { };
        [SerializeField, Tooltip("One tab each, in this order.")]
        private HomeSpot[] spots = { };
        [SerializeField, Tooltip("What the tool rack keeps.")]
        private HomeGear[] gear = { };

        public IReadOnlyList<HomeUpgrade> Upgrades => upgrades;
        public IReadOnlyList<HomeSpot> Spots => spots;
        public IReadOnlyList<HomeGear> Gear => gear;

        /// <summary>Null for one this version does not know.</summary>
        public HomeGear FindGear(string id)
        {
            foreach (HomeGear one in gear)
            {
                if (one.Id == id)
                {
                    return one;
                }
            }
            return null;
        }
    }
}
