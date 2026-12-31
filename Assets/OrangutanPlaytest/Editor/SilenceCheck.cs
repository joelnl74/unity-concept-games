using System.IO;
using UnityEditor;
using UnityEditor.Analytics;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.CrashReporting;
using UnityEngine;

namespace Orangutan.Playtest.Editor
{
    // A game linked to a Unity Cloud project reports about its players by itself, in solo too, unless every one of these is off.
    // Only a private game may contact anybody, so a build with one of them on is no playtest build.
    public static class SilenceCheck
    {
        // Values of the profile's Engine Diagnostics. Default means on as soon as a project is linked.
        private const string DiagnosticsField = "m_PlatformBuildProfile.m_InsightsSettingsContainer.m_BuildProfileEngineDiagnosticsState";
        private const int DiagnosticsDisabled = 0;
        private const string StartList = "RuntimeInitializeOnLoads.json";

        /// <summary>What would report about players in a build with this profile. Null when nothing does.</summary>
        public static string Problem(BuildProfile profile)
        {
            var diagnostics = new SerializedObject(profile).FindProperty(DiagnosticsField);
            if (diagnostics == null)
            {
                return $"{profile.name}: Engine Diagnostics was not found. This Unity version keeps it elsewhere; adapt SilenceCheck.";
            }
            if (diagnostics.intValue != DiagnosticsDisabled)
            {
                return $"{profile.name}: set Engine Diagnostics to Disabled in File > Build Profiles. Default is not off.";
            }
            return AnalyticsSettings.enabled ? "Analytics is on in Project Settings > Services." :
                PerformanceReportingSettings.enabled ? "Performance Reporting is on in Project Settings > Services." :
                CrashReportingSettings.enabled ? "Crash reporting is on in Project Settings > Services." : null;
        }

        /// <summary>The finished player must switch the engine's own statistics off at its start.</summary>
        public static void CheckPlayer(string folder)
        {
            string[] lists = Directory.GetFiles(folder, StartList, SearchOption.AllDirectories);
            if (lists.Length != 1 || !File.ReadAllText(lists[0]).Contains(nameof(NoStatistics)))
            {
                throw new BuildFailedException(nameof(NoStatistics) + " does not run in this player, so Unity's hardware statistics would be sent.");
            }
        }
    }
}
