using System;

namespace MergeDefence.Core
{
    /// <summary>
    /// Pure stat formulas for the 5 tower types matching GDD Section 6.
    /// </summary>
    public static class TowerStatsTable
    {
        private static readonly float[] LevelDamageMult = { 1.00f, 1.25f, 1.75f, 2.75f, 4.75f };
        private static readonly float[] LevelSpeedMult = { 1.00f, 1.06f, 1.15f, 1.30f, 1.52f };

        public static float GetLevelPowerMultiplier(int powerUpLevel)
        {
            int idx = Math.Min(Math.Max(1, powerUpLevel) - 1, LevelDamageMult.Length - 1);
            return LevelDamageMult[idx] * LevelSpeedMult[idx];
        }

        public static float GetDamage(TowerType type, int powerUpLevel, int pip)
        {
            int lv = Math.Max(1, powerUpLevel);
            int p = Math.Max(1, pip);
            float pipBonus = 1f + 0.20f * (p - 1) + 0.055f * (p - 1) * (p - 1);
            float levelMult = LevelDamageMult[Math.Min(lv - 1, LevelDamageMult.Length - 1)];

            float baseDmg;
            switch (type)
            {
                case TowerType.Dart:
                    baseDmg = 1.20f;
                    break;
                case TowerType.Bomb:
                    baseDmg = 1.30f;
                    break;
                case TowerType.Ice:
                    baseDmg = 0.72f;
                    break;
                case TowerType.Lightning:
                    baseDmg = 1.12f;
                    break;
                case TowerType.Joker:
                    baseDmg = 1.05f;
                    break;
                default:
                    baseDmg = 1.0f;
                    break;
            }

            return baseDmg * levelMult * pipBonus;
        }

        public static float GetCooldown(TowerType type, int powerUpLevel, int pip)
        {
            int lv = Math.Max(1, powerUpLevel);
            int p = Math.Max(1, pip);

            float baseCd;
            switch (type)
            {
                case TowerType.Dart:
                    baseCd = 0.62f;
                    break;
                case TowerType.Bomb:
                    baseCd = 1.30f;
                    break;
                case TowerType.Ice:
                    baseCd = 1.40f;
                    break;
                case TowerType.Lightning:
                    baseCd = 1.06f;
                    break;
                case TowerType.Joker:
                    baseCd = 0.92f;
                    break;
                default:
                    baseCd = 1.0f;
                    break;
            }

            float speedMult = LevelSpeedMult[Math.Min(lv - 1, LevelSpeedMult.Length - 1)];
            return (baseCd / speedMult) / p;
        }

        public static float GetRange(TowerType type, int powerUpLevel)
        {
            switch (type)
            {
                case TowerType.Dart: return 3.2f;
                case TowerType.Bomb: return 2.8f;
                case TowerType.Ice: return 2.7f;
                case TowerType.Lightning: return 3.0f;
                case TowerType.Joker: return 2.9f;
                default: return 2.8f;
            }
        }

        public static float GetSplashRadius(TowerType type, int powerUpLevel)
        {
            int lv = Math.Max(1, powerUpLevel);
            if (type == TowerType.Bomb)
            {
                return 1.4f + 0.12f * (lv - 1);
            }
            if (type == TowerType.Ice)
            {
                return 1.5f + 0.08f * (lv - 1);
            }
            return 0f;
        }

        public static float GetSlowFactor(int powerUpLevel, bool isBoss)
        {
            int lv = Math.Max(1, powerUpLevel);
            float factor = Math.Min(0.57f, 0.35f + 0.055f * (lv - 1));
            return isBoss ? factor * 0.5f : factor;
        }

        public static float GetSlowFactor(int powerUpLevel, BalloonTier tier)
        {
            int lv = Math.Max(1, powerUpLevel);
            float factor = Math.Min(0.57f, 0.35f + 0.055f * (lv - 1));
            float resist = BalloonLayerLogic.GetSlowResistance(tier);
            return factor * (1f - resist);
        }

        public static float GetSlowDuration(int powerUpLevel)
        {
            int lv = Math.Max(1, powerUpLevel);
            return 2.2f + 0.3f * (lv - 1);
        }

        public static int GetChainTargets(int powerUpLevel)
        {
            int lv = Math.Max(1, powerUpLevel);
            return Math.Min(7, 3 + (lv - 1));
        }

        public static float GetChainRadius()
        {
            return 2.3f;
        }
    }
}
