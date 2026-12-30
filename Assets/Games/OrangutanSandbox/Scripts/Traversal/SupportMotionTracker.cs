using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Works out how fast something moves and turns from where it was a moment ago. For kinematic bodies and animated
    /// objects, which report no speed of their own. The velocity is that of the last step.
    /// </summary>
    public sealed class SupportMotionTracker
    {
        private const float TeleportSpeed = 60f;    // m/s; faster than this it was put somewhere else, not moved

        private Quaternion lastRotation;
        private bool hasPose;

        public Vector3 Linear { get; private set; }
        public Vector3 Angular { get; private set; }
        public Vector3 Origin { get; private set; }

        public void Reset()
        {
            hasPose = false;
            Linear = Angular = Vector3.zero;
        }

        public void Sample(Vector3 position, Quaternion rotation, float seconds)
        {
            if (hasPose && seconds > 1e-5f)
            {
                Linear = (position - Origin) / seconds;
                Quaternion turn = rotation * Quaternion.Inverse(lastRotation);
                Vector3 half = new Vector3(turn.x, turn.y, turn.z) * Mathf.Sign(turn.w);
                float sine = half.magnitude;
                Angular = sine < 1e-6f ? Vector3.zero : half * (2f * Mathf.Asin(Mathf.Min(1f, sine)) / (sine * seconds));
                if (Linear.sqrMagnitude > TeleportSpeed * TeleportSpeed)
                {
                    Linear = Angular = Vector3.zero;
                }
            }
            hasPose = true;
            Origin = position;
            lastRotation = rotation;
        }

        public Vector3 VelocityAt(Vector3 world)
        {
            return Linear + Vector3.Cross(Angular, world - Origin);
        }
    }
}
