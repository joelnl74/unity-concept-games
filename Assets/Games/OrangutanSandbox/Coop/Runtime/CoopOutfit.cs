using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Each window shows what the other player wears. Every player has a wardrobe and a save of their own; only what they have confirmed
    /// is told, never what they are trying on. Sits on the shared orangutan.
    /// </summary>
    public sealed class CoopOutfit : NetworkBehaviour
    {
        private static readonly CosmeticSlot[] Slots = (CosmeticSlot[])Enum.GetValues(typeof(CosmeticSlot));

        [SerializeField, Tooltip("Of this orangutan")]
        private CosmeticWearer wearer;

        private readonly NetworkVariable<Outfit> outfit = new NetworkVariable<Outfit>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private PlayerCosmetics cosmetics;

        public Outfit Outfit => outfit.Value;

        public override void OnNetworkSpawn()
        {
            cosmetics = SandboxGame.Instance.Cosmetics;
            if (cosmetics == null)
            {
                return;
            }
            if (IsOwner)
            {
                // the one it plays with is dressed by PlayerCosmetics itself
                cosmetics.WornChanged += OnWornChanged;
                Tell();
                return;
            }
            outfit.OnValueChanged += OnTold;
            Show(outfit.Value);
        }

        public override void OnNetworkDespawn()
        {
            outfit.OnValueChanged -= OnTold;
            if (cosmetics != null)
            {
                cosmetics.WornChanged -= OnWornChanged;
            }
            cosmetics = null;
        }

        private void OnWornChanged(CosmeticSlot slot, CosmeticDefinition item) => Tell();

        private void Tell()
        {
            var now = new Outfit();
            foreach (var slot in Slots)
            {
                var item = cosmetics.Worn(slot);
                now[slot] = item != null ? new FixedString32Bytes(item.Id) : default;
            }
            outfit.Value = now;
        }

        private void OnTold(Outfit before, Outfit now) => Show(now);

        /// <summary>Until something is known it wears what everybody starts with.</summary>
        public void Show(in Outfit told)
        {
            if (!told.IsKnown)
            {
                return;
            }
            foreach (var slot in Slots)
            {
                wearer.Show(slot, told[slot].IsEmpty ? null : SandboxGame.Instance.Cosmetics.Catalog.Find(told[slot].ToString()));
            }
        }
    }
}
