using System;
using System.Collections.Generic;
using System.IO;
using ConceptGames.Hub;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ConceptGames.EditorTools
{
    /// <summary>
    /// First-open setup for the concept-games project. This creates the Hub scene and one scene per entry in
    /// <see cref="ConceptCatalog"/> that builds itself from code, puts them in Build Settings (Hub first),
    /// makes sure runtime-created shaders are included in builds, and opens the Hub.
    /// Re-run any time from the "Concept Games" menu.
    /// </summary>
    [InitializeOnLoad]
    public static class ConceptProjectSetup
    {
        const string DoneKey = "ConceptGames.SetupDone";

        static readonly string[] RuntimeShaders =
        {
            "Standard", "Unlit/Texture", "Sprites/Default", "UI/Default",
            "Legacy Shaders/Particles/Additive", "Legacy Shaders/Particles/Alpha Blended", "Skybox/Panoramic"
        };

        static ConceptProjectSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            // re-run whenever a catalog scene is missing (e.g. a new concept was just pulled)
            if (SessionState.GetBool(DoneKey, false) && AllScenesExist()) return;
            SessionState.SetBool(DoneKey, true);
            EnsureShadersIncluded();
            EnsureLegacyInput();
            bool hubMissing = !File.Exists(ConceptCatalog.HubScenePath);
            CreateMissingScenes();
            if (hubMissing) OpenScene(ConceptCatalog.HubScenePath);
        }

        static bool AllScenesExist()
        {
            if (!File.Exists(ConceptCatalog.HubScenePath)) return false;
            foreach (var g in ConceptCatalog.Games)
                if (!File.Exists(g.ScenePath)) return false;
            return true;
        }

        [MenuItem("Concept Games/Open Hub", priority = 0)]
        static void OpenHub()
        {
            CreateMissingScenes();
            OpenScene(ConceptCatalog.HubScenePath);
        }

        [MenuItem("Concept Games/Open Clean The Flue", priority = 20)]
        static void OpenCleanTheFlue()
        {
            CreateMissingScenes();
            var info = ConceptCatalog.Games.Find(g => g.Id == "clean-the-flue");
            if (info != null) OpenScene(info.ScenePath);
        }

        [MenuItem("Concept Games/Open Rooftops", priority = 21)]
        static void OpenRooftops()
        {
            CreateMissingScenes();
            var info = ConceptCatalog.Games.Find(g => g.Id == "rooftops");
            if (info != null) OpenScene(info.ScenePath);
        }

        [MenuItem("Concept Games/Open Orangutan Sandbox", priority = 22)]
        static void OpenOrangutanSandbox()
        {
            CreateMissingScenes();
            var info = ConceptCatalog.Games.Find(g => g.Id == "orangutan-sandbox");
            if (info != null) OpenScene(info.ScenePath);
        }

        [MenuItem("Concept Games/Open Four Mages", priority = 23)]
        static void OpenFourMages()
        {
            CreateMissingScenes();
            var info = ConceptCatalog.Games.Find(g => g.Id == "four-mages");
            if (info != null) OpenScene(info.ScenePath);
        }

        [MenuItem("Concept Games/Rebuild All Scenes", priority = 40)]
        static void RebuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateScene(ConceptCatalog.HubScenePath, "Hub", typeof(HubMenu));
            foreach (var g in ConceptCatalog.Games)
                if (!g.SceneIsAuthored) CreateGameScene(g);
            EnsureBuildSettings();
            EnsureShadersIncluded();
            OpenScene(ConceptCatalog.HubScenePath);
        }

        static void CreateMissingScenes()
        {
            if (!File.Exists(ConceptCatalog.HubScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                CreateScene(ConceptCatalog.HubScenePath, "Hub", typeof(HubMenu));
            }
            foreach (var g in ConceptCatalog.Games)
                if (!File.Exists(g.ScenePath)) CreateGameScene(g);
            EnsureBuildSettings();
        }

        static void CreateGameScene(ConceptInfo g)
        {
            if (g.SceneIsAuthored)
            {
                Debug.LogError("[ConceptGames] " + g.ScenePath + " is missing. It is laid out by hand, so restore it from version control.");
                return;
            }
            var type = Type.GetType(g.BootstrapType);
            if (type == null)
            {
                Debug.LogError("[ConceptGames] Can't find bootstrap type '" + g.BootstrapType + "' for " + g.Title);
                return;
            }
            CreateScene(g.ScenePath, "Game", type);
        }

        static void CreateScene(string path, string rootName, Type component)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject(rootName);
            go.AddComponent(component);
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.Refresh();
            Debug.Log("[ConceptGames] Created " + path);
        }

        static void OpenScene(string path)
        {
            if (!File.Exists(path)) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path);
        }

        static void EnsureBuildSettings()
        {
            var wanted = new List<string> { ConceptCatalog.HubScenePath };
            foreach (var g in ConceptCatalog.Games) wanted.Add(g.ScenePath);
            var list = new List<EditorBuildSettingsScene>();
            foreach (var p in wanted)
                if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            foreach (var s in EditorBuildSettings.scenes)
                if (!wanted.Contains(s.path)) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
        }

        /// <summary>
        /// The games read input with the classic Input Manager. If the project is set to the new Input System
        /// only, switch it to "Both" so those calls keep working.
        /// </summary>
        static void EnsureLegacyInput()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue != 1) return;
            prop.intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Concept Games",
                "Active Input Handling was set to the new Input System only. These prototypes use the classic Input Manager, " +
                "so it has been switched to 'Both'. Please restart the Unity Editor once.", "OK");
        }

        /// <summary>Shader.Find only works in builds for shaders that are included; add ours.</summary>
        static void EnsureShadersIncluded()
        {
            var settings = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset");
            if (settings == null) return;
            var so = new SerializedObject(settings);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;
            bool changed = false;
            foreach (var name in RuntimeShaders)
            {
                var shader = Shader.Find(name);
                if (shader == null) continue;
                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) { present = true; break; }
                if (present) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                changed = true;
            }
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
        }
    }
}
