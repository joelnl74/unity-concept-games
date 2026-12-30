using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OrangutanSandbox.Recording
{
    /// <summary>
    /// Records a short raw gameplay clip of the sandbox with Unity Recorder.
    /// The ape is steered through its ExternalInput hooks (the same ones the play tests use),
    /// so the clip shows real game code running, just with scripted stick input.
    /// Menu: Tools/Orangutan Sandbox/Record Gameplay Clip, or -executeMethod OrangutanSandbox.Recording.GameplayClipRecorder.RecordAndQuit
    /// </summary>
    [InitializeOnLoad]
    public static class GameplayClipRecorder
    {
        const string ScenePath = "Assets/Games/OrangutanSandbox/OrangutanSandbox.unity";
        const string ActiveKey = "OSB_ClipRecorder_Active";
        const string QuitKey = "OSB_ClipRecorder_Quit";
        const float WarmUp = 1.5f;
        const float Length = 12f;

        static RecorderController controller;
        static double startTime;
        static bool recording;
        static float nextJump;

        public static string OutputPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings", "orangutan_gameplay"));

        static GameplayClipRecorder()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            // A domain reload while already in play mode skips the event, so pick the run up here too.
            if (SessionState.GetBool(ActiveKey, false) && EditorApplication.isPlaying) EditorApplication.delayCall += Begin;
            EditorApplication.update += WatchTrigger;
        }

        // Dropping Temp/record_clip.trigger into the project starts a recording in an open editor (used for remote requests).
        static string TriggerPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "record_clip.trigger"));
        static double nextTriggerCheck;

        static void WatchTrigger()
        {
            if (EditorApplication.timeSinceStartup < nextTriggerCheck) return;
            nextTriggerCheck = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(TriggerPath) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            File.Delete(TriggerPath);
            Debug.Log("[ClipRecorder] Trigger file found, recording");
            Record();
        }

        [MenuItem("Tools/Orangutan Sandbox/Record Gameplay Clip")]
        public static void Record() => Start(false);

        public static void RecordAndQuit() => Start(true);

        static void Start(bool quit)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[ClipRecorder] Leave play mode first."); return; }
            EditorSceneManager.OpenScene(ScenePath);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(QuitKey, quit);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode) Begin();
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(ActiveKey, false);
                Debug.Log("[ClipRecorder] Saved " + OutputPath + ".mp4");
                if (SessionState.GetBool(QuitKey, false)) EditorApplication.Exit(0);
            }
        }

        static void Begin()
        {
            if (controller != null) return;
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Orangutan gameplay";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
            };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1280, OutputHeight = 720 };
            movie.AudioInputSettings.PreserveAudio = true;
            movie.OutputFile = OutputPath;
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRatePlayback = FrameRatePlayback.Constant;
            settings.FrameRate = 30f;
            settings.CapFrameRate = true;

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            controller = new RecorderController(settings);
            startTime = EditorApplication.timeSinceStartup;
            recording = false;
            nextJump = 2.5f;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) { Stop(); return; }
            var game = SandboxGame.Instance;
            float t = (float)(EditorApplication.timeSinceStartup - startTime);

            if (!recording && t >= WarmUp)
            {
                controller.PrepareRecording();
                controller.StartRecording();
                recording = true;
                Debug.Log("[ClipRecorder] Recording started");
            }

            if (game != null && game.Ape != null)
            {
                var ape = game.Ape;
                ape.ExternalInput = true;
                float r = Mathf.Max(0f, t - WarmUp);
                // Walk forward, then sweep through a lazy S-curve so the camera turns and shows the street.
                float yaw = Mathf.Sin(r * 0.45f) * 110f;
                ape.ExternalMove = r < 0.6f ? Vector3.zero : Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                if (r >= nextJump) { ape.PressTraverse(); nextJump += 2.2f; }
            }

            if (recording && t >= WarmUp + Length)
            {
                Stop();
                EditorApplication.ExitPlaymode();
            }
        }

        static void Stop()
        {
            EditorApplication.update -= Tick;
            if (controller != null && controller.IsRecording()) controller.StopRecording();
            controller = null;
            recording = false;
        }
    }
}
