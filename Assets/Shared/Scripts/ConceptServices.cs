using UnityEngine;
using UnityEngine.EventSystems;

namespace ConceptGames
{
    /// <summary>
    /// Lives across scene loads and owns everything shared: the overlay canvas, the EventSystem,
    /// toasts, settings, the pause menu and the debug panel. Created automatically.
    /// </summary>
    public class ConceptServices : MonoBehaviour
    {
        static ConceptServices instance;

        public static ToastFeed Toasts => Ensure().toasts;
        public static SettingsPanel Settings => Ensure().settings;
        public static PauseMenu Pause => Ensure().pause;
        public static DebugPanel Debug => Ensure().debug;

        ToastFeed toasts;
        SettingsPanel settings;
        PauseMenu pause;
        DebugPanel debug;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate() { Ensure(); }

        public static ConceptServices Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("ConceptServices");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ConceptServices>();
            instance.Build();
            return instance;
        }

        void Build()
        {
            ConceptSettings.Apply();

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var canvas = UIKit.Canvas("ServicesCanvas", transform, 100);
            toasts = gameObject.AddComponent<ToastFeed>();
            toasts.Init(canvas.transform);
            pause = gameObject.AddComponent<PauseMenu>();
            pause.Init(canvas.transform);
            settings = gameObject.AddComponent<SettingsPanel>();
            settings.Init(canvas.transform);
            debug = gameObject.AddComponent<DebugPanel>();
            debug.Init(canvas.transform);

            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) =>
            {
                pause.ForceClose();
                if (ConceptRuntime.Paused) ConceptRuntime.SetPaused(false);
            };
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F3) || Input.GetKeyDown(KeyCode.BackQuote)) debug.Toggle();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (ConceptRuntime.Current != null)
                {
                    if (pause.IsOpen || !ConceptRuntime.Current.OnBack()) pause.Toggle();
                }
                else if (settings.IsOpen) settings.Close();
            }
        }
    }
}
