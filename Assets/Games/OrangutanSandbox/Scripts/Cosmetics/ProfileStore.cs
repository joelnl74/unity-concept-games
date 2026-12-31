using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Keeps one player's profile in a small JSON file. A change is written to a new file first, which then takes the place of
    /// the old one in one step; the old one stays as a backup. The slow part of that, waiting for the disk, happens beside the
    /// game. A change is refused when the new file cannot even be opened. Should the disk fail after that, the game keeps the
    /// change, takes no further one before it is safe, and goes on trying. Settings and best scores stay in PlayerPrefs, as before.
    /// </summary>
    public sealed partial class ProfileStore
    {
        private const string FileName = "profile.json";
        private const string BackupEnding = ".bak", NewEnding = ".tmp", BrokenEnding = ".broken", NewerEnding = ".newer";
        /// <summary>Start the game with -profile NAME to play with another save, such as for two windows on one computer.</summary>
        private const string Argument = "-profile";

        /// <summary>Together well under a tenth of a second, and only when the file is held by something else.</summary>
        private const int Attempts = 5, PauseMilliseconds = 15;

        [AutoStaticsCleanup]
        private static string folder;
        /// <summary>What the stores are writing right now. Whoever reads a file waits for it.</summary>
        [AutoStaticsCleanup]
        private static Task lastWrite = Task.CompletedTask;

        private readonly string file;
        private readonly object door = new object();       // for the three below, which the writing thread changes too
        private bool isWriting;
        private byte[] waiting;     // the newest profile that is not on its way to the disk yet
        private bool isBehind;      // the disk failed, and "waiting" is what it still has to get
        private bool canWrite;      // false while the save exists but cannot be read: writing would lose it
        private bool isNewer;       // written by a later version of the game; after Load only the writing thread uses it

        public ProfileStore(string folder)
        {
            file = Path.Combine(folder, FileName);
            Current = PlayerProfile.CreateNew();
        }

        /// <summary>
        /// Where the player's profile is. The tests give this another value (TestProfiles), so a test run never touches the
        /// profile of whoever plays on this computer, or of another test run.
        /// </summary>
        public static string Folder { get => folder ??= PlayerFolder(); set => folder = value; }

        /// <summary>As it was last read or changed. Read it only: Commit changes it.</summary>
        public PlayerProfile Current { get; private set; }

        public string FilePath => file;

        /// <summary>The disk failed after a change was accepted. Flush tries again.</summary>
        public bool IsBehind
        {
            get
            {
                lock (door)
                {
                    return isBehind;
                }
            }
        }

        /// <summary>Waits until nothing is on its way to the disk any more: before a file is read, and before the game ends.</summary>
        public static void FinishWriting() => lastWrite.Wait();

        /// <summary>Reads the save. One that is broken is set aside and its backup is used.</summary>
        public void Load()
        {
            FinishWriting();
            isBehind = false;
            waiting = null;
            isNewer = false;
            canWrite = true;
            Current = PlayerProfile.CreateNew();
            if (TryRead(file, out PlayerProfile read, out bool isBroken))
            {
                Use(read);
                return;
            }
            if (!canWrite)
            {
                return;
            }
            if (isBroken)
            {
                SetAside();
            }
            if (TryRead(file + BackupEnding, out read, out _))
            {
                Debug.LogWarning("The saved profile was missing or broken. The backup is used.");
                Use(read);
            }
        }

        /// <summary>
        /// The only way to change a profile: uses a changed copy, and has it written beside the game. False when it cannot be
        /// written; everything is then as before, and the same call can be tried again. A file that something else holds is waited
        /// for a moment, unless the call is not patient: for what tries again by itself in the middle of play.
        /// </summary>
        public bool Commit(Action<PlayerProfile> change, bool isPatient = true)
        {
            if (!canWrite)
            {
                Load();
                if (!canWrite)
                {
                    return false;
                }
            }
            if (IsBehind && !(isPatient && Flush()))
            {
                return false;
            }
            PlayerProfile next = Current.Copy();
            change(next);
            if (!Send(ToText(next), isPatient ? Attempts : 1))
            {
                return false;
            }
            Current = next;
            return true;
        }

        /// <summary>Waits until everything is on the disk, and tries again what failed. False when it still does not work.</summary>
        public bool Flush()
        {
            FinishWriting();
            byte[] text;
            lock (door)
            {
                if (!isBehind)
                {
                    return true;
                }
                text = waiting;
            }
            if (!TryWrite(null, text))
            {
                return false;
            }
            lock (door)
            {
                isBehind = false;
                waiting = null;
            }
            return true;
        }

        /// <summary>The same beside the game. The answer is IsBehind, a little later.</summary>
        public void TryAgain()
        {
            byte[] text;
            lock (door)
            {
                if (!isBehind || isWriting)
                {
                    return;
                }
                text = waiting;
                waiting = null;
                isWriting = true;
            }
            Begin(null, text);
        }

        private void Begin(FileStream stream, byte[] text)
        {
            Task write = Task.Run(() => WriteAll(stream, text));
            lastWrite = lastWrite.IsCompleted ? write : Task.WhenAll(lastWrite, write);
        }

        /// <summary>False when the new file cannot be opened. That is where a full, locked or missing folder shows, and it takes no time.</summary>
        private bool Send(byte[] text, int attempts)
        {
            lock (door)
            {
                if (isWriting)
                {
                    waiting = text;     // the one before it is not needed any more
                    return true;
                }
            }
            FileStream stream = OpenNew(attempts);
            if (stream == null)
            {
                return false;
            }
            isWriting = true;       // nobody else is writing here
            Begin(stream, text);
            return true;
        }

        /// <summary>On its own thread: this one, and then whatever came meanwhile.</summary>
        private void WriteAll(FileStream stream, byte[] text)
        {
            while (true)
            {
                bool isDone = TryWrite(stream, text);
                stream = null;
                lock (door)
                {
                    isBehind = !isDone && waiting == null;
                    if (waiting == null)
                    {
                        waiting = isDone ? null : text;
                        isWriting = false;
                        return;
                    }
                    text = waiting;
                    waiting = null;
                }
            }
        }

        private static byte[] ToText(PlayerProfile profile) => Encoding.UTF8.GetBytes(JsonUtility.ToJson(profile, true));

        private static string PlayerFolder()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(arguments, Argument);
            string name = at >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : "player";
            foreach (char bad in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(bad, '_');
            }
            return Path.Combine(Application.persistentDataPath, "Profiles", name.Trim('.', ' '));
        }

        private static bool IsDiskProblem(Exception problem) => problem is IOException || problem is UnauthorizedAccessException;

        private void Use(PlayerProfile read)
        {
            isNewer = read.version > PlayerProfile.CurrentVersion;
            read.Migrate();
            Current = read;
        }

        private bool TryRead(string path, out PlayerProfile profile, out bool isBroken)
        {
            profile = null;
            isBroken = false;
            try
            {
                if (!File.Exists(path))
                {
                    return false;
                }
                profile = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(path));
                isBroken = profile == null;
                return profile != null;
            }
            catch (ArgumentException)       // not JSON, or cut off
            {
                isBroken = true;
                return false;
            }
            catch (Exception problem) when (IsDiskProblem(problem))
            {
                Debug.LogWarning("The saved profile cannot be read right now: " + problem.Message);
                canWrite = false;
                return false;
            }
        }

        private void SetAside()
        {
            try
            {
                File.Copy(file, file + BrokenEnding, true);
                File.Delete(file);
            }
            catch (Exception problem) when (IsDiskProblem(problem))
            {
                Debug.LogWarning("The broken profile could not be set aside: " + problem.Message);
                canWrite = false;
            }
        }

        /// <summary>A virus scanner or a backup may hold a file for a moment right after the last save, so everything is tried a few times.</summary>
        private bool TryWrite(FileStream stream, byte[] text)
        {
            for (int left = Attempts - 1; left >= 0; left--)
            {
                if (TryWriteOnce(ref stream, text, left == 0))
                {
                    return true;
                }
                if (left > 0)
                {
                    Thread.Sleep(PauseMilliseconds);
                }
            }
            return false;
        }

        /// <summary>Null when it cannot be opened, after a few tries.</summary>
        private FileStream OpenNew(int attempts)
        {
            for (int left = attempts - 1; ; left--)
            {
                try
                {
                    return Open();
                }
                catch (Exception problem) when (IsDiskProblem(problem))
                {
                    if (left == 0)
                    {
                        Warn(problem);
                        return null;
                    }
                }
                Thread.Sleep(PauseMilliseconds);
            }
        }

        private FileStream Open()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            return new FileStream(file + NewEnding, FileMode.Create, FileAccess.Write, FileShare.None);
        }

        /// <summary>Without a stream it opens one. It is closed afterwards in any case.</summary>
        private bool TryWriteOnce(ref FileStream open, byte[] text, bool isLast)
        {
            try
            {
                using (FileStream stream = open ?? Open())
                {
                    open = null;
                    stream.Write(text, 0, text.Length);
                    stream.Flush(true);
                }
                if (!File.Exists(file))
                {
                    File.Move(file + NewEnding, file);
                    return true;
                }
                if (isNewer)
                {
                    File.Copy(file, file + NewerEnding, true);      // what only the later version understands
                    isNewer = false;
                }
                File.Replace(file + NewEnding, file, file + BackupEnding);
                return true;
            }
            catch (Exception problem) when (IsDiskProblem(problem))
            {
                if (isLast)
                {
                    Warn(problem);
                }
                return false;
            }
        }

        private static void Warn(Exception problem) => Debug.LogWarning("The profile could not be saved: " + problem.Message);
    }
}
