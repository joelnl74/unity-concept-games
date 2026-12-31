using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The way of the hands from the end of one stretch of edge to the start of the next: round an outer or inner corner, or over
    /// a gap. It lies in the space of the thing it belongs to, and can be gone back at any moment.
    /// </summary>
    public sealed class EdgeTurn
    {
        private Vector3 fromEdge, toEdge, fromFacing, toFacing;     // in the space of the support
        private float side, length, share, gap;

        public Collider To { get; private set; }
        public bool IsThere => share >= 1f;
        /// <summary>At one of its two ends.</summary>
        public bool IsOver => share >= 1f || share <= 0f;

        /// <summary>False when there is no room for the body half way.</summary>
        public bool Begin(Transform support, Vector3 edge, Vector3 towards, in EdgeSpot to, float way, ClimbConfig config, WallProbe probe)
        {
            Quaternion back = Quaternion.Inverse(support.rotation);
            fromEdge = ContactSupport.ToLocal(support, edge);
            toEdge = ContactSupport.ToLocal(support, to.Edge);
            fromFacing = back * towards;
            toFacing = back * -to.Away;
            To = to.On;
            side = way;
            gap = config.BodyGap;
            length = Mathf.Max((to.Edge - edge).magnitude, gap * Vector3.Angle(towards, -to.Away) * Mathf.Deg2Rad, 0.05f);
            share = 0.5f;
            Now(support, out Vector3 half, out Vector3 facing);
            Vector3 centre = half - facing * gap;
            centre.y = half.y - config.TopRoom;
            share = 0f;
            return probe.IsFree(centre);
        }

        /// <summary>metres along the edge, to the right is positive.</summary>
        public void Advance(float metres)
        {
            share = Mathf.Clamp01(share + metres * side / length);
        }

        /// <summary>Between the hands, and the flat way the body faces there.</summary>
        public void Now(Transform support, out Vector3 edge, out Vector3 facing)
        {
            edge = ContactSupport.ToWorld(support, Vector3.Lerp(fromEdge, toEdge, share));
            facing = Vector3.ProjectOnPlane(support.rotation * Vector3.Slerp(fromFacing, toFacing, share), Vector3.up).normalized;
        }
    }
}
