using System.Threading;
using UnityEditor;
using UnityEngine;

namespace ConceptGames.EditorTools
{
    /// <summary>
    /// Automated runs without a window play no sound. The game still starts its sounds as usual, so tests can check them.
    /// An Editor with a window is never touched: Unity stores the mute for all Editors of this user, so the stored value is put back at once.
    /// </summary>
    [InitializeOnLoad]
    internal static class SilentBatchMode
    {
        private const string StoredMute = "AudioMasterMute";
        private const int LockWaitMs = 2000;

        static SilentBatchMode()
        {
            if (!Application.isBatchMode)
            {
                return;
            }

            Mute();
            EditorApplication.playModeStateChanged += _ => Mute();
        }

        private static void Mute()
        {
            if (EditorUtility.audioMasterMute)
            {
                return;
            }

            // several automated Editors can start together: one at a time, or one would store the mute of another
            using (var gate = new Mutex(false, "ConceptGames.SilentBatchMode"))
            {
                bool owned = false;
                try
                {
                    try
                    {
                        owned = gate.WaitOne(LockWaitMs);
                    }
                    catch (AbandonedMutexException)
                    {
                        owned = true;
                    }

                    bool had = EditorPrefs.HasKey(StoredMute);
                    bool stored = EditorPrefs.GetBool(StoredMute, false);
                    EditorUtility.audioMasterMute = true;
                    if (had)
                    {
                        EditorPrefs.SetBool(StoredMute, stored);
                    }
                    else
                    {
                        EditorPrefs.DeleteKey(StoredMute);
                    }
                }
                finally
                {
                    if (owned)
                    {
                        gate.ReleaseMutex();
                    }
                }
            }
        }
    }
}
