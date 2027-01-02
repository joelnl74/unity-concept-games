using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One upgrade for the rest of the run. Only the hero who chooses it gets it.</summary>
    [Serializable]
    public struct BoonSettings
    {
        public BoonKind kind;
        [Tooltip("Who can do something with it. The others never see it.")]
        public BoonUser user;
        public string title;
        [Tooltip("What it does, one short line.")]
        public string text;
        [Range(0.05f, 1f), Tooltip("How much better: 0.2 is a fifth more, or a fifth less waiting.")]
        public float share;
        [Min(0f), Tooltip("What it costs or how many: extra seconds for large spells, damage you lose alone, or hits.")]
        public float amount;
        [Min(0f), Tooltip("How close a friend has to be, metres.")]
        public float reach;
    }
}
