using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Something round that stands on the floor: nobody walks through it and it stops arrows.</summary>
    [Serializable]
    public struct RoomObstacle
    {
        [Tooltip("Metres from the middle of the floor.")]
        public Vector2 place;
        [Min(0.1f), Tooltip("Metres.")]
        public float radius;
    }
}
