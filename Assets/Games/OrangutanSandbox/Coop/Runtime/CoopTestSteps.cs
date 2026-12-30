using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ConceptGames;
using Unity.Netcode;
using Unity.Profiling;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Steps for the two-window test, given on the command line and run by LocalTestScript: they drive the own orangutan through the
    /// same calls the keyboard makes. Angles are degrees, places metres, parts of a value are separated by a colon.
    ///   both, alone                  wait until this window shows two orangutans, or only its own
    ///   until=1767120000000          wait for this moment (Unix milliseconds), the same in both windows
    ///   go=x:y:z:yaw                 stand there
    ///   walk=yaw:seconds, jump       walk that way, press the traversal button (also lets go of a hold)
    ///   hang=cafe_awning_bar         hang from that hold; pump=seconds swings on it
    ///   ground                       wait until it stands
    ///   look=yaw:pitch               turn the camera
    ///   stage=x:y:z:tx:ty:tz:fov     put the camera there; look gives it back
    ///   log=file.csv, logoff         write both positions of every frame with the wall clock
    ///   uncap, measure=5             no frame limit; frame times over so many seconds
    ///   pause, resume                the pause menu
    ///   exit                         the way out in the pause menu
    /// </summary>
    public static class CoopTestSteps
    {
        private static readonly string[] Verbs =
        {
            "both", "alone", "until", "go", "walk", "jump", "hang", "pump", "ground", "look", "stage", "log", "logoff", "uncap", "measure", "pause", "resume", "exit"
        };

        private static CoopTestLog log;

        public static bool Knows(string verb) => Array.IndexOf(Verbs, verb) >= 0;

        /// <summary>Runs until the step is done. The caller watches the time.</summary>
        public static IEnumerator Run(string verb, string value)
        {
            while (SandboxGame.Instance == null || SandboxGame.Instance.IsWaiting)
            {
                yield return null;
            }
            var game = SandboxGame.Instance;
            var ape = game.Ape;
            ape.ExternalInput = true;
            var parts = value.Split(':');
            float Number(int i) => float.Parse(parts[i], CultureInfo.InvariantCulture);
            switch (verb)
            {
                case "both":
                    while (game.Everyone.Count < 2 || !(game.Everyone[1] is RemoteOrangutan other) || !other.Track.HasAny)
                    {
                        yield return null;
                    }
                    break;
                case "alone":
                    while (game.Everyone.Count != 1)
                    {
                        yield return null;
                    }
                    break;
                case "until":
                    long at = long.Parse(value, CultureInfo.InvariantCulture);
                    while (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < at)
                    {
                        yield return null;
                    }
                    break;
                case "go":
                    ape.ExternalMove = Vector3.zero;
                    ape.Teleport(new Vector3(Number(0), Number(1), Number(2)));
                    // only walking turns it, so a few very small steps that way
                    var way = Quaternion.Euler(0f, Number(3), 0f) * Vector3.forward * 0.15f;
                    for (float end = Time.time + 3f; Time.time < end && Mathf.Abs(Mathf.DeltaAngle(ape.Facing, Number(3))) > 1f;)
                    {
                        ape.ExternalMove = way;
                        yield return new WaitForFixedUpdate();
                    }
                    ape.ExternalMove = Vector3.zero;
                    break;
                case "walk":
                    ape.ExternalMove = Quaternion.Euler(0f, Number(0), 0f) * Vector3.forward;
                    yield return new WaitForSeconds(Number(1));
                    ape.ExternalMove = Vector3.zero;
                    break;
                case "jump":
                    ape.PressTraverse();
                    yield return new WaitForFixedUpdate();
                    break;
                case "hang":
                    Grip hold = null;
                    foreach (var grip in game.Level.Grips)
                    {
                        if (grip.Name == value)
                        {
                            hold = grip;
                        }
                    }
                    if (hold == null)
                    {
                        Debug.LogError("[os-test] There is no hold called " + value);
                        yield return new WaitForSecondsRealtime(float.MaxValue);       // the step runs out of time: FAILED
                    }
                    ape.HangFrom(hold);
                    yield return new WaitForFixedUpdate();
                    break;
                case "pump":
                    for (float end = Time.time + Number(0); Time.time < end;)
                    {
                        ape.ExternalMove = ape.Velocity.x < -0.1f ? Vector3.left : Vector3.right;
                        yield return null;
                    }
                    ape.ExternalMove = Vector3.zero;
                    break;
                case "ground":
                    while (ape.State != ApeState.Ground || ape.StateTime < 0.3f)
                    {
                        yield return null;
                    }
                    break;
                case "look":
                    game.Cam.enabled = true;
                    game.Cam.Yaw = Number(0);
                    game.Cam.Pitch = Number(1);
                    game.Cam.Snap();
                    yield return null;
                    break;
                case "stage":
                    game.Cam.enabled = false;
                    game.Cam.transform.position = new Vector3(Number(0), Number(1), Number(2));
                    game.Cam.transform.LookAt(new Vector3(Number(3), Number(4), Number(5)));
                    game.Cam.Cam.fieldOfView = Number(6);
                    yield return null;
                    break;
                case "log":
                    log = new GameObject(nameof(CoopTestLog)).AddComponent<CoopTestLog>();
                    log.Open(value);
                    break;
                case "logoff":
                    UnityEngine.Object.Destroy(log.gameObject);
                    yield return null;
                    break;
                case "uncap":
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = -1;
                    break;
                case "measure":
                    yield return Measure(Number(0), game.Everyone.Count);
                    break;
                case "pause":
                    ConceptRuntime.SetPaused(true);
                    yield return null;
                    break;
                case "resume":
                    ConceptRuntime.SetPaused(false);
                    yield return null;
                    break;
                case "exit":
                    ConceptRuntime.BackToHub();
                    break;
            }
        }

        private static IEnumerator Measure(float seconds, int players)
        {
            var frames = new List<float>(20000);
            using var garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            long allocated = 0;
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
                allocated += garbage.LastValue;
            }
            frames.Sort();
            float sum = 0f;
            foreach (float ms in frames)
            {
                sum += ms;
            }
            string memory = garbage.Valid ? (allocated / frames.Count).ToString(CultureInfo.InvariantCulture) + " bytes" : "not available in this build";
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[os-test] frame time with {0} orangutans: average {1:0.000} ms, middle {2:0.000} ms, 95% below {3:0.000} ms, {4} frames, garbage per frame {5}",
                players, sum / frames.Count, frames[frames.Count / 2], frames[frames.Count * 95 / 100], frames.Count, memory));
        }

        public static string Describe()
        {
            var game = SandboxGame.Instance;
            if (game == null)
            {
                return "";
            }
            var text = new StringBuilder(" players=").Append(game.Everyone.Count).Append(" waiting=").Append(game.IsWaiting)
                .Append(" timescale=").Append(Time.timeScale.ToString(CultureInfo.InvariantCulture))
                .Append(" networkObjects=").Append(UnityEngine.Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include).Length);
            foreach (var one in game.Everyone)
            {
                text.Append(one is RemoteOrangutan ? " | other " : " | own ").Append(one.State)
                    .Append(one.transform.position.ToString("0.000", CultureInfo.InvariantCulture))
                    .Append(" facing ").Append(one.Facing.ToString("0", CultureInfo.InvariantCulture));
                if (one is RemoteOrangutan other)
                {
                    text.Append(" received ").Append(other.Track.Received).Append(" dropped ").Append(other.Track.Dropped);
                }
            }
            return text.ToString();
        }
    }
}
