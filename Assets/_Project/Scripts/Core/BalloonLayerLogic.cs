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
    /// Layered Bloons-style damage, overkill penetration, Ceramic/MOAB armor bonus, and splitting.
    /// </summary>
    public static class BalloonLayerLogic
    {
        public const int SpPerNormalLayer = 3;
        public const float CeramicShellHp = 8.0f;
        public const int CeramicShellSp = 18;
        public const float MoabDefaultHp = 90.0f;

        public static float GetMoveSpeed(BalloonTier tier)
        {
            switch (tier)
            {
                case BalloonTier.Red: return 1.5f;
                case BalloonTier.Blue: return 1.8f;
                case BalloonTier.Green: return 2.1f;
                case BalloonTier.Yellow: return 2.8f;
                case BalloonTier.Pink: return 3.5f;
                case BalloonTier.Ceramic: return 2.2f;
                case BalloonTier.Moab: return 0.9f;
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
                case BalloonTier.Ceramic: return 10;
                case BalloonTier.Moab: return 20;
                default: return 1;
            }
        }

        public static float GetInitialHp(BalloonTier tier, float customMoabHp = MoabDefaultHp)
        {
            if (tier == BalloonTier.Ceramic)
            {
                return CeramicShellHp;
            }
            if (tier == BalloonTier.Moab)
            {
                return Math.Max(1f, customMoabHp);
            }
            return 1.0f;
        }

        public static bool IsArmored(BalloonTier tier)
        {
            return tier == BalloonTier.Ceramic || tier == BalloonTier.Moab;
        }

        public static DamageOutcome ApplyDamage(
            BalloonTier currentTier,
            float currentHp,
            float rawDamage,
            bool isBombArmorBonus,
            int moabSplitCount = 2,
            int moabSpReward = 100)
        {
            if (rawDamage <= 0f)
            {
                return new DamageOutcome(currentTier, currentHp, 0, 0, false, BalloonTier.Red, 0);
            }

            if (IsArmored(currentTier))
            {
                float dmg = isBombArmorBonus ? rawDamage * 2.0f : rawDamage;
                float nextHp = currentHp - dmg;
                if (nextHp > 0.0001f)
                {
                    return new DamageOutcome(currentTier, nextHp, 0, 0, false, BalloonTier.Red, 0);
                }

                if (currentTier == BalloonTier.Ceramic)
                {
                    return new DamageOutcome(
                        BalloonTier.Ceramic,
                        0f,
                        1,
                        CeramicShellSp,
                        true,
                        BalloonTier.Pink,
                        2);
                }

                return new DamageOutcome(
                    BalloonTier.Moab,
                    0f,
                    1,
                    moabSpReward,
                    true,
                    BalloonTier.Ceramic,
                    Math.Max(1, moabSplitCount));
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
