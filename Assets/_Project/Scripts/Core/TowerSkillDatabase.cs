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

        private static readonly TowerSkillDefinition[][] SkillsByType = new TowerSkillDefinition[][]
        {
            // Dart
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Triple Volley", "Fires 3 rapid darts at nearby targets", 6.0f),
                new TowerSkillDefinition(4, "Piercing Crit", "Sniper dart dealing 3.5x DMG to strongest", 8.5f),
                new TowerSkillDefinition(5, "Arrow Rain", "Showers 7 darts across extended range", 12.0f)
            },
            // Bomb
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Cluster Mine", "Heavy bomb with 1.6x DMG & wider blast", 7.0f),
                new TowerSkillDefinition(4, "Armor Breaker", "4x armor-shredding hit on strongest enemy", 9.5f),
                new TowerSkillDefinition(5, "Mega Nuke", "Massive 3.2-radius blast (3.5x DMG)", 14.0f)
            },
            // Ice
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Frost Nova", "Freezing ring slows range by 55% (3.0s)", 7.5f),
                new TowerSkillDefinition(4, "Deep Freeze", "90% freeze burst on strongest cluster", 10.0f),
                new TowerSkillDefinition(5, "Blizzard Storm", "Chills & shatters every balloon on track", 14.5f)
            },
            // Lightning
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Forked Arc", "Extra 1.4x chain jumping +3 targets", 6.5f),
                new TowerSkillDefinition(4, "Overcharge", "+65% attack speed boost for 4.0s", 9.5f),
                new TowerSkillDefinition(5, "Thunderstorm", "Strikes 5 enemies anywhere for 2.8x DMG", 13.5f)
            },
            // Joker
            new TowerSkillDefinition[]
            {
                new TowerSkillDefinition(3, "Lucky Coin", "Grants +12 SP (+3 per Lv) bonus", 8.0f),
                new TowerSkillDefinition(4, "Wild Volley", "Unleashes a random Bomb/Ice/Bolt burst", 9.5f),
                new TowerSkillDefinition(5, "Jackpot Aura", "Buffs nearby towers +50% SPD & +25 SP", 13.0f)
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
