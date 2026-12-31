using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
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
        public string ScenePath;          // laid out by hand in the Editor, nothing creates it
        public string Pitch;              // one line for the card
        public string Description;        // a few lines for the detail panel
        public string Controls;           // with keyboard and mouse
        public string PadControls;        // with a controller (names of an Xbox one)
        public string Status;             // e.g. "Playtest", "Idea", "Prototype"
        public Color Accent = new Color(1f, 0.79f, 0.36f);
    }

    public static class ConceptCatalog
    {
        public const string HubScene = "Hub";
        public const string HubScenePath = "Assets/Hub/Hub.unity";

        [NoAutoStaticsCleanup]
        public static readonly List<ConceptInfo> Games = new List<ConceptInfo>
        {
            new ConceptInfo
            {
                Id = "clean-the-flue",
                Title = "Clean The Flue",
                Scene = "CleanTheFlue",
                ScenePath = "Assets/Games/CleanTheFlue/CleanTheFlue.unity",
                Pitch = "Chimney sweep incremental: scrub soot, sell it by the sack, buy better brushes.",
                Description =
                    "One cutaway house with a soot-choked flue. Scrub the soot loose, sell it, and upgrade " +
                    "your brushes until a rotary brush sweeps for you. Somewhere in the soot is Grandma's lost ring; " +
                    "the draught gauge ticks faster as you get close.\n\n" +
                    "Loop: sweep > collect > sell > upgrade. Win: 95% clean and the ring found.",
                Controls = "Hold LMB: brush   Click sack / E: sell   1-5 or Tab: upgrades   Scroll: zoom   WASD: move",
                PadControls = "Left stick: aim   RT: brush, click   X: sell   Y: upgrades   LB/RB: zoom   Right stick: move",
                Status = "Playtest",
                Accent = new Color(1f, 0.62f, 0.28f)
            },
            new ConceptInfo
            {
                Id = "rooftops",
                Title = "Clean The Flue: Rooftops",
                Scene = "Rooftops",
                ScenePath = "Assets/Games/Rooftops/Rooftops.unity",
                Pitch = "First-person spin-off: walk the terrace roofs, sweep six flues, automate with machines and a soot line.",
                Description =
                    "Six chimneys on Coal Row. Walk the roofs in first person, sweep each flue with extendable rods and dig out " +
                    "twelve things people lost down them (the draught gauge ticks near them). Haul soot to the scaffold hopper, " +
                    "buy longer rods and contracts for deeper flues, bolt rotary machines onto the stacks, then lay a soot line: " +
                    "chutes down the slope, gutters along the eaves and a downpipe over the merchant's cart.\n\n" +
                    "Loop: sweep > sell > upgrade > automate. Win: all six chimneys 90% swept.",
                PadControls = "Left stick: move, press to run   Right stick: look   A: jump   RT: sweep   X: use   Y: upgrades   " +
                              "D-pad up: build line   D-pad down: headlamp",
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
                Pitch = "Third-person physics playground: a mischievous orangutan, a golf cart and a waterfront town.",
                Description =
                    "One block of a Pacific Northwest harbour town to climb, swing through and mess with. Drive the golf cart, " +
                    "throw the furniture, bother the locals with a leaf blower, or run up to the treehouse.\n\n" +
                    "Signature stunt: leap out of the moving cart, swing across the rooftops and drop back in near the marina. " +
                    "The cart keeps rolling without you. There is one optional job and no way to lose.",
                PadControls = "Left stick: move   Right stick: look   A: jump, grab, swing   X: drive, pick up   RT: throw, blow   " +
                              "LB: handbrake   Y: call cart",
                Controls = "WASD/mouse move   Space jump, grab, swing   E drive, pick up   LMB throw, blow   Shift handbrake   R call cart",
                Status = "Prototype",
                Accent = new Color(1f, 0.48f, 0.14f)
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

    /// <summary>
    /// Optional, next to <see cref="IConceptGame"/>: the game brings its own pause, settings, toasts and debug panel. The
    /// shared ones are not shown then.
    /// </summary>
    public interface IOwnMenus
    {
        /// <summary>Esc: one step back in the menus, or open them.</summary>
        void ToggleMenu();
        void ToggleDebug();
    }

    /// <summary>Scene flow, pause state and time scale shared by the hub and every game.</summary>
    [AutoStaticsCleanup]
    public static partial class ConceptRuntime
    {
        public static IConceptGame Current { get; private set; }
        public static bool Paused { get; private set; }
        public static float DebugTimeScale { get; private set; } = 1f;
        public static event Action<bool> PauseChanged;
        /// <summary>Off while two people play: the pause menu then only blocks the input of this window.</summary>
        public static bool PauseStopsTime { get; set; } = true;
        /// <summary>Asked before a menu changes the scene. True when it was taken care of. For a session that has to end first.</summary>
        public static Func<string, bool> SceneRequest { get; set; }

        public static void Register(IConceptGame game)
        {
            Current = game;
            ConceptServices.Ensure().ShowSharedUi(!(game is IOwnMenus));
        }

        public static void Unregister(IConceptGame game)
        {
            if (Current != game) return;
            Current = null;
            ConceptServices.WakeSharedUi();
        }

        public static void SetPaused(bool paused)
        {
            if (Paused == paused) return;
            Paused = paused;
            if (PauseStopsTime)
            {
                Time.timeScale = paused ? 0f : DebugTimeScale;
                AudioListener.pause = paused;
            }
            Current?.OnPauseChanged(paused);
            PauseChanged?.Invoke(paused);
        }

        public static void SetDebugTimeScale(float scale)
        {
            if (!PauseStopsTime) return;
            DebugTimeScale = Mathf.Max(0.05f, scale);
            if (!Paused) Time.timeScale = DebugTimeScale;
        }

        public static void LoadScene(string scene)
        {
            SetPaused(false);
            if (SceneRequest != null && SceneRequest(scene)) return;
            SceneManager.LoadScene(scene);
        }

        public static void LoadGame(ConceptInfo info) => LoadScene(info.Scene);
        /// <summary>A build of one game has no hub in it; there its own first scene is the way back.</summary>
        public static void BackToHub() => LoadScene(Application.CanStreamedLevelBeLoaded(ConceptCatalog.HubScene)
            ? ConceptCatalog.HubScene : SceneUtility.GetScenePathByBuildIndex(0));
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
