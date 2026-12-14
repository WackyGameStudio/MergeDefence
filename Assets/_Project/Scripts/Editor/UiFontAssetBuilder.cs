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

        [MenuItem("MergeDefence/Build UI TMP Font Assets")]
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
                "게임시작웨이브준비전투보스타워소환합성재배치명당셔플업그레이드" +
                "순위리더보드닉네임등록다시하기무한도전승패트폭탄얼음번개조커" +
                "선두최강근접잠금완료대로이동방어한로비중구명칭점수플레이어모드" +
                "도움말완벽아쉬워요공격강화최고전설에이펙스캠페인확인닫기스킬해금연속충전보너스현상금격파" +
                "가이드조작핵심규칙주사위버프타깃공략팁지속딜러광역감속제어연쇄감전복제행운코인잭팟오라" +
                "\u2605\u2665\u25B6\u00B7";

            TMP_FontAsset symbols = CreateAndSaveFontAsset(
                $"{RawDir}/NotoSansSymbols2-Regular.ttf",
                $"{OutDir}/Font_Fallback_Symbols_SDF.asset",
                64,
                7,
                1024,
                symbolChars,
                null);

            TMP_FontAsset krDisplay = CreateAndSaveFontAsset(
                $"{RawDir}/Jua-Regular.ttf",
                $"{OutDir}/Font_Fallback_KR_SDF.asset",
                56,
                6,
                2048,
                krPrewarm,
                null);

            var uiBoldFallbacks = new List<TMP_FontAsset>();
            if (symbols != null) uiBoldFallbacks.Add(symbols);

            TMP_FontAsset uiBold = CreateAndSaveFontAsset(
                $"{RawDir}/Jua-Regular.ttf",
                $"{OutDir}/Font_UiBold_SDF.asset",
                56,
                6,
                2048,
                asciiChars + krPrewarm,
                uiBoldFallbacks);

            var uiSemiFallbacks = new List<TMP_FontAsset>();
            if (symbols != null) uiSemiFallbacks.Add(symbols);
            if (krDisplay != null) uiSemiFallbacks.Add(krDisplay);

            string semiSourcePath = File.Exists($"{RawDir}/NanumSquareRoundB.ttf")
                ? $"{RawDir}/NanumSquareRoundB.ttf"
                : $"{RawDir}/Jua-Regular.ttf";
            CreateAndSaveFontAsset(
                semiSourcePath,
                $"{OutDir}/Font_UiSemi_SDF.asset",
                56,
                6,
                2048,
                asciiChars + krPrewarm,
                uiSemiFallbacks);

            var displayFallbacks = new List<TMP_FontAsset>();
            if (symbols != null) displayFallbacks.Add(symbols);
            if (krDisplay != null) displayFallbacks.Add(krDisplay);

            CreateAndSaveFontAsset(
                $"{RawDir}/LilitaOne-Regular.ttf",
                $"{OutDir}/Font_Display_SDF.asset",
                76,
                8,
                1024,
                BuildAsciiPrintable(),
                displayFallbacks);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[UiFontAssetBuilder] Built casual rounded TMP SDF font assets under " + OutDir);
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
            int atlasSize,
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
                atlasSize,
                atlasSize,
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

            if (asset.atlasTextures != null)
            {
                for (int i = 0; i < asset.atlasTextures.Length; i++)
                {
                    Texture2D tex = asset.atlasTextures[i];
                    if (tex == null) continue;
                    tex.name = i == 0 ? (assetBaseName + " Atlas") : $"{assetBaseName} Atlas {i}";
                    if (!AssetDatabase.Contains(tex))
                    {
                        AssetDatabase.AddObjectToAsset(tex, asset);
                    }
                }
            }
            if (asset.material != null && !AssetDatabase.Contains(asset.material))
            {
                asset.material.name = assetBaseName + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
