using UnityEngine;
using UnityEngine.Analytics;
using UnityEngine.UnityConsent;

namespace Orangutan.Playtest
{
    /// <summary>
    /// Once a project is linked to Unity Cloud, the engine itself reports the hardware and the session of every player, solo ones too.
    /// Nobody was asked about that, so it is switched off before it starts. Only a private game contacts anybody.
    /// Engine Diagnostics does not listen to this; it is disabled in the build profile, and SilenceCheck watches over both.
    /// </summary>
    internal static class NoStatistics
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void SwitchOff()
        {
            Analytics.initializeOnStartup = false;
            Analytics.enabled = false;
            Analytics.deviceStatsEnabled = false;
            EndUserConsent.SetConsentState(new ConsentState { AnalyticsIntent = ConsentStatus.Denied, AdsIntent = ConsentStatus.Denied });
        }
    }
}
