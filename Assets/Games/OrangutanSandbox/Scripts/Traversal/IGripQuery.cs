using System.Collections.Generic;

namespace OrangutanSandbox
{
    /// <summary>
    /// Finds holds for a player. An answer depends on nothing but the snapshots and the query, so an indexed version must
    /// give exactly the same list as LinearGripQuery. Obstacles are not its business: the motor tests those, best first.
    /// </summary>
    public interface IGripQuery
    {
        /// <summary>Replaces the holds of the last tick.</summary>
        void SetGrips(List<GripSnapshot> grips);

        /// <summary>Clears the list and fills it in the order of GripCandidate.CompareTo.</summary>
        void Find(in GripQuery query, List<GripCandidate> candidates);
    }
}
