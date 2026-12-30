using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A door behind which townspeople spend the night. It stands on the ground in front of the door, with the arrow pointing at
    /// it. Several people can use the same one. Move, copy or delete them below Night > Doors; each person takes the nearest.
    /// </summary>
    public sealed class HomeDoor : MonoBehaviour
    {
        private const float DoorHeight = 2f, DoorWidth = 0.9f;

        [Tooltip("This close is close enough, m.")]
        [SerializeField, Min(0.3f)] private float reach = 0.9f;

        public float Reach => reach;
        public Vector3 Spot => transform.position;
        public Vector3 Inwards => transform.forward;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.72f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, reach);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, DoorHeight * 0.5f, reach), new Vector3(DoorWidth, DoorHeight, 0.05f));
            Gizmos.DrawRay(Vector3.up, Vector3.forward * reach);
        }
    }
}
