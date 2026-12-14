using System;

namespace MergeDefence.Core
{
    public readonly struct TowerSkillDefinition
    {
        public readonly int UnlockPip;
        public readonly string Name;
        public readonly string ShortDescription;
        public readonly float CooldownSeconds;

        public TowerSkillDefinition(int unlockPip, string name, string shortDescription, float cooldownSeconds)
        {
            UnlockPip = unlockPip;
            Name = name;
            ShortDescription = shortDescription;
            CooldownSeconds = cooldownSeconds;
        }
    }

    /// <summary>
    /// Defines 3/5/7-Pip active skills (15 total) with independent cooldowns and tower role tags.
    /// </summary>
    public static class TowerSkillDatabase
    {
        public const int SkillSlotsPerTower = 3;

        // Single source of truth for skill multipliers, counts, debuffs, buffs, and SP bonuses
        public const int DartTripleVolleyCount = 4;
        public const float DartTripleVolleyDmgMult = 1.45f;
        public const float DartPiercingCritDmgMult = 6.0f;
        public const float DartExecuteThreshold = 0.35f;
        public const float DartExecuteBonusMult = 1.40f;
        public const int DartArrowRainCount = 12;
        public const float DartArrowRainDmgMult = 1.95f;
        public const float DartUltimateSpeedBonus = 0.30f;
        public const float DartUltimateSpeedDuration = 3.5f;

        public const float BombClusterMineDmgMult = 2.0f;
        public const int BombClusterSubCount = 3;
        public const float BombClusterSubDmgMult = 0.85f;
        public const float BombClusterSubRadius = 1.1f;
        public const float BombArmorBreakerDmgMult = 5.6f;
        public const float BombArmorShatterAmp = 0.25f;
        public const float BombArmorShatterDuration = 5.0f;
        public const float BombMegaNukeDmgMult = 5.6f;
        public const float BombMegaNukeRadius = 3.6f;
        public const float BombMegaNukeAmp = 0.25f;
        public const float BombMegaNukeAmpDuration = 5.0f;

        public const float IceFrostNovaDmgMult = 1.7f;
        public const float IceFrostNovaSlow = 0.58f;
        public const float IceFrostNovaDuration = 3.2f;
        public const float IceDeepFreezeDmgMult = 2.9f;
        public const float IceDeepFreezeSlow = 0.92f;
        public const float IceDeepFreezeDuration = 2.6f;
        public const float IceDeepFreezeRadius = 2.0f;
        public const float IceDeepFreezeAmp = 0.20f;
        public const float IceDeepFreezeAmpDuration = 4.0f;
        public const float IceBlizzardStormDmgMult = 2.6f;
        public const float IceBlizzardSlow = 0.65f;
        public const float IceBlizzardDuration = 4.0f;
        public const float IceBlizzardAmp = 0.15f;
        public const float IceBlizzardAmpDuration = 4.0f;

        public const float LightningForkedArcDmgMult = 2.0f;
        public const int LightningForkedExtraChains = 3;
        public const float LightningOverchargeSelfSpd = 0.70f;
        public const float LightningOverchargeAllySpd = 0.25f;
        public const float LightningOverchargeAllyRadius = 2.1f;
        public const float LightningOverchargeDuration = 4.5f;
        public const float LightningOverchargePulseDmgMult = 1.6f;
        public const int LightningThunderstormCount = 6;
        public const float LightningThunderstormDmgMult = 5.2f;
        public const float LightningThunderstormSplashRadius = 1.1f;
        public const float LightningThunderstormSplashMult = 0.35f;

        public const int JokerLuckyCoinBaseSp = 16;
        public const int JokerLuckyCoinSpPerLv = 5;
        public const float JokerWildBombDmgMult = 2.6f;
        public const float JokerWildIceDmgMult = 2.0f;
        public const float JokerWildLightningDmgMult = 2.4f;
        public const int JokerWildChainTargets = 6;
        public const float JokerJackpotAuraRadius = 3.6f;
        public const float JokerJackpotAuraSpd = 0.55f;
        public const float JokerJackpotAuraDuration = 5.0f;
        public const int JokerJackpotAuraSp = 55;
        public const int JokerJackpotAuraSpPerLv = 8;
        public const float JokerJackpotBurstDmgMult = 2.6f;

        private static readonly TowerSkillDefinition[][] SkillsByType = new TowerSkillDefinition[][]
        {
            // Dart (Single-Target Assassin & Execute)
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Triple Volley", "Fires 4 rapid darts (1.45x DMG)", 5.2f),
                new TowerSkillDefinition(5, "Piercing Snipe", "Armor-ignoring beam (6.0x DMG, +40% execute <35% HP)", 7.2f),
                new TowerSkillDefinition(7, "Phantom Barrage", "12 armor-piercing darts (1.95x DMG) + 30% SPD (3.5s)", 9.2f)
            },
            // Bomb (Heavy Artillery & Armor Shredder)
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Cluster Bombs", "Heavy bomb (2.0x) + 3 cluster sub-blasts (0.85x)", 5.8f),
                new TowerSkillDefinition(5, "Armor Shatter", "5.6x blast & Armor Break (+25% DMG taken, 5.0s)", 7.8f),
                new TowerSkillDefinition(7, "Omega Nuke", "3.6-radius nuke (5.6x DMG) + 25% Vulnerability (5.0s)", 11.0f)
            },
            // Ice (Cryo CC & Brittle Amplifier)
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Frost Nova", "Frost ring (1.7x DMG) slows 58% (3.2s)", 6.0f),
                new TowerSkillDefinition(5, "Absolute Zero", "92% freeze burst (2.9x) + Brittle (+20% DMG taken, 4.0s)", 8.2f),
                new TowerSkillDefinition(7, "Glacial Apocalypse", "Global blizzard (2.6x DMG), 65% chill & +15% Brittle", 11.2f)
            },
            // Lightning (Chain Storm & Team Overdrive)
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Forked Arc", "2.0x electric chain jumping +3 extra targets", 5.4f),
                new TowerSkillDefinition(5, "Overcharge Surge", "+70% self / +25% nearby SPD (4.5s) + 1.6x shock pulse", 7.8f),
                new TowerSkillDefinition(7, "Skyfall Tempest", "6 global sky-bolts (5.2x DMG) with splash shockwaves", 10.4f)
            },
            // Joker (SP Engine & Legendary Aura Buffer)
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Lucky Coin", "Grants +16 SP (+5 per Lv) instant bonus", 7.2f),
                new TowerSkillDefinition(5, "Wild Roulette", "High-power Bomb (2.6x) / 75% Freeze / 6-Chain Bolt", 7.8f),
                new TowerSkillDefinition(7, "Grand Jackpot", "Nearby towers +55% SPD (5s), +55 SP (+8/Lv) & 2.6x burst", 10.4f)
            }
        };

        public static TowerSkillDefinition[] GetSkills(TowerType type)
        {
            return SkillsByType[(int)type];
        }

        public static TowerSkillDefinition GetSkill(TowerType type, int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= SkillSlotsPerTower)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIdx));
            }
            return SkillsByType[(int)type][slotIdx];
        }

        public static int GetUnlockedSkillCount(int pip)
        {
            if (pip < 3) return 0;
            if (pip < 5) return 1;
            if (pip < 7) return 2;
            return 3;
        }

        public static bool IsSkillUnlocked(int pip, int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= SkillSlotsPerTower) return false;
            int reqPip = slotIdx == 0 ? 3 : (slotIdx == 1 ? 5 : 7);
            return pip >= reqPip;
        }

        public static int GetSkillSlotUnlockedAtPip(int pip)
        {
            if (pip == 3) return 0;
            if (pip == 5) return 1;
            if (pip == 7) return 2;
            return -1;
        }

        public static float GetEffectiveCooldown(TowerType type, int slotIdx, int pip)
        {
            float baseCd = GetSkill(type, slotIdx).CooldownSeconds;
            if (pip >= 7) return baseCd * 0.90f;
            if (pip == 6) return baseCd * 0.95f;
            return baseCd;
        }

        public static string GetTowerRoleTag(TowerType type)
        {
            switch (type)
            {
                case TowerType.Dart: return "FAST DPS";
                case TowerType.Bomb: return "AOE / ARMOR";
                case TowerType.Ice: return "SLOW CC";
                case TowerType.Lightning: return "CHAIN RUSH";
                case TowerType.Joker: return "WILD / BUFF";
                default: return "TOWER";
            }
        }
    }
}
