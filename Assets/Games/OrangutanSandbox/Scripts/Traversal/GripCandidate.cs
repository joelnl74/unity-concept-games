using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// One possible spot on a hold. A long bar can give two: the one ahead, and the nearest one in case that is blocked.
    /// The order is: usable ones first, best score first, equal scores by stable ID.
    /// </summary>
    public struct GripCandidate : IComparable<GripCandidate>
    {
        public GripId Id;
        /// <summary>0 for the first choice on this hold, 1 for the nearest spot.</summary>
        public int Spot;
        /// <summary>The tick of the query that gave this answer.</summary>
        public int Tick;
        public Vector3 Point;
        /// <summary>The same point in the hold's own space, m. Keep this one: it stays right when the hold moves.</summary>
        public Vector3 LocalPoint;
        /// <summary>Lower is better. Meaningless when rejected.</summary>
        public float Score;
        public GripRejection Rejection;
        /// <summary>Set by the motor when it has asked the physics scene for a free path.</summary>
        public bool IsPathTested;

        public int CompareTo(GripCandidate other)
        {
            bool isOut = Rejection != GripRejection.None;
            if (isOut != (other.Rejection != GripRejection.None))
            {
                return isOut ? 1 : -1;
            }
            int order = isOut ? 0 : Score.CompareTo(other.Score);
            if (order == 0)
            {
                order = Id.CompareTo(other.Id);
            }
            return order != 0 ? order : Spot.CompareTo(other.Spot);
        }
    }
}
