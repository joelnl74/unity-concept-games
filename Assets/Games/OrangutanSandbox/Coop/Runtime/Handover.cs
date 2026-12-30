using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// When another window takes over something, it goes on from where that window shows it, which is a moment earlier than here. The
    /// difference is taken away over a short time instead of at once.
    /// </summary>
    public struct Handover
    {
        private Vector3 off;
        private Quaternion turned;
        private double since;

        /// <summary>From where it is here to where it is there. Further apart than the limit (m) it jumps.</summary>
        public void Begin(double now, Vector3 here, Quaternion rotationHere, Vector3 there, Quaternion rotationThere, float limit)
        {
            off = here - there;
            turned = rotationHere * Quaternion.Inverse(rotationThere);
            if (off.sqrMagnitude > limit * limit)
            {
                off = Vector3.zero;
                turned = Quaternion.identity;
            }
            since = now;
        }

        public void Apply(double now, float time, ref Vector3 position, ref Quaternion rotation)
        {
            float t = time > 0f ? (float)((now - since) / time) : 1f;
            if (t >= 1f)
            {
                return;
            }
            float left = 1f - Mathf.SmoothStep(0f, 1f, t);
            position += off * left;
            rotation = Quaternion.Slerp(Quaternion.identity, turned, left) * rotation;
        }
    }
}
