using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// "Check The Scene": the open scenes, every prefab of the game and every config in one go. It only looks: nothing is
    /// ever repaired, created or saved. Without a window:
    /// Unity -batchmode -projectPath X -executeMethod OrangutanSandbox.EditorTools.ProjectCheck.RunInBatchMode -logFile -
    /// </summary>
    public static class ProjectCheck
    {
        public const string ScenePath = SandboxLevelTools.Root + "OrangutanSandbox.unity";
        /// <summary>The multiplayer entry. Checked as soon as it exists.</summary>
        public const string PlaytestFolder = "Assets/OrangutanPlaytest";
        private const string Mark = "[Check] ";

        private static readonly string[] PrefabFolders = { SandboxLevelTools.Root + "Prefabs", PlaytestFolder };

        /// <summary>Everything, worst first.</summary>
        public static List<Finding> CheckAll()
        {
            HashSet<Material> seen = new HashSet<Material>();
            List<Finding> found = CheckPrefabs(seen);
            found.AddRange(CheckOpenScenes(seen));
            ConfigChecks.CheckAll(found);
            OldSystemChecks.CheckCode(found);
            return found.OrderByDescending(f => f.Severity).ToList();
        }

        /// <summary>Every loaded scene, unsaved changes included.</summary>
        public static List<Finding> CheckOpenScenes(HashSet<Material> seen = null)
        {
            List<Finding> found = new List<Finding>();
            seen = seen ?? new HashSet<Material>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    ReferenceChecks.Check(root, found);
                    ValueChecks.Check(root, found);
                    OldSystemChecks.Check(root, seen, found);
                }
            }
            CosmeticChecks.CheckPlaces(found);
            HomeChecks.CheckPlaces(found);
            FindChecks.CheckPlaces(found);
            found.AddRange(ContactChecks.CheckAll());
            return found;
        }

        public static List<Finding> CheckPrefabs(HashSet<Material> seen = null)
        {
            List<Finding> found = new List<Finding>();
            seen = seen ?? new HashSet<Material>();
            foreach (string path in PrefabPaths())
            {
                CheckPrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), path, seen, found);
            }
            return found;
        }

        /// <summary>One prefab, or a copy of it that is being tried out.</summary>
        public static void CheckPrefab(GameObject root, string path, HashSet<Material> seen, List<Finding> found)
        {
            ReferenceChecks.Check(root, found, path);
            ValueChecks.Check(root, found, path);
            OldSystemChecks.Check(root, seen, found, path);
            ContactChecks.CheckPrefab(root, path, found);
        }

        public static IEnumerable<string> PrefabPaths()
        {
            string[] folders = PrefabFolders.Where(AssetDatabase.IsValidFolder).ToArray();
            return AssetDatabase.FindAssets("t:Prefab", folders).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p, StringComparer.Ordinal);
        }

        public static bool IsCheckedPrefab(string path)
        {
            return path.EndsWith(".prefab") && PrefabFolders.Any(f => path.StartsWith(f + "/"));
        }

        [MenuItem("Concept Games/Orangutan Sandbox/Check The Scene", priority = 62)]
        private static void CheckMenu()
        {
            List<Finding> found = CheckAll();
            Log(found);
            EditorUtility.DisplayDialog("Orangutan Sandbox", found.Count == 0 ? "The open scene, the prefabs and the configs are fine."
                : Summary(found) + " in the open scene, the prefabs, the configs and the code. They are listed in the Console; click one to select the object.", "OK");
        }

        /// <summary>For the command line. Opens the game's scene, writes everything to the log and ends Unity with exit code 1 when there are errors.</summary>
        public static void RunInBatchMode()
        {
            EditorSceneManager.OpenScene(ScenePath);
            List<Finding> found = CheckAll();
            Log(found);
            Debug.Log(Mark + "Done: " + Summary(found) + ".");
            EditorApplication.Exit(found.Any(f => f.Severity == FindingSeverity.Error) ? 1 : 0);
        }

        private static string Summary(List<Finding> found)
        {
            return string.Join(", ", new[] { FindingSeverity.Error, FindingSeverity.Warning, FindingSeverity.Note }.Select(s => found.Count(f => f.Severity == s) + " " + s.ToString().ToLowerInvariant() + "s"));
        }

        private static void Log(List<Finding> found)
        {
            foreach (Finding finding in found)
            {
                LogType type = finding.Severity == FindingSeverity.Error ? LogType.Error : finding.Severity == FindingSeverity.Warning ? LogType.Warning : LogType.Log;
                Debug.LogFormat(type, LogOption.NoStacktrace, finding.Where, "{0}", Mark + finding);
            }
        }
    }
}
