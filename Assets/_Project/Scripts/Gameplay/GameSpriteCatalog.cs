using MergeDefence.Core;
using UnityEngine;

namespace MergeDefence.Gameplay
{
    [CreateAssetMenu(fileName = "GameSpriteCatalog", menuName = "MergeDefence/Game Sprite Catalog")]
    public sealed class GameSpriteCatalog : ScriptableObject
    {
        [Header("Towers")]
        public Sprite TowerDart;
        public Sprite TowerBomb;
        public Sprite TowerIce;
        public Sprite TowerLightning;
        public Sprite TowerJoker;

        [Header("Pips")]
        public Sprite PipDot;
        public Sprite PipStar;

        [Header("Balloons")]
        public Sprite BalloonBasic;
        public Sprite BalloonCeramic;
        public Sprite BalloonLead;
        public Sprite BalloonRegrow;
        public Sprite BalloonShielded;
        public Sprite BalloonTurbo;
        public Sprite BossMoab;
        public Sprite BossBfb;
        public Sprite BossZomg;

        [Header("Grid Tiles & Decor")]
        public Sprite TileGrass;
        public Sprite TileGrassAlt;
        public Sprite TilePath;
        public Sprite TileSlot;
        public Sprite TileSlotPrime;
        public Sprite SlotHighlight;
        public Sprite RangeCircle;
        public Sprite DecorBush;

        [Header("Projectiles")]
        public Sprite ProjDart;
        public Sprite ProjBomb;
        public Sprite ProjIce;
        public Sprite ProjLightning;
        public Sprite ProjJoker;

        [Header("Casual UI 9-Slice & Icons")]
        public Sprite UiBtnGlossy;
        public Sprite UiCardGlossy;
        public Sprite UiPanelCream;
        public Sprite UiBarFrame;
        public Sprite UiPillBadge;
        public Sprite UiIconHeart;
        public Sprite UiIconCoin;
        public Sprite UiIconShuffle;
        public Sprite UiIconSoundOn;
        public Sprite UiIconSoundOff;
        public Sprite UiIconInfo;

        public Sprite GetTowerSprite(TowerType type)
        {
            switch (type)
            {
                case TowerType.Dart: return TowerDart;
                case TowerType.Bomb: return TowerBomb;
                case TowerType.Ice: return TowerIce;
                case TowerType.Lightning: return TowerLightning;
                case TowerType.Joker: return TowerJoker;
                default: return TowerDart;
            }
        }

        public Sprite GetProjectileSprite(TowerType type)
        {
            switch (type)
            {
                case TowerType.Dart: return ProjDart;
                case TowerType.Bomb: return ProjBomb;
                case TowerType.Ice: return ProjIce;
                case TowerType.Lightning: return ProjLightning;
                case TowerType.Joker: return ProjJoker;
                default: return ProjDart;
            }
        }

        public static Color GetTowerAccentColor(TowerType type)
        {
            switch (type)
            {
                case TowerType.Dart: return new Color(0.231f, 0.510f, 0.965f, 1f);
                case TowerType.Bomb: return new Color(0.937f, 0.267f, 0.267f, 1f);
                case TowerType.Ice: return new Color(0.133f, 0.827f, 0.933f, 1f);
                case TowerType.Lightning: return new Color(0.980f, 0.800f, 0.082f, 1f);
                case TowerType.Joker: return new Color(0.659f, 0.333f, 0.969f, 1f);
                default: return Color.white;
            }
        }

        public static Color GetBalloonColor(BalloonTier tier)
        {
            switch (tier)
            {
                case BalloonTier.Red: return new Color(0.937f, 0.267f, 0.267f, 1f);
                case BalloonTier.Blue: return new Color(0.231f, 0.510f, 0.965f, 1f);
                case BalloonTier.Green: return new Color(0.133f, 0.773f, 0.369f, 1f);
                case BalloonTier.Yellow: return new Color(0.980f, 0.800f, 0.082f, 1f);
                case BalloonTier.Pink: return new Color(0.925f, 0.282f, 0.600f, 1f);
                default: return Color.white;
            }
        }
    }
}
