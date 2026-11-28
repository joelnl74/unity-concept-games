using UnityEditor;

namespace ConceptGames.EditorTools
{
    /// <summary>
    /// The games load their textures at runtime with Resources.Load&lt;Texture2D&gt;. A texture that gets
    /// imported with another shape (Unity can guess "Cube" for a square image with no saved settings)
    /// silently fails to load, so force every texture under Assets/Games and Assets/Shared to 2D.
    /// Bumping the version below makes Unity reimport those textures once.
    /// </summary>
    public class ConceptTextureImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Games/") && !assetPath.StartsWith("Assets/Shared/")) return;
            var importer = (TextureImporter)assetImporter;
            if (importer.textureShape != TextureImporterShape.Texture2D)
                importer.textureShape = TextureImporterShape.Texture2D;
        }
    }
}
