using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One hold as it is at this tick, in the world. Plain unmanaged data: this is all that choosing a hold may look at.</summary>
    public struct GripSnapshot
    {
        public GripId Id;
        /// <summary>The support instance it belongs to; none for a hold that stands on its own.</summary>
        public GripId OwnerId;
        /// <summary>Usable ends of the span. The same point twice for a single point.</summary>
        public Vector3 Start, End;
        public GripKind Kind;
        public HandMask Hands;
        public GripActions Actions;
        public bool IsEnabled;
        /// <summary>The side the body has to be on, unit length. Zero: any side.</summary>
        public Vector3 ApproachNormal;
        /// <summary>Cosine of how far from that normal still counts.</summary>
        public float ApproachCos;
        /// <summary>Away from the wall it is on, unit length. Zero: no wall.</summary>
        public Vector3 SurfaceNormal;
        /// <summary>Free room for a swinging body, m. 0: not measured.</summary>
        public float ClearanceMetres;
        /// <summary>Pose of the hold itself. A caught point is kept in this space.</summary>
        public Vector3 Position;
        public Quaternion Rotation;
        /// <summary>Motion of the support, m/s and rad/s, around VelocityOrigin.</summary>
        public Vector3 LinearVelocity, AngularVelocity, VelocityOrigin;

        public bool IsSpan => Start != End;

        public Vector3 Closest(Vector3 world)
        {
            Vector3 bar = End - Start;
            float length2 = bar.sqrMagnitude;
            return length2 < 1e-8f ? Start : Start + bar * Mathf.Clamp01(Vector3.Dot(world - Start, bar) / length2);
        }

        public Vector3 PointVelocity(Vector3 world)
        {
            return LinearVelocity + Vector3.Cross(AngularVelocity, world - VelocityOrigin);
        }

        public Vector3 ToLocal(Vector3 world)
        {
            return Quaternion.Inverse(Rotation) * (world - Position);
        }
    }
}
