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
        private const string GeneratedUiFolder = "Assets/_Project/Art/Generated/UI/";

        private void OnPreprocessTexture()
        {
            string norm = assetPath.Replace('\\', '/');
            if (!norm.StartsWith(GeneratedArtFolder))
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

            string fileName = Path.GetFileNameWithoutExtension(assetPath);
            if (norm.StartsWith(GeneratedUiFolder))
            {
                importer.spritePixelsPerUnit = 100f;
                var texSettings = new TextureImporterSettings();
                importer.ReadTextureSettings(texSettings);
                texSettings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(texSettings);

                if (fileName == "ui_pill_badge")
                {
                    importer.spriteBorder = new Vector4(28f, 20f, 28f, 20f);
                }
                else if (fileName == "ui_btn_glossy" ||
                         fileName == "ui_card_glossy" ||
                         fileName == "ui_panel_cream" ||
                         fileName == "ui_bar_frame")
                {
                    importer.spriteBorder = new Vector4(28f, 28f, 28f, 28f);
                }
                else
                {
                    importer.spriteBorder = Vector4.zero;
                }
                return;
            }

            importer.spritePixelsPerUnit = ResolvePixelsPerUnit(fileName);
        }

        private static float ResolvePixelsPerUnit(string fileName)
        {
            if (fileName.StartsWith("proj_") || fileName.StartsWith("pip_"))
            {
                return 128f;
            }
            if (fileName == "boss_moab" || fileName == "boss_bfb" || fileName == "boss_zomg" || fileName == "range_circle")
            {
                return 256f;
            }
            // Tiles & tower sprites (256px) -> 1.0 unit at PPU 256 (tiles scale cleanly to GridMapDefinition.TileSize)
            return 256f;
        }

        [MenuItem("MergeDefence/Reimport Generated Sprites")]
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
