using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The best stunts so far. Saved in PlayerPrefs like the shared settings, so they are still there the next time.</summary>
    public static class StuntBests
    {
        const string PlayerPrefix = "concept.orangutan-sandbox.";

        /// <summary>
        /// Where the bests are kept. The tests give this another value (TestBests), so a test run never touches the bests of
        /// whoever plays on this computer.
        /// </summary>
        public static string Prefix { get; set; } = PlayerPrefix;

        static string HoldsKey => Prefix + "stunt-holds";
        static string SecondsKey => Prefix + "stunt-seconds";

        /// <summary>False until the stunt has been done once.</summary>
        public static bool Any => PlayerPrefs.HasKey(HoldsKey) && PlayerPrefs.HasKey(SecondsKey);
        /// <summary>The most holds in one stunt. 0 before the first.</summary>
        public static int Holds => PlayerPrefs.GetInt(HoldsKey, 0);
        /// <summary>The fastest stunt, in tenths of a second as on the banner. 0 before the first.</summary>
        public static float Seconds => PlayerPrefs.GetFloat(SecondsKey, 0f);

        /// <summary>The time as the banner shows it. Results are compared like this too: a best has to look like one.</summary>
        public static float Rounded(float seconds) => Mathf.Round(seconds * 10f) / 10f;

        /// <summary>Compares a finished stunt with the bests and keeps whatever is better.</summary>
        public static void Add(int holds, float seconds, out bool faster, out bool moreHolds)
        {
            seconds = Rounded(seconds);
            faster = !Any || seconds < Seconds - 0.05f;
            moreHolds = !Any || holds > Holds;
            if (!faster && !moreHolds) return;
            float best = faster ? seconds : Seconds;
            PlayerPrefs.SetInt(HoldsKey, moreHolds ? holds : Holds);
            PlayerPrefs.SetFloat(SecondsKey, best);
            PlayerPrefs.Save();
        }

        public static void Forget()
        {
            PlayerPrefs.DeleteKey(HoldsKey);
            PlayerPrefs.DeleteKey(SecondsKey);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void UsePlayerBests() => Prefix = PlayerPrefix;
    }
}
