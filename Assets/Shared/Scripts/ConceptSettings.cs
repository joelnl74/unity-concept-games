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
        static bool loaded;
        static float master = 1f, music = 0.7f, sfx = 1f;
        static bool screenShake = true;

        public static event Action Changed;

        public static float Master { get { Load(); return master; } set { master = Mathf.Clamp01(value); Save(); } }
        public static float Music { get { Load(); return music; } set { music = Mathf.Clamp01(value); Save(); } }
        public static float Sfx { get { Load(); return sfx; } set { sfx = Mathf.Clamp01(value); Save(); } }
        public static bool ScreenShake { get { Load(); return screenShake; } set { screenShake = value; Save(); } }

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set { Screen.fullScreen = value; Changed?.Invoke(); }
        }

        public static int Quality
        {
            get => QualitySettings.GetQualityLevel();
            set
            {
                int v = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(v, true);
                PlayerPrefs.SetInt(Prefix + "quality", v);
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
            if (PlayerPrefs.HasKey(Prefix + "quality"))
            {
                int q = PlayerPrefs.GetInt(Prefix + "quality");
                if (q >= 0 && q < QualitySettings.names.Length) QualitySettings.SetQualityLevel(q, true);
            }
            AudioListener.volume = master;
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
