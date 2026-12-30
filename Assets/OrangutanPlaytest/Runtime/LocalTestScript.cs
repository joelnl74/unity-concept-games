using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using ConceptGames;
using OrangutanSandbox.Coop;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Orangutan.Playtest
{
    // Presses the panel's own buttons in the order given on the command line, for the two-process loopback test.
    // It does nothing unless the player was started with -osLocal and at least one step.
    //   host, join, wave, leave, solo   press that button (it must be visible and enabled)
    //   paired, idle, received=2        wait for that state
    //   status=text                     wait until the status line contains the text
    //   back                            the pause menu's way out of solo, then wait for a fresh panel
    //   verbose                         Netcode writes everything it does to the log
    //   town                            the host takes both into the town
    //   room                            wait for the room after a shared game ended
    //   wait=3, report, shot=file.png, quit
    //   everything in the town: see CoopTestSteps
    public sealed class LocalTestScript : MonoBehaviour
    {
        private const string Tag = "[os-test] ";
        private static bool hasRun;

        [SerializeField] private PlaytestPanel panel;
        [SerializeField, Min(1), Tooltip("Seconds a step may take before the run counts as failed")]
        private float stepTimeoutSeconds = 40f;

        private bool isLeaving, isRunning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetLastRun()
        {
            hasRun = false;
        }

        private IEnumerator Start()
        {
            var flags = LaunchFlags.Read(Environment.GetCommandLineArgs());
            if (hasRun || !flags.LocalTools || (flags.Steps.Count == 0 && flags.QuitAfterSeconds <= 0f))
            {
                yield break;
            }
            hasRun = true;
            CoopTestSteps.KeepSavesApart();
            // The steps go on after solo has replaced this scene.
            DontDestroyOnLoad(gameObject);
            if (flags.QuitAfterSeconds > 0f)
            {
                StartCoroutine(QuitLater(flags.QuitAfterSeconds));
            }
            yield return null;
            foreach (string step in flags.Steps)
            {
                int split = step.IndexOf('=');
                string verb = split < 0 ? step : step.Substring(0, split);
                string value = split < 0 ? "" : step.Substring(split + 1);
                float deadline = Time.realtimeSinceStartup + stepTimeoutSeconds;
                switch (verb)
                {
                    case "wait":
                        yield return new WaitForSecondsRealtime(float.Parse(value, CultureInfo.InvariantCulture));
                        break;
                    case "report":
                        break;
                    case "shot":
                        yield return SavePicture(value);
                        break;
                    case "quit":
                        Debug.Log(Tag + "PASSED all steps");
                        Application.Quit(0);
                        yield break;
                    case var _ when CoopTestSteps.Knows(verb):
                        var run = StartCoroutine(Follow(CoopTestSteps.Run(verb, value)));
                        while (isRunning && Time.realtimeSinceStartup < deadline)
                        {
                            yield return null;
                        }
                        if (isRunning)
                        {
                            StopCoroutine(run);
                            Debug.Log(Tag + "FAILED " + step + " | " + Describe());
                            Application.Quit(1);
                            yield break;
                        }
                        break;
                    default:
                        while (!TryStep(verb, value) && Time.realtimeSinceStartup < deadline)
                        {
                            yield return null;
                        }
                        if (Time.realtimeSinceStartup >= deadline)
                        {
                            Debug.Log(Tag + "FAILED " + step + " | " + Describe());
                            Application.Quit(1);
                            yield break;
                        }
                        break;
                }
                Debug.Log(Tag + step + " | " + Describe());
            }
        }

        private IEnumerator Follow(IEnumerator step)
        {
            isRunning = true;
            yield return step;
            isRunning = false;
        }

        private bool TryStep(string verb, string value)
        {
            if (verb == "back")
            {
                if (!isLeaving)
                {
                    isLeaving = true;
                    ConceptRuntime.BackToHub();
                    return false;
                }
                panel = FindAnyObjectByType<PlaytestPanel>();
                if (panel == null || panel.StatusText.Length == 0)
                {
                    return false;
                }
                isLeaving = false;
                return true;
            }
            if (verb == "room")
            {
                panel = FindAnyObjectByType<PlaytestPanel>();
                return panel != null && panel.StatusText.Length > 0;
            }
            if (panel == null)
            {
                return verb == "solo";
            }
            switch (verb)
            {
                case "verbose":
                    NetworkManager.Singleton.LogLevel = Unity.Netcode.LogLevel.Developer;
                    return true;
                case "host": return panel.Press("hostLocal");
                case "join": return panel.Press("joinLocal");
                case "wave":
                case "leave": return panel.Press(verb);
                case "town": return panel.Press("start");
                case "solo":
                    panel.Press(verb);
                    return false;
                case "paired": return panel.IsPaired;
                case "idle": return panel.IsIdle;
                case "received": return panel.WavesReceived >= int.Parse(value, CultureInfo.InvariantCulture);
                case "status": return panel.StatusText.Contains(value);
                default: return false;
            }
        }

        private string Describe()
        {
            string state = $"scene={SceneManager.GetActiveScene().name} managers={FindObjectsByType<NetworkManager>().Length} " +
                $"cameras={FindObjectsByType<Camera>().Count(c => c.isActiveAndEnabled)} listeners={FindObjectsByType<AudioListener>().Count(l => l.isActiveAndEnabled)} " +
                $"volume={AudioListener.volume.ToString(CultureInfo.InvariantCulture)}{CoopTestSteps.Describe()}";
            return panel == null ? state :
                $"{state} paired={panel.IsPaired} sent={panel.WavesSent} received={panel.WavesReceived} status=\"{panel.StatusText}\"";
        }

        private static IEnumerator SavePicture(string file)
        {
            yield return new WaitForEndOfFrame();
            var picture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            File.WriteAllBytes(file, picture.EncodeToPNG());
            Destroy(picture);
        }

        private static IEnumerator QuitLater(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Debug.Log(Tag + "closing after -osQuitAfter");
            Application.Quit(0);
        }
    }
}
