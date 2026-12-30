using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What can be found and worn.</summary>
    public partial class SandboxGame
    {
        [Header("Things to find and wear")]
        [OptionalReference("The comparison scene has nothing to find; the pause menu then has no wardrobe.")]
        [SerializeField] PlayerCosmetics cosmetics;

        public PlayerCosmetics Cosmetics => cosmetics;

        /// <summary>The Interact key comes here first. False when nothing to wear lies in reach.</summary>
        public bool TryCollect(OrangutanController who) => cosmetics != null && cosmetics.TryCollect(who);

        /// <summary>For the prompt. Null when nothing lies in reach.</summary>
        public CosmeticPickup PickupInReach => cosmetics != null ? cosmetics.InReach(ape) : null;
    }
}
