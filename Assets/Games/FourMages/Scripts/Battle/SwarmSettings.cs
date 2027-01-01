using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The place and the waves, as the rules use them.</summary>
    public struct SwarmSettings
    {
        public Vector2 ArenaHalfSize;
        public Vector2[] Doors;
        public float DoorSpread;
        public Vector2[] Dummies;
        public float RestSeconds;
        public SwarmWave[] Waves;
    }
}
