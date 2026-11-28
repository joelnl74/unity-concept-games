using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CleanTheFlue.EditorTools
{
    /// <summary>
    /// First-open setup. The repo ships no scene file; this creates Assets/Scenes/Main.unity with the
    /// Game object, adds it to Build Settings, and makes sure the shaders the game creates at runtime
    /// are included in player builds. Re-run any time from the "Clean The Flue" menu.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string DoneKey = "CleanTheFlue.SetupDone";

        static readonly string[] RuntimeShaders =
        {
            "Standard", "Unlit/Texture", "Sprites/Default", "UI/Default",
            "Legacy Shaders/Particles/Additive", "Legacy Shaders/Particles/Alpha Blended"
        };

        static ProjectSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool sceneMissing = !File.Exists(ScenePath);
            if (sceneMissing || !SessionState.GetBool(DoneKey, false))
            {
                SessionState.SetBool(DoneKey, true);
                EnsureShadersIncluded();
                EnsureLegacyInput();
                if (sceneMissing) CreateMainScene(openAfter: true);
                else EnsureBuildSettings();
            }
        }

        [MenuItem("Clean The Flue/Open Main Scene", priority = 0)]
        static void OpenMain()
        {
            if (!File.Exists(ScenePath)) CreateMainScene(openAfter: true);
            else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Clean The Flue/Rebuild Main Scene", priority = 1)]
        static void Rebuild()
        {
            CreateMainScene(openAfter: true);
            EnsureShadersIncluded();
        }

        static void CreateMainScene(bool openAfter)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("Game");
            game.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildSettings();
            AssetDatabase.Refresh();
            if (openAfter) EditorSceneManager.OpenScene(ScenePath);
            Debug.Log("[CleanTheFlue] Created " + ScenePath + ". Press Play to test.");
        }

        static void EnsureBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
                if (s.path == ScenePath) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        /// <summary>
        /// The prototype reads input with the classic Input Manager (UnityEngine.Input). If the project is set
        /// to "Input System Package (New)" only, switch it to "Both" so those calls keep working.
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
            EditorUtility.DisplayDialog("Clean The Flue",
                "Active Input Handling was set to the new Input System only. The prototype uses the classic Input Manager, " +
                "so it has been switched to 'Both'. Please restart the Unity Editor once.", "OK");
        }

        /// <summary>Shader.Find only works in builds for shaders that are included; add ours.</summary>
        static void EnsureShadersIncluded()
        {
            var settings = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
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
