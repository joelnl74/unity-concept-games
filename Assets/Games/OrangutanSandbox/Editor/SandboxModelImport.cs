using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// Finishes the models from Blender while they are imported, so nothing has to be added when the game starts: the block
    /// gets its collision, and the parts of the characters are joined so that forearms follow upper arms and so on.
    /// </summary>
    public class SandboxModelImport : AssetPostprocessor
    {
        const string Folder = "Assets/Games/OrangutanSandbox/";

        /// <summary>Scenery without a shadow of its own.</summary>
        static readonly string[] NoShadow = { "NC_Clouds", "NC_Far", "NC_Grass", "NC_Craft_", Pool, "ShopGlass" };
        /// <summary>LIB_ meshes are parts for prefabs, such as the gull. They are not shown in the block itself.</summary>
        const string PrefabPart = "LIB_", Pool = "NC_Pool";

        public override uint GetVersion() => 4;
        public override int GetPostprocessOrder() => 1100;     // after ConceptModelImport

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Folder)) return;
            switch (Path.GetFileNameWithoutExtension(assetPath))
            {
                case "Level": FinishLevel(root); break;
                case "Orangutan": Join(root.transform); ShowCurledHands(root); break;
                case "People": foreach (Transform person in root.transform) Join(person); break;
            }
        }

        static void FinishLevel(GameObject root)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (mf.name.StartsWith(PrefabPart)) { r.enabled = false; continue; }
                if (!mf.name.StartsWith("NC_")) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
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
