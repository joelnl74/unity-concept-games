using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One upgrade for the rest of the run. The whole party gets it.</summary>
    [Serializable]
    public struct BoonSettings
    {
        public BoonKind kind;
        public string title;
        [Tooltip("What it does, one short line.")]
        public string text;
        [Range(0.05f, 1f), Tooltip("How much better: 0.2 is a fifth more, or a fifth less waiting.")]
        public float share;
    }
}
