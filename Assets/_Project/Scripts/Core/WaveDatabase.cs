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
                new WaveSpawnEntry(BalloonTier.Bfb, 1, 1.0f, 3.2f, 1200f, 2, 350)),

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
            new WaveDefinition(25, true, 170,
                new WaveSpawnEntry(BalloonTier.Shielded, 10, 0.70f),
                new WaveSpawnEntry(BalloonTier.Moab, 3, 2.8f, 2.5f, 450f, 3, 120)),
            new WaveDefinition(26, false, 125,
                new WaveSpawnEntry(BalloonTier.Pink, 20, 0.24f),
                new WaveSpawnEntry(BalloonTier.Turbo, 8, 0.95f, 1.5f)),
            new WaveDefinition(27, false, 130,
                new WaveSpawnEntry(BalloonTier.Turbo, 12, 0.75f),
                new WaveSpawnEntry(BalloonTier.Shielded, 12, 0.68f, 1.0f)),
            new WaveDefinition(28, false, 140,
                new WaveSpawnEntry(BalloonTier.Turbo, 14, 0.65f),
                new WaveSpawnEntry(BalloonTier.Regrow, 16, 0.55f, 0.8f)),
            new WaveDefinition(29, false, 150,
                new WaveSpawnEntry(BalloonTier.Lead, 14, 0.52f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 16, 0.50f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Turbo, 14, 0.58f, 1.2f)),
            new WaveDefinition(30, true, 220,
                new WaveSpawnEntry(BalloonTier.Turbo, 13, 0.56f),
                new WaveSpawnEntry(BalloonTier.Shielded, 13, 0.56f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 1, 1.0f, 3.0f, 2800f, 3, 280)),

            // ================= ACT 4 (W31 - W40): Mixed Synergy Gauntlet =================
            new WaveDefinition(31, false, 160,
                new WaveSpawnEntry(BalloonTier.Shielded, 17, 0.50f),
                new WaveSpawnEntry(BalloonTier.Turbo, 17, 0.50f, 0.8f)),
            new WaveDefinition(32, false, 170,
                new WaveSpawnEntry(BalloonTier.Lead, 19, 0.44f),
                new WaveSpawnEntry(BalloonTier.Regrow, 19, 0.44f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 15, 0.50f, 1.1f)),
            new WaveDefinition(33, false, 180,
                new WaveSpawnEntry(BalloonTier.Turbo, 21, 0.42f),
                new WaveSpawnEntry(BalloonTier.Shielded, 17, 0.46f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Moab, 2, 3.6f, 2.4f, 620f, 3, 120)),
            new WaveDefinition(34, false, 190,
                new WaveSpawnEntry(BalloonTier.Ceramic, 23, 0.40f),
                new WaveSpawnEntry(BalloonTier.Turbo, 19, 0.44f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Regrow, 19, 0.44f, 0.9f)),
            new WaveDefinition(35, true, 260,
                new WaveSpawnEntry(BalloonTier.Shielded, 17, 0.44f),
                new WaveSpawnEntry(BalloonTier.Moab, 2, 2.9f, 2.0f, 720f, 3, 130),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 4.2f, 3.8f, 2700f, 3, 280)),
            new WaveDefinition(36, false, 200,
                new WaveSpawnEntry(BalloonTier.Turbo, 25, 0.36f),
                new WaveSpawnEntry(BalloonTier.Lead, 21, 0.38f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Shielded, 19, 0.40f, 0.9f)),
            new WaveDefinition(37, false, 215,
                new WaveSpawnEntry(BalloonTier.Regrow, 25, 0.36f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 25, 0.36f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Moab, 3, 3.0f, 2.1f, 800f, 4, 140)),
            new WaveDefinition(38, false, 230,
                new WaveSpawnEntry(BalloonTier.Turbo, 27, 0.32f),
                new WaveSpawnEntry(BalloonTier.Shielded, 23, 0.34f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 21, 0.38f, 0.9f)),
            new WaveDefinition(39, false, 245,
                new WaveSpawnEntry(BalloonTier.Lead, 23, 0.32f),
                new WaveSpawnEntry(BalloonTier.Regrow, 23, 0.32f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 27, 0.30f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 1, 1.0f, 2.8f, 3400f, 3, 300)),
            new WaveDefinition(40, true, 350,
                new WaveSpawnEntry(BalloonTier.Shielded, 20, 0.36f),
                new WaveSpawnEntry(BalloonTier.Turbo, 20, 0.36f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 3.2f, 8200f, 2, 500)),

            // ================= ACT 5 (W41 - W50): Endgame & OMEGA ZOMG =================
            new WaveDefinition(41, false, 260,
                new WaveSpawnEntry(BalloonTier.Turbo, 31, 0.28f),
                new WaveSpawnEntry(BalloonTier.Shielded, 25, 0.32f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Moab, 4, 2.4f, 1.9f, 880f, 4, 140)),
            new WaveDefinition(42, false, 275,
                new WaveSpawnEntry(BalloonTier.Lead, 27, 0.28f),
                new WaveSpawnEntry(BalloonTier.Regrow, 27, 0.28f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.8f, 2.4f, 3600f, 3, 300)),
            new WaveDefinition(43, false, 290,
                new WaveSpawnEntry(BalloonTier.Ceramic, 31, 0.26f),
                new WaveSpawnEntry(BalloonTier.Turbo, 30, 0.26f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Shielded, 27, 0.28f, 0.8f)),
            new WaveDefinition(44, false, 305,
                new WaveSpawnEntry(BalloonTier.Turbo, 33, 0.24f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 3.4f, 1.9f, 3800f, 3, 320)),
            new WaveDefinition(45, true, 440,
                new WaveSpawnEntry(BalloonTier.Turbo, 28, 0.26f),
                new WaveSpawnEntry(BalloonTier.Shielded, 25, 0.28f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 2.9f, 11800f, 2, 600)),
            new WaveDefinition(46, false, 330,
                new WaveSpawnEntry(BalloonTier.Lead, 31, 0.24f),
                new WaveSpawnEntry(BalloonTier.Regrow, 31, 0.24f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Shielded, 29, 0.26f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Moab, 5, 1.9f, 1.9f, 960f, 4, 150)),
            new WaveDefinition(47, false, 350,
                new WaveSpawnEntry(BalloonTier.Turbo, 37, 0.23f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 33, 0.24f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 3.0f, 2.1f, 4200f, 3, 340)),
            new WaveDefinition(48, false, 370,
                new WaveSpawnEntry(BalloonTier.Shielded, 34, 0.22f),
                new WaveSpawnEntry(BalloonTier.Turbo, 38, 0.20f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 2.7f, 11500f, 2, 550)),
            new WaveDefinition(49, false, 400,
                new WaveSpawnEntry(BalloonTier.Lead, 34, 0.22f),
                new WaveSpawnEntry(BalloonTier.Regrow, 34, 0.22f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Shielded, 32, 0.22f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Turbo, 40, 0.20f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 2.7f, 1.8f, 4500f, 3, 350)),
            new WaveDefinition(50, true, 700,
                new WaveSpawnEntry(BalloonTier.Shielded, 31, 0.22f),
                new WaveSpawnEntry(BalloonTier.Turbo, 36, 0.21f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 4.0f, 2.1f, 3950f, 3, 350),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 4.0f, 16800f, 2, 800)),

            // Act 6: Apex Challenge (Wave 51 - 60)
            new WaveDefinition(51, false, 650,
                new WaveSpawnEntry(BalloonTier.Lead, 23, 0.25f),
                new WaveSpawnEntry(BalloonTier.Regrow, 23, 0.24f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Shielded, 26, 0.23f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Turbo, 31, 0.21f, 1.1f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.6f, 2.2f, 3700f, 3, 500)),
            new WaveDefinition(52, false, 700,
                new WaveSpawnEntry(BalloonTier.Ceramic, 28, 0.21f),
                new WaveSpawnEntry(BalloonTier.Shielded, 30, 0.21f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 36, 0.19f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 3.2f, 2.0f, 3900f, 3, 500)),
            new WaveDefinition(53, false, 740,
                new WaveSpawnEntry(BalloonTier.Lead, 26, 0.22f),
                new WaveSpawnEntry(BalloonTier.Regrow, 28, 0.21f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Shielded, 32, 0.21f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Turbo, 38, 0.19f, 0.9f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 3.2f, 2.0f, 4050f, 3, 500)),
            new WaveDefinition(54, false, 780,
                new WaveSpawnEntry(BalloonTier.Shielded, 35, 0.20f),
                new WaveSpawnEntry(BalloonTier.Turbo, 40, 0.18f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 3.0f, 1.8f, 4200f, 3, 500)),
            new WaveDefinition(55, true, 1200,
                new WaveSpawnEntry(BalloonTier.Shielded, 34, 0.20f),
                new WaveSpawnEntry(BalloonTier.Turbo, 38, 0.18f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Zomg, 2, 5.2f, 2.8f, 16000f, 2, 1200)),
            new WaveDefinition(56, false, 840,
                new WaveSpawnEntry(BalloonTier.Lead, 28, 0.20f),
                new WaveSpawnEntry(BalloonTier.Shielded, 36, 0.19f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 44, 0.17f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 2.9f, 1.8f, 4300f, 3, 500)),
            new WaveDefinition(57, false, 880,
                new WaveSpawnEntry(BalloonTier.Regrow, 32, 0.19f),
                new WaveSpawnEntry(BalloonTier.Shielded, 38, 0.18f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 46, 0.17f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.2f, 1.8f, 4400f, 3, 500),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 3.6f, 18000f, 2, 1200)),
            new WaveDefinition(58, false, 920,
                new WaveSpawnEntry(BalloonTier.Lead, 32, 0.19f),
                new WaveSpawnEntry(BalloonTier.Shielded, 40, 0.18f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 48, 0.16f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 2.7f, 1.7f, 4500f, 3, 500)),
            new WaveDefinition(59, false, 980,
                new WaveSpawnEntry(BalloonTier.Regrow, 34, 0.18f),
                new WaveSpawnEntry(BalloonTier.Shielded, 42, 0.18f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 50, 0.16f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 2.9f, 1.6f, 4600f, 3, 500),
                new WaveSpawnEntry(BalloonTier.Zomg, 2, 4.8f, 3.0f, 19000f, 2, 1200)),
            new WaveDefinition(60, true, 2000,
                new WaveSpawnEntry(BalloonTier.Shielded, 42, 0.18f),
                new WaveSpawnEntry(BalloonTier.Turbo, 50, 0.16f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.4f, 1.6f, 4200f, 3, 500),
                new WaveSpawnEntry(BalloonTier.Zomg, 2, 4.8f, 2.8f, 20000f, 2, 1200),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 7.6f, 31000f, 3, 2000))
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
