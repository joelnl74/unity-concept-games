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
        [Tooltip("The stair down stays shut until this one is won.")]
        public bool guardsTheStair;
        [Tooltip("Afterwards everybody chooses an upgrade.")]
        public bool offersBoon;
    }
}
