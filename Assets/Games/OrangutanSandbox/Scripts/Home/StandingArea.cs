using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Where an orangutan stands to use something. This object is on the floor in the middle of the edge nearest to the thing; its
    /// blue axis points to it.
    /// </summary>
    public sealed class StandingArea : MonoBehaviour
    {
        [SerializeField, Min(0.3f), Tooltip("To both sides, metres.")]
        private float halfWidth = 1.2f;
        [SerializeField, Min(0.3f), Tooltip("Back from it, metres.")]
        private float depth = 1.5f;

        public bool Holds(Vector3 feet)
        {
            Vector3 local = transform.InverseTransformPoint(feet);
            return Mathf.Abs(local.x) < halfWidth && local.z < 0.3f && local.z > -depth && Mathf.Abs(local.y) < 0.8f;
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.78f, 0.17f);
            Gizmos.DrawWireCube(new Vector3(0f, 0.5f, 0.15f - depth * 0.5f), new Vector3(halfWidth * 2f, 1f, depth + 0.3f));
            Gizmos.DrawRay(Vector3.up * 0.5f, Vector3.forward);
        }
    }
}
