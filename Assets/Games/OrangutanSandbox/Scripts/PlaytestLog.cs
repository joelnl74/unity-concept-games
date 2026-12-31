using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ConceptGames;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox
{
    /// <summary>
    /// Writes down what a player does during a playtest: one text file each time the town is loaded, on this computer only,
    /// ending with a summary for the five success signals of the design document. Off until a tester switches it on in the
    /// debug panel (F3); the choice is remembered. This component only exists while it is on, and it only watches the
    /// game from outside, so it cannot change how anything plays. How to use it: Docs/OrangutanSandbox/PLAYTEST.md.
    /// </summary>
    [DefaultExecutionOrder(10000)]      // looks after everybody else has moved
    public partial class PlaytestLog : MonoBehaviour
    {
        const string FolderName = "Orangutan Sandbox playtest logs";
        const float RetryWindow = 60f;      // s; a leap this soon after the last attempt ended is a retry
        const float SaveEvery = 5f;         // s between saves when nothing happens
        const float StillAfter = 10f;       // s without moving before it counts as standing still
        const float StillSpeed = 0.3f;      // m/s
        const float BlowerPause = 1f;       // s; shorter gaps belong to the same burst
        const float ThrownSpeed = 3.5f;     // m/s relative to the orangutan; putting down is 1.2, the weakest throw 10
        const float PutInCart = 4f;         // m; nobody jumps this far in one step, so the game moved them

        static readonly string[] Ways = { "the ground", "the cart", "the air", "another hold" };
        static readonly string[] Doing = { "on foot", "driving", "in the air", "hanging" };
        const int Foot = 0, InCart = 1, InAir = 2, OnHold = 3;

        class HoldUse
        {
            public string Name;
            public readonly int[] From = new int[4];
        }

        class Attempt
        {
            public int Number, Holds;
            public float Start, Seconds;
            public bool Retry, Over, Landed;
            public string Result;
            public readonly StringBuilder Route = new StringBuilder();
        }

        // ------------------------------------------------------------------ the switch
        [AutoStaticsCleanup] static PlaytestLog current;

        /// <summary>Tests use a name and a folder of their own, so they never touch the player's.</summary>
        [AutoStaticsCleanup]
        public static string Setting = "orangutan.playtestlog";
        public static string Folder { get => folder ?? Path.Combine(Application.persistentDataPath, FolderName); set => folder = value; }
        [AutoStaticsCleanup] static string folder;

        /// <summary>The file being written, or null when nothing is.</summary>
        public static string CurrentFile => current != null && current.file != null ? current.file.Path : null;

        public static bool On
        {
            get => PlayerPrefs.GetInt(Setting, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(Setting, value ? 1 : 0);
                PlayerPrefs.Save();
                if (value) StartIfOn();
                else if (current != null) current.Stop("the log was switched off");
            }
        }

        /// <summary>For the button in the debug panel.</summary>
        public static void Toggle()
        {
            On = !On;
            if (!On && SandboxGame.Instance != null) SandboxGame.Instance.Toast("Playtest log is OFF", ToastKind.Info, 4f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Listen()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            StartIfOn();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => StartIfOn();

        static void StartIfOn()
        {
            if (current != null || SandboxGame.Instance == null || !On) return;
            SandboxGame.Instance.gameObject.AddComponent<PlaytestLog>();
        }

        // ------------------------------------------------------------------ what it remembers
        SandboxGame game;
        OrangutanController ape;
        LogFile file;
        readonly StringBuilder fresh = new StringBuilder();     // lines not saved yet
        string ending;

        float startedAt, now, nextSave;
        ApeState was;
        Vector3 wasAt;
        int stunts, allHolds;
        float firstCart = -1f, firstLeap = -1f, jobDone = -1f;

        readonly float[] spent = new float[4];
        float freeTime, stillFor, still, freeStill;

        readonly List<Attempt> attempts = new List<Attempt>();
        Attempt attempt;                                        // the one going on now
        int slowLeaps, wayUp;

        readonly Dictionary<Grip, HoldUse> holds = new Dictionary<Grip, HoldUse>();

        PropItem carried;
        readonly SortedDictionary<string, int> picked = new SortedDictionary<string, int>(StringComparer.Ordinal);
        int pickedUp, thrown;
        float firstPickup = -1f;
        readonly int[] pickedWhile = new int[4], thrownWhile = new int[4];

        readonly float[] blown = new float[4], burst = new float[4];
        float burstLength, blowerQuiet;

        // ------------------------------------------------------------------ start and stop
        void Awake()
        {
            current = this;
            game = GetComponent<SandboxGame>();
            ape = game.Ape;
            try { file = new LogFile(Folder); }
            catch (Exception e) { GiveUp(e); return; }

            float before = Time.timeSinceLevelLoad;
            startedAt = Time.time - before;
            now = before;
            was = ape.State;
            wasAt = ape.transform.position;
            stunts = game.StuntsDone;
            allHolds = game.Level.Grips.Count;
            carried = ape.Carried;

            fresh.Append("ORANGUTAN SANDBOX PLAYTEST LOG\n");
            fresh.Append("Started ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(", game version ").Append(Application.version).Append('\n');
            fresh.Append("This file stays on this computer. It holds no names or other personal data.\n");
            fresh.Append("Times are minutes:seconds of play since the town loaded. The clock stops in the pause menu.\n\n");
            if (before > 2f) Note("The log was switched on now. What happened before is missing.");
            if (game.MissionDone) { jobDone = now; Note("The valet job was already done."); }
            if (was == ApeState.Cart) { firstCart = now; Note("Already in the cart."); }
            Save();
            if (file == null) return;
            Debug.Log("[PlaytestLog] Writing to " + file.Path);
            game.Toast("Playtest log is ON: " + Path.GetFileName(file.Path), ToastKind.Info, 4f);
        }

        void OnApplicationQuit() => Close("the game was closed");

        void OnDestroy()
        {
            Close("the player left or restarted the town");
            if (current == this) current = null;
        }

        void Stop(string why)
        {
            Close(why);
            current = null;
            Destroy(this);
        }

        /// <summary>Only uses what it remembers itself: the rest of the scene may be gone already.</summary>
        void Close(string why)
        {
            if (file == null) return;
            ending = why;
            EndBurst();
            if (attempt != null) EndAttempt("not finished because " + why, false);
            Note("End: " + why + ".");
            Save();
            try { file?.Dispose(); } catch (Exception e) { Debug.LogWarning("[PlaytestLog] " + e.Message); }
            file = null;
        }

        /// <summary>The disk is full, the folder is locked: say so once and leave the game alone.</summary>
        void GiveUp(Exception e)
        {
            Debug.LogWarning("[PlaytestLog] Stopped, because writing failed: " + e.Message);
            try { file?.Dispose(); } catch (Exception) { /* nothing more to save */ }
            file = null;
            enabled = false;
            if (ending != null) return;         // closing down: no messages on screen any more
            if (game != null) game.Toast("Playtest log stopped: it could not write its file", ToastKind.Warning, 6f);
            current = null;
            Destroy(this);
        }

        // ------------------------------------------------------------------ watching
        // physics steps and frames both change the state, and several steps can fit in one frame
        void FixedUpdate() => Look();

        void LateUpdate()
        {
            Look();
            if (fresh.Length > 0 || now >= nextSave) Save();
        }

        void Look()
        {
            if (file == null) return;
            float t = Mathf.Max(now, Time.time - startedAt), dt = t - now;
            now = t;
            var s = ape.State;
            var at = ape.transform.position;
            CountTime(dt);
            if (s != was) StateChanged(s, at);
            // only the bay throws you back up onto the quay
            if (attempt != null && s == ApeState.Air && wasAt.y < 0f && at.y - wasAt.y > 0.6f) EndAttempt("fell in the bay", false);
            stunts = game.StuntsDone;
            if (ape.Carried != carried) CarriedChanged(s);
            WatchBlower(dt);
            was = s;
            wasAt = at;
        }

        static int Now(ApeState s) => s == ApeState.Cart ? InCart : s == ApeState.Swing || s == ApeState.Climb ? OnHold : s == ApeState.Ground || s == ApeState.Flop || s == ApeState.Vault ? Foot : InAir;

        void CountTime(float dt)
        {
            spent[Now(was)] += dt;
            bool free = game.MissionDone && !game.MissionActive;
            if (free && jobDone < 0f) { jobDone = now; Note("Valet job done. Free play from here."); }
            if (free) freeTime += dt;

            if (ape.Velocity.sqrMagnitude > StillSpeed * StillSpeed || ape.MoveInput != Vector3.zero || ape.Blowing) { stillFor = 0f; return; }
            float before = stillFor;
            stillFor += dt;
            if (stillFor < StillAfter) return;
            float add = before < StillAfter ? stillFor : dt;
            still += add;
            if (free) freeStill += Mathf.Min(add, freeTime);
        }

        void StateChanged(ApeState s, Vector3 at)
        {
            if (was == ApeState.Cart) LeftCart();
            if (s == ApeState.Reach && ape.Hold != null) wayUp = Now(was);
            if (s == ApeState.Swing) Grabbed(was == ApeState.Reach ? wayUp : Now(was));
            else if (s == ApeState.Cart) EnteredCart();
            else if (attempt != null && Now(s) == Foot && Now(was) != Foot && at.y < game.Rules.StreetHeight) EndAttempt("landed on the street", false);
        }

        // ------------------------------------------------------------------ cart and stunt
        void EnteredCart()
        {
            if (firstCart < 0f) { firstCart = now; Note("First time in the cart."); }
            if (attempt == null) return;
            if (game.StuntsDone > stunts) EndAttempt("LANDED IN THE CART", true);
            else if ((wasAt - game.Cart.SeatPosition).magnitude > PutInCart) EndAttempt("given up and put back in the cart", false);
            else EndAttempt("back in the cart but it did not count", false);
        }

        void LeftCart()
        {
            var cart = game.Cart.Body.linearVelocity;
            if (ape.Body.linearVelocity.y - cart.y < ape.Tuning.CartLeapSpeed / 2f) return;     // stepped out, or moved by the debug panel
            float speed = cart.magnitude;
            string how = "leapt from the cart at " + Num(speed) + " m/s";
            if (firstLeap < 0f) { firstLeap = now; how += " (first leap)"; }
            if (speed <= game.Rules.StuntMinSpeed)
            {
                slowLeaps++;
                Note("Too slow for a stunt: " + how + ".");
                return;
            }
            var last = attempts.Count > 0 ? attempts[attempts.Count - 1] : null;
            float gap = last == null ? float.MaxValue : now - last.Start - last.Seconds;
            attempt = new Attempt { Number = attempts.Count + 1, Start = now, Retry = gap <= RetryWindow };
            attempts.Add(attempt);
            Note("Attempt " + attempt.Number + ": " + how + (attempt.Retry ? ", a retry " + Num(gap) + " s after the last one " + (last.Landed ? "landed" : "failed") : "") + ".");
        }

        void EndAttempt(string result, bool landed)
        {
            attempt.Seconds = now - attempt.Start;
            attempt.Over = true;
            attempt.Landed = landed;
            attempt.Result = result;
            Note("Attempt " + attempt.Number + " over: " + result + ". " + Count(attempt.Holds, "hold") + " in " + Num(attempt.Seconds) + " s" + (attempt.Holds > 0 ? ": " + attempt.Route : "") + ".");
            attempt = null;
        }

        void Grabbed(int way)
        {
            var g = ape.Hold;
            bool known = holds.TryGetValue(g, out var use);
            if (!known) holds[g] = use = new HoldUse { Name = g.Name };
            if (++use.From[way] == 1) Note((known ? "Hold in a new way: " : "New hold: ") + use.Name + ", from " + Ways[way] + ".");
            if (attempt == null) return;
            attempt.Route.Append(attempt.Holds++ == 0 ? "" : " > ").Append(use.Name);
        }

        // ------------------------------------------------------------------ props and the leaf blower
        void CarriedChanged(ApeState s)
        {
            int doing = Now(s);
            if (carried != null)
            {
                bool threw = carried.Body.linearVelocity.magnitude > ThrownSpeed && (carried.Body.linearVelocity - ape.Velocity).magnitude > ThrownSpeed;
                string how = s == ApeState.Flop ? "Lost in a fall: " : threw ? "Threw: " : "Put down: ";
                if (threw && s != ApeState.Flop) { thrown++; thrownWhile[doing]++; }
                Note(how + carried.Type + ", " + Doing[doing] + ".");
            }
            carried = ape.Carried;
            if (carried == null) return;
            if (firstPickup < 0f) firstPickup = now;
            pickedUp++;
            pickedWhile[doing]++;
            picked.TryGetValue(carried.Type, out int n);
            picked[carried.Type] = n + 1;
            Note("Picked up: " + carried.Type + ", " + Doing[doing] + ".");
        }

        void WatchBlower(float dt)
        {
            if (ape.Blowing)
            {
                int doing = Now(ape.State);
                burst[doing] += dt;
                blown[doing] += dt;
                burstLength += dt;
                blowerQuiet = 0f;
            }
            else if (burstLength > 0f && (blowerQuiet += dt) > BlowerPause) EndBurst();
        }

        void EndBurst()
        {
            if (burstLength > 0f) Note("Leaf blower for " + Num(burstLength) + " s: " + Split(burst, true) + ".");
            Array.Clear(burst, 0, burst.Length);
            burstLength = blowerQuiet = 0f;
        }

        // ------------------------------------------------------------------ the text
        void Note(string text) => fresh.Append(Clock(now).PadLeft(7)).Append("  ").Append(text).Append('\n');

        static string Num(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        static string Clock(float t)
        {
            int tenths = Mathf.FloorToInt(t * 10f);
            return (tenths / 600).ToString(CultureInfo.InvariantCulture) + ":" + (tenths / 10 % 60).ToString("00", CultureInfo.InvariantCulture) + "." + tenths % 10;
        }
        static string Count(int n, string what) => n + " " + what + (n == 1 ? "" : "s");
        static string When(float t) => t < 0f ? "never" : Clock(t);

        /// <summary>"on foot 3, hanging 1", leaving out what never happened.</summary>
        static string Split(int[] n)
        {
            string s = "";
            for (int i = 0; i < n.Length; i++) if (n[i] > 0) s += (s == "" ? "" : ", ") + Doing[i] + " " + n[i];
            return s == "" ? "none" : s;
        }

        static string Split(float[] t, bool seconds)
        {
            string s = "";
            for (int i = 0; i < t.Length; i++) if (t[i] > 0f) s += (s == "" ? "" : ", ") + Doing[i] + " " + (seconds ? Num(t[i]) + " s" : Clock(t[i]));
            return s == "" ? "none" : s;
        }

        /// <summary>Rewritten with every save, so the file always ends with one that is up to date.</summary>
        string Summary()
        {
            var b = new StringBuilder("\nHOLDS USED   (how often, and from where)\n");
            int several = 0;
            var ways = new int[4];
            foreach (var h in holds.Values)
            {
                int kinds = 0;
                string from = "";
                for (int i = 0; i < 4; i++)
                {
                    if (h.From[i] == 0) continue;
                    kinds++;
                    ways[i]++;
                    from += (from == "" ? "" : ", ") + Ways[i] + " " + h.From[i];
                }
                if (kinds > 1) several++;
                b.Append("  ").Append(h.Name.PadRight(26)).Append(' ').Append(from).Append('\n');
            }
            if (holds.Count == 0) b.Append("  none\n");

            int landed = 0, held = 0, retries = 0, afterLanding = 0, tries = attempts.Count;
            string results = "";
            var kindsOfEnd = new Dictionary<string, int>();
            for (int i = 0; i < tries; i++)
            {
                var a = attempts[i];
                if (a.Landed) landed++;
                if (a.Holds > 0) held++;
                if (a.Retry) { retries++; if (attempts[i - 1].Landed) afterLanding++; }
                string end = a.Landed ? "landed in the cart" : a.Over ? a.Result : "still going";
                kindsOfEnd.TryGetValue(end, out int n);
                kindsOfEnd[end] = n + 1;
            }
            foreach (var e in kindsOfEnd) results += (results == "" ? "" : ", ") + e.Value + " " + e.Key;

            b.Append("\nSUMMARY\n");
            b.Append("Played ").Append(Clock(now)).Append(". ").Append(ending != null ? "Ended normally: " + ending + "." : "No normal ending: the game is still running, or it was closed suddenly. Saved at least every " + SaveEvery.ToString("0", CultureInfo.InvariantCulture) + " s.").Append('\n');
            b.Append("Time spent: ").Append(Split(spent, false)).Append(". Standing still: ").Append(Clock(still)).Append(".\n\n");

            b.Append("1. Tries the stunt without being told how\n");
            b.Append("   First in the cart: ").Append(When(firstCart)).Append(". First leap: ").Append(When(firstLeap)).Append(".\n");
            b.Append("   Attempts (leaps from a moving cart): ").Append(tries).Append(". Reached at least one hold: ").Append(held).Append(". Landed back in the cart: ").Append(landed).Append(".\n");
            if (tries > 0) b.Append("   How they ended: ").Append(results).Append(".\n");
            if (slowLeaps > 0) b.Append("   Leaps from a cart that was too slow: ").Append(slowLeaps).Append(".\n");
            b.Append("2. Repeats the stunt by choice\n");
            b.Append("   Retries within ").Append(RetryWindow.ToString("0", CultureInfo.InvariantCulture)).Append(" s: ").Append(retries).Append(" (after a success ").Append(afterLanding).Append(", after a failure ").Append(retries - afterLanding).Append(").\n");
            b.Append("3. Spends time in free roam without an objective\n");
            b.Append(jobDone < 0f ? "   The valet job was not finished, so there was an objective on screen all the time.\n"
                : "   Valet job done at " + Clock(jobDone) + ". Played after that: " + Clock(freeTime) + ", of which standing still: " + Clock(freeStill) + ".\n");
            b.Append("4. Uses grab points in more than one way\n");
            b.Append("   Different holds: ").Append(holds.Count).Append(" of ").Append(allHolds).Append(". Reached from the ground: ").Append(ways[Foot]).Append(", the cart: ").Append(ways[InCart])
                .Append(", the air: ").Append(ways[InAir]).Append(", another hold: ").Append(ways[OnHold]).Append(".\n");
            b.Append("   Holds reached in more than one way: ").Append(several).Append(".\n");
            b.Append("5. Picks up props and experiments\n");
            b.Append("   First pickup: ").Append(When(firstPickup)).Append(". Picked up: ").Append(pickedUp).Append(" (").Append(Split(pickedWhile)).Append("). Thrown: ").Append(thrown).Append(" (").Append(Split(thrownWhile)).Append(").\n");
            b.Append("   Different kinds: ").Append(picked.Count);
            string list = "";
            foreach (var p in picked) list += (list == "" ? " (" : ", ") + p.Key + " " + p.Value;
            b.Append(list).Append(list == "" ? ".\n" : ").\n");
            b.Append("   Leaf blower: ").Append(Split(blown, true)).Append(".\n");
            return b.ToString();
        }

        void Save()
        {
            if (file == null) return;
            nextSave = now + SaveEvery;
            try { file.Write(fresh.ToString(), Summary()); }
            catch (Exception e) { GiveUp(e); }
            fresh.Clear();
        }

        /// <summary>
        /// Lines that stay, followed by a summary that the next save replaces. Every save goes to Windows in one piece, so the
        /// file is whole even when the game is killed right after it.
        /// </summary>
        sealed class LogFile : IDisposable
        {
            public readonly string Path;
            readonly FileStream stream;
            long linesEnd;

            public LogFile(string folder)
            {
                Directory.CreateDirectory(folder);
                string stem = System.IO.Path.Combine(folder, "playtest_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture));
                Path = stem + ".txt";
                for (int n = 2; File.Exists(Path); n++) Path = stem + "_" + n + ".txt";
                stream = new FileStream(Path, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            }

            public void Write(string lines, string summary)
            {
                var bytes = Encoding.UTF8.GetBytes(lines + summary);
                stream.Position = linesEnd;
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush();
                if (stream.Length > stream.Position) stream.SetLength(stream.Position);
                linesEnd += Encoding.UTF8.GetByteCount(lines);
            }

            public void Dispose() => stream.Dispose();
        }
    }
}
