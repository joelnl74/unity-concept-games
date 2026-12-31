using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>
    /// What is only drawn is imported without a copy for the scripts. A collider made from such a mesh works in the Editor and can
    /// be missing in a build, so that must not happen.
    /// </summary>
    public sealed class SolidMeshTests
    {
        private const string Folder = "Assets/Games/OrangutanSandbox";
        private const string Scene = Folder + "/OrangutanSandbox.unity";
        private const string Level = Folder + "/Resources/OrangutanSandbox/Models/Level.fbx";

        [Test]
        public void EveryMeshThatIsSolidCanBeRead()
        {
            var unreadable = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Collect(AssetDatabase.LoadAssetAtPath<GameObject>(path), path, unreadable);
            }
            var scene = EditorSceneManager.OpenPreviewScene(Scene);
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    Collect(root, "scene", unreadable);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            CollectionAssert.IsEmpty(unreadable);
        }

        [Test]
        public void TheTownIsNotInMemoryTwice()
        {
            Mesh[] meshes = AssetDatabase.LoadAllAssetsAtPath(Level).OfType<Mesh>().ToArray();
            int twice = meshes.Where(m => m.isReadable).Sum(m => m.vertexCount);
            Assert.Less(twice, meshes.Sum(m => m.vertexCount) / 2, "Most of the town is only drawn");
        }

        private static void Collect(GameObject root, string where, List<string> unreadable)
        {
            unreadable.AddRange(root.GetComponentsInChildren<MeshCollider>(true)
                .Where(c => c.sharedMesh != null && !c.sharedMesh.isReadable)
                .Select(c => where + ": " + c.name + " uses " + c.sharedMesh.name));
        }
    }
}
