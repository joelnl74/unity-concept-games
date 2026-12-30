using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Something to find, lying at one place in the town. It only knows what it is and how it looks; PlayerCosmetics asks for
    /// it. The crate always stays: only the item on it goes, and only in the window of the player who owns it.
    /// </summary>
    public sealed class CosmeticPickup : MonoBehaviour
    {
        private static readonly List<CosmeticPickup> All = new List<CosmeticPickup>();

        [SerializeField, Tooltip("Names this place, such as marina.shed.crate_01. Every place has its own, and it stays the same for good.")]
        private string placementId = "area.place.crate_01";
        [SerializeField, Tooltip("What lies here.")]
        private CosmeticDefinition item;
        [SerializeField, Tooltip("What disappears once the player owns the item: the item itself and the glint over it.")]
        private GameObject display;
        [SerializeField, Tooltip("Middle of the item. Range, direction and line of sight are measured to it.")]
        private Transform point;

        /// <summary>Every place that is in the town now.</summary>
        public static IReadOnlyList<CosmeticPickup> Placed => All;

        public string PlacementId => placementId;
        public CosmeticDefinition Item => item;
        public Vector3 Point => point.position;
        /// <summary>Still there for the player at this machine.</summary>
        public bool IsShown => display.activeSelf;

        /// <summary>Null when there is no such place.</summary>
        public static CosmeticPickup Find(string placementId)
        {
            foreach (CosmeticPickup pickup in All)
            {
                if (pickup.placementId == placementId)
                {
                    return pickup;
                }
            }
            return null;
        }

        public void Show(bool isThere) => display.SetActive(isThere);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => All.Clear();

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        private void OnDrawGizmosSelected()
        {
            if (point != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(point.position, 0.2f);
            }
        }
    }
}
