using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A place on an edge that hands can take.</summary>
    public struct EdgeSpot
    {
        /// <summary>On the edge, on top, in the world.</summary>
        public Vector3 Edge;
        /// <summary>Flat, away from the thing it belongs to.</summary>
        public Vector3 Away;
        public Collider On;
    }
}
