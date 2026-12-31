using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One thing on sale: something to wear, or a loose thing that is put in the hand. Exactly one of the two.</summary>
    [Serializable]
    public sealed class ShopGood
    {
        [SerializeField, Tooltip("Something to wear. Empty for a loose thing.")]
        [OptionalReference("A loose thing has none.")]
        private CosmeticDefinition outfit;
        [SerializeField, Tooltip("A loose thing. The shop needs a Shop Stock of this kind in its room. Empty for something to wear.")]
        [OptionalReference("Something to wear has none.")]
        private PropDefinition prop;
        [SerializeField, Tooltip("What the player reads, for a loose thing.")]
        private string propName = "";
        [SerializeField, Tooltip("Square picture with a transparent background, for a loose thing.")]
        [OptionalReference("Something to wear brings its own.")]
        private Texture2D propIcon;
        [SerializeField, Min(1), Tooltip("Coins.")]
        private int price = 10;

        public CosmeticDefinition Outfit => outfit;
        public PropDefinition Prop => prop;
        public string Title => outfit != null ? outfit.DisplayName : propName;
        public Texture2D Icon => outfit != null ? outfit.Icon : propIcon;
        public int Price => price;
    }
}
