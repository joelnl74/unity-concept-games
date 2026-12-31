using System.Collections;
using System.Collections.Generic;
using System.Text;
using ConceptGames;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Two players in one town. Sits on the NetworkManager of the playtest room, so it exists only on the way into co-op: the solo
    /// game never sees it. The host decides who gets in, loads the town and spawns one orangutan for each, whenever they come. When a
    /// player leaves the session, everything of it is removed and the room opens again with the reason. When the host goes without
    /// the guest, the guest plays on alone where they are.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public sealed partial class CoopSession : MonoBehaviour
    {
        public const string FullMessage = "This game already has two players. Ask the host to make room, or play solo.";
        public const string OtherVersionMessage = "The other game is a different build. Both players need the same one.";
        private const string HostGoneMessage = "The host closed the game. Join again or play solo.";
        private const string LeftMessage = "You left the shared game.";
        private const string SilentMessage = "This window did not answer for too long.";
        private const string SignMessage = "sign-of-life";
        private const float StartTaken = 1.2f;      // m

        [AutoStaticsCleanup] private static string goodbye;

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

        private PartnerWatch watch;
        private NetworkManager.ConnectionApprovalResponse knocking;     // somebody waits at the door until the silent one is out
        private ulong guest, knocker;
        private readonly Queue<Visitor> early = new Queue<Visitor>();    // came while the host was on the way into the town
        private Visitor admitted;               // told yes last; Netcode lets them in at the start of the next frame
        private bool isOpening;                 // the host is on that way, until Netcode has told everybody to follow
        private bool isLeaving, isLoading, hasPlayed, isLost, wasLate;
        private float sinceSign;

        private struct Visitor
        {
            public ulong Client;
            public string Version;
            public NetworkManager.ConnectionApprovalResponse Answer;
        }

        public CoopConfig Config => config;
        /// <summary>Which build this is. Only the same build gets in.</summary>
        public string Build { get; set; } = "";
        /// <summary>What a friend needs to join over the internet, for the pause menu of the host. Null in every other game.</summary>
        public string InviteCode { get; set; }
        /// <summary>The same as the text to send to them.</summary>
        public string InviteText { get; set; }
        /// <summary>The last session ended because nothing was heard from the other one any more.</summary>
        public bool IsLost => isLost;
        public string TownPath => townPath;
        /// <summary>The town is loaded here, whether or not both players are in it already.</summary>
        public bool IsInTown { get; private set; }
        /// <summary>How far this window has come.</summary>
        public PlayerPhase Phase => isLoading ? PlayerPhase.Loading : !IsInTown ? PlayerPhase.Room :
            SandboxGame.Instance == null || SandboxGame.Instance.IsWaiting ? PlayerPhase.Loading : PlayerPhase.Town;
        /// <summary>The other player does not answer at the moment.</summary>
        public bool IsPartnerLate => watch.IsLate;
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
            watch ??= new PartnerWatch(config.LateAfter, config.GoneAfter, config.LoadingLimit);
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
            isLost = false;
            var network = manager.NetworkConfig;
            network.TickRate = config.TickRate;
            network.ConnectionApproval = true;
            network.ConnectionData = Encoding.UTF8.GetBytes(Version);
            network.ClientConnectionBufferTimeout = Mathf.RoundToInt(config.LoadingLimit);      // s; the host may be loading the town
            manager.ConnectionApprovalCallback = Approve;
            if (network.NetworkTransport is UnityTransport transport)
            {
                transport.DisconnectTimeoutMS = Mathf.RoundToInt(config.LoadingLimit * 1000f);      // the watch is quicker when it may be
            }
        }

        private string Version => config.Protocol + "|" + Application.version + "|" + Build;

        private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;        // only once the town is loaded there
            var visitor = new Visitor { Client = request.ClientNetworkId, Version = Encoding.UTF8.GetString(request.Payload), Answer = response };
            if (isOpening && visitor.Version == Version)
            {
                // Let in now, they would be told twice to load the town: with everything that is open here, and with the order that all follow.
                response.Pending = true;
                early.Enqueue(visitor);
                return;
            }
            Decide(visitor);
        }

        private void Decide(in Visitor visitor)
        {
            bool isHost = visitor.Client == NetworkManager.ServerClientId;
            if (!isHost && watch.MayBeReplaced && knocking == null && visitor.Version == Version)
            {
                visitor.Answer.Pending = true;        // Update sees the other one out first
                knocking = visitor.Answer;
                knocker = visitor.Client;
                return;
            }
            string refusal = Refusal(isHost, visitor.Version, Version, manager.ConnectedClientsIds.Count, config.MaxPlayers);
            if (refusal == null && !isHost)
            {
                Admit(visitor);
                return;
            }
            visitor.Answer.Approved = refusal == null;
            visitor.Answer.Reason = refusal;
            visitor.Answer.Pending = false;
        }

        private void Admit(in Visitor visitor)
        {
            visitor.Answer.Approved = true;
            visitor.Answer.Pending = false;
            admitted = visitor;
            Welcome(visitor.Client);
        }

        /// <summary>The host sets off in the very frame in which somebody was told yes: they wait after all.</summary>
        private void HoldBack()
        {
            if (admitted.Answer != null && admitted.Answer.Approved && manager.PendingClients.ContainsKey(admitted.Client))
            {
                admitted.Answer.Approved = false;
                admitted.Answer.Pending = true;
                early.Enqueue(admitted);
                watch.End();
            }
            admitted = default;
        }

        /// <summary>One a frame, so that the next one is counted against the one before.</summary>
        private void LetInEarly()
        {
            if (isOpening || early.Count == 0)
            {
                return;
            }
            var visitor = early.Dequeue();
            if (manager.PendingClients.ContainsKey(visitor.Client))      // else they did not wait
            {
                Decide(visitor);
            }
        }

        private void Welcome(ulong client)
        {
            guest = client;
            watch.Begin();
            wasLate = false;
            if (IsInTown)
            {
                Tell(config.JoiningText, 2, ToastKind.Info);
            }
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
            manager.CustomMessagingManager.RegisterNamedMessageHandler(SignMessage, OnSign);
        }

        // ------------------------------------------------------------------ is the other one still there
        private void Update()
        {
            if (!manager.IsListening || isLeaving)
            {
                return;
            }
            LetInEarly();
            var phase = Phase;
            hasPlayed |= phase == PlayerPhase.Town;
            if (!manager.IsServer && !watch.IsOn && manager.IsConnectedClient)
            {
                watch.Begin();
            }
            sinceSign += Time.unscaledDeltaTime;
            if (sinceSign > config.SignInterval)
            {
                SaySign(phase);
            }
            watch.Tick(Time.unscaledDeltaTime, phase);
            if (watch.IsLate != wasLate && !watch.IsGone)
            {
                wasLate = watch.IsLate;
                Tell(wasLate ? config.LateText : config.BackText, manager.IsServer ? 2 : 1, wasLate ? ToastKind.Warning : ToastKind.Good);
            }
            if (watch.IsGone || knocking != null)
            {
                SeeOut();
            }
        }

        private void SaySign(PlayerPhase phase, NetworkDelivery delivery = NetworkDelivery.Unreliable)
        {
            sinceSign = 0f;
            if (!watch.IsOn || (!manager.IsServer && !manager.IsConnectedClient))
            {
                return;
            }
            using var writer = new FastBufferWriter(1, Allocator.Temp);
            writer.WriteByteSafe((byte)phase);
            manager.CustomMessagingManager.SendNamedMessage(SignMessage, manager.IsServer ? guest : NetworkManager.ServerClientId, writer, delivery);
        }

        private void OnSign(ulong sender, FastBufferReader reader)
        {
            reader.ReadByteSafe(out byte phase);
            if (manager.IsServer && sender != guest)
            {
                return;
            }
            watch.Hear((PlayerPhase)Mathf.Min(phase, (byte)PlayerPhase.Town));
        }

        /// <summary>The other one is gone without a word. The host makes room, the guest closes the connection to nobody.</summary>
        private void SeeOut()
        {
            watch.End();
            wasLate = false;
            isLost = true;
            if (!manager.IsServer)
            {
                manager.Shutdown(true);
                return;
            }
            manager.DisconnectClient(guest, SilentMessage);
            if (knocking != null)
            {
                StartCoroutine(LetIn(new Visitor { Client = knocker, Version = Version, Answer = knocking }));
                knocking = null;
            }
        }

        private IEnumerator LetIn(Visitor visitor)
        {
            while (manager.IsListening && (isOpening || manager.ConnectedClientsIds.Count >= config.MaxPlayers))
            {
                yield return null;
            }
            Admit(visitor);
        }

        private void Tell(string text, int player, ToastKind kind)
        {
            if (IsInTown && SandboxGame.Instance != null)
            {
                SandboxGame.Instance.Toast(string.Format(text, player), kind, config.NewsTime);
            }
        }

        /// <summary>Host only. Loads the town in both windows; a player who joins later is brought there as well.</summary>
        public bool StartTown()
        {
            if (!manager.IsServer || IsInTown || isOpening)
            {
                return false;
            }
            HoldBack();
            isLoading = isOpening = true;
            SaySign(PlayerPhase.Loading, NetworkDelivery.Reliable);
            var status = manager.SceneManager.LoadScene(NameOf(townPath), LoadSceneMode.Single);
            isLoading = isOpening = status == SceneEventProgressStatus.Started;
            if (status != SceneEventProgressStatus.Started)
            {
                Debug.LogError($"CoopSession on {name}: the town '{townPath}' did not load: {status}. Is it in the scene list of the build profile?", this);
            }
            return status == SceneEventProgressStatus.Started;
        }

        private void OnSceneEvent(SceneEvent e)
        {
            if (!manager.IsServer)
            {
                bool begins = e.SceneEventType == SceneEventType.Load || e.SceneEventType == SceneEventType.Synchronize;
                bool ends = e.SceneEventType == SceneEventType.LoadComplete || e.SceneEventType == SceneEventType.SynchronizeComplete;
                if ((begins || ends) && isLoading != begins)
                {
                    isLoading = begins;
                    SaySign(Phase, NetworkDelivery.Reliable);
                }
                return;
            }
            if (!manager.IsServer || !IsInTown)
            {
                return;
            }
            bool isThere = e.SceneEventType == SceneEventType.LoadComplete && e.SceneName == NameOf(townPath);
            isOpening &= !(isThere && e.ClientId == NetworkManager.ServerClientId);
            if (isThere || e.SceneEventType == SceneEventType.SynchronizeComplete)
            {
                bool isLate = !isThere && e.ClientId != NetworkManager.ServerClientId;
                Spawn(e.ClientId);
                if (isLate)
                {
                    Tell(config.HereText, CoopOrangutan.NumberOf(e.ClientId), ToastKind.Good);
                }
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
            if (mode != LoadSceneMode.Single || scene.path == roomPath || isLeaving)
            {
                return;
            }
            if (!manager.IsListening)
            {
                if (scene.path == townPath && isLoading)
                {
                    // the host went while the town was still loading here: it is an ordinary town for one, and nothing of the session is needed
                    isLeaving = true;
                    SandboxGame.Instance.Toast(string.Format(config.HostLeftText, 1), ToastKind.Warning, config.NewsTime);
                    Destroy(gameObject);
                }
                return;
            }
            if (scene.path != townPath)
            {
                Remove();           // somebody left for another game by a way that does not ask
                return;
            }
            IsInTown = true;
            isLoading = false;
            CoopTime.Partner.Forget();
            ConceptRuntime.PauseStopsTime = false;
            ConceptRuntime.SceneRequest = OnMenuWantsScene;
            SandboxGame.Instance.Share(manager.IsServer);
            SandboxGame.Instance.Menus.ShowInvite(InviteCode, InviteText);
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
            if (!manager.IsServer || client != guest || !manager.IsListening || isLeaving)
            {
                return;             // not one of the two: the host itself, or somebody who was not let in
            }
            watch.End();
            wasLate = false;
            CoopTime.Partner.Forget();
            Tell(isLost ? config.LostText : config.LeftText, CoopOrangutan.NumberOf(client), isLost ? ToastKind.Warning : ToastKind.Info);
            isLost = false;
        }

        private void OnStopped(bool wasHost)
        {
            isOpening = false;
            early.Clear();
            admitted = default;
            if (!IsInTown || isLeaving)
            {
                return;
            }
            if (!hasPlayed)
            {
                End(WhyRefused ?? HostGoneMessage);
                return;
            }
            // the parts of the shared town have given back what they took along when they were despawned, just before this
            isLeaving = true;
            GiveBackTheMenus();
            SandboxGame.Instance.Menus.ShowInvite(null, null);
            SandboxGame.Instance.GoOnAlone();
            // a host only comes here when its own connection to the internet is gone
            bool isBroken = wasHost || isLost || (manager.DisconnectReason ?? "").Contains(SilentMessage);
            SandboxGame.Instance.Toast(string.Format(isBroken ? config.HostLostText : config.HostLeftText, wasHost ? 2 : 1), ToastKind.Warning, config.NewsTime);
            Destroy(gameObject);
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
