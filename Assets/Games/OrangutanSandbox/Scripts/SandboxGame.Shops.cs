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
        /// <summary>The player of this window paid so many coins for a loose thing and has it in hand.</summary>
        public event Action<PropItem, int> Bought;
        /// <summary>A shop took a loose thing from the player of this window, for so many coins.</summary>
        public event Action<PropItem, int> Sold;

        /// <summary>The counter the orangutan of this window stands at. Null for none.</summary>
        public ShopCounter CounterInReach => HasShops ? ShopCounter.At(ape) : null;

        /// <summary>The Interact key, after things to wear. False when there is no counter here and nothing to do at the treehouse.</summary>
        public bool TryShop(OrangutanController who)
        {
            if (who == ape && wallet != null)
            {
                wallet.KeepLoose();     // shop and treehouse count what is in the save
            }
            if (who != ape || CounterInReach is not { } counter)
            {
                return TryHome(who);
            }
            Menus.ShowShop(counter);
            return true;
        }

        internal void TellBought(PropItem prop, int price) => Bought?.Invoke(prop, price);

        internal void TellSold(PropItem prop, int price) => Sold?.Invoke(prop, price);

        internal void TellGaveBack(Townsperson owner) => GaveBack?.Invoke(owner);
    }
}
