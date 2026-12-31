using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Orangutan.Playtest.Editor
{
    /// <summary>
    /// The town behind the first screen is a picture, so that the first screen opens at once and does not start the town. This takes
    /// it anew, from the bay, after the town has changed. The town itself is only looked at and never saved.
    /// </summary>
    public static class FirstScreenPicture
    {
        private const string Town = "Assets/Games/OrangutanSandbox/OrangutanSandbox.unity";
        private const string Picture = "Assets/OrangutanPlaytest/UI/FirstScreenTown.png";
        private const string Reflection = "Assets/OrangutanPlaytest/UI/FirstScreenReflection.asset";
        // as the Room Camera of the first screen; wider, for ultrawide windows
        private const float FieldOfView = 35f;
        private const int Width = 4096, Height = 1576, ReflectionSize = 64;
        private static readonly Vector3 Spot = new Vector3(0f, 0.3f, -48f);
        // the side of the quay towards the bay; what lies wholly before it is left out, the first screen has its own boats and jetty
        private const float QuayFront = -11f;
        // these stand still in a picture, or are drawn by the first screen itself
        private static readonly string[] LeftOut = { "People", "Gulls", "Water" };

        [MenuItem("Concept Games/Orangutan Playtest/Take The Picture Behind The First Screen")]
        public static void Take()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            string before = EditorSceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(Town, OpenSceneMode.Single);
            foreach (Transform t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)))
            {
                if (LeftOut.Contains(t.name))
                {
                    t.gameObject.SetActive(false);
                }
            }
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                r.enabled &= r.bounds.max.z > QuayFront;
            }
            var camera = new GameObject("Picture Camera").AddComponent<Camera>();
            camera.transform.position = Spot;
            camera.fieldOfView = FieldOfView;
            camera.farClipPlane = 3000f;
            camera.cullingMask = ~LayerMask.GetMask("UI");
            TakePicture(camera);
            TakeReflection(camera);
            if (!string.IsNullOrEmpty(before))
            {
                EditorSceneManager.OpenScene(before);
            }
        }

        private static void TakePicture(Camera camera)
        {
            // twice the size, then made smaller: smooth edges
            var large = RenderTexture.GetTemporary(Width * 2, Height * 2, 24, RenderTextureFormat.ARGB32);
            var small = RenderTexture.GetTemporary(Width, Height, 0, RenderTextureFormat.ARGB32);
            large.filterMode = FilterMode.Bilinear;
            camera.targetTexture = large;
            camera.Render();
            Graphics.Blit(large, small);
            var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            RenderTexture.active = small;
            pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            File.WriteAllBytes(Picture, pixels.EncodeToPNG());
            Object.DestroyImmediate(pixels);
            RenderTexture.ReleaseTemporary(large);
            RenderTexture.ReleaseTemporary(small);
            AssetDatabase.ImportAsset(Picture);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Picture);
            importer.maxTextureSize = Width;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        private static void TakeReflection(Camera camera)
        {
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(Reflection);
            bool isNew = cube == null;
            if (isNew)
            {
                cube = new Cubemap(ReflectionSize, TextureFormat.RGB24, true);
            }
            camera.RenderToCubemap(cube);
            cube.Apply(true);
            if (isNew)
            {
                AssetDatabase.CreateAsset(cube, Reflection);
            }
            EditorUtility.SetDirty(cube);
            AssetDatabase.SaveAssetIfDirty(cube);
        }
    }
}
