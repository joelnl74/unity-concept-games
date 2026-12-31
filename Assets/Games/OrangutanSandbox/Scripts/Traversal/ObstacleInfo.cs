using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What LandingQuery found out about an edge or a low obstacle. Everything in the world, m.</summary>
    public struct ObstacleInfo
    {
        /// <summary>On the near top edge.</summary>
        public Vector3 Edge;
        /// <summary>Flat direction over the obstacle, away from the orangutan, unit length.</summary>
        public Vector3 Over;
        /// <summary>Of the edge above the feet or the lip that was given.</summary>
        public float Height;
        /// <summary>From the near to the far edge of the top. Infinite when there is no far edge nearby.</summary>
        public float Thickness;
        /// <summary>Standing on it, just past the edge.</summary>
        public LandingSpot Top;
        /// <summary>Standing on the ground behind it.</summary>
        public LandingSpot Behind;
        /// <summary>From the lip to where the body has to go up, to get round what hangs over it, m, level. Zero when it goes up where it hangs.</summary>
        public Vector3 WayOut;
        /// <summary>What the hands take on that way: the outer edge of what hangs over the lip. Only when there is a WayOut.</summary>
        public Vector3 Eave;
        /// <summary>A crouched body can pass over it to the place behind.</summary>
        public bool IsPathClear;
        /// <summary>A body can go on for another metre, from behind it or else from on top.</summary>
        public bool IsExitClear;
    }
}
