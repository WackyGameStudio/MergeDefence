using System.IO;
using UnityEditor;
using UnityEngine;

namespace MergeDefence.Editor
{
    /// <summary>
    /// Automatically imports generated sprites under Assets/_Project/Art/Generated/
    /// as lossless RGBA32 2D sprites with consistent PPU and center pivot.
    /// </summary>
    public sealed class SpriteImportConfigurator : AssetPostprocessor
    {
        private const string GeneratedArtFolder = "Assets/_Project/Art/Generated/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(GeneratedArtFolder))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePivot = new Vector2(0.5f, 0.5f);
            importer.spritePixelsPerUnit = ResolvePixelsPerUnit(Path.GetFileNameWithoutExtension(assetPath));
        }

        private static float ResolvePixelsPerUnit(string fileName)
        {
            if (fileName.StartsWith("proj_") || fileName.StartsWith("pip_"))
            {
                return 128f;
            }
            if (fileName == "boss_moab" || fileName == "range_circle")
            {
                return 256f;
            }
            // Tiles & tower sprites (256px) -> 1.0 unit at PPU 256 (tiles scale cleanly to GridMapDefinition.TileSize)
            return 256f;
        }

        [MenuItem("DicePop/Reimport Generated Sprites")]
        public static void ReimportGeneratedSprites()
        {
            if (!Directory.Exists(GeneratedArtFolder))
            {
                Debug.LogWarning("[SpriteImportConfigurator] Folder not found: " + GeneratedArtFolder);
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art/Generated" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            AssetDatabase.Refresh();
        }
    }
}
