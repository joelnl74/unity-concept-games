using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Another way the same fight can go: other enemies, from other gates, in another order.</summary>
    [Serializable]
    public struct SpawnSet
    {
        [Tooltip("For us only. Players never see it.")]
        public string title;
        public SpawnGroup[] groups;
    }
}
