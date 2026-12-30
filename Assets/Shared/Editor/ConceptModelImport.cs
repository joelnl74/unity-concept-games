using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace ConceptGames.EditorTools
{
    /// <summary>
    /// Import rules for models under Assets/Games: static art with no animation, meshes readable because the games
    /// add mesh colliders at runtime, and pictures next to a model found by name.
    /// </summary>
    public class ConceptModelImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;
        public override int GetPostprocessOrder() => 1000;     // after the render pipeline's own material setup

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Games/")) return;
            var m = (ModelImporter)assetImporter;
            m.isReadable = true;
            m.importAnimation = false;
            m.animationType = ModelImporterAnimationType.None;
            m.importCameras = false;
            m.importLights = false;
            m.importBlendShapes = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
        }

        /// <summary>Blender writes plain material colours as linear values, but Unity reads them as sRGB, which darkens them.</summary>
        void OnPreprocessMaterialDescription(MaterialDescription d, Material m, AnimationClip[] clips)
        {
            if (!assetPath.StartsWith("Assets/Games/") || !m.HasProperty("_BaseColor")) return;
            bool textured = d.TryGetProperty("DiffuseColor", out TexturePropertyDescription tex) && tex.texture != null;
            if (textured) m.SetColor("_BaseColor", Color.white);
            else if (d.TryGetProperty("DiffuseColor", out Vector4 c))
            {
                float alpha = m.GetColor("_BaseColor").a;
                m.SetColor("_BaseColor", new Color(Mathf.LinearToGammaSpace(c.x), Mathf.LinearToGammaSpace(c.y), Mathf.LinearToGammaSpace(c.z), alpha));
            }
        }
    }
}
