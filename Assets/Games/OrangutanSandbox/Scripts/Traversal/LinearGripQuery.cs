using System.Collections.Generic;

namespace OrangutanSandbox
{
    /// <summary>Looks at every hold. Simple, quick enough for a block, and the reference for faster ones.</summary>
    public sealed class LinearGripQuery : IGripQuery
    {
        private readonly List<GripSnapshot> grips = new List<GripSnapshot>(128);

        public void SetGrips(List<GripSnapshot> newGrips)
        {
            grips.Clear();
            for (int i = 0; i < newGrips.Count; i++)
            {
                grips.Add(newGrips[i]);     // AddRange makes a temporary array
            }
        }

        public void Find(in GripQuery query, List<GripCandidate> candidates)
        {
            candidates.Clear();
            for (int i = 0; i < grips.Count; i++)
            {
                GripRules.Evaluate(grips[i], query, candidates);
            }
        }
    }
}
