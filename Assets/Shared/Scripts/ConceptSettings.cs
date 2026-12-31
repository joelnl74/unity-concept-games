using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace ConceptGames
{
    /// <summary>Player settings shared by every concept game, saved in PlayerPrefs.</summary>
    [AutoStaticsCleanup]
    public static partial class ConceptSettings
    {
        const string Prefix = "concept.";
        // not "quality": that one counted six levels which all looked the same
        const string QualityKey = Prefix + "graphics", VSyncKey = Prefix + "vsync", FrameLimitKey = Prefix + "fps";
        static bool loaded;
        static float master = 1f, music = 0.7f, sfx = 1f;
        static bool screenShake = true;
        static bool vSync = true;
        static int frameLimit;

        public static event Action Changed;

        public static float Master { get { Load(); return master; } set { master = Mathf.Clamp01(value); Save(); } }
        public static float Music { get { Load(); return music; } set { music = Mathf.Clamp01(value); Save(); } }
        public static float Sfx { get { Load(); return sfx; } set { sfx = Mathf.Clamp01(value); Save(); } }
        public static bool ScreenShake { get { Load(); return screenShake; } set { screenShake = value; Save(); } }

        public static bool Fullscreen
        {
            get => ConceptScreen.IsFullscreen;
            set { ConceptScreen.IsFullscreen = value; Changed?.Invoke(); }
        }

        /// <summary>Waits for the display, so the picture never tears. While it is on there is no other frame limit.</summary>
        public static bool VSync
        {
            get { Load(); return vSync; }
            set
            {
                Load();
                vSync = value;
                PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0);
                ApplyFrameRate();
                Changed?.Invoke();
            }
        }

        /// <summary>Frames per second, 0 for no limit.</summary>
        public static int FrameLimit
        {
            get { Load(); return frameLimit; }
            set
            {
                Load();
                frameLimit = Mathf.Max(0, value);
                PlayerPrefs.SetInt(FrameLimitKey, frameLimit);
                ApplyFrameRate();
                Changed?.Invoke();
            }
        }

        public static int Quality
        {
            get => QualitySettings.GetQualityLevel();
            set
            {
                Load();
                int v = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(v, true);
                ApplyFrameRate();       // every level brings its own vertical sync
                PlayerPrefs.SetInt(QualityKey, v);
                Changed?.Invoke();
            }
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            master = PlayerPrefs.GetFloat(Prefix + "master", master);
            music = PlayerPrefs.GetFloat(Prefix + "music", music);
            sfx = PlayerPrefs.GetFloat(Prefix + "sfx", sfx);
            screenShake = PlayerPrefs.GetInt(Prefix + "shake", 1) == 1;
            // in the Editor the level picked in Project Settings stays until somebody uses the settings page
            int quality = PlayerPrefs.GetInt(QualityKey, Application.isEditor ? -1 : FirstQuality.Guess());
            if (quality >= 0 && quality < QualitySettings.names.Length) QualitySettings.SetQualityLevel(quality, true);
            vSync = PlayerPrefs.GetInt(VSyncKey, 1) == 1;
            frameLimit = Mathf.Max(0, PlayerPrefs.GetInt(FrameLimitKey, 0));
            // until the player chooses, a game may have its own limit
            if (PlayerPrefs.HasKey(VSyncKey) || PlayerPrefs.HasKey(FrameLimitKey)) ApplyFrameRate();
            AudioListener.volume = master;
        }

        static void ApplyFrameRate()
        {
            QualitySettings.vSyncCount = vSync ? 1 : 0;
            Application.targetFrameRate = vSync || frameLimit == 0 ? -1 : frameLimit;
        }

        static void Save()
        {
            PlayerPrefs.SetFloat(Prefix + "master", master);
            PlayerPrefs.SetFloat(Prefix + "music", music);
            PlayerPrefs.SetFloat(Prefix + "sfx", sfx);
            PlayerPrefs.SetInt(Prefix + "shake", screenShake ? 1 : 0);
            AudioListener.volume = master;
            Changed?.Invoke();
        }

        /// <summary>Call once at startup to apply saved values.</summary>
        public static void Apply() { Load(); }
    }
}
