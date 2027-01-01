using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One room of the level: its floor, its doors and its waves. The middle of every floor is (0, 0).</summary>
    [Serializable]
    public struct RoomSettings
    {
        [Tooltip("What the player reads on the way in.")]
        public string title;
        [Tooltip("Half the width and height of the floor, metres.")]
        public Vector2 halfSize;
        [Tooltip("Where the four mages come in.")]
        public Vector2 entrance;
        [Tooltip("Middle of every gate that enemies come through.")]
        public Vector2[] doors;
        [Tooltip("Where a boss stands up. Only for a room with a boss.")]
        public Vector2 bossPlace;
        public RoomObstacle[] obstacles;
        [Tooltip("More than one is a choice. None: the level ends here.")]
        public RoomExit[] exits;
        public SwarmWave[] waves;
    }
}
