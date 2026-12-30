using UnityEngine;

namespace OrangutanSandbox
{
    public enum GripKind
    {
        Bar,
        [InspectorName("Ledge (leads up to a roof)")] Ledge,
        [InspectorName("Lamp post (not from the cart)")] LampPost,
        [InspectorName("Branch (leaves instead of dust)")] Branch,
    }

    /// <summary>
    /// A hold the orangutan can hang from. Move, duplicate or delete these in the scene: the level finds them by itself.
    /// The gizmo shows where the hand goes and where the body hangs.
    /// </summary>
    public class Grip : MonoBehaviour
    {
        const float GizmoHand = 0.12f, GizmoHang = 0.85f, GizmoBody = 0.3f;

        [Tooltip("Decides when Space picks this hold and what it sounds like.")]
        [SerializeField] GripKind kind;

        /// <summary>Cached, because reading a GameObject's name makes garbage.</summary>
        public string Name => cachedName ??= name;
        public Vector3 Position => transform.position;
        public GripKind Kind => kind;
        /// <summary>Leads up to a roof, not onwards along the street.</summary>
        public bool Ledge => kind == GripKind.Ledge;

        string cachedName;

        void OnDrawGizmos()
        {
            Gizmos.color = kind == GripKind.Ledge ? new Color(0.4f, 0.8f, 1f) : kind == GripKind.LampPost ? new Color(1f, 0.6f, 0.2f)
                : kind == GripKind.Branch ? new Color(0.4f, 0.9f, 0.3f) : new Color(1f, 0.9f, 0.2f);
            Gizmos.DrawSphere(transform.position, GizmoHand);
        }

        void OnDrawGizmosSelected()
        {
            var body = transform.position + Vector3.down * GizmoHang;
            Gizmos.DrawLine(transform.position, body);
            Gizmos.DrawWireSphere(body, GizmoBody);
        }
    }
}
