using System.IO;
using UnityEditor;
using UnityEngine;

namespace MergeDefence.Editor
{
    public sealed class AudioImportConfigurator : AssetPostprocessor
    {
        private const string BgmFolder = "Assets/_Project/Audio/BGM/";
        private const string SfxFolder = "Assets/_Project/Audio/SFX/";

        private void OnPreprocessAudio()
        {
            string norm = assetPath.Replace('\\', '/');
            var importer = (AudioImporter)assetImporter;

            if (norm.StartsWith(BgmFolder))
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.7f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = false;
            }
            else if (norm.StartsWith(SfxFolder))
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
            }
        }

        [MenuItem("MergeDefence/Reimport Project Audio")]
        public static void ReimportProjectAudio()
        {
            if (!Directory.Exists("Assets/_Project/Audio"))
            {
                Debug.LogWarning("[AudioImportConfigurator] Audio folder not found.");
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            AssetDatabase.Refresh();
        }
    }
}
