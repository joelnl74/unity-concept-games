using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Coins and the shops they are spent in.</summary>
    public partial class SandboxGame
    {
        [Header("Shops")]
        [OptionalReference("The comparison scene has no shops to go into, and no coins.")]
        [SerializeField] PlayerWallet wallet;

        public PlayerWallet Wallet => wallet;
        public bool HasShops => wallet != null && cosmetics != null;

        /// <summary>The job is done, just now.</summary>
        public event Action JobFinished;
        /// <summary>The orangutan of this window gave this person their belonging back.</summary>
        public event Action<Townsperson> GaveBack;

        /// <summary>The counter the orangutan of this window stands at. Null for none.</summary>
        public ShopCounter CounterInReach => HasShops ? ShopCounter.At(ape) : null;

        /// <summary>The Interact key, after things to wear. False when there is no counter here.</summary>
        public bool TryShop(OrangutanController who)
        {
            if (who != ape || CounterInReach is not { } counter)
            {
                return false;
            }
            Menus.ShowShop(counter);
            return true;
        }

        internal void TellGaveBack(Townsperson owner) => GaveBack?.Invoke(owner);
    }
}
