using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The level: its rooms, how they connect, and the waves in each.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Swarm", fileName = "SwarmConfig")]
    public sealed class SwarmConfig : ScriptableObject
    {
        [SerializeField, Tooltip("The first one is where the level starts.")]
        private RoomSettings[] rooms;
        [SerializeField, Min(0f), Tooltip("How far skeletons spread out around a door, metres.")]
        private float doorSpread = 2f;
        [SerializeField, Tooltip("Places of the training dummies in the first room, metres from the middle of the floor.")]
        private Vector2[] dummies;
        [SerializeField, Min(0f), Tooltip("Rest before every wave, seconds.")]
        private float restSeconds = 4f;
        [SerializeField, Min(0.1f), Tooltip("A player this close to an open exit goes through, metres.")]
        private float exitReach = 2f;
        [SerializeField, Min(0.1f), Tooltip("How long the screen takes to go dark on the way to the next room, seconds.")]
        private float travelSeconds = 0.4f;
        [SerializeField, Min(0f), Tooltip("How long the stairs of a dungeon floor wait for the other players after the first one is there, seconds.")]
        private float gatherSeconds = 10f;
        [SerializeField, Min(0f), Tooltip("Doors that shut for a fight wait so long for the friends of the computer, seconds.")]
        private float friendGatherSeconds = 3f;
        [SerializeField, Min(0f), Tooltip("Who is set down behind such doors cannot be hurt for so long, seconds.")]
        private float setDownSafeSeconds = 2f;

        public string TitleOf(int room) => rooms[room].title;

        /// <summary>A plain copy for the rules, so that a fight never touches the asset.</summary>
        public SwarmSettings ToSettings()
        {
            return new SwarmSettings
            {
                Rooms = (RoomSettings[])rooms.Clone(),
                DoorSpread = doorSpread,
                Dummies = (Vector2[])dummies.Clone(),
                RestSeconds = restSeconds,
                ExitReach = exitReach,
                TravelSeconds = travelSeconds,
                GatherSeconds = gatherSeconds,
                FriendGatherSeconds = friendGatherSeconds,
                SetDownSafeSeconds = setDownSafeSeconds
            };
        }
    }
}
