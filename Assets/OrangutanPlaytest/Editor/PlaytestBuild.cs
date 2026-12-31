using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Orangutan.Playtest.Editor
{
    // Builds the saved scenes of the playtest build profile. No construction or scene edits.
    // The profile has its own scene list, product name and window settings, so the hub and its other games keep theirs.
    public static class PlaytestBuild
    {
        private const string ProfileFolder = "Assets/OrangutanPlaytest/BuildProfiles/";

        // For the players, copied beside the game.
        private const string HowToFile = "Assets/OrangutanPlaytest/Editor/HowToPlayTogether.txt";
        private const string LocalRevision = "local";

        internal static bool Running { get; private set; }
        internal static string Revision { get; private set; }
        internal static string BootScene { get; private set; }
        internal static string[] Scenes { get; private set; }
        internal static bool RelayEnabled { get; set; }
        internal static bool BootChecked { get; set; }

        [MenuItem("Tools/Orangutan/Build active desktop playtest")]
        public static void BuildLocal()
        {
            var folder = Path.GetFullPath(Path.Combine("Builds", "Local", Guid.NewGuid().ToString("N")));
            Build(folder, NewLocalRevision());
            EditorUtility.RevealInFinder(folder);
        }

        public static void BuildBatch()
        {
            if (Application.unityVersion != Environment.GetEnvironmentVariable("OS_EXPECTED_UNITY"))
            {
                throw new BuildFailedException($"Wrong Unity version {Application.unityVersion}. Check UNITY_EXE.");
            }
            string path = Environment.GetEnvironmentVariable("OS_PLAYTEST_OUTPUT");
            string revision = Environment.GetEnvironmentVariable("OS_PLAYTEST_REVISION");
            if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path) ||
                !Regex.IsMatch(revision ?? "", "^(local|[a-f0-9]{12})$"))
            {
                throw new BuildFailedException("Run Tools/Orangutan/build.py to supply a fresh output and revision.");
            }
            Build(path, revision == LocalRevision ? NewLocalRevision() : revision);
        }

        // Two builds of changing sources must never take each other for the same one: only players with the same build get together.
        private static string NewLocalRevision() => LocalRevision + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);

        public static string ProfilePath(BuildTarget target)
        {
            return ProfileFolder + (target == BuildTarget.StandaloneOSX ? "Orangutan-macOS.asset" : "Orangutan-Windows.asset");
        }

        private static void Build(string folder, string revision)
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
            if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneOSX)
            {
                throw new BuildFailedException("Activate Windows x64 or macOS in Build Profiles.");
            }
            if (Directory.Exists(folder) || File.Exists(folder))
            {
                throw new BuildFailedException("Refusing to overwrite an output. Select a fresh directory.");
            }
            string profilePath = ProfilePath(target);
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(profilePath);
            if (profile == null || !profile.overrideGlobalScenes)
            {
                throw new BuildFailedException($"{profilePath}: missing, or Override Global Scene List is off. " +
                    "Fix it in File > Build Profiles: playtest scene first, then the offline game scene.");
            }
            if (SilenceCheck.Problem(profile) is string problem)
            {
                throw new BuildFailedException(problem);
            }
            // The profile keeps its own copy of the player settings, so a project linked later has to reach it too.
            string linkedProject = CloudProjectSettings.projectId;
            if (!string.IsNullOrEmpty(linkedProject) && !File.ReadAllText(profilePath).Contains("cloudProjectId: " + linkedProject))
            {
                throw new BuildFailedException($"{profilePath}: its player settings name another Unity Cloud project than Project Settings > Services. " +
                    "In File > Build Profiles reset the profile's player settings, then set Product Name, Windowed and Run In Background again.");
            }
            var scenes = profile.GetScenesForBuild().Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0 || scenes.Any(p => !File.Exists(p)) ||
                scenes.Distinct().Count() != scenes.Length)
            {
                throw new BuildFailedException($"{profilePath}: Scene List is empty or has a missing or duplicate scene.");
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    throw new BuildFailedException("Save open scenes before building.");
                }
            }
            Directory.CreateDirectory(folder);
            string player = target == BuildTarget.StandaloneOSX ? "Orangutan.app" : "Orangutan.exe";
            var options = new BuildPlayerWithProfileOptions
            {
                buildProfile = profile,
                locationPathName = Path.Combine(folder, player),
                options = BuildOptions.StrictMode | BuildOptions.CleanBuildCache
            };
            // Building with a profile also makes it the active one. Left that way, the Editor would lose the hub from its scene list.
            var activeBefore = BuildProfile.GetActiveBuildProfile();
            Revision = revision;
            BootScene = scenes[0];
            Scenes = scenes;
            BootChecked = false;
            Running = true;
            try
            {
                BuildReport result = BuildPipeline.BuildPlayer(options);
                if (result == null || result.summary.result != BuildResult.Succeeded || !BootChecked)
                {
                    throw new BuildFailedException("No verified playtest build. Inspect the build log and first scene.");
                }
                SilenceCheck.CheckPlayer(folder);
                File.WriteAllText(Path.Combine(folder, "playtest-id.txt"), revision);
                File.WriteAllText(Path.Combine(folder, "playtest-mode.txt"), RelayEnabled ? "relay" : "local-only");
                if (RelayEnabled)
                {
                    File.WriteAllText(Path.Combine(folder, Path.GetFileName(HowToFile)), File.ReadAllText(HowToFile).Replace("{build}", revision));
                }
                Debug.Log($"Playtest {revision} built for {target} in {folder}");
            }
            finally
            {
                Running = false;
                if (BuildProfile.GetActiveBuildProfile() != activeBefore)
                {
                    BuildProfile.SetActiveBuildProfile(activeBefore);
                }
            }
        }
    }

    public sealed class ValidatePlaytestScene : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        private static bool EnabledInSavedHierarchy(Behaviour component)
        {
            if (!component.enabled)
            {
                return false;
            }
            for (Transform parent = component.transform; parent != null; parent = parent.parent)
            {
                if (!parent.gameObject.activeSelf)
                {
                    return false;
                }
            }
            return true;
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (!PlaytestBuild.Running || scene.path != PlaytestBuild.BootScene)
            {
                return;
            }
            var panels = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlaytestPanel>(true)).ToArray();
            if (panels.Length != 1 || !EnabledInSavedHierarchy(panels[0]) || !panels[0].HasBindings)
            {
                throw new BuildFailedException($"Expected one enabled PlaytestPanel with all references in {scene.path}.");
            }
            var missing = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SoloEntry>(true))
                .FirstOrDefault(entry => !PlaytestBuild.Scenes.Contains(entry.OfflineScenePath));
            if (missing != null)
            {
                throw new BuildFailedException($"{scene.path}: {missing.name} > SoloEntry > Offline Scene '{missing.OfflineScenePath}' " +
                    "is not in the profile's Scene List. Add it or assign another scene.");
            }
            if (panels[0].RelayRequested && panels[0].CloudBlockReason != null)
            {
                throw new BuildFailedException(panels[0].CloudBlockReason);
            }
            if (!panels[0].RelayRequested)
            {
                Debug.LogWarning("Online invitations are disabled in this local-only build.");
            }
            // This is Unity's transient build copy. Never modify or save the source scene.
            panels[0].StampBuildCopy(PlaytestBuild.Revision);
            PlaytestBuild.RelayEnabled = panels[0].RelayRequested;
            PlaytestBuild.BootChecked = true;
        }
    }
}
