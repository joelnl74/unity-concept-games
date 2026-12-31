using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The counter of a shop. This object stands on the floor in front of it, where customers stand; its blue axis points to the
    /// shopkeeper.
    /// </summary>
    public sealed class ShopCounter : MonoBehaviour
    {
        private static readonly List<ShopCounter> All = new List<ShopCounter>();
        // over the counter itself, so that the sign belongs to the shopkeeper also when seen from the side
        private const float SignForward = 1f;

        [SerializeField] private ShopDefinition shop;
        [SerializeField, Tooltip("Who stands behind it.")]
        private Shopkeeper keeper;
        [SerializeField, Tooltip("The loose things this shop sells.")]
        private ShopStock[] stock = { };
        [SerializeField, Min(0.5f), Tooltip("To both sides along the counter, metres.")]
        private float halfWidth = 1.6f;
        [SerializeField, Min(0.5f), Tooltip("Back from the counter, metres.")]
        private float depth = 1.5f;
        [SerializeField, Min(0.5f), Tooltip("Height of the sign with the key, metres above this object.")]
        private float signHeight = 1.7f;

        /// <summary>Every counter that is in the town now.</summary>
        public static IReadOnlyList<ShopCounter> Placed => All;

        public ShopDefinition Shop => shop;
        public Shopkeeper Keeper => keeper;
        public Vector3 SignPoint => transform.position + transform.forward * SignForward + Vector3.up * signHeight;

        /// <summary>The counter this orangutan stands at. Null for none.</summary>
        public static ShopCounter At(OrangutanController who)
        {
            if (!who.OnFeet)
            {
                return null;
            }
            for (int i = 0; i < All.Count; i++)     // asked in every frame, so without an enumerator
            {
                if (All[i].Serves(who.transform.position))
                {
                    return All[i];
                }
            }
            return null;
        }

        /// <summary>One that is still on the shelf. Null when it is sold out.</summary>
        public ShopStock StockOf(PropDefinition kind)
        {
            foreach (ShopStock one in stock)
            {
                if (one != null && one.Prop.Definition == kind && one.IsForSale)
                {
                    return one;
                }
            }
            return null;
        }

        private bool Serves(Vector3 at)
        {
            Vector3 local = transform.InverseTransformPoint(at);
            return Mathf.Abs(local.x) < halfWidth && local.z < 0.5f && local.z > -depth && Mathf.Abs(local.y) < 0.8f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => All.Clear();

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.78f, 0.17f);
            Gizmos.DrawWireCube(new Vector3(0f, 0.5f, 0.25f - depth * 0.5f), new Vector3(halfWidth * 2f, 1f, depth + 0.5f));
            Gizmos.DrawRay(Vector3.up * 0.5f, Vector3.forward);
        }
    }
}
