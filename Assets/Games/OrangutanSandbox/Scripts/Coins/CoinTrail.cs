using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A few loose coins that show a way worth climbing. The coins are the children, each placed by hand in the scene, in the order
    /// they are meant to be taken. This only knows where they are; LooseCoins draws them and gives them to the player.
    /// </summary>
    public sealed class CoinTrail : MonoBehaviour
    {
        [SerializeField, Tooltip("Names this trail for tests and maps, such as cafe.awning. Every trail has its own.")]
        private string trailId = "area.place";

        [OptionalReference("Nearly every trail is simply there.")]
        [SerializeField, Tooltip("The coins are only there together with this, such as an arc over a ramp that has to be built first. Usually empty.")]
        private GameObject onlyWith;

        public string TrailId => trailId;
        public bool IsOpen => onlyWith == null || onlyWith.activeInHierarchy;

        /// <summary>Adds the middle of every coin, in order.</summary>
        public void AddPlaces(List<Vector3> places)
        {
            foreach (Transform coin in transform)
            {
                places.Add(coin.position);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            for (int i = 1; i < transform.childCount; i++)
            {
                Gizmos.DrawLine(transform.GetChild(i - 1).position, transform.GetChild(i).position);
            }
        }
    }
}
