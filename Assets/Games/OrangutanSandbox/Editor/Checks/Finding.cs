using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>One thing that is wrong: where it is, what it is and what to do about it.</summary>
    public sealed class Finding
    {
        private Finding(FindingSeverity severity, string asset, string objectPath, string component, string field, string problem, string fix, Object where)
        {
            Severity = severity;
            Asset = asset;
            ObjectPath = objectPath;
            Component = component;
            Field = field;
            Problem = problem;
            Fix = fix;
            Where = where;
        }

        public FindingSeverity Severity { get; }
        /// <summary>Scene, prefab, config or script, from Assets/ on.</summary>
        public string Asset { get; }
        /// <summary>From the root down. Empty for a config or script.</summary>
        public string ObjectPath { get; }
        public string Component { get; }
        /// <summary>As the Inspector calls it. Empty when it is about the whole component or object.</summary>
        public string Field { get; }
        public string Problem { get; }
        public string Fix { get; }
        /// <summary>What to select when somebody clicks the message.</summary>
        public Object Where { get; }

        /// <summary>About a component in a scene or prefab. Leave asset out, except for a copy that does not know where it came from.</summary>
        public static Finding On(Component component, FindingSeverity severity, string field, string problem, string fix, string asset = null)
        {
            return new Finding(severity, asset ?? AssetOf(component.gameObject), PathOf(component.transform), component.GetType().Name, field, problem, fix, component);
        }

        public static Finding On(GameObject item, FindingSeverity severity, string problem, string fix, string asset = null)
        {
            return new Finding(severity, asset ?? AssetOf(item), PathOf(item.transform), "GameObject", "", problem, fix, item);
        }

        /// <summary>About an asset that has no objects in it: a config or a script.</summary>
        public static Finding On(Object item, string component, FindingSeverity severity, string field, string problem, string fix, string asset = null)
        {
            return new Finding(severity, asset ?? AssetDatabase.GetAssetPath(item), "", component, field, problem, fix, item);
        }

        public override string ToString()
        {
            string text = Severity + ": " + Asset;
            foreach (string part in new[] { ObjectPath, Component, Field })
            {
                text += string.IsNullOrEmpty(part) ? "" : " > " + part;
            }
            return text + ": " + Problem + " Fix: " + Fix;
        }

        /// <summary>From the root down. Objects that share their name with a neighbour get their place in the list, so that the path is unique.</summary>
        public static string PathOf(Transform item)
        {
            string path = NameOf(item);
            for (Transform t = item.parent; t != null; t = t.parent)
            {
                path = NameOf(t) + "/" + path;
            }
            return path;
        }

        private static string NameOf(Transform item)
        {
            if (item.parent == null)
            {
                return item.name;
            }
            foreach (Transform other in item.parent)
            {
                if (other != item && other.name == item.name)
                {
                    return item.name + "[" + item.GetSiblingIndex() + "]";
                }
            }
            return item.name;
        }

        private static string AssetOf(GameObject item)
        {
            Scene scene = item.scene;
            if (!scene.IsValid())
            {
                return AssetDatabase.GetAssetPath(item);
            }
            return string.IsNullOrEmpty(scene.path) ? "(unsaved scene)" : scene.path;
        }
    }
}
