using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// What is still made with an old Unity system: uGUI instead of UI Toolkit, the Input Manager instead of the Input
    /// System, immediate mode GUI, the Animation component, and materials that only the built-in render pipeline can draw.
    /// </summary>
    public static class OldSystemChecks
    {
        /// <summary>Set this to Error once the HUD and the input have been replaced.</summary>
        public const FindingSeverity Severity = FindingSeverity.Warning;

        /// <summary>Game code. Tests and Editor code may use what they like.</summary>
        private static readonly string[] CodeFolders = { SandboxLevelTools.Root + "Scripts", ProjectCheck.PlaytestFolder };

        private static readonly Dictionary<string, string> OldComponents = new Dictionary<string, string>
        {
            { "UnityEngine.Canvas", "use a UI Document (UI Toolkit)" },
            { "UnityEngine.CanvasGroup", "use the opacity style of a UI Toolkit element" },
            { "UnityEngine.EventSystems.StandaloneInputModule", "use the Input System with UI Toolkit" },
            { "UnityEngine.Animation", "use an Animator or code" },
            { "UnityEngine.TextMesh", "use a world space UI Document" },
        };

        private static readonly (string name, Regex pattern, string fix)[] OldCode =
        {
            ("UnityEngine.Input", new Regex(@"UnityEngine\.Input\b(?!System)|(?<![\w.])Input\.(Get\w+|mouse\w+|any\w+|touch\w*|acceleration|gyro|inputString)"), "read an action of the Input System."),
            ("UnityEngine.UI", new Regex(@"UnityEngine\.(UI|EventSystems)\b(?!E)"), "use UI Toolkit (UnityEngine.UIElements)."),
            ("OnGUI", new Regex(@"\bvoid\s+OnGUI\s*\(|(?<![\w.])GUI(Layout)?\.\w"), "use UI Toolkit (UnityEngine.UIElements)."),
        };

        private static readonly ShaderTagId Pipeline = new ShaderTagId("RenderPipeline");

        /// <summary>Components and materials. A material that is used a lot is reported once: pass the same set for a whole run.</summary>
        public static void Check(GameObject root, HashSet<Material> seen, List<Finding> found, string asset = null)
        {
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                {
                    continue;
                }
                if (InsteadOf(component.GetType()) is string fix && !IsListedWithItsPrefab(component))
                {
                    found.Add(Finding.On(component, Severity, "", "this is an old Unity system.", fix + ".", asset));
                }
                if (component is Renderer renderer)
                {
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material != null && seen.Add(material) && IsBuiltInOnly(material.shader))
                        {
                            found.Add(Finding.On(renderer, Severity, "Materials", "\"" + material.name + "\" uses the built-in pipeline shader \"" + material.shader.name + "\".", "choose a Universal Render Pipeline shader.", asset));
                        }
                    }
                }
            }
        }

        public static void CheckCode(List<Finding> found)
        {
            string[] folders = CodeFolders.Where(AssetDatabase.IsValidFolder).ToArray();
            foreach (string path in AssetDatabase.FindAssets("t:MonoScript", folders).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p, StringComparer.Ordinal))
            {
                if (path.EndsWith(".cs") && !path.Contains("/Editor/") && !path.Contains("/Tests/"))
                {
                    CheckCode(File.ReadAllText(path), AssetDatabase.LoadAssetAtPath<MonoScript>(path), path, found);
                }
            }
        }

        /// <summary>One file. Comments do not count.</summary>
        public static void CheckCode(string code, MonoScript script, string path, List<Finding> found)
        {
            string[] lines = Regex.Replace(code, @"//[^\n]*", "").Split('\n');
            foreach ((string name, Regex pattern, string fix) in OldCode)
            {
                List<int> at = Enumerable.Range(1, lines.Length).Where(i => pattern.IsMatch(lines[i - 1])).ToList();
                if (at.Count > 0)
                {
                    found.Add(Finding.On(script, Path.GetFileNameWithoutExtension(path), Severity, "line " + string.Join(", ", at), "it uses " + name + ", an old Unity system.", fix, path));
                }
            }
        }

        private static string InsteadOf(Type type)
        {
            if (OldComponents.TryGetValue(type.FullName ?? "", out string fix))
            {
                return fix;
            }
            for (Type t = type; t != null; t = t.BaseType)
            {
                if (t.Namespace == "UnityEngine.UI")
                {
                    return "use a UI Toolkit element";
                }
            }
            return null;
        }

        // The prefab is in the same report, so its copies in the scene would only repeat it.
        private static bool IsListedWithItsPrefab(Component component)
        {
            return PrefabUtility.IsPartOfPrefabInstance(component) && !PrefabUtility.IsAddedComponentOverride(component)
                && ProjectCheck.IsCheckedPrefab(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(component));
        }

        /// <summary>No part of it says that it is for the Universal pipeline. Sky and screen shaders work in both and never say so.</summary>
        private static bool IsBuiltInOnly(Shader shader)
        {
            if (shader == null || shader.name.StartsWith("Skybox/") || shader.name.StartsWith("Hidden/"))
            {
                return false;
            }
            for (int i = 0; i < shader.subshaderCount; i++)
            {
                if (shader.FindSubshaderTagValue(i, Pipeline).name == "UniversalPipeline")
                {
                    return false;
                }
            }
            return true;
        }
    }
}
