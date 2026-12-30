using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A place where one gull spends the night: a post, a railing, the ridge of a roof. It stands with its feet on this object
    /// and faces the way the arrow points. Move, copy or delete them below Life > Roosts; with fewer roosts, fewer gulls sleep.
    /// </summary>
    public sealed class GullRoost : MonoBehaviour
    {
        private const float BodyHeight = 0.22f, BodyRadius = 0.16f, ArrowLength = 0.45f;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.55f, 0.75f, 1f);
            Vector3 body = transform.position + Vector3.up * BodyHeight;
            Gizmos.DrawLine(transform.position, body);
            Gizmos.DrawSphere(body, BodyRadius);
            Gizmos.DrawRay(body, transform.forward * ArrowLength);
        }
    }
}
