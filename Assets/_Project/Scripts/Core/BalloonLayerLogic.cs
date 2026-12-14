using System;

namespace MergeDefence.Core
{
    public readonly struct DamageOutcome
    {
        public readonly BalloonTier ResultingTier;
        public readonly float RemainingHp;
        public readonly int LayersPopped;
        public readonly int SpEarned;
        public readonly bool IsDestroyed;
        public readonly BalloonTier SplitChildTier;
        public readonly int SplitChildCount;

        public DamageOutcome(
            BalloonTier resultingTier,
            float remainingHp,
            int layersPopped,
            int spEarned,
            bool isDestroyed,
            BalloonTier splitChildTier,
            int splitChildCount)
        {
            ResultingTier = resultingTier;
            RemainingHp = remainingHp;
            LayersPopped = layersPopped;
            SpEarned = spEarned;
            IsDestroyed = isDestroyed;
            SplitChildTier = splitChildTier;
            SplitChildCount = splitChildCount;
        }
    }

    /// <summary>
    /// Layered Bloons-style damage, type resistances/counters, Regrow regen, and 3-tier boss splitting across 13 enemy types.
    /// </summary>
    public static class BalloonLayerLogic
    {
        public const int SpPerNormalLayer = 3;

        public const float LeadShellHp = 6.0f;
        public const int LeadShellSp = 14;

        public const float RegrowShellHp = 5.0f;
        public const int RegrowShellSp = 15;
        public const float RegrowRatePerSec = 0.70f;

        public const float CeramicShellHp = 10.0f;
        public const int CeramicShellSp = 18;

        public const float ShieldedShellHp = 10.0f;
        public const int ShieldedShellSp = 20;

        public const float TurboShellHp = 6.0f;
        public const int TurboShellSp = 22;

        public const float MoabDefaultHp = 100.0f;
        public const float BfbDefaultHp = 1400.0f;
        public const float ZomgDefaultHp = 6500.0f;
        public const float SplitBfbHp = 1200.0f;
        public const float SplitMoabHp = 220.0f;

        public static float GetMoveSpeed(BalloonTier tier)
        {
            switch (tier)
            {
                case BalloonTier.Red: return 1.5f;
                case BalloonTier.Blue: return 1.8f;
                case BalloonTier.Green: return 2.1f;
                case BalloonTier.Yellow: return 2.8f;
                case BalloonTier.Pink: return 3.5f;
                case BalloonTier.Lead: return 1.6f;
                case BalloonTier.Regrow: return 2.0f;
                case BalloonTier.Ceramic: return 2.2f;
                case BalloonTier.Shielded: return 2.3f;
                case BalloonTier.Turbo: return 4.4f;
                case BalloonTier.Moab: return 0.90f;
                case BalloonTier.Bfb: return 0.68f;
                case BalloonTier.Zomg: return 0.52f;
                default: return 1.5f;
            }
        }

        public static int GetLifeDamage(BalloonTier tier)
        {
            switch (tier)
            {
                case BalloonTier.Red: return 1;
                case BalloonTier.Blue: return 2;
                case BalloonTier.Green: return 3;
                case BalloonTier.Yellow: return 4;
                case BalloonTier.Pink: return 5;
                case BalloonTier.Lead: return 6;
                case BalloonTier.Regrow: return 7;
                case BalloonTier.Shielded: return 8;
                case BalloonTier.Turbo: return 9;
                case BalloonTier.Ceramic: return 10;
                case BalloonTier.Moab:
                case BalloonTier.Bfb:
                case BalloonTier.Zomg:
                    return 20;
                default: return 1;
            }
        }

        public static int GetThreatRank(BalloonTier tier)
        {
            switch (tier)
            {
                case BalloonTier.Red: return 1;
                case BalloonTier.Blue: return 2;
                case BalloonTier.Green: return 3;
                case BalloonTier.Yellow: return 4;
                case BalloonTier.Pink: return 5;
                case BalloonTier.Lead: return 6;
                case BalloonTier.Regrow: return 7;
                case BalloonTier.Ceramic: return 8;
                case BalloonTier.Shielded: return 9;
                case BalloonTier.Turbo: return 10;
                case BalloonTier.Moab: return 20;
                case BalloonTier.Bfb: return 30;
                case BalloonTier.Zomg: return 40;
                default: return 1;
            }
        }

        public static bool IsBoss(BalloonTier tier)
        {
            return tier == BalloonTier.Moab || tier == BalloonTier.Bfb || tier == BalloonTier.Zomg;
        }

        public static bool IsArmored(BalloonTier tier)
        {
            return tier == BalloonTier.Ceramic || tier == BalloonTier.Lead || IsBoss(tier);
        }

        public static bool HasShellHp(BalloonTier tier)
        {
            return (int)tier >= (int)BalloonTier.Ceramic;
        }

        public static float GetSlowResistance(BalloonTier tier)
        {
            switch (tier)
            {
                case BalloonTier.Moab: return 0.50f;
                case BalloonTier.Bfb: return 0.60f;
                case BalloonTier.Zomg: return 0.70f;
                default: return 0f;
            }
        }

        public static float GetRegenRatePerSecond(BalloonTier tier, bool isSlowed)
        {
            if (tier != BalloonTier.Regrow) return 0f;
            return isSlowed ? RegrowRatePerSec * 0.5f : RegrowRatePerSec;
        }

        public static string GetBossDisplayName(BalloonTier tier)
        {
            switch (tier)
            {
                case BalloonTier.Moab: return "MOAB BOSS";
                case BalloonTier.Bfb: return "BFB DREADNOUGHT";
                case BalloonTier.Zomg: return "ZOMG TITAN";
                default: return "BOSS";
            }
        }

        public static float GetInitialHp(BalloonTier tier, float customBossHp = -1f)
        {
            switch (tier)
            {
                case BalloonTier.Lead: return LeadShellHp;
                case BalloonTier.Regrow: return RegrowShellHp;
                case BalloonTier.Ceramic: return CeramicShellHp;
                case BalloonTier.Shielded: return ShieldedShellHp;
                case BalloonTier.Turbo: return TurboShellHp;
                case BalloonTier.Moab: return customBossHp > 0f ? customBossHp : MoabDefaultHp;
                case BalloonTier.Bfb: return customBossHp > 0f ? customBossHp : BfbDefaultHp;
                case BalloonTier.Zomg: return customBossHp > 0f ? customBossHp : ZomgDefaultHp;
                default: return 1.0f;
            }
        }

        public static float GetDamageMultiplier(BalloonTier tier, DamageSourceType source)
        {
            switch (tier)
            {
                case BalloonTier.Lead:
                    if (source == DamageSourceType.Physical) return 0.5f;
                    if (source == DamageSourceType.Explosive) return 2.0f;
                    if (source == DamageSourceType.Electric || source == DamageSourceType.Piercing) return 1.5f;
                    return 1.0f;

                case BalloonTier.Shielded:
                    if (source == DamageSourceType.Explosive) return 0.6f;
                    if (source == DamageSourceType.Electric) return 2.2f;
                    return 1.0f;

                case BalloonTier.Ceramic:
                    if (source == DamageSourceType.Explosive) return 2.0f;
                    if (source == DamageSourceType.Piercing) return 1.3f;
                    return 1.0f;

                case BalloonTier.Moab:
                case BalloonTier.Bfb:
                case BalloonTier.Zomg:
                    if (source == DamageSourceType.Explosive) return 1.6f;
                    if (source == DamageSourceType.Piercing) return 1.4f;
                    return 1.0f;

                default:
                    return 1.0f;
            }
        }

        public static DamageOutcome ApplyDamage(
            BalloonTier currentTier,
            float currentHp,
            float rawDamage,
            bool isBombArmorBonus,
            int bossSplitCount = 2,
            int bossSpReward = 100)
        {
            return ApplyDamage(
                currentTier,
                currentHp,
                rawDamage,
                isBombArmorBonus ? DamageSourceType.Explosive : DamageSourceType.Physical,
                bossSplitCount,
                bossSpReward);
        }

        public static DamageOutcome ApplyDamage(
            BalloonTier currentTier,
            float currentHp,
            float rawDamage,
            DamageSourceType source,
            int bossSplitCount = 2,
            int bossSpReward = 100)
        {
            if (rawDamage <= 0f)
            {
                return new DamageOutcome(currentTier, currentHp, 0, 0, false, BalloonTier.Red, 0);
            }

            if (HasShellHp(currentTier))
            {
                float dmg = rawDamage * GetDamageMultiplier(currentTier, source);
                float nextHp = currentHp - dmg;
                if (nextHp > 0.0001f)
                {
                    return new DamageOutcome(currentTier, nextHp, 0, 0, false, BalloonTier.Red, 0);
                }

                switch (currentTier)
                {
                    case BalloonTier.Lead:
                        return new DamageOutcome(BalloonTier.Lead, 0f, 1, LeadShellSp, true, BalloonTier.Green, 2);
                    case BalloonTier.Regrow:
                        return new DamageOutcome(BalloonTier.Regrow, 0f, 1, RegrowShellSp, true, BalloonTier.Yellow, 2);
                    case BalloonTier.Ceramic:
                        return new DamageOutcome(BalloonTier.Ceramic, 0f, 1, CeramicShellSp, true, BalloonTier.Pink, 2);
                    case BalloonTier.Shielded:
                        return new DamageOutcome(BalloonTier.Shielded, 0f, 1, ShieldedShellSp, true, BalloonTier.Pink, 2);
                    case BalloonTier.Turbo:
                        return new DamageOutcome(BalloonTier.Turbo, 0f, 1, TurboShellSp, true, BalloonTier.Pink, 2);
                    case BalloonTier.Moab:
                        return new DamageOutcome(BalloonTier.Moab, 0f, 1, bossSpReward, true, BalloonTier.Ceramic, Math.Max(1, bossSplitCount));
                    case BalloonTier.Bfb:
                        return new DamageOutcome(BalloonTier.Bfb, 0f, 1, bossSpReward, true, BalloonTier.Moab, Math.Max(1, bossSplitCount));
                    case BalloonTier.Zomg:
                        return new DamageOutcome(BalloonTier.Zomg, 0f, 1, bossSpReward, true, BalloonTier.Bfb, Math.Max(1, bossSplitCount));
                }
            }

            // Normal layered balloons: Red(0) .. Pink(4)
            BalloonTier tier = currentTier;
            float layerHp = currentHp;
            float dmgLeft = rawDamage;
            int popped = 0;

            while (dmgLeft > 0.0001f)
            {
                if (dmgLeft + 0.0001f < layerHp)
                {
                    layerHp -= dmgLeft;
                    dmgLeft = 0f;
                    break;
                }

                dmgLeft -= layerHp;
                popped++;

                if (tier == BalloonTier.Red)
                {
                    return new DamageOutcome(
                        BalloonTier.Red,
                        0f,
                        popped,
                        popped * SpPerNormalLayer,
                        true,
                        BalloonTier.Red,
                        0);
                }

                tier = (BalloonTier)((int)tier - 1);
                layerHp = 1.0f;
            }

            return new DamageOutcome(
                tier,
                layerHp,
                popped,
                popped * SpPerNormalLayer,
                false,
                BalloonTier.Red,
                0);
        }
    }
}
