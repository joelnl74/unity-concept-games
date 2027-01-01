using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Puts the game together: makes the fight, gives every mage a player or an AI, and steps it.</summary>
    public sealed class FourMagesGame : MonoBehaviour, IConceptGame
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
        private const float BossHeight = 3.3f;

        private readonly MageCommand[] commands = new MageCommand[Battle.PartySize];
        private AiParty friends;
        private DebugCommand[] debugCommands;
        private int ownSlot;

        public Battle Battle { get; private set; }
        public string Title => "Four Mages";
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
            hud.RestartRequested += OnRestartRequested;
        }

        private void Start()
        {
            view.Init(Battle, ownSlot, comboConfig.ToSettings().MarkSeconds);
            sound.Init(Battle, ownSlot);
            hud.Bind(Battle, spellBook, view.Look, ownSlot);
            OnDeviceChanged();
            PadMenu.Prepare();
        }

        private void FixedUpdate()
        {
            commands[ownSlot] = input.NextCommand(Battle.Mages[ownSlot], Battle.Crowd);
            friends.Think(Battle, commands, Time.fixedDeltaTime);
            Battle.Tick(commands, Time.fixedDeltaTime);
            view.PlayEvents();
            sound.PlayEvents();
            rumble.Play(Battle.Events, ownSlot);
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
            view.Show(Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime), Time.deltaTime);
        }

        private void OnDisable()
        {
            input.StartRequested -= OnStartRequested;
            input.PauseRequested -= OnPauseRequested;
            input.DeviceChanged -= OnDeviceChanged;
            input.ClassRequested -= OnClassRequested;
            hud.RestartRequested -= OnRestartRequested;
        }

        private void OnDestroy() => ConceptRuntime.Unregister(this);

        public void OnPauseChanged(bool paused)
        {
        }

        public bool OnBack() => false;

        public string DebugStatus()
        {
            BattleScore score = Battle.Score;
            return $"{Battle.Room.title}, {Battle.Phase}, wave {Battle.WaveNumber}, {Battle.Crowd.SkeletonCount} skeletons\n" +
                $"Party combos: you finished {score.FinishedByPlayer}, you set up {score.SetUpByPlayer}, " +
                $"AI only {score.BetweenAiMages}\n" +
                $"Alone {score.Alone}, missed marks {score.MissedMarks}, " +
                $"casts {score.PlayerCasts}, miscasts {score.PlayerMiscasts}";
        }

        private void MakeBattle()
        {
            var slots = new PlayerSlots();
            slots.TryJoin(PlayerSlots.LocalPeerId, out ownSlot);
            HeroClass[] classes = partyConfig.Classes;
            classes[ownSlot] = ClassChoice.Load();
            var settings = new BattleSettings(
                mageConfig.ToSettings(), enemyConfig.ToSettings(), comboConfig.ToSettings(),
                swarmConfig.ToSettings(), spellBook.ToSettings(), System.Array.ConvertAll(floorConfigs, floor => floor.ToSettings()),
                partyConfig.ToSettings(classes), warriorConfig.ToSettings());
            int seed = System.Environment.TickCount;
            Battle = new Battle(settings, slots.TakenSlots(), seed);
            friends = new AiParty(aiConfig, Battle, seed);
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
            if (isStart)
            {
                ClassChoice.Save(Battle.Mages[ownSlot].Class == HeroClass.Warrior ? HeroClass.Mage : HeroClass.Warrior);
                ConceptRuntime.ReloadCurrentScene();
            }
            else if (input.Pad != null)
            {
                OnPauseRequested();
            }
        }

        private void OnPauseRequested() => ConceptServices.Pause.Toggle();

        private void OnDeviceChanged() => hud.ShowButtons(input.Pad == null ? null : PadButtons.NamesOf(input.Pad));

        private void OnRestartRequested() => ConceptRuntime.ReloadCurrentScene();
    }
}
