using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The pictures of the player at this machine: small numbered files beside their save, the newest last. When there are too
    /// many the oldest goes. A folder that cannot be read or written means no pictures, never an error in the game.
    /// </summary>
    public sealed class PhotoAlbum
    {
        private const string FolderName = "Photos", Start = "photo_", Ending = ".jpg", NewEnding = ".tmp";

        private readonly List<string> files = new();
        private readonly int limit;
        private int last;       // number of the newest picture, whether it is saved yet or not

        public PhotoAlbum(string folder, int limit)
        {
            Folder = Path.Combine(folder, FolderName);
            this.limit = limit;
            Read();
        }

        /// <summary>A picture came or went.</summary>
        public event Action Changed;

        public string Folder { get; }

        /// <summary>Full paths, the oldest first.</summary>
        public IReadOnlyList<string> Files => files;
        public int Limit => limit;

        /// <summary>Where the next picture goes. Every call gives another one.</summary>
        public string NextFile()
        {
            last++;
            return Path.Combine(Folder, Start + last.ToString("D6", CultureInfo.InvariantCulture) + Ending);
        }

        /// <summary>
        /// Puts a finished picture on the disk. Works on any thread and throws what the disk says. It becomes a picture in one
        /// step, so a half written one is never shown.
        /// </summary>
        public static void Write(string file, byte[] jpg)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string fresh = file + NewEnding;
            File.WriteAllBytes(fresh, jpg);
            File.Move(fresh, file);
        }

        /// <summary>That file is there now.</summary>
        public void Add(string file)
        {
            int at = files.BinarySearch(file, StringComparer.Ordinal);
            if (at < 0)
            {
                files.Insert(~at, file);
            }
            for (int i = files.Count - limit; i > 0; i--)
            {
                TryDelete(files[0]);
                files.RemoveAt(0);
            }
            Changed?.Invoke();
        }

        /// <summary>False when the disk does not let go of it. Then it stays in the list as well.</summary>
        public bool Delete(string file)
        {
            if (!TryDelete(file))
            {
                return false;
            }
            files.Remove(file);
            Changed?.Invoke();
            return true;
        }

        public static int NumberOf(string file) => int.TryParse(Path.GetFileNameWithoutExtension(file).Substring(Start.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : 0;

        private static bool TryDelete(string file)
        {
            try
            {
                File.Delete(file);
                return true;
            }
            catch (Exception e) when (IsDisk(e))
            {
                Debug.LogWarning("[OrangutanSandbox] A photo could not be deleted: " + e.GetType().Name);
                return false;
            }
        }

        private void Read()
        {
            try
            {
                if (!Directory.Exists(Folder))
                {
                    return;
                }
                foreach (string file in Directory.GetFiles(Folder, Start + "*" + Ending))
                {
                    string number = Path.GetFileNameWithoutExtension(file).Substring(Start.Length);
                    if (int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int n))
                    {
                        files.Add(file);
                        last = Math.Max(last, n);
                    }
                }
                files.Sort(StringComparer.Ordinal);
            }
            catch (Exception e) when (IsDisk(e))
            {
                Debug.LogWarning("[OrangutanSandbox] The photos could not be read: " + e.GetType().Name);
            }
        }

        /// <summary>What goes wrong with files and is nobody's mistake.</summary>
        public static bool IsDisk(Exception e) => e is IOException or UnauthorizedAccessException or System.Security.SecurityException;
    }
}
