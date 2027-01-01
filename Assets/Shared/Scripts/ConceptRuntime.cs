using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ConceptGames
{
    /// <summary>One entry in the hub. Add a line to <see cref="ConceptCatalog.Games"/> for each new concept.</summary>
    public class ConceptInfo
    {
        public string Id;
        public string Title;
        public string Scene;              // scene name (file name without .unity)
        public string ScenePath;          // where the editor setup creates it
        public string BootstrapType;      // assembly-qualified component type added to the scene's root object
        public bool SceneIsAuthored;      // laid out by hand in the editor: the setup tool never creates or overwrites it
        public string Pitch;              // one line for the card
        public string Description;        // a few lines for the detail panel
        public string Controls;
        public string Status;             // e.g. "Playtest", "Idea", "Prototype"
        public Color Accent = new Color(1f, 0.79f, 0.36f);
    }

    public static class ConceptCatalog
    {
        public const string HubScene = "Hub";
        public const string HubScenePath = "Assets/Hub/Hub.unity";

        public static readonly List<ConceptInfo> Games = new List<ConceptInfo>
        {
            new ConceptInfo
            {
                Id = "clean-the-flue",
                Title = "Clean The Flue",
                Scene = "CleanTheFlue",
                ScenePath = "Assets/Games/CleanTheFlue/CleanTheFlue.unity",
                BootstrapType = "CleanTheFlue.GameBootstrap, ConceptGames.CleanTheFlue",
                Pitch = "Chimney sweep incremental: scrub soot, sell it by the sack, buy better brushes.",
                Description =
                    "One cutaway house with a soot-choked flue. Scrub the soot loose, sell it, and upgrade " +
                    "your brushes until a rotary brush sweeps for you. Somewhere in the soot is Grandma's lost ring; " +
                    "the draught gauge ticks faster as you get close.\n\n" +
                    "Loop: sweep > collect > sell > upgrade. Win: 95% clean and the ring found.",
                Controls = "Hold LMB: brush   Click sack / E: sell   1-5 or Tab: upgrades   Scroll: zoom   W/S: move",
                Status = "Playtest",
                Accent = new Color(1f, 0.62f, 0.28f)
            },
            new ConceptInfo
            {
                Id = "rooftops",
                Title = "Clean The Flue: Rooftops",
                Scene = "Rooftops",
                ScenePath = "Assets/Games/Rooftops/Rooftops.unity",
                BootstrapType = "CleanTheFlue.Rooftops.RooftopsGame, ConceptGames.Rooftops",
                Pitch = "First-person spin-off: walk the terrace roofs, sweep six flues, automate with machines and a soot line.",
                Description =
                    "Six chimneys on Coal Row. Walk the roofs in first person, sweep each flue with extendable rods and dig out " +
                    "twelve things people lost down them (the draught gauge ticks near them). Haul soot to the scaffold hopper, " +
                    "buy longer rods and contracts for deeper flues, bolt rotary machines onto the stacks, then lay a soot line: " +
                    "chutes down the slope, gutters along the eaves and a downpipe over the merchant's cart.\n\n" +
                    "Loop: sweep > sell > upgrade > automate. Win: all six chimneys 90% swept.",
                Controls = "WASD/mouse move   LMB sweep   E use   Tab upgrades   B build line (1/2, R, RMB)   F headlamp",
                Status = "Prototype",
                Accent = new Color(0.55f, 0.75f, 1f)
            },
            new ConceptInfo
            {
                Id = "orangutan-sandbox",
                Title = "Orangutan Sandbox",
                Scene = "OrangutanSandbox",
                ScenePath = "Assets/Games/OrangutanSandbox/OrangutanSandbox.unity",
                BootstrapType = "OrangutanSandbox.SandboxGame, ConceptGames.OrangutanSandbox",
                SceneIsAuthored = true,
                Pitch = "Third-person physics playground: a mischievous orangutan, a golf cart and a waterfront town.",
                Description =
                    "One block of a Pacific Northwest harbour town to climb, swing through and mess with. Drive the golf cart, " +
                    "throw the furniture, bother the locals with a leaf blower, or run up to the treehouse.\n\n" +
                    "Signature stunt: leap out of the moving cart, swing across the rooftops and drop back in near the marina. " +
                    "The cart keeps rolling without you. There is one optional job and no way to lose.",
                Controls = "WASD/mouse move   Space jump, grab, swing   E drive, pick up   LMB throw, blow   Shift handbrake   R call cart",
                Status = "Prototype",
                Accent = new Color(1f, 0.48f, 0.14f)
            },
            new ConceptInfo
            {
                Id = "four-mages-dungeon",
                Title = "Four Mages: the dungeon",
                Scene = "NorthWalk",
                ScenePath = "Assets/Games/FourMages/NorthWalk.unity",
                BootstrapType = "ConceptGames.FourMages.FourMagesGame, ConceptGames.FourMages",
                SceneIsAuthored = true,
                Pitch = "Three floors down into the catacombs, and a boss at the bottom.",
                Description =
                    "You and three AI mages go down into the catacombs. Every floor has a short, dangerous way and a longer one. " +
                    "Upgrades go along to the next floor. Beat the Bone Warden at the bottom to get out.",
                Controls = "WASD move   Q fire  E water  R storm  F earth   LMB cast, RMB around you   Space dodge   MMB point out",
                Status = "Prototype",
                Accent = new Color(0.72f, 0.52f, 1f)
            },
            new ConceptInfo
            {
                Id = "four-mages-online",
                Title = "Four Mages: play together",
                Scene = "Lobby",
                ScenePath = "Assets/Games/FourMages/Lobby.unity",
                BootstrapType = "ConceptGames.FourMages.Online.LobbyViewController, ConceptGames.FourMages.Online",
                SceneIsAuthored = true,
                Pitch = "The dungeon with up to four players online. The computer plays the empty places.",
                Description =
                    "Make a party, give your friends the code, and go down into the catacombs together. Everybody needs the same " +
                    "version of the game. Friends can come in later, and the computer takes over for whoever leaves.",
                Controls = "WASD move   Q fire  E water  R storm  F earth   LMB cast, RMB around you   Space dodge   MMB point out",
                Status = "Prototype",
                Accent = new Color(0.72f, 0.52f, 1f)
            },
            new ConceptInfo
            {
                Id = "four-mages",
                Title = "Four Mages: the arena",
                Scene = "FourMages",
                ScenePath = "Assets/Games/FourMages/FourMages.unity",
                BootstrapType = "ConceptGames.FourMages.FourMagesGame, ConceptGames.FourMages",
                SceneIsAuthored = true,
                Pitch = "Co-op magic roguelike, first test: type elements and finish each other's spells.",
                Description =
                    "You and three AI mages against a growing swarm of skeletons. Every element leaves a mark. Hit a friend's " +
                    "mark with a different element and the two of you set off a spell that is twice as strong.\n\n" +
                    "This is the first test of the idea and of the gothic pixel art: practise on the dummies, then face five waves, " +
                    "up to a hundred skeletons at once.",
                Controls = "WASD move   Q fire  E water  R storm  F earth   LMB cast, RMB around you   Space dodge   MMB point out   Enter start",
                Status = "Prototype",
                Accent = new Color(0.72f, 0.52f, 1f)
            },
        };
    }

    /// <summary>A debug-panel button a game exposes.</summary>
    public class DebugCommand
    {
        public readonly string Label;
        public readonly Action Run;
        public DebugCommand(string label, Action run) { Label = label; Run = run; }
    }

    /// <summary>An on/off switch in the debug panel.</summary>
    public class DebugToggle
    {
        public readonly string Label;
        public readonly Func<bool> Get;
        public readonly Action<bool> Set;
        public DebugToggle(string label, Func<bool> get, Action<bool> set) { Label = label; Get = get; Set = set; }
    }

    /// <summary>A named row of switches. Clicking the name switches the whole row.</summary>
    public class DebugToggleRow
    {
        public readonly string Label;
        public readonly DebugToggle[] Toggles;
        public DebugToggleRow(string label, params DebugToggle[] toggles) { Label = label; Toggles = toggles; }
    }

    /// <summary>Optional, next to <see cref="IConceptGame"/>: adds a second debug panel full of switches.</summary>
    public interface IDebugToggles
    {
        string DebugTogglesTitle { get; }
        IReadOnlyList<DebugToggleRow> DebugToggles { get; }
    }

    /// <summary>Implemented by each concept game's root component so the shared pause and debug menus can drive it.</summary>
    public interface IConceptGame
    {
        string Title { get; }
        void OnPauseChanged(bool paused);
        IReadOnlyList<DebugCommand> DebugCommands { get; }
        string DebugStatus();
        /// <summary>Esc was pressed: return true if the game closed one of its own screens (so the pause menu stays shut).</summary>
        bool OnBack();
    }

    /// <summary>Scene flow, pause state and time scale shared by the hub and every game.</summary>
    public static class ConceptRuntime
    {
        public static IConceptGame Current { get; private set; }
        public static bool Paused { get; private set; }
        public static float DebugTimeScale { get; private set; } = 1f;
        /// <summary>For online play: the others go on while you are in the menu, so time does too.</summary>
        public static bool KeepsRunningInMenu { get; set; }
        public static event Action<bool> PauseChanged;

        public static void Register(IConceptGame game)
        {
            Current = game;
            ConceptServices.Ensure();
        }

        public static void Unregister(IConceptGame game)
        {
            if (Current == game) Current = null;
        }

        public static void SetPaused(bool paused)
        {
            if (Paused == paused) return;
            Paused = paused;
            bool stopsTime = paused && !KeepsRunningInMenu;
            Time.timeScale = stopsTime ? 0f : DebugTimeScale;
            AudioListener.pause = stopsTime;
            Current?.OnPauseChanged(paused);
            PauseChanged?.Invoke(paused);
        }

        public static void SetDebugTimeScale(float scale)
        {
            DebugTimeScale = Mathf.Max(0.05f, scale);
            if (!Paused) Time.timeScale = DebugTimeScale;
        }

        public static void LoadScene(string scene)
        {
            SetPaused(false);
            SceneManager.LoadScene(scene);
        }

        public static void LoadGame(ConceptInfo info) => LoadScene(info.Scene);
        public static void BackToHub() => LoadScene(ConceptCatalog.HubScene);
        public static void ReloadCurrentScene() => LoadScene(SceneManager.GetActiveScene().name);

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
