using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>An opening in the wall of a room that is shut during a fight.</summary>
    [Serializable]
    public struct DoorSettings
    {
        [Tooltip("What is shut, from wall to wall. Metres from the middle of the floor.")]
        public Rect opening;
        [Tooltip("The way from the opening into the room, such as (1, 0).")]
        public Vector2 inward;
    }
}
