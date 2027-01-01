using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One floor of the dungeon as the rules use it.</summary>
    public sealed class FloorSettings
    {
        public WalkGrid Grid { get; set; }
        public Vector2[] StartPlaces { get; set; }
        public Vector2 Stair { get; set; }
        public float StairReach { get; set; }
        public FloorArea[] Areas { get; set; }
        public FloorEncounter[] Encounters { get; set; }
        public WeightSettings Weight { get; set; }

        /// <summary>Enemies per second from one gate.</summary>
        public float SpawnPerSecond { get; set; }
    }
}
