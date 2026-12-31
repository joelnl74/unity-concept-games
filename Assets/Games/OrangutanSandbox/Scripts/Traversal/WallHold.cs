using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A spot for one hand or foot on a wall.</summary>
    public struct WallHold
    {
        public Vector3 Point;
        /// <summary>Up on an edge, away from the wall elsewhere.</summary>
        public Vector3 Normal;
        /// <summary>What it is on.</summary>
        public Transform Space;
        public bool IsEdge;
        /// <summary>That edge is a rail or a frame thin enough to close a hand round. Point is the middle of it then.</summary>
        public bool IsThin;
    }
}
