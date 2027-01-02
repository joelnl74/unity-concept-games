using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One floor of the dungeon. The map comes from floor.json, the enemies are chosen here.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Floor", fileName = "FloorConfig")]
    public sealed class FloorConfig : ScriptableObject
    {
        [SerializeField, Tooltip("What the player reads.")]
        private string title;
        [SerializeField, TextArea(4, 12), Tooltip("The top row first. 0 wall, 1 everybody, 2 enemies only, 3 low thing: shots go over it.")]
        private string[] rows;
        [SerializeField, TextArea(4, 12), Tooltip("As above: 1 on the stone rim of a pool, where no puddle and no spell is drawn. Empty: nowhere.")]
        private string[] kerbRows;
        [SerializeField, Min(0.1f), Tooltip("Metres.")]
        private float cellSize = 0.5f;
        [SerializeField, Tooltip("One per mage, metres from the middle of the floor.")]
        private Vector2[] startPlaces;
        [SerializeField, Tooltip("The way down.")]
        private Vector2 stair;
        [SerializeField, Min(0.1f), Tooltip("A player this close to the open stair goes down, metres.")]
        private float stairReach = 1.5f;
        [SerializeField, Min(0.1f), Tooltip("Enemies per second from one gate.")]
        private float spawnPerSecond = 5f;
        [SerializeField] private FloorArea[] areas;
        [SerializeField] private FloorEncounter[] encounters;
        [SerializeField] private WeightSettings weight;
        [SerializeField, Range(1, FloorRun.ElementCount), Tooltip("For a mage with less experience than all fights of the first floor are worth: this many elements before the first fight, and one more after every fight.")]
        private int openElements = FloorRun.ElementCount;
        [SerializeField, Tooltip("Everybody chooses from these. What a hero took does not come back for that hero.")]
        private BoonSettings[] boons;
        [SerializeField, Min(0f), Tooltip("Keys do nothing for so long after the upgrades appear, seconds.")]
        private float boonLockSeconds = 0.8f;
        [SerializeField, Min(0f), Tooltip("Who has chosen waits so long for the other players. Then the computer chooses for them, seconds.")]
        private float boonWaitSeconds = 15f;
        [SerializeField, Tooltip("Opening it gives one more upgrade, metres from the middle of the floor.")]
        private Vector2 chest;
        [SerializeField, Min(0f), Tooltip("A player this close opens it, metres. 0: there is no chest.")]
        private float chestReach;
        [SerializeField, Tooltip("The gates of the fights that shut their doors. Empty: there are none.")]
        private RoomDoorsView doorsPrefab;

        public string Title => title;
        public RoomDoorsView DoorsPrefab => doorsPrefab;

        public FloorSettings ToSettings()
        {
            var grid = new WalkGrid(rows, cellSize, kerbRows);
            return new FloorSettings
            {
                Grid = grid,
                ClosedRooms = System.Array.ConvertAll(
                    encounters, each => each.shutsDoors ? new ClosedRoom(grid, each.doors, each.zone.center) : null),
                StartPlaces = (Vector2[])startPlaces.Clone(),
                Stair = stair,
                StairReach = stairReach,
                SpawnPerSecond = spawnPerSecond,
                Areas = (FloorArea[])areas.Clone(),
                Encounters = (FloorEncounter[])encounters.Clone(),
                Weight = weight,
                OpenElements = openElements,
                Boons = (BoonSettings[])boons.Clone(),
                BoonLockSeconds = boonLockSeconds,
                BoonWaitSeconds = boonWaitSeconds,
                Chest = chest,
                ChestReach = chestReach
            };
        }
    }
}
