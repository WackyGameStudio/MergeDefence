using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace MergeDefence.Editor
{
    public static class UiFontAssetBuilder
    {
        private const string RawDir = "Assets/_Project/Resources/Fonts/Raw";
        private const string OutDir = "Assets/_Project/Resources/Fonts";

        [MenuItem("DicePop/Build UI TMP Font Assets")]
        public static void BuildAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }

            if (!AssetDatabase.IsValidFolder(OutDir))
            {
                Directory.CreateDirectory(OutDir);
                AssetDatabase.Refresh();
            }

            string asciiChars = BuildAsciiPrintable() + "\u00B7";
            string symbolChars = "\u2605\u2606\u2665\u2666\u25B6\u25C0\u25CF\u2022\u00B7\u2192\u2460\u2461\u2462\u2463\u2464\u2713\u2715";
            string krChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz\uAC00\uB098\uB2E4\uB77C\uB9C8\uBC14\uC0AC\uC544\uC790\uCC28\uCE74\uD0C0\uD30C\uD558\u2605\u2665\u25B6\u00B7";

            TMP_FontAsset symbols = CreateAndSaveFontAsset(
                $"{RawDir}/NotoSansSymbols2-Regular.ttf",
                $"{OutDir}/Font_Fallback_Symbols_SDF.asset",
                72,
                8,
                symbolChars,
                null);

            TMP_FontAsset kr = CreateAndSaveFontAsset(
                $"{RawDir}/Jua-Regular.ttf",
                $"{OutDir}/Font_Fallback_KR_SDF.asset",
                72,
                8,
                krChars,
                null);

            var uiFallbacks = new List<TMP_FontAsset>();
            if (symbols != null) uiFallbacks.Add(symbols);
            if (kr != null) uiFallbacks.Add(kr);

            TMP_FontAsset uiSemi = CreateAndSaveFontAsset(
                $"{RawDir}/Poppins-SemiBold.ttf",
                $"{OutDir}/Font_UiSemi_SDF.asset",
                80,
                9,
                asciiChars,
                uiFallbacks);

            TMP_FontAsset uiBold = CreateAndSaveFontAsset(
                $"{RawDir}/Poppins-Bold.ttf",
                $"{OutDir}/Font_UiBold_SDF.asset",
                80,
                9,
                asciiChars,
                uiFallbacks);

            var displayFallbacks = new List<TMP_FontAsset>();
            if (uiBold != null) displayFallbacks.Add(uiBold);
            if (symbols != null) displayFallbacks.Add(symbols);
            if (kr != null) displayFallbacks.Add(kr);

            CreateAndSaveFontAsset(
                $"{RawDir}/LilitaOne-Regular.ttf",
                $"{OutDir}/Font_Display_SDF.asset",
                90,
                9,
                BuildAsciiPrintable(),
                displayFallbacks);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[UiFontAssetBuilder] Built 5 TMP SDF font assets under " + OutDir);
        }

        private static string BuildAsciiPrintable()
        {
            var sb = new StringBuilder(100);
            for (int c = 32; c <= 126; c++)
            {
                sb.Append((char)c);
            }
            return sb.ToString();
        }

        private static TMP_FontAsset CreateAndSaveFontAsset(
            string ttfPath,
            string outAssetPath,
            int pointSize,
            int padding,
            string prewarmChars,
            List<TMP_FontAsset> fallbacks)
        {
            Font srcFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (srcFont == null)
            {
                Debug.LogError("[UiFontAssetBuilder] Missing source font at " + ttfPath);
                return null;
            }

            if (File.Exists(outAssetPath))
            {
                AssetDatabase.DeleteAsset(outAssetPath);
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(
                srcFont,
                pointSize,
                padding,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (asset == null)
            {
                Debug.LogError("[UiFontAssetBuilder] TMP_FontAsset.CreateFontAsset returned null for " + ttfPath);
                return null;
            }

            string assetBaseName = Path.GetFileNameWithoutExtension(outAssetPath);
            asset.name = assetBaseName;
            if (fallbacks != null && fallbacks.Count > 0)
            {
                asset.fallbackFontAssetTable = new List<TMP_FontAsset>(fallbacks);
            }

            if (!string.IsNullOrEmpty(prewarmChars))
            {
                asset.TryAddCharacters(prewarmChars, out string missing);
                if (!string.IsNullOrEmpty(missing))
                {
                    Debug.Log($"[UiFontAssetBuilder] {assetBaseName} missing chars delegated to fallback: '{missing}'");
                }
            }

            AssetDatabase.CreateAsset(asset, outAssetPath);

            if (asset.atlasTexture != null)
            {
                asset.atlasTexture.name = assetBaseName + " Atlas";
                AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            }
            if (asset.material != null)
            {
                asset.material.name = assetBaseName + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
