using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// Keeps the connection of a party while the scenes change, and takes the party from the lobby into the dungeon
    /// and back. Goes away when the player opens something else.
    /// </summary>
    public sealed partial class PartyOnline : MonoBehaviour
    {
        private const float QuitSeconds = 3f;
        private const string NameKey = "FourMages.PlayerName";
        private const string HeroKey = "FourMages.Hero";

        [SerializeField] private NetworkManager manager;
        [SerializeField] private UnityTransport transport;
        [SerializeField] private OnlineConfig config;

        private readonly Dictionary<ulong, PartySeat> expected = new Dictionary<ulong, PartySeat>();
        private readonly OnlineFlags flags = new OnlineFlags();
        private CancellationTokenSource leaving;
        private SessionStarter starter;
        private RelaySessions sessions;
        private PartyLink link;
        private SlowLink slowLink;
        private PilotedSteps piloted;
        private bool awaitsDungeon;
        private bool isQuitting;
        private bool hasStartedByFlag;

        /// <summary>The one that lives through the scenes. Null outside the lobby and its runs.</summary>
        [AutoStaticsCleanup]
        public static PartyOnline Current { get; private set; }

        /// <summary>Something that the lobby shows is different.</summary>
        public event Action Changed;

        /// <summary>Null while this player is in no party.</summary>
        public PartyRoom Room { get; private set; }

        /// <summary>What friends type to join. Empty for a guest and for a direct connection.</summary>
        public string Code { get; private set; } = string.Empty;
        public bool IsConnecting { get; private set; }

        /// <summary>Why the last attempt failed or the party ended.</summary>
        public OnlineFault Fault { get; private set; }
        public string PlayerName { get; private set; }
        public HeroClass Hero { get; private set; }
        public bool CanChooseHero => config.HasWarrior;

        /// <summary>What this player has earned with the class they chose.</summary>
        private HeroProgress Progress => flags.Level > 0
            ? new HeroProgress(flags.Level, ~0).Clamped(Hero) : ProgressSave.Load().Of(Hero, config.Progress);

        private void Awake()
        {
            Current = this;
            DontDestroyOnLoad(gameObject);
            leaving = new CancellationTokenSource();
            starter = new SessionStarter(manager, config.ConnectSeconds);
            sessions = new RelaySessions(config, starter, flags.Profile);
            PlayerName = flags.Name ?? PlayerPrefs.GetString(NameKey, string.Empty);
            Hero = flags.IsWarrior ? HeroClass.Warrior : (HeroClass)PlayerPrefs.GetInt(HeroKey, 0);
            if (!CanChooseHero)
            {
                Hero = HeroClass.Mage;
            }
            manager.ConnectionApprovalCallback = Approve;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            manager.OnConnectionEvent += OnConnectionEvent;
            manager.OnClientStopped += OnStopped;
            Application.wantsToQuit += OnWantsToQuit;
        }

        private void Start() => FollowFlags();

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            manager.OnConnectionEvent -= OnConnectionEvent;
            manager.OnClientStopped -= OnStopped;
            Application.wantsToQuit -= OnWantsToQuit;
        }

        private void OnDestroy()
        {
            leaving.Cancel();
            leaving.Dispose();
            CloseRoom();
            _ = sessions.CloseAsync();
            if (Current == this)
            {
                Current = null;
            }
        }

        public void Choose(string playerName, HeroClass hero)
        {
            PlayerName = PartyRoom.Tidy(playerName);
            Hero = hero;
            PlayerPrefs.SetString(NameKey, PlayerName);
            PlayerPrefs.SetInt(HeroKey, (int)hero);
            Room?.Choose(PlayerName, hero, Progress);
            Changed?.Invoke();
        }

        public void Host() => _ = ConnectAsync(async () => Code = await sessions.HostAsync(leaving.Token));

        public void Join(string code)
        {
            string tidy = code.Trim().ToUpperInvariant();
            if (tidy.Length == 0)
            {
                Fail(OnlineFault.WrongCode);
                return;
            }
            _ = ConnectAsync(() => sessions.JoinAsync(tidy, leaving.Token));
        }

        /// <summary>Host only.</summary>
        public void BeginRun() => Room.BeginRun(Environment.TickCount);

        /// <summary>The same dungeon and the same class with three friends of the computer, and no connection.</summary>
        public void PlayAlone()
        {
            ClassChoice.Save(Hero);
            ConceptRuntime.LoadScene(config.DungeonScene);
        }

        /// <summary>Out of the party. The lobby stays open.</summary>
        public void Leave() => _ = LeaveAsync(OnlineFault.None);

        private async Task ConnectAsync(Func<Task> connect)
        {
            if (IsConnecting || Room != null)
            {
                return;
            }
            IsConnecting = true;
            Fault = OnlineFault.None;
            Changed?.Invoke();
            try
            {
                manager.NetworkConfig.ConnectionData = new PartyTicket(PlayerName, Hero, Progress).ToBytes();
                await connect();
                IsConnecting = false;
            }
            catch (Exception error)
            {
                IsConnecting = false;
                if (this == null || error is OperationCanceledException)
                {
                    return;
                }
                Debug.LogWarning($"No party: {OnlineFaults.NameOf(error)} {(error as OnlineException)?.Fault}");
                await LeaveAsync(OnlineFaults.Of(error, Application.internetReachability == NetworkReachability.NotReachable));
                return;
            }
            Changed?.Invoke();
        }

        private async Task LeaveAsync(OnlineFault fault)
        {
            CloseRoom();
            Code = string.Empty;
            Task closed = sessions.CloseAsync();
            await starter.StopAsync();
            await closed;
            if (this != null)
            {
                Fail(fault);
            }
        }

        private void Fail(OnlineFault fault)
        {
            Fault = fault;
            Changed?.Invoke();
        }

        private void OpenRoom()
        {
            link = new PartyLink(manager);
            slowLink = flags.Lag > 0 ? new SlowLink(link, flags.Lag / 1000.0) : null;
            Room = new PartyRoom(slowLink ?? (IPartyLink)link, manager.LocalClientId, NetworkManager.ServerClientId, PlayerName, Hero, Progress,
                config.Party.Wanted);
            Room.Changed += OnRoomChanged;
            Room.RunBegan += OnRunBegan;
            Room.RunEnded += OnRunEnded;
            Changed?.Invoke();
        }

        private void CloseRoom()
        {
            expected.Clear();
            Room?.Dispose();
            link?.Dispose();
            Room = null;
            link = null;
            slowLink = null;
        }

        private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool isHost = request.ClientNetworkId == NetworkManager.ServerClientId;
            bool isReadable = PartyTicket.TryRead(request.Payload, out PartyTicket ticket);
            int people = 0;
            for (int i = 0; Room != null && i < Battle.PartySize; i++)
            {
                people += Room.SeatAt(i).Player.HasValue ? 1 : 0;
            }
            OnlineFault fault = isHost ? OnlineFault.None
                : !isReadable || !ticket.IsSameGame ? OnlineFault.OtherVersion
                : people + expected.Count >= Battle.PartySize ? OnlineFault.Full : OnlineFault.None;
            response.Approved = fault == OnlineFault.None;
            response.Reason = fault.ToString();
            response.CreatePlayerObject = false;
            if (response.Approved && !isHost)
            {
                expected[request.ClientNetworkId] = new PartySeat { Name = ticket.Name, Hero = ticket.Hero, Progress = ticket.Progress };
            }
        }

        private void OnConnectionEvent(NetworkManager _, ConnectionEventData data)
        {
            bool isOwn = data.ClientId == manager.LocalClientId;
            if (data.EventType == ConnectionEvent.ClientConnected && isOwn && Room == null)
            {
                OpenRoom();
            }
            else if (data.EventType == ConnectionEvent.ClientConnected && manager.IsHost && expected.Remove(data.ClientId, out PartySeat seat))
            {
                Room.TryArrive(data.ClientId, seat.Name, seat.Hero, seat.Progress);
            }
            else if (data.EventType == ConnectionEvent.ClientDisconnected && manager.IsHost && !isOwn)
            {
                expected.Remove(data.ClientId);
                Room?.Leave(data.ClientId);
            }
        }

        private void OnStopped(bool wasHost)
        {
            if (Room == null || IsConnecting || isQuitting)
            {
                return;
            }
            // Nobody here asked for it: the connection is gone
            bool isInDungeon = SceneManager.GetActiveScene().name != config.LobbyScene;
            _ = LeaveAsync(wasHost ? OnlineFault.NoInternet : OnlineFault.HostLeft);
            if (isInDungeon)
            {
                ConceptRuntime.LoadScene(config.LobbyScene);
            }
        }

        private void OnRoomChanged()
        {
            Changed?.Invoke();
            int people = 0;
            for (int i = 0; i < Battle.PartySize; i++)
            {
                people += Room.SeatAt(i).Player.HasValue ? 1 : 0;
            }
            if (Room.IsHost && !Room.IsRunning && !hasStartedByFlag && flags.PeopleToStart > 0 && people >= flags.PeopleToStart)
            {
                hasStartedByFlag = true;
                BeginRun();
            }
        }

        private void OnRunBegan(PartyRun run)
        {
            if (flags.IsPiloted)
            {
                piloted = new PilotedSteps(run.Steps, config.MakePilot(run.OwnSlot, run.OwnSlot), Time.fixedDeltaTime);
                run.Steps = piloted;
                run.IsTest = true;
            }
            run.Finished += Room.EndRun;
            if (flags.BackSeconds > 0)
            {
                GoBackAfter(run, flags.BackSeconds);
            }
            PartyRun.Next = run;
            awaitsDungeon = true;
            ConceptRuntime.LoadScene(config.DungeonScene);
        }

        private static async void GoBackAfter(PartyRun run, float seconds)
        {
            while (!run.IsOver)
            {
                await Awaitable.NextFrameAsync();
            }
            await Awaitable.WaitForSecondsAsync(seconds);
            run.Finish();
        }

        private void OnRunEnded() => ConceptRuntime.LoadScene(config.LobbyScene);

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == config.LobbyScene)
            {
                // A run gives experience and talents: the others have to know before the next one
                Room?.Choose(PlayerName, Hero, Progress);
                return;
            }
            bool isDungeon = scene.name == config.DungeonScene;
            if (isDungeon && awaitsDungeon)
            {
                awaitsDungeon = false;
            }
            else if (isDungeon && Room != null)
            {
                // "Restart this game" in the menu: for a party that is the lobby
                Room.EndRun();
            }
            else
            {
                _ = starter.StopAsync();
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            slowLink?.Deliver(Time.realtimeSinceStartupAsDouble);
            if (flags.IsPiloted && Time.frameCount % 600 == 0 && Room != null)
            {
                Debug.Log($"Party: {Room.Report}, {piloted?.Report}, {1f / Time.smoothDeltaTime:0} frames per second");
            }
        }

        private void FollowFlags()
        {
            AudioListener.volume = flags.IsSilent ? 0f : 1f;
            if (flags.IsDirectHost || flags.IsDirectGuest)
            {
                transport.SetConnectionData("127.0.0.1", config.DirectPort);
                _ = ConnectAsync(() => starter.StartAsync(flags.IsDirectGuest, leaving.Token));
            }
            else if (flags.IsRelayHost)
            {
                _ = ConnectAsync(async () =>
                {
                    Code = await sessions.HostAsync(leaving.Token);
                    File.WriteAllText(flags.CodeFile, Code);
                });
            }
            else if (flags.IsRelayGuest)
            {
                Join(File.ReadAllText(flags.CodeFile));
            }
        }

        /// <summary>Closing the window would leave the session open for a while, and a friend waiting for it.</summary>
        private bool OnWantsToQuit()
        {
            if (isQuitting || Room == null)
            {
                return true;
            }
            isQuitting = true;
            QuitWhenClosed(sessions.CloseAsync());
            return false;
        }

        private static async void QuitWhenClosed(Task closed)
        {
            float end = Time.realtimeSinceStartup + QuitSeconds;
            while (!closed.IsCompleted && Time.realtimeSinceStartup < end)
            {
                await Awaitable.NextFrameAsync();
            }
            Application.Quit();
        }
    }
}
