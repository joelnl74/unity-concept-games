using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What moves a support, which decides how its speed is found.</summary>
    public enum SupportMotion
    {
        [InspectorName("Still (part of a building)")] Still,
        [InspectorName("Rigidbody (on this object or above)")] Rigidbody,
        [InspectorName("Animated each frame, no Rigidbody")] Animated,
    }
}
