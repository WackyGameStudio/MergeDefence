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
            string krPrewarm =
                "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
                "\uAC8C\uC784\uC2DC\uC791\uC6E8\uC774\uBE0C\uC900\uBE44\uC804\uD22C\uBCF4\uC2A4\uD0C0\uC6CC\uC18C\uD658\uD569\uC131\uC7AC\uBC30\uCE58\uBA85\uB2F9\uC154\uD50C\uC5C5\uADF8\uB808\uB4DC" +
                "\uC21C\uC704\uB9AC\uB354\uBCF4\uB2C9\uB124\uC784\uB4F1\uB85D\uB2E4\uC2DC\uD558\uAE30\uBB34\uD55C\uB3C4\uC804\uC2B9\uD328\uD2B8\uD3ED\uD0C4\uC5BC\uC74C\uBC88\uAC1C\uC870\uCEE4" +
                "\uC120\uB450\uCD5C\uAC15\uADFC\uC811\uC7A0\uAE40\uC644\uB8CC\uB300\uB8CC\uC774\uB3D9\uBC29\uC5B4\uD55C\uB85C\uBE44\uC911\uAD6C\uBA85\uCE6D\uC810\uC218\uD50C\uB808\uC5B4\uBAA8\uB4DC" +
                "\u2605\u2665\u25B6\u00B7";

            TMP_FontAsset symbols = CreateAndSaveFontAsset(
                $"{RawDir}/NotoSansSymbols2-Regular.ttf",
                $"{OutDir}/Font_Fallback_Symbols_SDF.asset",
                72,
                8,
                symbolChars,
                null);

            TMP_FontAsset krDisplay = CreateAndSaveFontAsset(
                $"{RawDir}/Jua-Regular.ttf",
                $"{OutDir}/Font_Fallback_KR_SDF.asset",
                72,
                8,
                krPrewarm,
                null);

            TMP_FontAsset krBold = CreateAndSaveFontAsset(
                $"{RawDir}/GothicA1-Bold.ttf",
                $"{OutDir}/Font_Fallback_KR_Bold_SDF.asset",
                72,
                8,
                krPrewarm,
                null);

            TMP_FontAsset krSemi = CreateAndSaveFontAsset(
                $"{RawDir}/GothicA1-SemiBold.ttf",
                $"{OutDir}/Font_Fallback_KR_Semi_SDF.asset",
                72,
                8,
                krPrewarm,
                null);

            var uiSemiFallbacks = new List<TMP_FontAsset>();
            if (symbols != null) uiSemiFallbacks.Add(symbols);
            if (krSemi != null) uiSemiFallbacks.Add(krSemi);
            else if (krDisplay != null) uiSemiFallbacks.Add(krDisplay);

            TMP_FontAsset uiSemi = CreateAndSaveFontAsset(
                $"{RawDir}/Poppins-SemiBold.ttf",
                $"{OutDir}/Font_UiSemi_SDF.asset",
                80,
                9,
                asciiChars,
                uiSemiFallbacks);

            var uiBoldFallbacks = new List<TMP_FontAsset>();
            if (symbols != null) uiBoldFallbacks.Add(symbols);
            if (krBold != null) uiBoldFallbacks.Add(krBold);
            else if (krDisplay != null) uiBoldFallbacks.Add(krDisplay);

            TMP_FontAsset uiBold = CreateAndSaveFontAsset(
                $"{RawDir}/Poppins-Bold.ttf",
                $"{OutDir}/Font_UiBold_SDF.asset",
                80,
                9,
                asciiChars,
                uiBoldFallbacks);

            var displayFallbacks = new List<TMP_FontAsset>();
            if (uiBold != null) displayFallbacks.Add(uiBold);
            if (symbols != null) displayFallbacks.Add(symbols);
            if (krDisplay != null) displayFallbacks.Add(krDisplay);

            CreateAndSaveFontAsset(
                $"{RawDir}/LilitaOne-Regular.ttf",
                $"{OutDir}/Font_Display_SDF.asset",
                90,
                9,
                BuildAsciiPrintable(),
                displayFallbacks);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[UiFontAssetBuilder] Built 7 TMP SDF font assets under " + OutDir);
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
