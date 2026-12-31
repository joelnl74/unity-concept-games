using System;
using System.Collections.Generic;
using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>Quality, frame rate and window as they were before a test, put back at the end together with what is saved about them.</summary>
    public sealed class KeptDisplay : IDisposable
    {
        private static readonly string[] Keys = { "concept.graphics", "concept.vsync", "concept.fps", "concept.windowWidth", "concept.windowHeight" };

        private readonly Dictionary<string, int> saved = new();
        private readonly bool vSync = ConceptSettings.VSync;
        private readonly int limit = ConceptSettings.FrameLimit;
        private readonly int quality = QualitySettings.GetQualityLevel();
        private readonly int vSyncCount = QualitySettings.vSyncCount;
        private readonly int frameRate = Application.targetFrameRate;

        public KeptDisplay()
        {
            foreach (string key in Keys)
            {
                if (PlayerPrefs.HasKey(key))
                {
                    saved[key] = PlayerPrefs.GetInt(key);
                }
                PlayerPrefs.DeleteKey(key);
            }
        }

        public void Dispose()
        {
            ConceptScreen.Window = null;
            ConceptSettings.VSync = vSync;
            ConceptSettings.FrameLimit = limit;
            QualitySettings.SetQualityLevel(quality, true);
            QualitySettings.vSyncCount = vSyncCount;
            Application.targetFrameRate = frameRate;
            foreach (string key in Keys)
            {
                PlayerPrefs.DeleteKey(key);
                if (saved.TryGetValue(key, out int value))
                {
                    PlayerPrefs.SetInt(key, value);
                }
            }
        }
    }
}
