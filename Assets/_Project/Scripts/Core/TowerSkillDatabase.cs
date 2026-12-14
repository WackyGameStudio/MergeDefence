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
    /// Defines 3/4/5-Pip active skills (15 total) with independent cooldowns and tower role tags.
    /// </summary>
    public static class TowerSkillDatabase
    {
        public const int SkillSlotsPerTower = 3;

        // Single source of truth for skill multipliers, counts, and SP bonuses
        public const int DartTripleVolleyCount = 4;
        public const float DartTripleVolleyDmgMult = 1.45f;
        public const float DartPiercingCritDmgMult = 6.0f;
        public const int DartArrowRainCount = 8;
        public const float DartArrowRainDmgMult = 1.85f;

        public const float BombClusterMineDmgMult = 2.2f;
        public const float BombArmorBreakerDmgMult = 6.2f;
        public const float BombMegaNukeDmgMult = 5.0f;

        public const float IceFrostNovaDmgMult = 1.8f;
        public const float IceDeepFreezeDmgMult = 2.8f;
        public const float IceBlizzardStormDmgMult = 2.2f;

        public const float LightningForkedArcDmgMult = 2.1f;
        public const float LightningThunderstormDmgMult = 4.6f;

        public const int JokerLuckyCoinBaseSp = 15;
        public const int JokerLuckyCoinSpPerLv = 5;
        public const float JokerWildBombDmgMult = 2.2f;
        public const float JokerWildIceDmgMult = 1.6f;
        public const float JokerWildLightningDmgMult = 2.0f;
        public const int JokerJackpotAuraSp = 30;

        private static readonly TowerSkillDefinition[][] SkillsByType = new TowerSkillDefinition[][]
        {
            // Dart
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Triple Volley", "Fires 4 rapid darts (1.45x DMG)", 5.0f),
                new TowerSkillDefinition(4, "Piercing Crit", "Sniper dart dealing 6.0x DMG to strongest", 7.0f),
                new TowerSkillDefinition(5, "Arrow Rain", "Showers 8 darts (1.85x DMG) across range", 9.6f)
            },
            // Bomb
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Cluster Mine", "Heavy bomb with 2.2x DMG & wider blast", 5.6f),
                new TowerSkillDefinition(4, "Armor Breaker", "6.2x armor-shredding hit on strongest enemy", 7.8f),
                new TowerSkillDefinition(5, "Mega Nuke", "Massive 3.2-radius blast (5.0x DMG)", 11.0f)
            },
            // Ice
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Frost Nova", "Freezing ring (1.8x DMG) slows 55% (3.0s)", 6.0f),
                new TowerSkillDefinition(4, "Deep Freeze", "90% freeze burst (2.8x DMG) on cluster", 8.2f),
                new TowerSkillDefinition(5, "Blizzard Storm", "Chills & blasts every balloon (2.2x DMG)", 11.4f)
            },
            // Lightning
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Forked Arc", "Extra 2.1x chain jumping +3 targets", 5.2f),
                new TowerSkillDefinition(4, "Overcharge", "+65% attack speed boost for 4.0s", 7.8f),
                new TowerSkillDefinition(5, "Thunderstorm", "Strikes 5 enemies anywhere for 4.6x DMG", 10.6f)
            },
            // Joker
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Lucky Coin", "Grants +15 SP (+5 per Lv) bonus", 7.0f),
                new TowerSkillDefinition(4, "Wild Volley", "Unleashes a high-power Bomb/Ice/Bolt burst", 7.8f),
                new TowerSkillDefinition(5, "Jackpot Aura", "Buffs nearby towers +50% SPD & +30 SP", 10.8f)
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
            if (pip == 3) return 1;
            if (pip == 4) return 2;
            return 3;
        }

        public static bool IsSkillUnlocked(int pip, int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= SkillSlotsPerTower) return false;
            return pip >= (slotIdx + 3);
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
