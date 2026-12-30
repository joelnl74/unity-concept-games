using System;
using System.Threading.Tasks;
using OrangutanSandbox.Coop;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace Orangutan.Playtest
{
    // This control panel stays active in the authored playtest scene.
    // MPS owns online startup. Only separate loopback mode calls StartHost or StartClient.
    public sealed class PlaytestPanel : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private NetworkManager manager;
        [SerializeField] private PeerWave peer;
        [SerializeField, Tooltip("Takes over once both players go into the town")]
        private CoopSession coop;
        [SerializeField] private UnityEvent playSolo;
        [SerializeField] private PlaytestCloudConfig cloud;
        [SerializeField, Range(LaunchFlags.LowestPort, LaunchFlags.HighestPort), Tooltip("Port for two windows on this computer. Start both with -osLocal -osPort to use another one")]
        private int localPort = 7777;
        [SerializeField, Min(1), Tooltip("Seconds Join B waits for a host on this computer")]
        private float localConnectSeconds = 8f;
        [SerializeField, Min(1), Tooltip("Seconds to wait for the private online connection")]
        private float relayConnectSeconds = 30f;
        private string initializedTarget;

        public bool RelayRequested => cloud != null && cloud.EnablePrivateRelay;
        public string CloudBlockReason => cloud == null ? "No cloud config. Solo and local tests are available." :
            cloud.BlockReason(Application.cloudProjectId);
        private string Target => Application.cloudProjectId + "/" + cloud.EnvironmentName;
        private bool CanOpenRelay => revision != null && CloudBlockReason == null;

        // Read by the local two-window test.
        public bool IsPaired => paired;
        public bool IsIdle => !busy && !Online && !ManagerIsBusy;
        public int WavesSent => sentCount;
        public int WavesReceived => waveCount;
        public string StatusText => status != null ? status.text : "";
        private bool ManagerIsBusy => manager != null && (manager.IsListening || manager.ShutdownInProgress);

        private VisualElement idleControls, sessionControls, localControls;
        private Button host, join, copy, leave, wave, solo, hostLocal, joinLocal, start;
        private bool direct;
        private bool Online => direct || session != null;
        private bool localTools;
        private TextField invite;
        private Label status;
        [SerializeField, HideInInspector] private string packagedRevision;
        private string revision;
        private float connectionDeadline;
        private bool transportReady;

#if UNITY_EDITOR
        public void StampBuildCopy(string id)
        {
            packagedRevision = id;
        }
#endif
        private ISession session;
        private bool busy, hosting, paired, cancelRequested, closing;
        private int waveCount, sentCount;

        public bool HasBindings => document != null && document.visualTreeAsset != null &&
            document.panelSettings != null && manager != null && manager.NetworkConfig != null &&
            manager.NetworkConfig.NetworkTransport is UnityTransport &&
            manager.NetworkConfig.EnableSceneManagement && peer != null && coop != null && coop.HasBindings &&
            playSolo != null && playSolo.GetPersistentEventCount() > 0 &&
            playSolo.GetPersistentTarget(0) != null;

        private void Start()
        {
            if (!HasBindings)
            {
                Debug.LogError("PlaytestPanel needs UI, NGO/UTP, scene management, PeerWave and a solo action.", this);
                return;
            }
            // Coming back from the solo game, the mouse may still be locked and hidden.
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            var root = document.rootVisualElement;
            idleControls = root.Q("idleControls");
            sessionControls = root.Q("sessionControls");
            localControls = root.Q("localControls");
            host = root.Q<Button>("host");
            join = root.Q<Button>("join");
            copy = root.Q<Button>("copy");
            leave = root.Q<Button>("leave");
            wave = root.Q<Button>("wave");
            solo = root.Q<Button>("solo");
            hostLocal = root.Q<Button>("hostLocal");
            joinLocal = root.Q<Button>("joinLocal");
            start = root.Q<Button>("start");
            var flags = LaunchFlags.Read(Environment.GetCommandLineArgs());
            localTools = Application.isEditor || flags.LocalTools;
            localPort = flags.Port ?? localPort;
            invite = root.Q<TextField>("invite");
            status = root.Q<Label>("status");
            var build = root.Q<Label>("build");
            if (idleControls == null || sessionControls == null || localControls == null || start == null || hostLocal == null || joinLocal == null || host == null || join == null || copy == null || leave == null || wave == null ||
                solo == null || invite == null || status == null || build == null)
            {
                Debug.LogError("PlaytestPanel.uxml is missing a required named control.", this);
                return;
            }
            revision = Application.isEditor ? "editor" : packagedRevision;
            if (string.IsNullOrWhiteSpace(revision)) { revision = null; }
            build.text = "Build   /   " + (revision ?? "unstamped") + "   /   " +
                (CanOpenRelay ? cloud.EnvironmentName : "offline");
            hostLocal.clicked += HostLocal;
            joinLocal.clicked += JoinLocal;
            host.clicked += Host;
            join.clicked += Join;
            copy.clicked += Copy;
            leave.clicked += Leave;
            wave.clicked += Wave;
            solo.clicked += Solo;
            start.clicked += StartTown;
            peer.Received += ReceiveWave;
            status.text = CloudBlockReason ?? (revision == null ? "Use the Orangutan build tool for online play." :
                "Host a private game or paste a friend’s invite.");
            status.text = CoopSession.TakeGoodbye() ?? status.text;
            if (flags.PortProblem != null)
            {
                status.text = flags.PortProblem;
            }
            Refresh();
        }

        private void Refresh()
        {
            bool online = Online;
            bool idle = !online && !busy;
            idleControls.style.display = idle ? DisplayStyle.Flex : DisplayStyle.None;
            sessionControls.style.display = idle ? DisplayStyle.None : DisplayStyle.Flex;
            localControls.style.display = localTools ? DisplayStyle.Flex : DisplayStyle.None;
            host.SetEnabled(idle && CanOpenRelay);
            join.SetEnabled(idle && CanOpenRelay);
            solo.SetEnabled(idle);
            invite.SetEnabled(idle && CanOpenRelay);
            copy.style.display = session != null && hosting ? DisplayStyle.Flex : DisplayStyle.None;
            wave.style.display = online ? DisplayStyle.Flex : DisplayStyle.None;
            wave.SetEnabled(paired && !busy);
            start.style.display = direct && hosting ? DisplayStyle.Flex : DisplayStyle.None;
            start.SetEnabled(paired && !busy);
            leave.text = busy && !closing ? "Cancel" : "Leave session";
            leave.SetEnabled(!closing && !cancelRequested);
        }

        private void Solo()
        {
            if (!busy && !Online)
            {
                playSolo.Invoke();
            }
        }

        private void HostLocal() => StartLocal(true);
        private void JoinLocal() => StartLocal(false);

        private void StartLocal(bool asHost)
        {
            if (!localTools || Online || busy)
            {
                return;
            }
            if (ManagerIsBusy || NetworkManager.Singleton != manager)
            {
                status.text = "The last session is still closing. Try again in a moment.";
                return;
            }
            // Direct test mode never initializes a Unity Services session.
            try
            {
                coop.Prepare();
                var transport = (UnityTransport)manager.NetworkConfig.NetworkTransport;
                transport.SetConnectionData("127.0.0.1", (ushort)localPort, "127.0.0.1");
                hosting = asHost;
                direct = asHost ? manager.StartHost() : manager.StartClient();
                connectionDeadline = Time.realtimeSinceStartup + localConnectSeconds;
                transportReady = false;
                waveCount = sentCount = 0;
                status.text = direct ? (hosting ? $"Local host ready on port {localPort}. Choose Join B in the second window." :
                    $"Looking for a local host on port {localPort}…") : LocalStartProblem(asHost);
            }
            catch (Exception error)
            {
                status.text = LocalStartProblem(asHost);
                Debug.LogWarning("Direct connection failed: " + error.GetType().Name);
                if (manager.IsListening) { manager.Shutdown(); }
                direct = false;
            }
            Refresh();
        }

        private string LocalStartProblem(bool asHost)
        {
            return asHost ? $"Port {localPort} is already in use. Close the other host, or start both windows with another -osPort." :
                "Could not start the local connection. Close other test windows and try again.";
        }

        // Presses a button the way the keyboard does. False when a player could not press it right now.
        internal bool Press(string control)
        {
            var button = status != null ? document.rootVisualElement.Q<Button>(control) : null;
            if (button == null || !button.enabledInHierarchy)
            {
                return false;
            }
            for (VisualElement shown = button; shown != null; shown = shown.parent)
            {
                if (shown.style.display == DisplayStyle.None)
                {
                    return false;
                }
            }
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
            return true;
        }

        private async void Host()
        {
            await ConnectAsync(true, null);
        }

        private async void Join()
        {
            if (!CanOpenRelay)
            {
                return;
            }
            switch (PlaytestInvite.Read(invite.value, revision, cloud.EnvironmentName, out string code))
            {
                case InviteProblem.None:
                    await ConnectAsync(false, code);
                    break;
                case InviteProblem.OtherBuild:
                    status.text = "Different build. Download both platforms from the same run.";
                    break;
                case InviteProblem.OtherEnvironment:
                    status.text = "Different test environment. Get matching playtest builds.";
                    break;
                default:
                    status.text = "Paste the complete invite from Copy invite.";
                    break;
            }
        }

        private async Task ConnectAsync(bool asHost, string code)
        {
            if (busy || Online || !CanOpenRelay)
            {
                return;
            }
            if (ManagerIsBusy || NetworkManager.Singleton != manager)
            {
                status.text = "Check the active NetworkManager or finish the previous session.";
                return;
            }
            busy = true;
            hosting = asHost;
            cancelRequested = false;
            status.text = "Connecting to Unity Services…";
            Refresh();
            try
            {
                string requestedTarget = Target;
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                {
                    var init = new InitializationOptions();
                    init.SetEnvironmentName(cloud.EnvironmentName);
                    init.SetProfile(cloud.TestProfile);
                    await UnityServices.InitializeAsync(init);
                    initializedTarget = requestedTarget;
                }
                // A pre-existing bootstrap must prove which project/environment it used.
                // This standalone panel has no way to verify an unrelated initializer.
                if (this == null || cancelRequested)
                {
                    return;
                }
                if (UnityServices.State != ServicesInitializationState.Initialized ||
                    initializedTarget != requestedTarget || !CanOpenRelay ||
                    Target != requestedTarget || AuthenticationService.Instance.Profile != cloud.TestProfile)
                {
                    status.text = "Unverified Unity Services target. Check the playtest bootstrap and restart.";
                    return;
                }
                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }
                if (this == null || cancelRequested)
                {
                    return;
                }
                if (!CanOpenRelay || Target != requestedTarget ||
                    AuthenticationService.Instance.Profile != cloud.TestProfile)
                {
                    status.text = "Playtest profile or target changed. Restart the application.";
                    return;
                }
                status.text = asHost ? "Opening private Relay session…" : "Joining your friend…";
                ISession created;
                if (asHost)
                {
                    var options = new SessionOptions { MaxPlayers = 2, IsPrivate = true }.WithRelayNetwork();
                    created = await MultiplayerService.Instance.CreateSessionAsync(options);
                }
                else
                {
                    created = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
                }
                if (this == null || cancelRequested)
                {
                    await DisposeSessionAsync(created, asHost);
                    return;
                }
                session = created;
                connectionDeadline = Time.realtimeSinceStartup + relayConnectSeconds;
                transportReady = false;
                invite.value = asHost ? PlaytestInvite.Format(revision, cloud.EnvironmentName, session.Code) : "";
                status.text = asHost ? "Copy your invite and send it privately." : "Waiting for the host scene…";
                waveCount = sentCount = 0;
            }
            catch (Exception error)
            {
                if (this != null)
                {
                    status.text = "Could not connect. Check the invite, capacity and network, then retry.";
                    Debug.LogWarning("Playtest connection failed: " + error.GetType().Name);
                    await StopManagerAsync();
                }
            }
            finally
            {
                busy = false;
                if (this != null)
                {
                    if (cancelRequested)
                    {
                        status.text = "Cancelled. Ready to retry.";
                    }
                    cancelRequested = false;
                    Refresh();
                }
            }
        }

        private void Update()
        {
            if (!Online || busy)
            {
                return;
            }
            bool ready = manager != null && manager.IsListening &&
                (hosting ? manager.IsHost : manager.IsConnectedClient);
            if (!transportReady && !ready && manager.IsListening && Time.realtimeSinceStartup < connectionDeadline)
            {
                return;
            }
            if (!ready)
            {
                _ = CloseAsync(EndReason());
                return;
            }
            transportReady = true;
            bool connected = peer.IsSpawned && (!hosting || manager.ConnectedClientsIds.Count == 2);
            if (connected != paired)
            {
                paired = connected;
                status.text = !paired ? "Waiting for a partner…" : hosting ? "Two players connected. Go into the town together." :
                    "Two players connected. The host takes you both into the town.";
                Refresh();
            }
        }

        private string EndReason()
        {
            if (!hosting && coop.WhyRefused != null)
            {
                return coop.WhyRefused;
            }
            if (transportReady)
            {
                return hosting ? "The session stopped. Host again or play solo." :
                    "The host closed the session. Join again or play solo.";
            }
            return direct ? $"No local host answered on port {localPort}. Choose Host A in the other window first, or give both the same -osPort." :
                "The connection did not open in time. Try again or play solo.";
        }

        private void Copy()
        {
            if (session != null && hosting && !busy)
            {
                GUIUtility.systemCopyBuffer = invite.value;
                status.text = "Invite copied. Send it privately.";
            }
        }

        private void StartTown()
        {
            if (paired && hosting && !busy && coop.StartTown())
            {
                status.text = "Loading the town for both…";
                start.SetEnabled(false);
            }
        }

        private void Wave()
        {
            if (paired && !busy)
            {
                peer.SendWave();
                sentCount++;
                status.text = $"Wave sent.  Sent {sentCount}, received {waveCount}.";
            }
        }

        private void ReceiveWave()
        {
            if (status != null && !busy)
            {
                waveCount++;
                status.text = $"Your friend waved!  Sent {sentCount}, received {waveCount}.";
            }
        }

        private async void Leave()
        {
            if (busy)
            {
                cancelRequested = true;
                status.text = "Cancelling after the current service request…";
                Refresh();
                return;
            }
            await CloseAsync("Session ended. Ready to play.");
        }

        private static async Task DisposeSessionAsync(ISession active, bool host)
        {
            if (host)
            {
                await active.AsHost().DeleteAsync();
            }
            else
            {
                await active.LeaveAsync();
            }
        }

        // The next Host or Join needs the port and the manager back, so wait until both are really free.
        private async Task StopManagerAsync()
        {
            if (manager != null && manager.IsListening)
            {
                manager.Shutdown();
            }
            while (this != null && ManagerIsBusy)
            {
                await Awaitable.NextFrameAsync();
            }
        }

        private async Task CloseAsync(string message)
        {
            if (!Online || closing)
            {
                return;
            }
            closing = busy = true;
            var active = session;
            session = null;
            direct = false;
            paired = false;
            if (this != null)
            {
                invite.value = "";
                status.text = "Closing session…";
                Refresh();
            }
            try
            {
                if (active != null)
                {
                    await DisposeSessionAsync(active, hosting);
                }
            }
            catch (Exception error)
            {
                message = "Disconnected. Service cleanup was not confirmed. Restart if retry fails.";
                Debug.LogWarning("Session cleanup failed: " + error.GetType().Name);
            }
            finally
            {
                await StopManagerAsync();
                busy = closing = false;
                if (this != null)
                {
                    status.text = message;
                    Refresh();
                }
            }
        }

        private void OnDestroy()
        {
            cancelRequested = true;
            if (peer != null)
            {
                peer.Received -= ReceiveWave;
            }
            if (host != null) { host.clicked -= Host; }
            if (join != null) { join.clicked -= Join; }
            if (copy != null) { copy.clicked -= Copy; }
            if (leave != null) { leave.clicked -= Leave; }
            if (wave != null) { wave.clicked -= Wave; }
            if (solo != null) { solo.clicked -= Solo; }
            if (start != null) { start.clicked -= StartTown; }
            if (hostLocal != null) { hostLocal.clicked -= HostLocal; }
            if (joinLocal != null) { joinLocal.clicked -= JoinLocal; }
            // A direct connection goes on into the town. CoopSession, which outlives this scene, ends it when another scene opens.
            if (session != null)
            {
                _ = CloseAsync("Closed.");
            }
        }
    }
}
