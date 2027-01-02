using UnityEditor;

namespace Rush.EditorTools
{
    /// <summary>放進 Resources/Art 的圖自動設成 UI 用的 Sprite。</summary>
    public class ArtImportSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Art/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
        }
    }
}
