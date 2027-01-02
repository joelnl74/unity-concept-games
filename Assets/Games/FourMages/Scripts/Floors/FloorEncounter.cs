using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A fight with a fixed number of enemies. It begins when a player walks in.</summary>
    [Serializable]
    public struct FloorEncounter
    {
        public string title;
        [Tooltip("Walking in here begins it, metres from the middle of the floor.")]
        public Rect zone;
        public SpawnGroup[] groups;
        [Tooltip("Other ways this fight can go. Every run gets one of these or the groups above.")]
        public SpawnSet[] others;
        [Tooltip("The stair down stays shut until this one is won.")]
        public bool guardsTheStair;
        [Tooltip("Afterwards everybody chooses an upgrade.")]
        public bool offersBoon;

        [Tooltip("Nobody gets in or out of the room before this fight is over.")]
        public bool shutsDoors;
        [Tooltip("Every opening of the room.")]
        public DoorSettings[] doors;

        /// <summary>In how many ways this fight can go.</summary>
        public int SetCount => 1 + (others?.Length ?? 0);

        /// <param name="set">0 is the first way, and the others follow.</param>
        public SpawnGroup[] GroupsOf(int set) => set == 0 ? groups : others[set - 1].groups;
    }
}
