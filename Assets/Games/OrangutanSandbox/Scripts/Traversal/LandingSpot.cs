using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A place to stand that was looked at.</summary>
    public struct LandingSpot
    {
        /// <summary>There was ground at all. Without it the rest means nothing.</summary>
        public bool HasGround;
        /// <summary>The ground is level, wide enough and the body fits.</summary>
        public bool IsFree;
        public Vector3 Feet, Normal;
    }
}
