using UnityEditor;

namespace Game.EditorTools
{
    /// <summary>
    /// Any picture put under Assets/Game/Art imports as one UI sprite, so a final picture only
    /// needs the right file name: no import settings to change by hand (docs/art-list.md).
    /// </summary>
    public sealed class ArtImportRules : AssetPostprocessor
    {
        const string ArtRoot = "Assets/Game/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            // Backgrounds are 1920 wide; the default 2048 limit keeps them sharp.
            if (importer.maxTextureSize < 2048) importer.maxTextureSize = 2048;
            // Interface pieces are stretched from their corners (9-slice), so they need a border.
            if (assetPath.StartsWith(ArtRoot + "UI/")) importer.spriteBorder = new UnityEngine.Vector4(24, 24, 24, 24);
        }
    }
}
