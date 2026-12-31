using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>The assets in Config/, and the ones the HUD keeps beside its layouts in UI/: every kind is there, every slot is filled, every number makes sense, and every sound they name exists.</summary>
    public static class ConfigChecks
    {
        public const string Folder = SandboxLevelTools.Root + "Config";
        public const string UiFolder = SandboxLevelTools.Root + "UI";

        public static void CheckAll(List<Finding> found)
        {
            List<ScriptableObject> configs = Load();
            SoundLibrary library = configs.OfType<SoundLibrary>().FirstOrDefault();
            foreach (ScriptableObject config in configs)
            {
                Check(config, library, found);
            }
            CosmeticChecks.CheckAssets(configs, found);
            HomeChecks.CheckAssets(configs, found);
            PropChecks.CheckAssets(configs, found);
            foreach (Type type in Kinds())
            {
                if (configs.All(c => c.GetType() != type))
                {
                    string menu = type.GetCustomAttribute<CreateAssetMenuAttribute>().menuName;
                    found.Add(Finding.On(AssetDatabase.LoadAssetAtPath<DefaultAsset>(Folder), type.Name, FindingSeverity.Warning, "", "there is no asset of this kind.", "right-click the folder > Create > " + menu + ", and assign it where it is used."));
                }
            }
        }

        /// <summary>One config. Give the asset path for a copy that is not in the project.</summary>
        public static void Check(ScriptableObject config, SoundLibrary library, List<Finding> found, string asset = null)
        {
            ReferenceChecks.Check(config, found, asset);
            if (!ReferenceChecks.IsOwn(config.GetType()))
            {
                return;     // a Volume Profile keeps its own numbers in order
            }
            ValueChecks.Check(config, found, asset);
            if (config is SoundLibrary sounds)
            {
                foreach (IGrouping<string, SoundLibrary.Entry> same in sounds.Sounds.Where(s => s.Clip != null).GroupBy(s => s.Clip.name).Where(g => g.Count() > 1))
                {
                    found.Add(Finding.On(config, nameof(SoundLibrary), FindingSeverity.Warning, "Sounds", "\"" + same.Key + "\" is in it " + same.Count() + " times, and only the last one is played.", "remove the others.", asset));
                }
            }
            if (config is FeedbackConfig && library != null)
            {
                CheckSoundNames(config, library, found, asset);
            }
        }

        /// <summary>The kinds of config this game knows, found by their entry in the Create menu.</summary>
        public static IEnumerable<Type> Kinds()
        {
            return TypeCache.GetTypesWithAttribute<CreateAssetMenuAttribute>().Where(t => !t.IsAbstract && ReferenceChecks.IsOwn(t)).OrderBy(t => t.Name, StringComparer.Ordinal);
        }

        public static List<ScriptableObject> Load()
        {
            return AssetDatabase.FindAssets("t:ScriptableObject", new[] { Folder, UiFolder }).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<ScriptableObject>).Where(c => c != null)
                .Where(c => ReferenceChecks.IsOwn(c.GetType()) || !AssetDatabase.GetAssetPath(c).StartsWith(UiFolder, StringComparison.Ordinal)).ToList();      // layouts and style sheets are Unity's own
        }

        // Clips are chosen by name here, so a typing mistake would only be a sound that never plays.
        private static void CheckSoundNames(ScriptableObject config, SoundLibrary library, List<Finding> found, string asset)
        {
            HashSet<string> known = new HashSet<string>(library.Sounds.Where(s => s.Clip != null).Select(s => s.Clip.name));
            using (SerializedObject values = new SerializedObject(config))
            {
                foreach (SerializedProperty property in SerializedFields.All(values))
                {
                    if (property.propertyType != SerializedPropertyType.String || known.Contains(property.stringValue))
                    {
                        continue;
                    }
                    bool isMain = property.name == nameof(FeedbackConfig.MomentSettings.Sound) || property.name == nameof(FeedbackConfig.CoinSound);
                    if (isMain || property.stringValue != "")       // the other sound is only for some moments
                    {
                        found.Add(Finding.On(config, config.GetType().Name, FindingSeverity.Error, SerializedFields.Label(property.propertyPath), "there is no sound called \"" + property.stringValue + "\" in " + library.name + ".", "copy the exact name of a clip in Config/SoundLibrary.", asset));
                    }
                }
            }
        }
    }
}
