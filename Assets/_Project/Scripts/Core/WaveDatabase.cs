using System;
using System.Collections.Generic;

namespace MergeDefence.Core
{
    public sealed class WaveSpawnEntry
    {
        public BalloonTier Tier { get; }
        public int Count { get; }
        public float IntervalSeconds { get; }
        public float StartDelaySeconds { get; }
        public float BossHp { get; }
        public int BossSplitCount { get; }
        public int BossSpReward { get; }

        public WaveSpawnEntry(
            BalloonTier tier,
            int count,
            float intervalSeconds,
            float startDelaySeconds = 0f,
            float bossHp = -1f,
            int bossSplitCount = 2,
            int bossSpReward = 100)
        {
            Tier = tier;
            Count = count;
            IntervalSeconds = intervalSeconds;
            StartDelaySeconds = startDelaySeconds;
            BossHp = bossHp;
            BossSplitCount = bossSplitCount;
            BossSpReward = bossSpReward;
        }
    }

    public sealed class WaveDefinition
    {
        public int WaveNumber { get; }
        public bool IsBossWave { get; }
        public int ClearBonusSp { get; }
        public IReadOnlyList<WaveSpawnEntry> Entries { get; }

        public WaveDefinition(int waveNumber, bool isBossWave, int clearBonusSp, params WaveSpawnEntry[] entries)
        {
            WaveNumber = waveNumber;
            IsBossWave = isBossWave;
            ClearBonusSp = clearBonusSp;
            Entries = entries;
        }
    }

    /// <summary>
    /// 50-wave 5-Act campaign covering all 13 enemy types, plus Endless Mode scaling for Wave 51+.
    /// </summary>
    public static class WaveDatabase
    {
        public const int TotalCampaignWaves = 50;
        public const int TotalChallengeWaves = 60;

        private static readonly WaveDefinition[] CampaignWaves = new WaveDefinition[]
        {
            // ================= ACT 1 (W1 - W10): Onboarding & Speed =================
            new WaveDefinition(1, false, 20,
                new WaveSpawnEntry(BalloonTier.Red, 10, 0.85f)),
            new WaveDefinition(2, false, 25,
                new WaveSpawnEntry(BalloonTier.Red, 8, 0.70f),
                new WaveSpawnEntry(BalloonTier.Blue, 6, 0.80f, 1.5f)),
            new WaveDefinition(3, false, 30,
                new WaveSpawnEntry(BalloonTier.Blue, 10, 0.65f),
                new WaveSpawnEntry(BalloonTier.Green, 5, 0.85f, 2.0f)),
            new WaveDefinition(4, false, 35,
                new WaveSpawnEntry(BalloonTier.Blue, 10, 0.55f),
                new WaveSpawnEntry(BalloonTier.Green, 10, 0.65f, 1.8f)),
            new WaveDefinition(5, true, 65,
                new WaveSpawnEntry(BalloonTier.Blue, 10, 0.55f),
                new WaveSpawnEntry(BalloonTier.Moab, 1, 1.0f, 2.5f, 100f, 2, 110)),
            new WaveDefinition(6, false, 45,
                new WaveSpawnEntry(BalloonTier.Green, 14, 0.50f),
                new WaveSpawnEntry(BalloonTier.Yellow, 8, 0.65f, 1.5f)),
            new WaveDefinition(7, false, 50,
                new WaveSpawnEntry(BalloonTier.Yellow, 16, 0.48f)),
            new WaveDefinition(8, false, 55,
                new WaveSpawnEntry(BalloonTier.Yellow, 12, 0.45f),
                new WaveSpawnEntry(BalloonTier.Pink, 10, 0.52f, 1.6f)),
            new WaveDefinition(9, false, 60,
                new WaveSpawnEntry(BalloonTier.Pink, 20, 0.40f)),
            new WaveDefinition(10, true, 100,
                new WaveSpawnEntry(BalloonTier.Yellow, 12, 0.42f),
                new WaveSpawnEntry(BalloonTier.Pink, 10, 0.42f, 1.4f),
                new WaveSpawnEntry(BalloonTier.Moab, 1, 1.0f, 3.0f, 240f, 3, 150)),

            // ================= ACT 2 (W11 - W20): Lead, Ceramic & Regrow =================
            new WaveDefinition(11, false, 70,
                new WaveSpawnEntry(BalloonTier.Pink, 14, 0.40f),
                new WaveSpawnEntry(BalloonTier.Lead, 5, 1.25f, 1.5f)),
            new WaveDefinition(12, false, 75,
                new WaveSpawnEntry(BalloonTier.Lead, 6, 1.05f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 4, 1.35f, 2.0f)),
            new WaveDefinition(13, false, 80,
                new WaveSpawnEntry(BalloonTier.Pink, 20, 0.32f),
                new WaveSpawnEntry(BalloonTier.Lead, 8, 0.90f, 1.2f)),
            new WaveDefinition(14, false, 85,
                new WaveSpawnEntry(BalloonTier.Ceramic, 7, 1.00f),
                new WaveSpawnEntry(BalloonTier.Pink, 18, 0.30f, 1.0f)),
            new WaveDefinition(15, true, 130,
                new WaveSpawnEntry(BalloonTier.Lead, 8, 0.85f),
                new WaveSpawnEntry(BalloonTier.Moab, 2, 3.5f, 2.5f, 280f, 3, 160)),
            new WaveDefinition(16, false, 95,
                new WaveSpawnEntry(BalloonTier.Pink, 16, 0.30f),
                new WaveSpawnEntry(BalloonTier.Regrow, 8, 0.95f, 1.2f)),
            new WaveDefinition(17, false, 100,
                new WaveSpawnEntry(BalloonTier.Regrow, 12, 0.78f),
                new WaveSpawnEntry(BalloonTier.Lead, 8, 0.85f, 1.0f)),
            new WaveDefinition(18, false, 110,
                new WaveSpawnEntry(BalloonTier.Ceramic, 10, 0.75f),
                new WaveSpawnEntry(BalloonTier.Regrow, 12, 0.70f, 1.0f)),
            new WaveDefinition(19, false, 120,
                new WaveSpawnEntry(BalloonTier.Pink, 26, 0.24f),
                new WaveSpawnEntry(BalloonTier.Lead, 10, 0.65f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 10, 0.65f, 1.2f)),
            new WaveDefinition(20, true, 220,
                new WaveSpawnEntry(BalloonTier.Regrow, 10, 0.70f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 8, 0.75f, 1.0f),
                new WaveSpawnEntry(BalloonTier.Bfb, 1, 1.0f, 3.2f, 1400f, 2, 350)),

            // ================= ACT 3 (W21 - W30): Shielded & Turbo =================
            new WaveDefinition(21, false, 130,
                new WaveSpawnEntry(BalloonTier.Pink, 22, 0.25f),
                new WaveSpawnEntry(BalloonTier.Shielded, 6, 1.15f, 1.5f)),
            new WaveDefinition(22, false, 140,
                new WaveSpawnEntry(BalloonTier.Shielded, 10, 0.90f),
                new WaveSpawnEntry(BalloonTier.Lead, 10, 0.70f, 1.0f)),
            new WaveDefinition(23, false, 150,
                new WaveSpawnEntry(BalloonTier.Regrow, 14, 0.62f),
                new WaveSpawnEntry(BalloonTier.Shielded, 10, 0.82f, 1.0f)),
            new WaveDefinition(24, false, 160,
                new WaveSpawnEntry(BalloonTier.Ceramic, 14, 0.58f),
                new WaveSpawnEntry(BalloonTier.Shielded, 12, 0.72f, 0.8f)),
            new WaveDefinition(25, true, 240,
                new WaveSpawnEntry(BalloonTier.Shielded, 10, 0.70f),
                new WaveSpawnEntry(BalloonTier.Moab, 3, 2.8f, 2.5f, 450f, 3, 180)),
            new WaveDefinition(26, false, 175,
                new WaveSpawnEntry(BalloonTier.Pink, 20, 0.24f),
                new WaveSpawnEntry(BalloonTier.Turbo, 8, 0.95f, 1.5f)),
            new WaveDefinition(27, false, 185,
                new WaveSpawnEntry(BalloonTier.Turbo, 12, 0.75f),
                new WaveSpawnEntry(BalloonTier.Shielded, 12, 0.68f, 1.0f)),
            new WaveDefinition(28, false, 195,
                new WaveSpawnEntry(BalloonTier.Turbo, 14, 0.65f),
                new WaveSpawnEntry(BalloonTier.Regrow, 16, 0.55f, 0.8f)),
            new WaveDefinition(29, false, 210,
                new WaveSpawnEntry(BalloonTier.Lead, 14, 0.52f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 16, 0.50f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Turbo, 14, 0.58f, 1.2f)),
            new WaveDefinition(30, true, 320,
                new WaveSpawnEntry(BalloonTier.Turbo, 12, 0.60f),
                new WaveSpawnEntry(BalloonTier.Shielded, 12, 0.60f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 1, 1.0f, 3.0f, 2600f, 3, 450)),

            // ================= ACT 4 (W31 - W40): Mixed Synergy Gauntlet =================
            new WaveDefinition(31, false, 230,
                new WaveSpawnEntry(BalloonTier.Shielded, 16, 0.52f),
                new WaveSpawnEntry(BalloonTier.Turbo, 16, 0.52f, 0.8f)),
            new WaveDefinition(32, false, 245,
                new WaveSpawnEntry(BalloonTier.Lead, 18, 0.45f),
                new WaveSpawnEntry(BalloonTier.Regrow, 18, 0.45f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 14, 0.52f, 1.2f)),
            new WaveDefinition(33, false, 260,
                new WaveSpawnEntry(BalloonTier.Turbo, 20, 0.44f),
                new WaveSpawnEntry(BalloonTier.Shielded, 16, 0.48f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Moab, 2, 4.0f, 2.5f, 550f, 3, 180)),
            new WaveDefinition(34, false, 275,
                new WaveSpawnEntry(BalloonTier.Ceramic, 22, 0.42f),
                new WaveSpawnEntry(BalloonTier.Turbo, 18, 0.45f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Regrow, 18, 0.45f, 1.0f)),
            new WaveDefinition(35, true, 380,
                new WaveSpawnEntry(BalloonTier.Shielded, 16, 0.45f),
                new WaveSpawnEntry(BalloonTier.Moab, 2, 3.0f, 2.0f, 650f, 3, 200),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 4.5f, 4.0f, 2400f, 3, 420)),
            new WaveDefinition(36, false, 290,
                new WaveSpawnEntry(BalloonTier.Turbo, 24, 0.38f),
                new WaveSpawnEntry(BalloonTier.Lead, 20, 0.40f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Shielded, 18, 0.42f, 1.0f)),
            new WaveDefinition(37, false, 310,
                new WaveSpawnEntry(BalloonTier.Regrow, 24, 0.38f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 24, 0.38f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Moab, 3, 3.2f, 2.2f, 700f, 4, 210)),
            new WaveDefinition(38, false, 330,
                new WaveSpawnEntry(BalloonTier.Turbo, 26, 0.34f),
                new WaveSpawnEntry(BalloonTier.Shielded, 22, 0.36f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 20, 0.40f, 1.0f)),
            new WaveDefinition(39, false, 350,
                new WaveSpawnEntry(BalloonTier.Lead, 22, 0.34f),
                new WaveSpawnEntry(BalloonTier.Regrow, 22, 0.34f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 26, 0.32f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 1, 1.0f, 3.0f, 3200f, 3, 480)),
            new WaveDefinition(40, true, 520,
                new WaveSpawnEntry(BalloonTier.Shielded, 18, 0.40f),
                new WaveSpawnEntry(BalloonTier.Turbo, 18, 0.40f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 3.5f, 6500f, 2, 750)),

            // ================= ACT 5 (W41 - W50): Endgame & OMEGA ZOMG =================
            new WaveDefinition(41, false, 380,
                new WaveSpawnEntry(BalloonTier.Turbo, 30, 0.30f),
                new WaveSpawnEntry(BalloonTier.Shielded, 24, 0.34f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Moab, 4, 2.5f, 2.0f, 750f, 4, 220)),
            new WaveDefinition(42, false, 400,
                new WaveSpawnEntry(BalloonTier.Lead, 26, 0.30f),
                new WaveSpawnEntry(BalloonTier.Regrow, 26, 0.30f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 4.0f, 2.5f, 3000f, 3, 450)),
            new WaveDefinition(43, false, 420,
                new WaveSpawnEntry(BalloonTier.Ceramic, 30, 0.28f),
                new WaveSpawnEntry(BalloonTier.Turbo, 28, 0.28f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Shielded, 26, 0.30f, 0.8f)),
            new WaveDefinition(44, false, 440,
                new WaveSpawnEntry(BalloonTier.Turbo, 32, 0.26f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 3.6f, 2.0f, 3200f, 3, 480)),
            new WaveDefinition(45, true, 650,
                new WaveSpawnEntry(BalloonTier.Turbo, 26, 0.30f),
                new WaveSpawnEntry(BalloonTier.Shielded, 22, 0.32f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 3.2f, 9500f, 2, 900)),
            new WaveDefinition(46, false, 480,
                new WaveSpawnEntry(BalloonTier.Lead, 30, 0.26f),
                new WaveSpawnEntry(BalloonTier.Regrow, 30, 0.26f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Shielded, 28, 0.28f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Moab, 5, 2.0f, 2.0f, 800f, 4, 220)),
            new WaveDefinition(47, false, 510,
                new WaveSpawnEntry(BalloonTier.Turbo, 36, 0.24f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 32, 0.26f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 3.2f, 2.2f, 3500f, 3, 500)),
            new WaveDefinition(48, false, 540,
                new WaveSpawnEntry(BalloonTier.Shielded, 32, 0.25f),
                new WaveSpawnEntry(BalloonTier.Turbo, 36, 0.22f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 3.0f, 8500f, 2, 850)),
            new WaveDefinition(49, false, 580,
                new WaveSpawnEntry(BalloonTier.Lead, 32, 0.24f),
                new WaveSpawnEntry(BalloonTier.Regrow, 32, 0.24f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Shielded, 30, 0.25f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Turbo, 38, 0.22f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 3.0f, 2.0f, 3600f, 3, 520)),
            new WaveDefinition(50, true, 1000,
                new WaveSpawnEntry(BalloonTier.Shielded, 28, 0.26f),
                new WaveSpawnEntry(BalloonTier.Turbo, 32, 0.24f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 4.5f, 2.2f, 3400f, 3, 500),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 4.5f, 14000f, 2, 1200)),

            // Act 6: Apex Challenge (Wave 51 - 60)
            new WaveDefinition(51, false, 650,
                new WaveSpawnEntry(BalloonTier.Lead, 22, 0.26f),
                new WaveSpawnEntry(BalloonTier.Regrow, 22, 0.25f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Shielded, 26, 0.24f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Turbo, 30, 0.22f, 1.2f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.6f, 2.2f, 3600f, 3, 500)),
            new WaveDefinition(52, false, 700,
                new WaveSpawnEntry(BalloonTier.Ceramic, 28, 0.22f),
                new WaveSpawnEntry(BalloonTier.Shielded, 30, 0.22f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 36, 0.20f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.2f, 2.0f, 3800f, 3, 500)),
            new WaveDefinition(53, false, 740,
                new WaveSpawnEntry(BalloonTier.Lead, 26, 0.23f),
                new WaveSpawnEntry(BalloonTier.Regrow, 28, 0.22f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Shielded, 32, 0.22f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Turbo, 38, 0.19f, 1.0f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 3.4f, 2.0f, 3900f, 3, 500)),
            new WaveDefinition(54, false, 780,
                new WaveSpawnEntry(BalloonTier.Shielded, 36, 0.20f),
                new WaveSpawnEntry(BalloonTier.Turbo, 42, 0.18f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 3.0f, 1.8f, 4100f, 3, 500)),
            new WaveDefinition(55, true, 1200,
                new WaveSpawnEntry(BalloonTier.Shielded, 34, 0.21f),
                new WaveSpawnEntry(BalloonTier.Turbo, 38, 0.19f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Zomg, 2, 5.2f, 2.8f, 16000f, 2, 1200)),
            new WaveDefinition(56, false, 840,
                new WaveSpawnEntry(BalloonTier.Lead, 28, 0.21f),
                new WaveSpawnEntry(BalloonTier.Shielded, 38, 0.19f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 44, 0.17f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 2.9f, 1.8f, 4200f, 3, 500)),
            new WaveDefinition(57, false, 880,
                new WaveSpawnEntry(BalloonTier.Regrow, 32, 0.20f),
                new WaveSpawnEntry(BalloonTier.Shielded, 40, 0.19f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 46, 0.17f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.2f, 1.8f, 4300f, 3, 500),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 3.6f, 18000f, 2, 1200)),
            new WaveDefinition(58, false, 920,
                new WaveSpawnEntry(BalloonTier.Lead, 32, 0.19f),
                new WaveSpawnEntry(BalloonTier.Shielded, 42, 0.18f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 50, 0.16f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 2.6f, 1.6f, 4400f, 3, 500)),
            new WaveDefinition(59, false, 980,
                new WaveSpawnEntry(BalloonTier.Regrow, 34, 0.18f),
                new WaveSpawnEntry(BalloonTier.Shielded, 44, 0.18f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 52, 0.16f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 2.8f, 1.6f, 4500f, 3, 500),
                new WaveSpawnEntry(BalloonTier.Zomg, 2, 4.8f, 3.0f, 19000f, 2, 1200)),
            new WaveDefinition(60, true, 2000,
                new WaveSpawnEntry(BalloonTier.Shielded, 46, 0.18f),
                new WaveSpawnEntry(BalloonTier.Turbo, 54, 0.16f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.2f, 1.5f, 4200f, 3, 500),
                new WaveSpawnEntry(BalloonTier.Zomg, 2, 4.6f, 2.8f, 22000f, 2, 1200),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 7.5f, 35000f, 3, 2000))
        };

        public static WaveDefinition GetWave(int waveNumber)
        {
            int w = Math.Max(1, waveNumber);
            if (w <= TotalChallengeWaves)
            {
                return CampaignWaves[w - 1];
            }

            // Endless Mode scaling (Wave 61+)
            int extra = w - TotalChallengeWaves;
            bool isBoss = (w % 5) == 0;
            int turboCount = 46 + extra * 5;
            int shieldedCount = 40 + extra * 4;
            float interval = Math.Max(0.11f, 0.18f - extra * 0.006f);

            if (isBoss)
            {
                int zomgCount = 2 + (extra / 5);
                float zomgHp = 24000f + extra * 2800f;
                return new WaveDefinition(
                    w,
                    true,
                    1200 + extra * 60,
                    new WaveSpawnEntry(BalloonTier.Shielded, shieldedCount, interval),
                    new WaveSpawnEntry(BalloonTier.Turbo, turboCount, interval, 0.5f),
                    new WaveSpawnEntry(BalloonTier.Zomg, zomgCount, 4.0f, 2.5f, zomgHp, 2, 1200));
            }

            return new WaveDefinition(
                w,
                false,
                850 + extra * 40,
                new WaveSpawnEntry(BalloonTier.Shielded, shieldedCount, interval),
                new WaveSpawnEntry(BalloonTier.Turbo, turboCount, interval, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4 + (extra / 3), 2.6f, 1.8f, 4500f + extra * 350f, 3, 500));
        }
    }
}
