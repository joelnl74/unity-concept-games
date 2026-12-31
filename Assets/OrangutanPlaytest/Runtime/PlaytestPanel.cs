using System;
using System.Threading;
using System.Threading.Tasks;
using ConceptGames;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Orangutan.Playtest
{
    // The first screen: solo, a private game over the internet, and two windows on one computer. Solo never waits for anything here.
    // Private games are asked for through IPrivateGames, which contacts nobody before the player chooses to host or to join. Only the
    // separate loopback mode calls StartHost or StartClient itself. In both cases CoopSession takes over on the way into the town.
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
        [SerializeField, HideInInspector] private string packagedRevision;

        private IPrivateGames games;            // null: online play is not set up in this build
        private CancellationTokenSource opening;
        private MenuFocus startPage, sessionPage;
        private CodePad codePad;
        private SandboxOptions options;
        private StartSettings settings;
        private MenuActionLabels labels;
        private VisualElement page, safe, localControls, codeBox, backPart, erasePart, changePart, pagePart;
        private KeyChip eraseKey;
        private Label backHelp;
        private Button host, openJoin, copy, leave, wave, solo, start;
        private Label status, code, onlineHint, build;
        private string revision, inviteText;
        private bool direct, online, busy, hosting, paired, closing, localTools, transportReady, isLoadingTown, isJoinOpen;
        private float connectionDeadline, lastUpdate;
        private int waveCount, sentCount;

        public bool RelayRequested => cloud != null && cloud.EnablePrivateRelay;
        public string CloudBlockReason => cloud == null ? "No cloud config. Solo and local tests are available." :
            cloud.BlockReason(Application.cloudProjectId);

        // Read by the two-window test.
        public bool IsPaired => paired;
        public bool IsIdle => !busy && !Online && !ManagerIsBusy;
        public int WavesSent => sentCount;
        public int WavesReceived => waveCount;
        public string StatusText => status != null ? status.text : "";
        internal string InviteText => inviteText;
        internal SandboxOptions Options => options;
        internal StartSettings Settings => settings;

        /// <summary>Not in a game yet, so one step back gives it up. A host who waits for a friend is in one.</summary>
        private bool IsConnecting => opening != null || direct && !hosting && !transportReady;

        private bool ManagerIsBusy => manager != null && (manager.IsListening || manager.ShutdownInProgress);
        private bool Online => direct || online;
        private string Welcome => games != null ? "Play alone, or with one friend over the internet." : "Pick how to play.";
        private string EnvironmentName => cloud != null ? cloud.EnvironmentName : "";

#if UNITY_EDITOR
        public void StampBuildCopy(string id)
        {
            packagedRevision = id;
        }
#endif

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
            var flags = LaunchFlags.Read(Environment.GetCommandLineArgs());
            localTools = Application.isEditor || flags.LocalTools;
            localPort = flags.Port ?? localPort;
            revision = Application.isEditor ? "editor" : string.IsNullOrWhiteSpace(packagedRevision) ? null : packagedRevision;
            coop.Build = revision ?? "";
            string blocked = revision == null ? "This build has no stamp. Use the Orangutan build tool for online play." : CloudBlockReason;
            if (blocked == null)
            {
                games = new RelayGames(manager, coop, cloud, flags.Profile, relayConnectSeconds);
            }
            else if (RelayRequested)
            {
                Debug.LogWarning("Online play is off: " + blocked, this);
            }
            Bind(document.rootVisualElement);
            peer.Received += ReceiveWave;
            status.text = flags.PortProblem ?? CoopSession.TakeGoodbye() ?? Welcome;
            Refresh();
        }

        private void Bind(VisualElement root)
        {
            localControls = Find<VisualElement>(root, "localControls");
            codeBox = Find<VisualElement>(root, "codeBox");
            page = root;
            safe = Find<VisualElement>(root, "safe");
            backPart = Find<VisualElement>(root, "backPart");
            erasePart = Find<VisualElement>(root, "erasePart");
            changePart = Find<VisualElement>(root, "changePart");
            pagePart = Find<VisualElement>(root, "pagePart");
            eraseKey = Find<KeyChip>(root, "eraseKey");
            backHelp = Find<Label>(root, "backHelp");
            code = Find<Label>(root, "code");
            onlineHint = Find<Label>(root, "onlineHint");
            status = Find<Label>(root, "status");
            solo = OnClick(root, "solo", Solo);
            host = OnClick(root, "host", Host);
            openJoin = OnClick(root, "openJoin", OpenJoin);
            copy = OnClick(root, "copy", Copy);
            start = OnClick(root, "start", StartTown);
            wave = OnClick(root, "wave", Wave);
            leave = OnClick(root, "leave", Leave);
            OnClick(root, "hostLocal", () => StartLocal(true));
            OnClick(root, "joinLocal", () => StartLocal(false));
            OnClick(root, "join", Join);
            OnClick(root, "joinBack", CloseJoin);
            OnClick(root, "openSettings", OpenSettings);
            OnClick(root, "quit", ConceptRuntime.Quit);
            build = Find<Label>(root, "build");
            startPage = new MenuFocus(Find<VisualElement>(root, "idleControls"), () => { });
            sessionPage = new MenuFocus(Find<VisualElement>(root, "sessionControls"), BackFromSession);
            codePad = new CodePad(Find<VisualElement>(root, "joinControls"), Paste, CloseJoin);
            // saved at once by whichever of the two screens changes them, and read again by the town
            options = new SandboxOptions();
            settings = new StartSettings(Find<VisualElement>(root, "settings"), options, CloseSettings);
            labels = new MenuActionLabels(ConceptServices.Input);
            options.Changed += ApplyOptions;
            labels.Changed += RefreshKeys;
            ApplyOptions();
            RefreshKeys();
        }

        private T Find<T>(VisualElement root, string part) where T : VisualElement
        {
            return root.Q<T>(part) ?? throw new MissingReferenceException("PlaytestPanel.uxml needs a " + typeof(T).Name + " named \"" + part + "\" (UIDocument on " + name + ").");
        }

        private Button OnClick(VisualElement root, string part, Action action)
        {
            var button = Find<Button>(root, part);
            button.clicked += action;
            return button;
        }

        /// <summary>For tests, which never go online: private games of their own.</summary>
        internal void Use(IPrivateGames other)
        {
            games = other;
            Refresh();
        }

        private void ApplyOptions() => options.ApplyTo(page, safe);

        private void RefreshKeys()
        {
            page.Query<KeyChip>().ForEach(chip => chip.Refresh(labels));
            eraseKey.Show(labels.Device, PlayerActionLabels.GlyphOf(InputSystem.actions.FindAction(InputNames.Erase, true), labels.Device));
            ShowHelp();
        }

        private void ShowHelp()
        {
            bool isSettings = settings.IsOpen, isIdle = !Online && !busy;
            Show(changePart, isSettings);
            Show(pagePart, isSettings);
            Show(erasePart, isIdle && isJoinOpen && labels.Device != OrangutanSandbox.PromptDevice.KeyboardMouse);     // Backspace needs no telling
            Show(backPart, isSettings || !isIdle || isJoinOpen);        // from the first page there is nowhere to go back to
            backHelp.text = IsConnecting ? "Cancel" : "Back";
        }

        private void OpenSettings()
        {
            Show(Find<VisualElement>(page, "card"), false);
            settings.Open();
            ShowHelp();
        }

        private void CloseSettings()
        {
            settings.Close();
            Show(Find<VisualElement>(page, "card"), true);
            ShowHelp();
        }

        private void Refresh()
        {
            bool idle = !Online && !busy;
            bool canPlayOnline = games != null;
            host.SetEnabled(canPlayOnline);
            openJoin.SetEnabled(canPlayOnline);
            onlineHint.text = canPlayOnline ? "Your friend needs the code the host gets." : PrivateGameFault.TextOf(PrivateGameProblem.NotSetUp);
            build.text = "Build " + (revision ?? "unstamped") + "  ·  " + (canPlayOnline ? "online ready" : "solo only");
            Show(localControls, localTools);
            Show(codeBox, online && hosting);
            Show(wave, Online && !busy);
            wave.SetEnabled(paired);
            Show(start, Online && hosting && !busy);
            start.SetEnabled(coop.Phase == PlayerPhase.Room);       // the friend can come later as well
            leave.text = busy && !closing ? "Cancel" : "Leave";
            leave.SetEnabled(!closing && (opening == null || !opening.IsCancellationRequested));
            isJoinOpen &= idle;
            ShowHelp();
            if (!idle)
            {
                startPage.Close();
                codePad.Close();
                sessionPage.Open();
                return;
            }
            sessionPage.Close();
            if (isJoinOpen)
            {
                startPage.Close();
                codePad.Open();
            }
            else
            {
                codePad.Close();
                startPage.Open();
            }
        }

        private static void Show(VisualElement part, bool isShown) => part.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;

        private void Solo()
        {
            if (!busy && !Online)
            {
                playSolo.Invoke();
            }
        }

        // ------------------------------------------------------------------ two windows on this computer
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
                waveCount = sentCount = 0;
                coop.Prepare();
                var transport = (UnityTransport)manager.NetworkConfig.NetworkTransport;
                transport.SetConnectionData("127.0.0.1", (ushort)localPort, "127.0.0.1");
                hosting = asHost;
                direct = asHost ? manager.StartHost() : manager.StartClient();
                Begin(localConnectSeconds);
                status.text = direct ? (hosting ? $"Local host ready on port {localPort}. Choose Join B in the second window, now or once you are in the town." :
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
            if (direct && hosting)
            {
                sessionPage.Focus(start);
            }
        }

        private void Begin(float connectSeconds)
        {
            connectionDeadline = Time.realtimeSinceStartup + connectSeconds;
            transportReady = isLoadingTown = false;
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

        // ------------------------------------------------------------------ a private game over the internet
        private void OpenJoin()
        {
            isJoinOpen = true;
            status.text = "Type the code, paste it, or pick it key by key.";
            Refresh();
        }

        private void CloseJoin()
        {
            isJoinOpen = false;
            status.text = Welcome;
            Refresh();
            startPage.Focus(openJoin);
        }

        private void Paste() => EnterCode(ConceptClipboard.Text);

        /// <summary>A code alone, or everything Copy code gives.</summary>
        internal void EnterCode(string text)
        {
            var problem = PlaytestInvite.Read(text, revision, EnvironmentName, out string found);
            if (problem == InviteProblem.None)
            {
                codePad.Code = found;
            }
            status.text = problem == InviteProblem.None ? "Choose Join." : PrivateGameFault.TextOf(problem);
        }

        private async void Host() => await ConnectAsync(null);

        private async void Join()
        {
            if (isJoinOpen)
            {
                await ConnectAsync(codePad.Code);
            }
        }

        /// <summary>Hosts without a code, joins with one.</summary>
        private async Task ConnectAsync(string friendCode)
        {
            if (busy || Online || games == null)
            {
                return;
            }
            if (ManagerIsBusy || NetworkManager.Singleton != manager)
            {
                status.text = "The last session is still closing. Try again in a moment.";
                return;
            }
            bool wasJoinOpen = isJoinOpen;
            busy = true;
            hosting = friendCode == null;
            waveCount = sentCount = 0;
            status.text = hosting ? "Opening a private game…" : "Looking for your friend’s game…";
            var cancel = opening = new CancellationTokenSource();
            Refresh();
            string problem = null;
            try
            {
                if (hosting)
                {
                    string own = await games.HostAsync(cancel.Token);
                    inviteText = PlaytestInvite.Format(revision, EnvironmentName, own);
                    coop.InviteCode = PlaytestInvite.Show(own);
                    coop.InviteText = inviteText;
                }
                else
                {
                    await games.JoinAsync(friendCode, cancel.Token);
                }
                // It may succeed in the very moment it is given up. Then there is a game, and it has to go again.
                if (cancel.IsCancellationRequested)
                {
                    if (coop != null && coop.Phase != PlayerPhase.Room)
                    {
                        coop.End("Cancelled.");     // the town of the friend is being loaded already, and only that can turn back
                    }
                    await games.CloseAsync();
                }
            }
            catch (OperationCanceledException)
            {
                problem = "Cancelled.";
            }
            catch (Exception error)
            {
                var kind = PrivateGameFault.Of(error, Application.internetReachability == NetworkReachability.NotReachable);
                problem = PrivateGameFault.TextOf(kind);
                Debug.LogWarning($"No private game: {kind} ({PrivateGameFault.NameOf(error)})");       // never the text of the error, it may name the code
            }
            if (this == null)
            {
                return;         // in the town already, where CoopSession has taken over
            }
            if (cancel.IsCancellationRequested)
            {
                problem = "Cancelled.";
            }
            if (problem != null)
            {
                await StopManagerAsync();
                if (this == null)
                {
                    return;
                }
                ForgetInvite();
            }
            opening = null;
            busy = false;
            online = problem == null;
            isJoinOpen = wasJoinOpen;
            if (online)
            {
                Begin(relayConnectSeconds);
                code.text = hosting ? coop.InviteCode : "";
            }
            status.text = problem ?? (hosting ? "Give your friend the code. They can join now, or once you are in the town." : "Your friend let you in.");
            Refresh();
            if (online && hosting)
            {
                sessionPage.Focus(copy);
            }
        }

        private void Copy()
        {
            if (online && hosting && !busy)
            {
                ConceptClipboard.Text = inviteText;
                status.text = "Copied. Send it to your friend only.";
                sessionPage.Focus(start);
            }
        }

        // ------------------------------------------------------------------ while connected
        private void Update()
        {
            // a time in which this window itself stood still is no time spent waiting
            float now = Time.realtimeSinceStartup;
            connectionDeadline += Mathf.Max(now - lastUpdate - 1f, 0f);
            lastUpdate = now;
            if (!Online || busy)
            {
                return;
            }
            bool ready = manager != null && manager.IsListening &&
                (hosting ? manager.IsHost : manager.IsConnectedClient);
            if (!ready && manager.IsListening && coop.Phase == PlayerPhase.Loading)
            {
                if (!isLoadingTown)
                {
                    isLoadingTown = true;
                    status.text = "Your friend is in the town already. Loading it…";
                }
                return;             // a slow computer may need longer for the town than for the connection
            }
            if (!transportReady && !ready && manager.IsListening && now < connectionDeadline)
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
                status.text = !paired ? "Waiting for your friend…" : hosting ? "You are both here. Go into the town together." :
                    "You are both here. The host takes you into the town.";
                Refresh();
            }
        }

        private string EndReason()
        {
            if (!hosting && coop.WhyRefused != null)
            {
                return coop.WhyRefused;
            }
            if (coop.IsLost || (online && hosting))
            {
                return "The connection broke. Check the internet, then try again or play solo.";
            }
            if (transportReady)
            {
                return hosting ? "The session stopped. Host again or play solo." :
                    "The host closed the session. Join again or play solo.";
            }
            return direct ? $"No local host answered on port {localPort}. Choose Host A in the other window first, or give both the same -osPort." :
                PrivateGameFault.TextOf(PrivateGameProblem.NoAnswer);
        }

        private void StartTown()
        {
            if (hosting && !busy && coop.StartTown())
            {
                status.text = paired ? "Loading the town for both…" : "Loading the town. Your friend can join at any time.";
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
            waveCount++;
            if (status != null && !busy)
            {
                status.text = $"Your friend waved!  Sent {sentCount}, received {waveCount}.";
            }
        }

        // ------------------------------------------------------------------ the way out
        /// <summary>Gives up a try at once. A game that is open only shows the way out, because somebody may be in it.</summary>
        private void BackFromSession()
        {
            if (IsConnecting)
            {
                Leave();
            }
            else
            {
                sessionPage.Focus(leave);
            }
        }

        private async void Leave()
        {
            if (opening != null)
            {
                if (opening.IsCancellationRequested)
                {
                    return;
                }
                // Cancelling may end the attempt at once, and that has the last word.
                status.text = "Cancelling…";
                opening.Cancel();
                Refresh();
                return;
            }
            await CloseAsync(IsConnecting ? "Cancelled." : "You left the game.");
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
            status.text = "Closing…";
            Refresh();
            if (online)
            {
                await games.CloseAsync();
            }
            await StopManagerAsync();
            if (this == null)
            {
                return;
            }
            closing = busy = direct = online = paired = false;
            ForgetInvite();
            status.text = message;
            Refresh();
        }

        private void ForgetInvite()
        {
            coop.InviteCode = coop.InviteText = inviteText = null;
            code.text = "";
        }

        private void OnDestroy()
        {
            if (peer != null)
            {
                peer.Received -= ReceiveWave;
            }
            if (status == null)
            {
                return;
            }
            options.Changed -= ApplyOptions;
            labels.Changed -= RefreshKeys;
            labels.Dispose();
            settings.Close();
            startPage.Close();
            sessionPage.Close();
            codePad.Close();
            // On the way into the town the connection goes on, and CoopSession, which outlives this scene, ends it. Otherwise nobody would.
            if (coop == null || coop.Phase == PlayerPhase.Room)
            {
                opening?.Cancel();
                if (online)
                {
                    _ = games.CloseAsync();
                }
            }
        }
    }
}
