using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ConceptGames.FourMages
{
    /// <summary>Puts the game together: makes the fight, gives every mage a player or an AI, and steps it.</summary>
    public sealed class FourMagesGame : MonoBehaviour, IConceptGame, IPausePage
    {
        [Header("Numbers")]
        [SerializeField] private MageConfig mageConfig;
        [SerializeField] private PartyConfig partyConfig;
        [SerializeField] private WarriorConfig warriorConfig;
        [SerializeField] private EnemyConfig enemyConfig;
        [SerializeField] private ComboConfig comboConfig;
        [SerializeField] private SwarmConfig swarmConfig;
        [SerializeField] private SpellBook spellBook;
        [SerializeField] private AiMageConfig aiConfig;
        [SerializeField] private ProgressConfig progressConfig;
        [SerializeField, Tooltip("Only for a dungeon, from the top down. Empty: the fight goes from room to room.")]
        private FloorConfig[] floorConfigs;

        [Header("Scene")]
        [SerializeField] private LocalMageInput input;
        [SerializeField] private BattleView view;
        [SerializeField] private CameraFollow follow;
        [SerializeField] private BattleHudViewController hud;
        [SerializeField] private SoundView sound;
        [SerializeField] private PadRumble rumble;

        /// <summary>The camera looks at the chest of the boss, metres above its feet.</summary>
        private const float ChooseWaitSeconds = 1f;
        private const float BossHeight = 4.2f;

        private BattleRunner runner;
        private IBattleSteps steps;
        private PartyRun online;
        private DebugCommand[] debugCommands;
        private int ownSlot;
        private float lastStepTime;
        private bool isRewarded;
        private HeldSwitch keysFade;
        private HeldSwitch partyFade;
        private float rewardTime;
        private PauseMenu pauseMenu;

        public Battle Battle => runner.Battle;
        public string Title => "Four Mages";
        public string PausePageTitle => hud.SpellsTitle;
        public IReadOnlyList<DebugCommand> DebugCommands => debugCommands;

        private void Awake()
        {
            debugCommands = new[]
            {
                new DebugCommand("Start the swarm", OnStartRequested),
                new DebugCommand("Hurt my mage", () => Battle.Mages[ownSlot].TryHurt(50f)),
                new DebugCommand("Beat everybody", () => Battle.Crowd.BeatAll()),
                new DebugCommand("Heal my mage", () => Battle.Mages[ownSlot].Heal(1f))
            };
            MakeBattle();
            ConceptRuntime.Register(this);
        }

        private void OnEnable()
        {
            input.StartRequested += OnStartRequested;
            input.PauseRequested += OnPauseRequested;
            input.DeviceChanged += OnDeviceChanged;
            input.ClassRequested += OnClassRequested;
            input.RunePressed += OnRunePressed;
            hud.RestartRequested += OnRestartRequested;
            hud.SpellsClosed += OnSpellsClosed;
            if (online != null)
            {
                online.NamesChanged += OnNamesChanged;
            }
        }

        private void Start()
        {
            view.Init(Battle, ownSlot, comboConfig.ToSettings().MarkSeconds, System.Array.ConvertAll(floorConfigs, floor => floor.DoorsPrefab));
            sound.Init(Battle, ownSlot);
            hud.Bind(Battle, spellBook, view.Look, ownSlot, online?.Names, online is { IsTest: true });
            OnDeviceChanged();
            PadMenu.Prepare();
        }

        private void FixedUpdate()
        {
            Mage own = Battle.Mages[ownSlot];
            // Online the fight goes on while you are in the menu, so your mage waits
            steps.Offer(ConceptRuntime.Paused
                ? new MageCommand { AimPoint = own.AimPoint }
                : input.NextCommand(own, Battle.Crowd));
            while (steps.TryStep(runner))
            {
                lastStepTime = Time.fixedTime;
                view.PlayEvents();
                sound.PlayEvents();
                rumble.Play(Battle.Events, ownSlot);
            }
            if (Battle.IsOver && !isRewarded)
            {
                isRewarded = true;
                rewardTime = Time.unscaledTime;
                if (online != null)
                {
                    online.IsOver = true;
                }
                Reward();
            }
        }

        private void Update()
        {
            sound.Show(Time.unscaledDeltaTime);
            rumble.Show(input.Pad, Time.unscaledDeltaTime);
            if (ConceptRuntime.Paused && input.Pad != null)
            {
                PadMenu.KeepSelection();
            }
            follow.LookAt(Battle.Mages[ownSlot].AimPoint);
            int boss = Battle.Crowd.FindBoss();
            follow.KeepInView(boss < 0 ? null : Battle.Crowd.Enemies[boss].Position + Vector2.up * BossHeight);
            view.Show(Mathf.Clamp01((Time.time - lastStepTime) / Time.fixedDeltaTime), Time.deltaTime);
            LookConfig look = view.Look;
            hud.FadeKeys(keysFade.Show(view.IsNeeded(follow.PlaceOf(look.KeysArea)), look.PanelHoldSeconds, Time.deltaTime));
            hud.FadeParty(partyFade.Show(view.IsNeeded(follow.PlaceOf(look.PartyArea)), look.PanelHoldSeconds, Time.deltaTime));
        }

        private void OnDisable()
        {
            input.StartRequested -= OnStartRequested;
            input.PauseRequested -= OnPauseRequested;
            input.DeviceChanged -= OnDeviceChanged;
            input.ClassRequested -= OnClassRequested;
            input.RunePressed -= OnRunePressed;
            hud.RestartRequested -= OnRestartRequested;
            hud.SpellsClosed -= OnSpellsClosed;
            if (online != null)
            {
                online.NamesChanged -= OnNamesChanged;
            }
        }

        private void OnDestroy()
        {
            ConceptRuntime.KeepsRunningInMenu = false;
            // The other games have the same menu. When the whole game closes it may be gone already
            if (pauseMenu != null)
            {
                pauseMenu.NameResumeButton(null);
            }
            PadMenu.Release();
            ConceptRuntime.Unregister(this);
        }

        public void OnPauseChanged(bool paused)
        {
        }

        public bool OnBack() => false;

        public void ShowPausePage() => hud.ShowSpells();

        public void HidePausePage() => hud.HideSpells();

        public string DebugStatus()
        {
            BattleScore score = Battle.Score;
            return $"{Battle.Room.title}, {Battle.Phase}, wave {Battle.WaveNumber}, {Battle.Crowd.SkeletonCount} skeletons\n" +
                $"Party combos: you finished {score.FinishedByPlayer}, you set up {score.SetUpByPlayer}, " +
                $"AI only {score.BetweenAiMages}\n" +
                $"Alone {score.Alone}, missed marks {score.MissedMarks}, " +
                $"casts {score.PlayerCasts}, miscasts {score.PlayerMiscasts}";
        }

        /// <summary>Win or lose, everybody learns something from a run through the dungeon.</summary>
        private void Reward()
        {
            if (Battle.Floor == null)
            {
                return;
            }
            HeroClass hero = Battle.Mages[ownSlot].Class;
            int gained = progressConfig.ExperienceFor(Battle.FloorsFinished, Battle.Floor.WonShare);
            ProgressSave save = ProgressSave.Load();
            save.Add(hero, gained);
            if (online is not { IsTest: true })
            {
                save.Save();
            }
            hud.ShowProgress(progressConfig, save, hero, gained);
        }

        private HeroProgress[] LoadProgress(HeroClass[] classes)
        {
            if (online != null)
            {
                return online.Progress;
            }
            var players = new HeroProgress[Battle.PartySize];
            var isPerson = new bool[Battle.PartySize];
            players[ownSlot] = ProgressSave.Load().Of(classes[ownSlot], progressConfig);
            isPerson[ownSlot] = true;
            return HeroProgress.FillParty(players, isPerson, classes);
        }

        /// <summary>This player and three friends of the computer, who fill in what the player is not.</summary>
        private HeroClass[] MakePartyAlone()
        {
            var classes = new HeroClass[Battle.PartySize];
            var isPerson = new bool[Battle.PartySize];
            classes[ownSlot] = ClassChoice.Load();
            isPerson[ownSlot] = true;
            FriendClasses.Fill(classes, isPerson, partyConfig.Wanted);
            return classes;
        }

        private void MakeBattle()
        {
            online = PartyRun.Next;
            PartyRun.Next = null;
            ownSlot = online?.OwnSlot ?? 0;
            steps = online?.Steps ?? new SoloSteps(ownSlot);
            ConceptRuntime.KeepsRunningInMenu = online != null;
            HeroClass[] classes = online?.Heroes ?? MakePartyAlone();
            var settings = new BattleSettings(
                mageConfig.ToSettings(), enemyConfig.ToSettings(), comboConfig.ToSettings(),
                swarmConfig.ToSettings(), spellBook.ToSettings(), System.Array.ConvertAll(floorConfigs, floor => floor.ToSettings()),
                partyConfig.ToSettings(classes, progressConfig, LoadProgress(classes)), warriorConfig.ToSettings(), progressConfig.Talents);
            runner = new BattleRunner(settings, aiConfig, online?.Seed ?? System.Environment.TickCount, Time.fixedDeltaTime);
        }

        private void OnStartRequested()
        {
            if (Battle.IsOver)
            {
                OnRestartRequested();
                return;
            }
            if (Battle.Phase != BattlePhase.Practice && input.Pad != null)
            {
                // The same button of a controller is the menu during a fight, as in most games
                OnPauseRequested();
                return;
            }
            Battle.StartSwarm();
        }

        /// <summary>Before the first fight you can still change. Later the same button of a controller is the menu.</summary>
        private void OnClassRequested()
        {
            bool isStart = Battle.Floor != null ? Battle.RoomNumber == 0 && Battle.Floor.Begun == 0 : Battle.Phase == BattlePhase.Practice;
            // Online everybody chose in the lobby
            if (isStart && online == null)
            {
                ClassChoice.Save(Battle.Mages[ownSlot].Class == HeroClass.Warrior ? HeroClass.Mage : HeroClass.Warrior);
                ConceptRuntime.ReloadCurrentScene();
            }
            else if (input.Pad != null)
            {
                OnPauseRequested();
            }
        }

        /// <summary>After a run the same buttons choose a talent. Not at once: you may still be fighting.</summary>
        private void OnRunePressed(int button)
        {
            if (isRewarded && Time.unscaledTime - rewardTime > ChooseWaitSeconds)
            {
                hud.ChooseTalent(button);
            }
        }

        private void OnPauseRequested() => ConceptServices.Pause.Toggle();

        private void OnSpellsClosed() => ConceptServices.Pause.ClosePage();

        private void OnDeviceChanged()
        {
            Gamepad pad = PadButtons.ShownFor(input.Pad, Gamepad.current, PadButtons.IsSteamDeck);
            string[] names = pad == null ? null : PadButtons.NamesOf(pad);
            hud.ShowButtons(names);
            pauseMenu = ConceptServices.Pause;
            pauseMenu.NameResumeButton(names?[PadButtons.Back]);
        }

        private void OnNamesChanged() => hud.ShowNames(online.Names);

        private void OnRestartRequested()
        {
            if (online != null)
            {
                online.Finish();
                return;
            }
            ConceptRuntime.ReloadCurrentScene();
        }
    }
}
