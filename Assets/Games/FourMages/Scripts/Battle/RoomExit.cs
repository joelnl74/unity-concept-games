using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A way out that opens when the room is empty.</summary>
    [Serializable]
    public struct RoomExit
    {
        [Tooltip("Metres from the middle of the floor.")]
        public Vector2 place;
        [Min(0), Tooltip("The room behind it, counted from 0.")]
        public int room;
    }
}
