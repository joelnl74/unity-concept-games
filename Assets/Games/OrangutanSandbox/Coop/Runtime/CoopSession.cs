using System.Collections;
using System.Text;
using ConceptGames;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Two players in one town. Sits on the NetworkManager of the playtest room, so it exists only on the way into co-op: the solo
    /// game never sees it. The host decides who gets in, loads the town for both and spawns one orangutan for each. When the
    /// session ends for whatever reason, everything of it is removed and the room opens again with the reason.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public sealed class CoopSession : MonoBehaviour
    {
        private const string FullMessage = "This game already has two players. Ask the host to make room, or play solo.";
        private const string OtherVersionMessage = "The other window is a different build. Use the same build in both.";
        private const string HostGoneMessage = "The host closed the game. Join again or play solo.";
        private const string LeftMessage = "You left the shared game.";
        private const float StartTaken = 1.2f;      // m

        private static string goodbye;

        [SerializeField] private NetworkManager manager;
        [SerializeField] private CoopConfig config;
        [SerializeField, Tooltip("One per player. Must also be in the network prefabs list of the NetworkManager")]
        private NetworkObject orangutanPrefab;
        [SerializeField, Tooltip("What both players share in the town: the cart, and the partner marker. Spawned once by the host")]
        private NetworkObject townPrefab;
#if UNITY_EDITOR
        [SerializeField, Tooltip("The game scene both windows load")]
        private UnityEditor.SceneAsset townScene;
        [SerializeField, Tooltip("Where both windows go when the session ends")]
        private UnityEditor.SceneAsset roomScene;
#endif
        [SerializeField, HideInInspector] private string townPath = "";
        [SerializeField, HideInInspector] private string roomPath = "";

        private bool isLeaving;

        public CoopConfig Config => config;
        public string TownPath => townPath;
        /// <summary>The town is loaded here, whether or not both players are in it already.</summary>
        public bool IsInTown { get; private set; }
        public bool HasBindings => manager != null && config != null && orangutanPrefab != null && townPrefab != null && townPath.Length > 0 && roomPath.Length > 0;

        /// <summary>Why the last session ended, once.</summary>
        public static string TakeGoodbye()
        {
            string text = goodbye;
            goodbye = null;
            return text;
        }

        private void OnEnable()
        {
            manager.OnServerStarted += Listen;
            manager.OnClientStarted += Listen;
            manager.OnClientStopped += OnStopped;
            manager.OnClientDisconnectCallback += OnGone;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            manager.OnServerStarted -= Listen;
            manager.OnClientStarted -= Listen;
            manager.OnClientStopped -= OnStopped;
            manager.OnClientDisconnectCallback -= OnGone;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (IsInTown && !isLeaving)
            {
                GiveBackTheMenus();
            }
        }

        // ------------------------------------------------------------------ who gets in
        /// <summary>Call before StartHost or StartClient.</summary>
        public void Prepare()
        {
            var network = manager.NetworkConfig;
            network.TickRate = config.TickRate;
            network.ConnectionApproval = true;
            network.ConnectionData = Encoding.UTF8.GetBytes(Version);
            manager.ConnectionApprovalCallback = Approve;
        }

        private string Version => config.Protocol + "|" + Application.version;

        private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;        // only once the town is loaded there
            string refusal = Refusal(request.ClientNetworkId == NetworkManager.ServerClientId, Encoding.UTF8.GetString(request.Payload), Version,
                manager.ConnectedClientsIds.Count, config.MaxPlayers);
            response.Approved = refusal == null;
            response.Reason = refusal;
        }

        /// <summary>Null when the player may join.</summary>
        public static string Refusal(bool isHost, string theirVersion, string ownVersion, int playersNow, int maxPlayers)
        {
            if (isHost)
            {
                return null;
            }
            return theirVersion != ownVersion ? OtherVersionMessage : playersNow >= maxPlayers ? FullMessage : null;
        }

        /// <summary>What the host answered when it did not let this player in, or null. Netcode puts its own technical notes in the same place.</summary>
        public string WhyRefused
        {
            get
            {
                string reason = manager.DisconnectReason ?? "";
                return reason.Contains(FullMessage) ? FullMessage : reason.Contains(OtherVersionMessage) ? OtherVersionMessage : null;
            }
        }

        // ------------------------------------------------------------------ into the town
        private void Listen()
        {
            manager.SceneManager.OnSceneEvent -= OnSceneEvent;
            manager.SceneManager.OnSceneEvent += OnSceneEvent;
        }

        /// <summary>Host only. Loads the town in both windows; a player who joins later is brought there as well.</summary>
        public bool StartTown()
        {
            if (!manager.IsServer || IsInTown)
            {
                return false;
            }
            var status = manager.SceneManager.LoadScene(NameOf(townPath), LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started)
            {
                Debug.LogError($"CoopSession on {name}: the town '{townPath}' did not load: {status}. Is it in the scene list of the build profile?", this);
            }
            return status == SceneEventProgressStatus.Started;
        }

        private void OnSceneEvent(SceneEvent e)
        {
            if (!manager.IsServer || !IsInTown)
            {
                return;
            }
            bool isThere = e.SceneEventType == SceneEventType.LoadComplete && e.SceneName == NameOf(townPath);
            if (isThere || e.SceneEventType == SceneEventType.SynchronizeComplete)
            {
                Spawn(e.ClientId);
            }
        }

        private void Spawn(ulong client)
        {
            if (!manager.ConnectedClients.TryGetValue(client, out var player) || player.PlayerObject != null)
            {
                return;
            }
            var town = SandboxGame.Instance;
            if (client == NetworkManager.ServerClientId)
            {
                Instantiate(townPrefab).Spawn(true);
            }
            var starts = town.Level.Starts;
            int number = CoopOrangutan.NumberOf(client);
            var start = starts[number - 1];
            var near = town.NearestOrangutan(start.position);
            if (near != null && (near.transform.position - start.position).magnitude < StartTaken)
            {
                start = starts[starts.Count - number];
            }
            Instantiate(orangutanPrefab, start.position, start.rotation).SpawnAsPlayerObject(client, true);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || scene.path == roomPath || !manager.IsListening || isLeaving)
            {
                return;
            }
            if (scene.path != townPath)
            {
                Remove();           // somebody left for another game by a way that does not ask
                return;
            }
            IsInTown = true;
            ConceptRuntime.PauseStopsTime = false;
            ConceptRuntime.SceneRequest = OnMenuWantsScene;
            SandboxGame.Instance.Share(manager.IsServer && config.CanHostDrive, config.CanCarry);
        }

        // ------------------------------------------------------------------ and out again
        /// <summary>The pause menu: "restart" puts the own orangutan back at the start, every other way out ends the session.</summary>
        private bool OnMenuWantsScene(string scene)
        {
            if (scene != NameOf(townPath) && scene != townPath)
            {
                End(LeftMessage);
                return true;
            }
            var town = SandboxGame.Instance;
            if (!town.IsWaiting)
            {
                town.Ape.Teleport(town.Level.Starts[manager.IsServer ? 0 : 1].position);
                town.Cam.Snap();
            }
            return true;
        }

        private void OnGone(ulong client)
        {
            if (manager.IsServer && client != NetworkManager.ServerClientId && IsInTown && !isLeaving)
            {
                SandboxGame.Instance.Toast("Player 2 left. You can play on; they can join again.", ToastKind.Info, 5f);
            }
        }

        private void OnStopped(bool wasHost)
        {
            if (IsInTown && !isLeaving)
            {
                End(WhyRefused ?? HostGoneMessage);
            }
        }

        /// <summary>Leaves the town and opens the room again. Safe to call more than once.</summary>
        public void End(string reason)
        {
            if (isLeaving)
            {
                return;
            }
            isLeaving = true;
            goodbye = reason;
            GiveBackTheMenus();
            StartCoroutine(BackToTheRoom());
        }

        private IEnumerator BackToTheRoom()
        {
            if (manager.IsListening)
            {
                manager.Shutdown();
            }
            // the room brings its own manager, and that one needs the port
            while (manager.ShutdownInProgress || manager.IsListening)
            {
                yield return null;
            }
            SceneManager.LoadSceneAsync(roomPath, LoadSceneMode.Single);
            Destroy(gameObject);
        }

        private void Remove()
        {
            isLeaving = true;
            GiveBackTheMenus();
            manager.Shutdown();
            Destroy(gameObject);
        }

        private static void GiveBackTheMenus()
        {
            ConceptRuntime.SetPaused(false);
            ConceptRuntime.PauseStopsTime = true;
            ConceptRuntime.SceneRequest = null;
        }

        private static string NameOf(string path) => System.IO.Path.GetFileNameWithoutExtension(path);

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Players cannot hold a scene asset, so its path is stored next to it.
            townPath = townScene != null ? UnityEditor.AssetDatabase.GetAssetPath(townScene) : "";
            roomPath = roomScene != null ? UnityEditor.AssetDatabase.GetAssetPath(roomScene) : "";
        }
#endif
    }
}
