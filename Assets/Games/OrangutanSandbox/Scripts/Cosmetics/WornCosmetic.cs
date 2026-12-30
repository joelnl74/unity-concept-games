using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What an orangutan has on in one place.</summary>
    public sealed class WornCosmetic
    {
        public WornCosmetic(CosmeticDefinition item, GameObject visual)
        {
            Item = item;
            Visual = visual.transform;
            Looks = visual.GetComponentsInChildren<Renderer>(true);
        }

        public CosmeticDefinition Item { get; }
        public Transform Visual { get; }
        public Renderer[] Looks { get; }
    }
}
