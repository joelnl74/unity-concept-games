using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What WallProbe found around a climbing body.</summary>
    public struct WallFeel
    {
        /// <summary>Something steep enough and not too overhanging to hold on to is within reach.</summary>
        public bool Holds;
        /// <summary>Away from everything it touches, the nearest counting most. Unit length. Smooth over corners, bevels and sills.</summary>
        public Vector3 Normal;
        /// <summary>From the body to the nearest thing, m, and the way from that thing to the body.</summary>
        public float Nearest;
        public Vector3 Away;
        /// <summary>The nearest spot to hold on to, what it is on, and how far that is, m.</summary>
        public Vector3 Point;
        /// <summary>The way from that spot to the body.</summary>
        public Vector3 FromPoint;
        public Collider Collider;
        public float Distance;
        /// <summary>Flat distance straight ahead to the wall, m. Infinity when there is none.</summary>
        public float Ahead;
        /// <summary>Something flat hangs over it, this far above the top of the body, m. Infinity when there is none.</summary>
        public float Ceiling;
        /// <summary>Not over the body, but between it and the wall something sticks out above it.</summary>
        public bool IsUnder;
    }
}
