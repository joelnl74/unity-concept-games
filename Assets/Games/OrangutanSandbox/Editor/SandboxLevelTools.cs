using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// Menu tools for the map. The scene is the place to lay out the block; these only bring in what is new after an export
    /// from Blender, and check that nothing is missing. They never move or delete anything.
    /// </summary>
    public static class SandboxLevelTools
    {
        public const string Root = "Assets/Games/OrangutanSandbox/";
        const string Menu = "Concept Games/Orangutan Sandbox/";
        const string GrabMark = "GRAB_", PropMark = "PROP_", PersonMark = "NPC_";

        [MenuItem(Menu + "Add New Markers From Blender", priority = 60)]
        static void AddNewMenu()
        {
            var level = Object.FindFirstObjectByType<SandboxLevel>();
            if (level == null) { EditorUtility.DisplayDialog("Orangutan Sandbox", "Open OrangutanSandbox.unity first.", "OK"); return; }
            var added = AddNew(level);
            EditorUtility.DisplayDialog("Orangutan Sandbox", added.Count == 0 ? "Every marker of Level.fbx is already in the scene."
                : "Added " + added.Count + ":\n" + string.Join("\n", added.Take(20)) + (added.Count > 20 ? "\n..." : ""), "OK");
        }

        /// <summary>Turns GRAB_, PROP_ and NPC_ empties of the model that were not seen before into scene objects.</summary>
        public static List<string> AddNew(SandboxLevel level)
        {
            var known = level.GetComponent<ImportedMarkers>();
            var seen = new HashSet<string>(known.Names);
            var added = new List<string>();
            Undo.RecordObject(known, "Add markers");
            foreach (var t in level.transform.Find("Level").GetComponentsInChildren<Transform>())
            {
                if (seen.Contains(t.name) || !Create(level.transform, t)) continue;
                known.Names.Add(t.name);
                added.Add(t.name);
            }
            EditorUtility.SetDirty(known);
            if (added.Count > 0) EditorSceneManager.MarkSceneDirty(level.gameObject.scene);
            return added;
        }

        static bool Create(Transform world, Transform marker)
        {
            string n = marker.name;
            if (n.StartsWith(GrabMark))
            {
                var go = new GameObject(n.Substring(GrabMark.Length));
                Undo.RegisterCreatedObjectUndo(go, "Add hold");
                go.transform.SetParent(world.Find("Grips"), false);
                go.transform.position = marker.position;
                var so = new SerializedObject(go.AddComponent<Grip>());
                so.FindProperty("kind").intValue = (int)KindOf(go.name);
                so.ApplyModifiedPropertiesWithoutUndo();
                return true;
            }
            if (n.StartsWith(PropMark)) return Place("Prefabs/Props/", n.Substring(PropMark.Length), world.Find("Props"), marker.position, Random.Range(0f, 360f));
            if (n.StartsWith(PersonMark)) return Place("Prefabs/People/", n.Substring(PersonMark.Length), world.Find("People"), marker.position, 0f);
            return false;
        }

        /// <summary>The names used in Blender say what kind of hold it is.</summary>
        static GripKind KindOf(string n) => n.StartsWith("cornice") ? GripKind.Ledge : n.StartsWith("lamp") ? GripKind.LampPost
            : n.StartsWith("tree") || n.StartsWith("cedar") ? GripKind.Branch : GripKind.Bar;

        /// <summary>A marker name is the prefab's name and a number, for example Chair_012.</summary>
        static bool Place(string folder, string n, Transform parent, Vector3 at, float yaw)
        {
            string path = Root + folder + n.Split('_')[0] + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning("[OrangutanSandbox] " + n + " needs a prefab at " + path); return false; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(go, "Add " + n);
            go.name = n;
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return true;
        }

        [MenuItem(Menu + "Add New Sounds To The Library", priority = 61)]
        public static void AddNewSounds()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:SoundLibrary", new[] { Root.TrimEnd('/') }))
            {
                var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(AssetDatabase.GUIDToAssetPath(guid));
                Undo.RecordObject(library, "Add sounds");
                library.Sounds.RemoveAll(s => s.Clip == null);
                foreach (var clipGuid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root.TrimEnd('/') }))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(clipGuid));
                    if (library.Sounds.All(s => s.Clip != clip)) library.Sounds.Add(new SoundLibrary.Entry { Clip = clip });
                }
                library.Sounds.Sort((a, b) => string.CompareOrdinal(a.Clip.name, b.Clip.name));
                EditorUtility.SetDirty(library);
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem(Menu + "Check The Scene", priority = 62)]
        static void CheckMenu()
        {
            var problems = Check();
            foreach (var p in problems) Debug.LogWarning("[OrangutanSandbox] " + p.text, p.where);
            EditorUtility.DisplayDialog("Orangutan Sandbox", problems.Count == 0 ? "No empty references found."
                : problems.Count + " empty references. They are listed in the Console; click one to select the object.", "OK");
        }

        /// <summary>Every empty object reference on this game's own components in the open scene.</summary>
        public static List<(string text, Object where)> Check()
        {
            var found = new List<(string, Object)>();
            foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c == null || c.GetType().Namespace != "OrangutanSandbox") continue;
                var p = new SerializedObject(c).GetIterator();
                while (p.NextVisible(true))
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null)
                        found.Add((c.name + ": " + c.GetType().Name + "." + p.propertyPath + " is empty", c));
            }
            return found;
        }
    }
}
