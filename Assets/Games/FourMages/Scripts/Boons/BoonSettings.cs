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
        [Range(0.05f, 1f), Tooltip("How much better: 0.2 is a fifth more, or a fifth less waiting. Burning steps: share of the time magma burns. Kind steam: share of the health per second. Last spark: share of the damage of chain lightning. Gathering stone: how far to the middle, 1 is all the way.")]
        public float share;
        [Min(0f), Tooltip("What it costs or how many: extra seconds for large spells, damage you lose alone, hits, damage per second of burning steps, or jumps of the last spark.")]
        public float amount;
        [Min(0f), Tooltip("How close a friend has to be, how large burning steps are, how far the last spark jumps, or how much further a stone gathers than it hits, metres.")]
        public float reach;
    }
}
