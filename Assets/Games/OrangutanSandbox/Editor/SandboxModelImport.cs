using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// Finishes the models from Blender while they are imported, so nothing has to be added when the game starts: the block
    /// gets its collision, and the parts of the characters are joined so that forearms follow upper arms and so on.
    /// Pre-Bake Collision Mesh stays off in the models: in a Unity 6000.7.1f1 build it only slowed the loading of the town
    /// (from about 0.3 to 0.8 s), because the build marks the meshes but holds no baked collision. Measure in a build first.
    /// </summary>
    public class SandboxModelImport : AssetPostprocessor
    {
        const string Folder = "Assets/Games/OrangutanSandbox/";

        /// <summary>Scenery without a shadow of its own.</summary>
        static readonly string[] NoShadow = { "NC_Clouds", "NC_Far", "NC_Grass", "NC_Craft_", Pool, "ShopGlass" };
        /// <summary>LIB_ meshes are parts for prefabs, such as the gull. They are not shown in the block itself.</summary>
        const string PrefabPart = "LIB_", Pool = "NC_Pool";

        public override uint GetVersion() => 12;
        public override int GetPostprocessOrder() => 1100;     // after ConceptModelImport

        /// <summary>Materials whose name starts like this are plants and get the soft, wind-moved shader.</summary>
        static readonly string[] Plants = { "leaf", "pine", "vine", "needle", "fern", "moss", "hydrangea", "flower" };
        /// <summary>Plain green paint in the shops, on shirts and signs.</summary>
        static readonly string[] NotPlants = { "leaf", "leaf_deep" };
        /// <summary>And these are scenery on the horizon, which the haze must not swallow.</summary>
        static readonly string[] Horizon = { "mountain", "snow", "far_", "cloud" };
        const string MaterialPrefix = "OS_", FoliageShader = Folder + "Materials/Foliage.shader", BackdropShader = Folder + "Materials/Backdrop.shader",
            BeamShader = Folder + "Materials/LightBeam.shader";

        void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
        {
            if (!assetPath.StartsWith(Folder) || !material.name.StartsWith(MaterialPrefix)) return;
            string name = material.name.Substring(MaterialPrefix.Length);
            bool beam = name.EndsWith("_beam");
            bool plant = !beam && System.Array.IndexOf(NotPlants, name) < 0 && System.Array.Exists(Plants, p => name.StartsWith(p));
            if (!beam && !plant && !System.Array.Exists(Horizon, p => name.StartsWith(p))) return;
            string path = beam ? BeamShader : plant ? FoliageShader : BackdropShader;
            context.DependsOnSourceAsset(path);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null) { context.LogImportWarning("Missing " + path + ": " + material.name + " keeps the plain shader."); return; }
            var colour = material.GetColor("_BaseColor");
            material.shader = shader;
            material.SetColor("_BaseColor", colour);
            material.enableInstancing = true;
            if (beam) { material.SetColor("_EmissionColor", Color.black); material.renderQueue = -1; return; }     // dark until its lamp group says otherwise
            if (!plant) material.SetColor("_EmissionColor", Color.white);     // full daylight: the day clock takes it down from there
            // moss grows on branches people hang from
            if (name.StartsWith("moss")) { material.SetFloat("_Sway", 0f); material.SetFloat("_Flutter", 0f); }
            // light goes right through a cloud: a pale blue belly, never a grey one
            if (name.StartsWith("cloud")) { material.SetFloat("_Fill", 0.62f); material.SetFloat("_Haze", 0.2f); }
            // petals let light through without turning green
            if (name.StartsWith("flower") || name.StartsWith("hydrangea")) material.SetColor("_GlowColor", Color.white);
        }

        /// <summary>
        /// A mesh without colours reads as white, which the plant shader would take for "moves freely". Only leaves that were
        /// marked loose in Blender may move: never a trunk, moss on a branch with a hold, or a book in a leafy green.
        /// </summary>
        static void StillWithoutShade(GameObject root)
        {
            foreach (var part in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = part.sharedMesh;
                var drawn = part.GetComponent<MeshRenderer>();
                if (mesh == null || drawn == null || mesh.HasVertexAttribute(VertexAttribute.Color)) continue;
                if (!System.Array.Exists(drawn.sharedMaterials, m => m != null && m.shader.name == "OrangutanSandbox/Foliage")) continue;
                var still = new Color32[mesh.vertexCount];
                for (int i = 0; i < still.Length; i++) still[i] = new Color32(255, 0, 255, 255);
                mesh.colors32 = still;
            }
        }

        /// <summary>Surfaces are looked at from a low angle all the time: without this, paving and road turn to mush a few metres ahead.</summary>
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder + "Resources/OrangutanSandbox/Models/Textures/")) return;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (name != "osb_fur" && name != "osb_sky" && name != "osb_water") ((TextureImporter)assetImporter).anisoLevel = 8;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Folder)) return;
            StillWithoutShade(root);
            switch (Path.GetFileNameWithoutExtension(assetPath))
            {
                case "Level": case "Golf": case "Town": FinishLevel(root); KeepOnGraphicsCardOnly(root); break;
                case "Orangutan": Join(root.transform); ShowCurledHands(root); break;
                case "People": foreach (Transform person in root.transform) Join(person); break;
            }
        }

        /// <summary>
        /// A readable mesh is in memory twice, once for the scripts and once for the graphics card. Collision is made from the
        /// first when the town loads; what is only drawn does without it. Most of the town is only drawn.
        /// </summary>
        static void KeepOnGraphicsCardOnly(GameObject root)
        {
            var solid = new HashSet<Mesh>();
            foreach (var collider in root.GetComponentsInChildren<MeshCollider>(true)) solid.Add(collider.sharedMesh);
            foreach (var part in root.GetComponentsInChildren<MeshFilter>(true))
            {
                // parts for prefabs may get their collision there
                if (part.sharedMesh.isReadable && !solid.Contains(part.sharedMesh) && !part.name.StartsWith(PrefabPart)) part.sharedMesh.UploadMeshData(true);
            }
        }

        static void FinishLevel(GameObject root)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (mf.name.StartsWith(PrefabPart)) { r.enabled = false; continue; }
                // a drawn piece with a simple COL_ twin leaves the collision to that one
                bool twin = root.transform.Find("COL_" + mf.name) != null;
                if (!twin && !mf.name.StartsWith("NC_")) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                if (mf.name.StartsWith("COL_")) r.enabled = false;
                if (mf.name.StartsWith(Pool)) mf.sharedMesh.colors = new Color[mf.sharedMesh.vertexCount];     // black: the swell of the bay stays out of it
                if (System.Array.Exists(NoShadow, n => mf.name.StartsWith(n))) r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>Part name without the .001 suffix Blender adds when two models use the same name.</summary>
        public static string PartName(Transform t)
        {
            int dot = t.name.IndexOf('.');
            return dot < 0 ? t.name : t.name.Substring(0, dot);
        }

        static void Join(Transform root)
        {
            var parts = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) parts[PartName(t)] = t;
            foreach (var part in parts)
            {
                string parentName = ParentOf(part.Key, parts.ContainsKey("Chest") ? "Chest" : "Torso");
                if (parentName != null && parts.TryGetValue(parentName, out var parent)) part.Value.SetParent(parent, true);
            }
        }

        /// <summary>There are two hands on each wrist. OrangutanPose shows one of them; in the editor it is the curled one.</summary>
        static void ShowCurledHands(GameObject root)
        {
            foreach (var hand in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (hand.name.StartsWith("HandOpen"))
                {
                    hand.enabled = false;
                }
            }
        }

        /// <summary>trunk is the part that carries head and arms: the chest of the orangutan, the torso of a person.</summary>
        static string ParentOf(string part, string trunk)
        {
            const string forearm = "Forearm", shin = "Shin";
            if (part.StartsWith("Hand") || part.StartsWith("Foot")) return "Ends";      // beside the arm, which stretches by its scale
            if (part == "Head" || part.StartsWith("Arm") || part.StartsWith("UpperArm")) return trunk;
            if (part.StartsWith("Head")) return "Head";                                  // HeadCrown, HeadSocket
            if (part.StartsWith(forearm)) return "UpperArm" + part.Substring(forearm.Length);
            return part.StartsWith(shin) ? "Thigh" + part.Substring(shin.Length) : null;
        }
    }
}
