using UnityEngine;
using UnityEngine.Analytics;
using UnityEngine.UnityConsent;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// A project that is linked to Unity Cloud reports the hardware and the session of every player, also of those
    /// who play alone. Nobody was asked, so it is off before it starts. Only a party contacts anybody.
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
