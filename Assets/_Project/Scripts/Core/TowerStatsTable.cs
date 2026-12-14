using System;

namespace MergeDefence.Core
{
    /// <summary>
    /// Pure stat formulas for the 5 tower types matching GDD Section 6.
    /// </summary>
    public static class TowerStatsTable
    {
        public static float GetDamage(TowerType type, int powerUpLevel, int pip)
        {
            int lv = Math.Max(1, powerUpLevel);
            int p = Math.Max(1, pip);
            float pipBonus = 1f + 0.10f * (p - 1);

            float baseDmg;
            switch (type)
            {
                case TowerType.Dart:
                    baseDmg = 1.0f + 0.6f * (lv - 1);
                    break;
                case TowerType.Bomb:
                    baseDmg = 1.0f + 0.7f * (lv - 1);
                    break;
                case TowerType.Ice:
                    baseDmg = 0.5f + 0.15f * (lv - 1);
                    break;
                case TowerType.Lightning:
                    baseDmg = 1.0f + 0.4f * (lv - 1);
                    break;
                case TowerType.Joker:
                    baseDmg = 1.0f + 0.5f * (lv - 1);
                    break;
                default:
                    baseDmg = 1.0f;
                    break;
            }

            return baseDmg * pipBonus;
        }

        public static float GetCooldown(TowerType type, int powerUpLevel, int pip)
        {
            int lv = Math.Max(1, powerUpLevel);
            int p = Math.Max(1, pip);

            float baseCd;
            float levelSpeedGain = 0f;
            switch (type)
            {
                case TowerType.Dart:
                    baseCd = 0.65f;
                    levelSpeedGain = 0.08f * (lv - 1);
                    break;
                case TowerType.Bomb:
                    baseCd = 1.35f;
                    break;
                case TowerType.Ice:
                    baseCd = 1.50f;
                    break;
                case TowerType.Lightning:
                    baseCd = 1.10f;
                    break;
                case TowerType.Joker:
                    baseCd = 0.95f;
                    levelSpeedGain = 0.06f * (lv - 1);
                    break;
                default:
                    baseCd = 1.0f;
                    break;
            }

            float levelScaledCd = baseCd / (1f + levelSpeedGain);
            return levelScaledCd / p;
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
            float factor = Math.Min(0.55f, 0.35f + 0.05f * (lv - 1));
            return isBoss ? factor * 0.5f : factor;
        }

        public static float GetSlowFactor(int powerUpLevel, BalloonTier tier)
        {
            int lv = Math.Max(1, powerUpLevel);
            float factor = Math.Min(0.55f, 0.35f + 0.05f * (lv - 1));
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
