using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Puts the game together: makes the fight, gives every mage a player or an AI, and steps it.</summary>
    public sealed class FourMagesGame : MonoBehaviour, IConceptGame
    {
        [Header("Numbers")]
        [SerializeField] private MageConfig mageConfig;
        [SerializeField] private EnemyConfig enemyConfig;
        [SerializeField] private ComboConfig comboConfig;
        [SerializeField] private SwarmConfig swarmConfig;
        [SerializeField] private SpellBook spellBook;
        [SerializeField] private AiMageConfig aiConfig;

        [Header("Scene")]
        [SerializeField] private LocalMageInput input;
        [SerializeField] private BattleView view;
        [SerializeField] private CameraFollow follow;
        [SerializeField] private BattleHudViewController hud;

        private readonly MageCommand[] commands = new MageCommand[Battle.PartySize];
        private readonly AiMage[] brains = new AiMage[Battle.PartySize];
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
                new DebugCommand("Heal my mage", () => Battle.Mages[ownSlot].Heal(1f))
            };
            MakeBattle();
            ConceptRuntime.Register(this);
        }

        private void OnEnable()
        {
            input.StartRequested += OnStartRequested;
            hud.RestartRequested += OnRestartRequested;
        }

        private void Start()
        {
            view.Init(Battle, ownSlot, comboConfig.ToSettings().MarkSeconds);
            follow.Init(Battle.ArenaHalfSize);
            hud.Bind(Battle, spellBook, view.Look, ownSlot);
        }

        private void FixedUpdate()
        {
            commands[ownSlot] = input.NextCommand(Battle.Mages[ownSlot]);
            for (int i = 0; i < brains.Length; i++)
            {
                if (brains[i] != null)
                {
                    commands[i] = brains[i].Think(Battle, Time.fixedDeltaTime);
                }
            }
            Battle.Tick(commands, Time.fixedDeltaTime);
            view.PlayEvents();
        }

        private void Update()
        {
            view.Show(Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime), Time.deltaTime);
        }

        private void OnDisable()
        {
            input.StartRequested -= OnStartRequested;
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
            return $"{Battle.Phase}, wave {Battle.WaveNumber}, {Battle.Crowd.SkeletonCount} skeletons\n" +
                $"Party combos: you finished {score.FinishedByPlayer}, you set up {score.SetUpByPlayer}, " +
                $"AI only {score.BetweenAiMages}\n" +
                $"Alone {score.Alone}, missed marks {score.MissedMarks}, " +
                $"casts {score.PlayerCasts}, miscasts {score.PlayerMiscasts}";
        }

        private void MakeBattle()
        {
            var slots = new PlayerSlots();
            slots.TryJoin(PlayerSlots.LocalPeerId, out ownSlot);
            var settings = new BattleSettings(
                mageConfig.ToSettings(), enemyConfig.ToSettings(), comboConfig.ToSettings(),
                swarmConfig.ToSettings(), spellBook.ToSettings());
            int seed = System.Environment.TickCount;
            Battle = new Battle(settings, slots.TakenSlots(), seed);
            int aiIndex = 0;
            foreach (Mage mage in Battle.Mages)
            {
                if (!mage.IsHuman)
                {
                    brains[mage.Slot] = new AiMage(
                        aiConfig.ToSettings(), mage, aiConfig.FavouriteOf(aiIndex), seed + mage.Slot);
                    aiIndex++;
                }
            }
        }

        private void OnStartRequested()
        {
            if (Battle.IsOver)
            {
                OnRestartRequested();
                return;
            }
            Battle.StartSwarm();
        }

        private void OnRestartRequested() => ConceptRuntime.ReloadCurrentScene();
    }
}
