using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What is above the top edge of a climb surface.</summary>
    public enum ClimbTop
    {
        [InspectorName("Open (the surface just ends)")] Open,
        [InspectorName("Mantle (a place to stand above it)")] Mantle,
    }
}
