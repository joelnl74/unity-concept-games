using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>
    /// Writes a small CSV of timestamped events per session, so a playtester can send it back.
    /// File: Application.persistentDataPath/playtest_log.csv (path is shown on the win screen).
    /// </summary>
    public class PlaytestLog
    {
        readonly string sessionId = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        readonly float startTime;
        public string FilePath { get; }

        public PlaytestLog()
        {
            startTime = Time.realtimeSinceStartup;
            FilePath = Path.Combine(Application.persistentDataPath, "playtest_log.csv");
            if (Application.isBatchMode) return;    // tests are no playtest
            try
            {
                if (!File.Exists(FilePath))
                    File.WriteAllText(FilePath, "session,seconds,event,detail\n", Encoding.UTF8);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CleanTheFlue] Playtest log disabled: " + e.Message);
            }
        }

        public float Elapsed => Time.realtimeSinceStartup - startTime;

        public void Event(string name, string detail = "")
        {
            string line = string.Format("{0},{1:0.0},{2},\"{3}\"\n", sessionId, Elapsed, name, detail.Replace("\"", "'"));
            Debug.Log("[Playtest] " + name + " " + detail);
            if (Application.isBatchMode) return;
            try { File.AppendAllText(FilePath, line, Encoding.UTF8); }
            catch (Exception) { /* logging must never break the game */ }
        }
    }
}
