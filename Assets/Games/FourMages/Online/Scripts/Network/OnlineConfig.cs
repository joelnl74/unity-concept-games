using UnityEngine;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// Where parties meet. The cloud project itself is in the project settings of whoever makes the build, and
    /// never here: this repository is public.
    /// </summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Online", fileName = "OnlineConfig")]
    public sealed class OnlineConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Name of the environment in Unity Cloud. Keep to a test environment.")]
        private string environmentName = "playtest";
        [SerializeField, Min(1f), Tooltip("So long a guest waits for the host to open the door, seconds.")]
        private float connectSeconds = 20f;
        [SerializeField, Min(1), Tooltip("So often a player tries to connect, the first time included.")]
        private int connectTries = 3;
        [SerializeField, Min(1f), Tooltip("Wait before the next try, seconds. The service refuses whoever asks too often.")]
        private float againSeconds = 3f;
        [SerializeField, Tooltip("For a test with two windows on one computer, without internet.")]
        private ushort directPort = 7799;

        [SerializeField, Tooltip("Players can choose between the classes only when the warrior is ready.")]
        private bool hasWarrior;
        [SerializeField, Tooltip("What the levels of the players cost and give, the same as in the dungeon.")]
        private ProgressConfig progress;
        [SerializeField, Tooltip("What the friends of the computer look at when they choose a class, the same as in the dungeon.")]
        private PartyConfig party;

        [Header("Scenes")]
        [SerializeField] private string lobbyScene = "Lobby";
        [SerializeField] private string dungeonScene = "NorthWalk";

        [Header("Test games that play by themselves")]
        [SerializeField] private AiMageConfig pilot;
        [SerializeField, Tooltip("The floors of the dungeon, from the top down.")]
        private FloorConfig[] floors;

        public string EnvironmentName => environmentName;
        public float ConnectSeconds => connectSeconds;
        public int ConnectTries => connectTries;
        public float AgainSeconds => againSeconds;
        public bool HasWarrior => hasWarrior;
        public ProgressConfig Progress => progress;
        public PartyConfig Party => party;
        public ushort DirectPort => directPort;
        public string LobbyScene => lobbyScene;
        public string DungeonScene => dungeonScene;

        public AutoPilot MakePilot(int slot, int seed)
        {
            return new AutoPilot(slot, seed, pilot.ToSettings(), System.Array.ConvertAll(floors, floor => floor.ToSettings()));
        }
    }
}
