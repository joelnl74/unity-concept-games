using System;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Keeps one player's profile in a small JSON file. A change is written to a new file first, which then takes the place of
    /// the old one in one step; the old one stays as a backup. What is in memory only changes when that worked, so the game
    /// never shows something that is not saved. Settings and best scores stay in PlayerPrefs, as before.
    /// </summary>
    public sealed class ProfileStore
    {
        private const string FileName = "profile.json";
        private const string BackupEnding = ".bak", NewEnding = ".tmp", BrokenEnding = ".broken", NewerEnding = ".newer";
        /// <summary>Start the game with -profile NAME to play with another save, such as for two windows on one computer.</summary>
        private const string Argument = "-profile";

        /// <summary>Together well under a tenth of a second, and only when saving fails.</summary>
        private const int Attempts = 5, PauseMilliseconds = 15;

        private static string folder;

        private readonly string file;
        private bool canWrite;      // false while the save exists but cannot be read: writing would lose it
        private bool isNewer;       // written by a later version of the game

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

        /// <summary>As it was last read or written. Read it only: Commit changes it.</summary>
        public PlayerProfile Current { get; private set; }

        public string FilePath => file;

        /// <summary>Reads the save. One that is broken is set aside and its backup is used.</summary>
        public void Load()
        {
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
        /// The only way to change a profile: writes a changed copy, and uses it once it is safely on the disk. False when it
        /// could not be written; everything is then as before, and the same call can be tried again.
        /// </summary>
        public bool Commit(Action<PlayerProfile> change)
        {
            if (!canWrite)
            {
                Load();
                if (!canWrite)
                {
                    return false;
                }
            }
            PlayerProfile next = Current.Copy();
            change(next);
            if (!TryWrite(next))
            {
                return false;
            }
            Current = next;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void UsePlayerFolder() => folder = null;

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

        /// <summary>A virus scanner or a backup may hold the file for a moment right after the last save, so it tries a few times.</summary>
        private bool TryWrite(PlayerProfile profile)
        {
            for (int left = Attempts - 1; left > 0; left--)
            {
                if (TryWriteOnce(profile, false))
                {
                    return true;
                }
                Thread.Sleep(PauseMilliseconds);
            }
            return TryWriteOnce(profile, true);
        }

        private bool TryWriteOnce(PlayerProfile profile, bool isLast)
        {
            string fresh = file + NewEnding;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                using (FileStream stream = new FileStream(fresh, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] text = Encoding.UTF8.GetBytes(JsonUtility.ToJson(profile, true));
                    stream.Write(text, 0, text.Length);
                    stream.Flush(true);
                }
                if (!File.Exists(file))
                {
                    File.Move(fresh, file);
                    return true;
                }
                if (isNewer)
                {
                    File.Copy(file, file + NewerEnding, true);      // what only the later version understands
                    isNewer = false;
                }
                File.Replace(fresh, file, file + BackupEnding);
                return true;
            }
            catch (Exception problem) when (IsDiskProblem(problem))
            {
                if (isLast)
                {
                    Debug.LogWarning("The profile could not be saved: " + problem.Message);
                }
                return false;
            }
        }
    }
}
