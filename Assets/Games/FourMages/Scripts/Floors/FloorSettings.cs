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

        /// <summary>At the index of the fight that shuts its doors. Null for a fight in an open room.</summary>
        public ClosedRoom[] ClosedRooms { get; set; } = new ClosedRoom[0];

        /// <summary>Null when the doors of this fight stay open.</summary>
        public ClosedRoom ClosedRoomOf(int encounter) => encounter < ClosedRooms.Length ? ClosedRooms[encounter] : null;

        /// <summary>How many elements a new mage has here before the first fight is won. Every fight opens one more.</summary>
        public int OpenElements { get; set; } = FloorRun.ElementCount;

        /// <summary>Every upgrade of this floor. Empty: nothing to choose.</summary>
        public BoonSettings[] Boons { get; set; } = new BoonSettings[0];

        /// <summary>Keys do nothing for so long after the upgrades appear, seconds.</summary>
        public float BoonLockSeconds { get; set; }

        /// <summary>A player who has chosen waits so long for the others, seconds.</summary>
        public float BoonWaitSeconds { get; set; }

        /// <summary>Opening it gives one more upgrade, and you may swap the three once.</summary>
        public Vector2 Chest { get; set; }

        /// <summary>A player this close opens it, metres. 0: there is no chest.</summary>
        public float ChestReach { get; set; }

        /// <summary>Enemies per second from one gate.</summary>
        public float SpawnPerSecond { get; set; }
    }
}
