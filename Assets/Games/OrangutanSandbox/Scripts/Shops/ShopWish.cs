using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A kind of loose thing that a shop buys from the orangutan.</summary>
    [Serializable]
    public sealed class ShopWish
    {
        [SerializeField, Tooltip("What it buys.")]
        private PropDefinition prop;
        [SerializeField, Tooltip("What the player reads.")]
        private string title = "Thing";
        [SerializeField, Tooltip("Square picture with a transparent background.")]
        private Texture2D icon;
        [SerializeField, Min(1), Tooltip("Coins. Keep it below the price in any shop that sells the same thing.")]
        private int pays = 2;

        public PropDefinition Prop => prop;
        public string Title => title;
        public Texture2D Icon => icon;
        public int Pays => pays;
    }
}
