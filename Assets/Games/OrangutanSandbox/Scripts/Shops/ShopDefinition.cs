using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What one shop sells and buys. Only game coins: nothing here has to do with real money.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Shop", fileName = "Shop")]
    public sealed class ShopDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Over the counter.")]
        private string displayName = "Shop";
        [SerializeField, Tooltip("What the shopkeeper says when the orangutan comes to the counter.")]
        private string greeting = "Welcome!";
        [SerializeField, Tooltip("In the order of the counter.")]
        private ShopGood[] goods = { };
        [SerializeField, Tooltip("Loose things the shop takes from the orangutan's hands.")]
        private ShopWish[] wishes = { };
        [SerializeField, Range(0f, 1f), Tooltip("Share of the price that comes back for something to wear that was bought here.")]
        private float resale = 0.5f;

        public string DisplayName => displayName;
        public string Greeting => greeting;
        public IReadOnlyList<ShopGood> Goods => goods;
        public IReadOnlyList<ShopWish> Wishes => wishes;

        public int ResaleOf(ShopGood good) => Mathf.FloorToInt(good.Price * resale);

        public bool Sells(CosmeticDefinition item)
        {
            foreach (ShopGood good in goods)
            {
                if (item != null && good.Outfit == item)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Null when the shop has no use for it.</summary>
        public ShopWish WishFor(PropItem prop)
        {
            foreach (ShopWish wish in wishes)
            {
                if (prop != null && wish.Prop == prop.Definition)
                {
                    return wish;
                }
            }
            return null;
        }
    }
}
