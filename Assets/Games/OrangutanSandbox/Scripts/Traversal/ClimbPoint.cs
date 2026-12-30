using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A spot on a climb surface. Coord is what to remember between steps: metres to the climber's right (x) and up from
    /// the foot (y). It stays right when the surface moves. The rest is in the world, at the moment it was asked for.
    /// </summary>
    public struct ClimbPoint
    {
        public ClimbSurface Surface;
        public Vector2 Coord;
        public Vector3 Point;
        /// <summary>Away from the surface.</summary>
        public Vector3 Normal;
        public Vector3 Up;
        /// <summary>To the right of somebody who faces the surface.</summary>
        public Vector3 Along;
    }
}
