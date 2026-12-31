using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ConceptGames
{
    /// <summary>
    /// Lives across scene loads and owns everything shared: toasts, settings, the pause menu, the debug panel and the keys for
    /// them. Comes from the prefab Shared/Resources/ConceptShared/ConceptServices, by itself.
    /// </summary>
    public partial class ConceptServices : MonoBehaviour
    {
        private const string PrefabPath = "ConceptShared/ConceptServices";

        [AutoStaticsCleanup] private static ConceptServices instance;

        [SerializeField, Tooltip("Services.uxml, above the documents of the games.")]
        private UIDocument document;
        [SerializeField] private ConceptInput input;
        [SerializeField, Tooltip("One line of the event log.")]
        private VisualTreeAsset logLine;
        [SerializeField, Tooltip("One button of the debug panel.")]
        private VisualTreeAsset debugCommand;

        private ToastFeed toasts;
        private SettingsPanel settings;
        private PauseMenu pause;
        private DebugPanel debug;
        private int lastBackFrame = -10;

        public static ToastFeed Toasts => Ensure().toasts;
        public static SettingsPanel Settings => Ensure().settings;
        public static PauseMenu Pause => Ensure().pause;
        public static DebugPanel Debug => Ensure().debug;
        public static ConceptInput Input => Ensure().input;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate() => Ensure();

        public static ConceptServices Ensure()
        {
            if (instance != null)
            {
                return instance;
            }
            var prefab = Resources.Load<ConceptServices>(PrefabPath);
            if (prefab == null)
            {
                throw new MissingReferenceException("Assets/Shared/Resources/" + PrefabPath + ".prefab is missing. Restore it from version control.");
            }
            instance = Instantiate(prefab);
            instance.name = prefab.name;
            DontDestroyOnLoad(instance.gameObject);
            instance.Bind();
            return instance;
        }

        private void Bind()
        {
            ConceptSettings.Apply();
            var root = document.rootVisualElement;
            toasts = new ToastFeed(root.Q("toasts"));
            settings = new SettingsPanel(root.Q("settings"), PressBack);
            pause = new PauseMenu(root.Q("pause"), root.Q("log"), logLine, settings, toasts, PressBack);
            debug = new DebugPanel(root.Q("debug"), debugCommand, toasts);
            input.Dress(root);
            input.ControllerLost += OnControllerLost;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            input.ControllerLost -= OnControllerLost;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            pause.ForceClose();
            if (mode == LoadSceneMode.Single)
            {
                toasts.Clear();         // they were about the game that is gone
            }
            if (ConceptRuntime.Paused)
            {
                ConceptRuntime.SetPaused(false);
            }
        }

        /// <summary>Off while a game with <see cref="IOwnMenus"/> runs.</summary>
        public void ShowSharedUi(bool show) => document.rootVisualElement.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

        public static void WakeSharedUi()
        {
            if (instance != null && instance.document.rootVisualElement != null)
            {
                instance.ShowSharedUi(true);
            }
        }

        /// <summary>
        /// A game that reads the pause and debug keys together with the rest of its input sets this while it runs, and passes
        /// them on with <see cref="PressBack"/> and <see cref="PressDebug"/>. That way no press counts twice.
        /// </summary>
        public bool LeavesKeysToGame { get; set; }

        private void Update()
        {
            toasts.IsCompact = MenuFocus.IsAnyOpen;
            toasts.Tick(Time.unscaledDeltaTime);
            debug.Tick(Time.unscaledDeltaTime);
            bool isPause = input.TakePause(), isDebug = input.TakeDebug();
            if (LeavesKeysToGame)
            {
                return;
            }
            if (isDebug)
            {
                PressDebug();
            }
            if (isPause)
            {
                PressBack();
            }
        }

        public void PressDebug()
        {
            if (ConceptRuntime.Current is IOwnMenus own)
            {
                own.ToggleDebug();
            }
            else
            {
                debug.Toggle();
            }
        }

        /// <summary>One step back: closes what is open, or opens the pause menu of a running game.</summary>
        public void PressBack()
        {
            if (ConceptRuntime.Current is IOwnMenus own)
            {
                own.ToggleMenu();
                return;
            }
            // Escape arrives twice, as the pause key and as UI Toolkit's cancel event
            if (Time.frameCount - lastBackFrame <= 1)
            {
                return;
            }
            lastBackFrame = Time.frameCount;
            if (ConceptRuntime.Current == null)
            {
                settings.Close();
            }
            else if (pause.IsOpen || !ConceptRuntime.Current.OnBack())
            {
                pause.Toggle();
            }
        }

        /// <summary>True when this place on the screen (pixels from the bottom left) is on a panel and not on the game.</summary>
        public static bool IsOnPanel(UIDocument document, Vector2 screen)
        {
            var panel = document.rootVisualElement?.panel;
            var at = new Vector2(screen.x, Screen.height - screen.y);
            return panel != null && panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, at)) != null;
        }

        /// <summary>The same for the shared panels.</summary>
        public bool IsOnSharedUi(Vector2 screen) => IsOnPanel(document, screen);

        private void OnControllerLost()
        {
            if (LeavesKeysToGame || ConceptRuntime.Current == null)
            {
                return;
            }
            if (!pause.IsOpen)
            {
                pause.Open();
            }
            toasts.Show(input.Config.ControllerLostText, ToastKind.Warning, input.Config.ControllerLostTime);
        }
    }
}
