using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ConceptGames.EditorTools
{
    /// <summary>
    /// First-open setup for the concept-games project. This puts the Hub scene and the scene of every entry in
    /// <see cref="ConceptCatalog"/> in the build list (Hub first), makes sure shaders that code asks for are included in
    /// builds, and has a menu to open each scene. The scenes are made by hand: a missing one is named, never created.
    /// </summary>
    [InitializeOnLoad]
    public static class ConceptProjectSetup
    {
        const string DoneKey = "ConceptGames.SetupDone";

        static readonly string[] RuntimeShaders =
        {
            "Standard", "Unlit/Texture", "Sprites/Default",
            "Legacy Shaders/Particles/Additive", "Legacy Shaders/Particles/Alpha Blended", "Skybox/Panoramic"
        };

        static ConceptProjectSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool(DoneKey, false)) return;
            SessionState.SetBool(DoneKey, true);
            EnsureShadersIncluded();
            CheckScenes();
        }

        [MenuItem("Concept Games/Open Hub", priority = 0)]
        static void OpenHub()
        {
            OpenScene(ConceptCatalog.HubScenePath);
        }

        [MenuItem("Concept Games/Open Clean The Flue", priority = 20)]
        static void OpenCleanTheFlue()
        {
            var info = ConceptCatalog.Games.Find(g => g.Id == "clean-the-flue");
            if (info != null) OpenScene(info.ScenePath);
        }

        [MenuItem("Concept Games/Open Rooftops", priority = 21)]
        static void OpenRooftops()
        {
            var info = ConceptCatalog.Games.Find(g => g.Id == "rooftops");
            if (info != null) OpenScene(info.ScenePath);
        }

        [MenuItem("Concept Games/Open Orangutan Sandbox", priority = 22)]
        static void OpenOrangutanSandbox()
        {
            var info = ConceptCatalog.Games.Find(g => g.Id == "orangutan-sandbox");
            if (info != null) OpenScene(info.ScenePath);
        }

        static void CheckScenes()
        {
            Check(ConceptCatalog.HubScenePath);
            foreach (var g in ConceptCatalog.Games) Check(g.ScenePath);
            EnsureBuildSettings();
        }

        static bool Check(string path)
        {
            if (File.Exists(path)) return true;
            Debug.LogError("[ConceptGames] " + path + " is missing. It is made by hand, so restore it from version control.");
            return false;
        }

        static void OpenScene(string path)
        {
            if (!Check(path)) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path);
        }

        static void EnsureBuildSettings()
        {
            var wanted = new List<string> { ConceptCatalog.HubScenePath };
            foreach (var g in ConceptCatalog.Games) wanted.Add(g.ScenePath);
            var list = new List<EditorBuildSettingsScene>();
            foreach (var p in wanted)
                if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            // globalScenes, not scenes: with a build profile active, scenes would rewrite that profile's own list
            foreach (var s in EditorBuildSettings.globalScenes)
                if (!wanted.Contains(s.path)) list.Add(s);
            EditorBuildSettings.globalScenes = list.ToArray();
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
