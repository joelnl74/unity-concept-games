using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The rooms and what is the same in all of them, as the rules use them.</summary>
    public struct SwarmSettings
    {
        public RoomSettings[] Rooms;
        public float DoorSpread;
        public Vector2[] Dummies;
        public float RestSeconds;
        public float ExitReach;
        public float TravelSeconds;
        public float GatherSeconds;

        /// <summary>The same for the friends of the computer, before the doors of a room shut.</summary>
        public float FriendGatherSeconds;
    }
}
