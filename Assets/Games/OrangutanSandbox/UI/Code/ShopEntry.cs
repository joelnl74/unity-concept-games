namespace OrangutanSandbox
{
    /// <summary>One tile of the shop: something on sale, or something the shop would take.</summary>
    public readonly struct ShopEntry
    {
        public readonly ShopGood Good;
        public readonly ShopWish Wish;
        public readonly int Price;

        public ShopEntry(ShopGood good, int price)
        {
            Good = good;
            Wish = null;
            Price = price;
        }

        public ShopEntry(ShopWish wish)
        {
            Good = null;
            Wish = wish;
            Price = wish.Pays;
        }

        public CosmeticDefinition Outfit => Good?.Outfit;
        public string Title => Good != null ? Good.Title : Wish.Title;
        public UnityEngine.Texture2D Icon => Good != null ? Good.Icon : Wish.Icon;
    }
}
