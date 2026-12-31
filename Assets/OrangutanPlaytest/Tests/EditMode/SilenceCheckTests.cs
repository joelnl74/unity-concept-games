using System.IO;
using NUnit.Framework;
using Orangutan.Playtest.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace Orangutan.Playtest.Tests
{
    /// <summary>No playtest build reports about its players. See SilenceCheck.</summary>
    public sealed class SilenceCheckTests
    {
        private const string Diagnostics = "m_PlatformBuildProfile.m_InsightsSettingsContainer.m_BuildProfileEngineDiagnosticsState";

        private static BuildProfile Windows => AssetDatabase.LoadAssetAtPath<BuildProfile>(PlaytestBuild.ProfilePath(BuildTarget.StandaloneWindows64));

        [Test]
        public void ThePlaytestProfileReportsNothing()
        {
            Assert.IsNull(SilenceCheck.Problem(Windows));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void DiagnosticsThatAreOnOrLeftToUnityStopTheBuild(int state)
        {
            var profile = Object.Instantiate(Windows);
            try
            {
                var settings = new SerializedObject(profile);
                settings.FindProperty(Diagnostics).intValue = state;
                settings.ApplyModifiedPropertiesWithoutUndo();
                StringAssert.Contains("Engine Diagnostics", SilenceCheck.Problem(profile));
            }
            finally
            {
                Object.DestroyImmediate(profile);
            }
        }

        [Test]
        public void APlayerWithoutTheSwitchStopsTheBuild()
        {
            string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(folder);
            try
            {
                string list = Path.Combine(folder, "RuntimeInitializeOnLoads.json");
                Assert.Throws<BuildFailedException>(() => SilenceCheck.CheckPlayer(folder));
                File.WriteAllText(list, "{\"root\":[]}");
                Assert.Throws<BuildFailedException>(() => SilenceCheck.CheckPlayer(folder));
                File.WriteAllText(list, "{\"root\":[{\"className\":\"NoStatistics\",\"methodName\":\"SwitchOff\"}]}");
                Assert.DoesNotThrow(() => SilenceCheck.CheckPlayer(folder));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }
}
