using System.IO;
using MergeDefence.Gameplay;
using MergeDefence.Gameplay.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MergeDefence.Editor
{
    public static class MainSceneBuilder
    {
        private const string ArtDir = "Assets/_Project/Art/Generated";
        private const string UiArtDir = "Assets/_Project/Art/Generated/UI";
        private const string BgmDir = "Assets/_Project/Audio/BGM";
        private const string SfxDir = "Assets/_Project/Audio/SFX";
        private const string DataDir = "Assets/_Project/Data";
        private const string CatalogPath = "Assets/_Project/Data/GameSpriteCatalog.asset";
        private const string AudioCatalogPath = "Assets/_Project/Data/GameAudioCatalog.asset";
        private const string ScenesDir = "Assets/_Project/Scenes";
        private const string ScenePath = "Assets/_Project/Scenes/MainGame.unity";

        [MenuItem("MergeDefence/Build MainGame Scene")]
        public static void BuildMainGameScene()
        {
            EnsureFolder(DataDir);
            EnsureFolder(ScenesDir);

            SpriteImportConfigurator.ReimportGeneratedSprites();
            AudioImportConfigurator.ReimportProjectAudio();
            GameSpriteCatalog catalog = BuildOrUpdateCatalog();
            GameAudioCatalog audioCatalog = BuildOrUpdateAudioCatalog();
            ConfigureLandscapeSettings();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.086f, 0.145f, 0.137f, 1f); // #162523
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<CameraShake2D>();

            // 2. Global Light 2D (required for URP 2D Sprite-Lit-Default)
            var lightGo = new GameObject("Global Light 2D");
            var light2d = lightGo.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Global;
            light2d.intensity = 1f;
            light2d.color = Color.white;

            // 3. EventSystem (New Input System UI module)
            var eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<InputSystemUIInputModule>();

            // 4. GameRoot
            var rootGo = new GameObject("GameRoot");
            rootGo.AddComponent<GridBoardView>();
            rootGo.AddComponent<SimpleVfxSpawner>();
            rootGo.AddComponent<BalloonManager>();
            rootGo.AddComponent<ProjectileManager>();
            rootGo.AddComponent<DragInputController>();
            var audioMgr = rootGo.AddComponent<AudioManager>();
            audioMgr.SetAudioCatalog(audioCatalog);
            EditorUtility.SetDirty(audioMgr);
            var gm = rootGo.AddComponent<GameManager>();
            gm.SetSpriteCatalog(catalog);
            EditorUtility.SetDirty(gm);

            // 5. UI Canvas (1920x1080 landscape, mobile-ready SafeArea)
            var canvasGo = new GameObject("UICanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var safeGo = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeRt = safeGo.GetComponent<RectTransform>();
            safeRt.anchorMin = Vector2.zero;
            safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;

            var hud = safeGo.AddComponent<GameHudController>();
            hud.SetGameManager(gm);
            EditorUtility.SetDirty(hud);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[MainSceneBuilder] Built and saved " + ScenePath);
        }

        private static GameSpriteCatalog BuildOrUpdateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameSpriteCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<GameSpriteCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.TowerDart = LoadSprite("tower_dart.png");
            catalog.TowerBomb = LoadSprite("tower_bomb.png");
            catalog.TowerIce = LoadSprite("tower_ice.png");
            catalog.TowerLightning = LoadSprite("tower_lightning.png");
            catalog.TowerJoker = LoadSprite("tower_joker.png");

            catalog.PipDot = LoadSprite("pip_dot.png");
            catalog.PipStar = LoadSprite("pip_star.png");

            catalog.BalloonBasic = LoadSprite("balloon_basic.png");
            catalog.BalloonCeramic = LoadSprite("balloon_ceramic.png");
            catalog.BalloonLead = LoadSprite("balloon_lead.png");
            catalog.BalloonRegrow = LoadSprite("balloon_regrow.png");
            catalog.BalloonShielded = LoadSprite("balloon_shielded.png");
            catalog.BalloonTurbo = LoadSprite("balloon_turbo.png");
            catalog.BossMoab = LoadSprite("boss_moab.png");
            catalog.BossBfb = LoadSprite("boss_bfb.png");
            catalog.BossZomg = LoadSprite("boss_zomg.png");

            catalog.TileGrass = LoadSprite("tile_grass.png");
            catalog.TileGrassAlt = LoadSprite("tile_grass_alt.png");
            catalog.TilePath = LoadSprite("tile_path.png");
            catalog.TileSlot = LoadSprite("tile_slot.png");
            catalog.TileSlotPrime = LoadSprite("tile_slot_prime.png");
            catalog.SlotHighlight = LoadSprite("slot_highlight.png");
            catalog.RangeCircle = LoadSprite("range_circle.png");
            catalog.DecorBush = LoadSprite("decor_bush.png");

            catalog.ProjDart = LoadSprite("proj_dart.png");
            catalog.ProjBomb = LoadSprite("proj_bomb.png");
            catalog.ProjIce = LoadSprite("proj_ice.png");
            catalog.ProjLightning = LoadSprite("proj_lightning.png");
            catalog.ProjJoker = LoadSprite("proj_joker.png");

            catalog.UiBtnGlossy = LoadUiSprite("ui_btn_glossy.png");
            catalog.UiCardGlossy = LoadUiSprite("ui_card_glossy.png");
            catalog.UiPanelCream = LoadUiSprite("ui_panel_cream.png");
            catalog.UiBarFrame = LoadUiSprite("ui_bar_frame.png");
            catalog.UiPillBadge = LoadUiSprite("ui_pill_badge.png");
            catalog.UiIconHeart = LoadUiSprite("ui_icon_heart.png");
            catalog.UiIconCoin = LoadUiSprite("ui_icon_coin.png");
            catalog.UiIconShuffle = LoadUiSprite("ui_icon_shuffle.png");
            catalog.UiIconSoundOn = LoadUiSprite("ui_icon_sound_on.png");
            catalog.UiIconSoundOff = LoadUiSprite("ui_icon_sound_off.png");
            catalog.UiIconInfo = LoadUiSprite("ui_icon_info.png");

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static GameAudioCatalog BuildOrUpdateAudioCatalog()
        {
            var audio = AssetDatabase.LoadAssetAtPath<GameAudioCatalog>(AudioCatalogPath);
            if (audio == null)
            {
                audio = ScriptableObject.CreateInstance<GameAudioCatalog>();
                AssetDatabase.CreateAsset(audio, AudioCatalogPath);
            }

            audio.BgmMain = LoadAudioClip($"{BgmDir}/bgm_main.ogg");
            audio.BgmBoss = LoadAudioClip($"{BgmDir}/bgm_boss.ogg");

            audio.SfxPop = LoadAudioClip($"{SfxDir}/sfx_pop.wav");
            audio.SfxSummon = LoadAudioClip($"{SfxDir}/sfx_summon.wav");
            audio.SfxMerge = LoadAudioClip($"{SfxDir}/sfx_merge.wav");
            audio.SfxJoker = LoadAudioClip($"{SfxDir}/sfx_joker.wav");
            audio.SfxRelocate = LoadAudioClip($"{SfxDir}/sfx_relocate.wav");
            audio.SfxShuffle = LoadAudioClip($"{SfxDir}/sfx_shuffle.wav");
            audio.SfxBomb = LoadAudioClip($"{SfxDir}/sfx_bomb.wav");
            audio.SfxIce = LoadAudioClip($"{SfxDir}/sfx_ice.wav");
            audio.SfxLightning = LoadAudioClip($"{SfxDir}/sfx_lightning.wav");
            audio.SfxBossWarn = LoadAudioClip($"{SfxDir}/sfx_boss_warn.wav");
            audio.SfxVictory = LoadAudioClip($"{SfxDir}/sfx_victory.wav");
            audio.SfxGameOver = LoadAudioClip($"{SfxDir}/sfx_gameover.wav");

            EditorUtility.SetDirty(audio);
            AssetDatabase.SaveAssets();
            return audio;
        }

        private static AudioClip LoadAudioClip(string path)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                Debug.LogWarning("[MainSceneBuilder] AudioClip not found at " + path);
            }
            return clip;
        }

        private static Sprite LoadSprite(string fileName)
        {
            string path = $"{ArtDir}/{fileName}";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning("[MainSceneBuilder] Sprite not found at " + path);
            }
            return sprite;
        }

        private static Sprite LoadUiSprite(string fileName)
        {
            string path = $"{UiArtDir}/{fileName}";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning("[MainSceneBuilder] UI Sprite not found at " + path);
            }
            return sprite;
        }

        private static void ConfigureLandscapeSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
