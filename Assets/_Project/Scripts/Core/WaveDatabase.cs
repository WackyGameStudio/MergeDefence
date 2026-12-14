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
                new WaveSpawnEntry(BalloonTier.Red, 14, 0.65f)),
            new WaveDefinition(2, false, 25,
                new WaveSpawnEntry(BalloonTier.Red, 12, 0.52f),
                new WaveSpawnEntry(BalloonTier.Blue, 10, 0.58f, 1.2f)),
            new WaveDefinition(3, false, 30,
                new WaveSpawnEntry(BalloonTier.Blue, 15, 0.48f),
                new WaveSpawnEntry(BalloonTier.Green, 8, 0.62f, 1.5f)),
            new WaveDefinition(4, false, 35,
                new WaveSpawnEntry(BalloonTier.Blue, 16, 0.42f),
                new WaveSpawnEntry(BalloonTier.Green, 16, 0.48f, 1.4f)),
            new WaveDefinition(5, true, 65,
                new WaveSpawnEntry(BalloonTier.Blue, 13, 0.48f),
                new WaveSpawnEntry(BalloonTier.Moab, 1, 1.0f, 2.2f, 105f, 2, 110)),
            new WaveDefinition(6, false, 45,
                new WaveSpawnEntry(BalloonTier.Green, 22, 0.36f),
                new WaveSpawnEntry(BalloonTier.Yellow, 12, 0.48f, 1.2f)),
            new WaveDefinition(7, false, 50,
                new WaveSpawnEntry(BalloonTier.Yellow, 25, 0.35f)),
            new WaveDefinition(8, false, 55,
                new WaveSpawnEntry(BalloonTier.Yellow, 19, 0.33f),
                new WaveSpawnEntry(BalloonTier.Pink, 16, 0.38f, 1.2f)),
            new WaveDefinition(9, false, 60,
                new WaveSpawnEntry(BalloonTier.Pink, 32, 0.28f)),
            new WaveDefinition(10, true, 100,
                new WaveSpawnEntry(BalloonTier.Yellow, 19, 0.30f),
                new WaveSpawnEntry(BalloonTier.Pink, 16, 0.30f, 1.0f),
                new WaveSpawnEntry(BalloonTier.Moab, 1, 1.0f, 2.6f, 300f, 3, 150)),

            // ================= ACT 2 (W11 - W20): Lead, Ceramic & Regrow =================
            new WaveDefinition(11, false, 70,
                new WaveSpawnEntry(BalloonTier.Pink, 22, 0.28f),
                new WaveSpawnEntry(BalloonTier.Lead, 8, 0.90f, 1.2f)),
            new WaveDefinition(12, false, 75,
                new WaveSpawnEntry(BalloonTier.Lead, 10, 0.75f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 7, 0.95f, 1.5f)),
            new WaveDefinition(13, false, 80,
                new WaveSpawnEntry(BalloonTier.Pink, 32, 0.23f),
                new WaveSpawnEntry(BalloonTier.Lead, 13, 0.65f, 1.0f)),
            new WaveDefinition(14, false, 85,
                new WaveSpawnEntry(BalloonTier.Ceramic, 11, 0.72f),
                new WaveSpawnEntry(BalloonTier.Pink, 28, 0.22f, 0.8f)),
            new WaveDefinition(15, true, 130,
                new WaveSpawnEntry(BalloonTier.Lead, 13, 0.62f),
                new WaveSpawnEntry(BalloonTier.Moab, 2, 3.0f, 2.2f, 300f, 3, 160)),
            new WaveDefinition(16, false, 95,
                new WaveSpawnEntry(BalloonTier.Pink, 26, 0.22f),
                new WaveSpawnEntry(BalloonTier.Regrow, 13, 0.68f, 1.0f)),
            new WaveDefinition(17, false, 100,
                new WaveSpawnEntry(BalloonTier.Regrow, 19, 0.56f),
                new WaveSpawnEntry(BalloonTier.Lead, 13, 0.60f, 0.8f)),
            new WaveDefinition(18, false, 110,
                new WaveSpawnEntry(BalloonTier.Ceramic, 16, 0.54f),
                new WaveSpawnEntry(BalloonTier.Regrow, 19, 0.50f, 0.8f)),
            new WaveDefinition(19, false, 120,
                new WaveSpawnEntry(BalloonTier.Pink, 42, 0.17f),
                new WaveSpawnEntry(BalloonTier.Lead, 16, 0.46f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 16, 0.46f, 1.0f)),
            new WaveDefinition(20, true, 220,
                new WaveSpawnEntry(BalloonTier.Regrow, 16, 0.50f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 13, 0.54f, 0.8f),
                new WaveSpawnEntry(BalloonTier.Bfb, 1, 1.0f, 2.8f, 1150f, 2, 350)),

            // ================= ACT 3 (W21 - W30): Shielded & Turbo =================
            new WaveDefinition(21, false, 130,
                new WaveSpawnEntry(BalloonTier.Pink, 38, 0.17f),
                new WaveSpawnEntry(BalloonTier.Shielded, 12, 0.75f, 1.2f)),
            new WaveDefinition(22, false, 140,
                new WaveSpawnEntry(BalloonTier.Shielded, 19, 0.58f),
                new WaveSpawnEntry(BalloonTier.Lead, 18, 0.48f, 0.8f)),
            new WaveDefinition(23, false, 150,
                new WaveSpawnEntry(BalloonTier.Regrow, 25, 0.42f),
                new WaveSpawnEntry(BalloonTier.Shielded, 19, 0.52f, 0.8f)),
            new WaveDefinition(24, false, 160,
                new WaveSpawnEntry(BalloonTier.Ceramic, 25, 0.38f),
                new WaveSpawnEntry(BalloonTier.Shielded, 22, 0.46f, 0.6f)),
            new WaveDefinition(25, true, 170,
                new WaveSpawnEntry(BalloonTier.Shielded, 19, 0.45f),
                new WaveSpawnEntry(BalloonTier.Moab, 3, 2.4f, 2.2f, 520f, 3, 120)),
            new WaveDefinition(26, false, 125,
                new WaveSpawnEntry(BalloonTier.Pink, 36, 0.16f),
                new WaveSpawnEntry(BalloonTier.Turbo, 16, 0.60f, 1.0f)),
            new WaveDefinition(27, false, 130,
                new WaveSpawnEntry(BalloonTier.Turbo, 22, 0.48f),
                new WaveSpawnEntry(BalloonTier.Shielded, 22, 0.44f, 0.7f)),
            new WaveDefinition(28, false, 140,
                new WaveSpawnEntry(BalloonTier.Turbo, 26, 0.42f),
                new WaveSpawnEntry(BalloonTier.Regrow, 28, 0.36f, 0.6f)),
            new WaveDefinition(29, false, 150,
                new WaveSpawnEntry(BalloonTier.Lead, 25, 0.36f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 28, 0.34f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Turbo, 26, 0.38f, 0.8f)),
            new WaveDefinition(30, true, 220,
                new WaveSpawnEntry(BalloonTier.Turbo, 24, 0.36f),
                new WaveSpawnEntry(BalloonTier.Shielded, 24, 0.36f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Bfb, 1, 1.0f, 2.5f, 2650f, 3, 280)),

            // ================= ACT 4 (W31 - W40): Mixed Synergy Gauntlet =================
            new WaveDefinition(31, false, 160,
                new WaveSpawnEntry(BalloonTier.Shielded, 31, 0.32f),
                new WaveSpawnEntry(BalloonTier.Turbo, 31, 0.32f, 0.5f)),
            new WaveDefinition(32, false, 170,
                new WaveSpawnEntry(BalloonTier.Lead, 34, 0.29f),
                new WaveSpawnEntry(BalloonTier.Regrow, 34, 0.29f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 28, 0.33f, 0.8f)),
            new WaveDefinition(33, false, 180,
                new WaveSpawnEntry(BalloonTier.Turbo, 38, 0.27f),
                new WaveSpawnEntry(BalloonTier.Shielded, 31, 0.30f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Moab, 2, 2.8f, 1.9f, 680f, 3, 120)),
            new WaveDefinition(34, false, 190,
                new WaveSpawnEntry(BalloonTier.Ceramic, 40, 0.26f),
                new WaveSpawnEntry(BalloonTier.Turbo, 34, 0.29f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Regrow, 34, 0.29f, 0.7f)),
            new WaveDefinition(35, true, 260,
                new WaveSpawnEntry(BalloonTier.Shielded, 31, 0.29f),
                new WaveSpawnEntry(BalloonTier.Moab, 2, 2.4f, 1.8f, 780f, 3, 130),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.5f, 3.0f, 2750f, 3, 280)),
            new WaveDefinition(36, false, 200,
                new WaveSpawnEntry(BalloonTier.Turbo, 44, 0.24f),
                new WaveSpawnEntry(BalloonTier.Lead, 38, 0.25f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Shielded, 34, 0.26f, 0.6f)),
            new WaveDefinition(37, false, 215,
                new WaveSpawnEntry(BalloonTier.Regrow, 44, 0.24f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 44, 0.24f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Moab, 3, 2.5f, 1.7f, 840f, 4, 140)),
            new WaveDefinition(38, false, 230,
                new WaveSpawnEntry(BalloonTier.Turbo, 48, 0.21f),
                new WaveSpawnEntry(BalloonTier.Shielded, 40, 0.22f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 38, 0.25f, 0.6f)),
            new WaveDefinition(39, false, 245,
                new WaveSpawnEntry(BalloonTier.Lead, 40, 0.21f),
                new WaveSpawnEntry(BalloonTier.Regrow, 40, 0.21f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Turbo, 48, 0.19f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Bfb, 1, 1.0f, 2.3f, 3200f, 3, 300)),
            new WaveDefinition(40, true, 350,
                new WaveSpawnEntry(BalloonTier.Shielded, 34, 0.24f),
                new WaveSpawnEntry(BalloonTier.Turbo, 34, 0.24f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 2.8f, 6000f, 2, 500)),

            // ================= ACT 5 (W41 - W50): Endgame & OMEGA ZOMG =================
            new WaveDefinition(41, false, 260,
                new WaveSpawnEntry(BalloonTier.Turbo, 52, 0.19f),
                new WaveSpawnEntry(BalloonTier.Shielded, 42, 0.22f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Moab, 4, 2.1f, 1.6f, 960f, 4, 140)),
            new WaveDefinition(42, false, 275,
                new WaveSpawnEntry(BalloonTier.Lead, 46, 0.19f),
                new WaveSpawnEntry(BalloonTier.Regrow, 46, 0.19f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.1f, 2.0f, 3800f, 3, 300)),
            new WaveDefinition(43, false, 290,
                new WaveSpawnEntry(BalloonTier.Ceramic, 52, 0.18f),
                new WaveSpawnEntry(BalloonTier.Turbo, 50, 0.18f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Shielded, 46, 0.19f, 0.6f)),
            new WaveDefinition(44, false, 305,
                new WaveSpawnEntry(BalloonTier.Turbo, 54, 0.17f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 2.8f, 1.6f, 4200f, 3, 320)),
            new WaveDefinition(45, true, 440,
                new WaveSpawnEntry(BalloonTier.Turbo, 48, 0.18f),
                new WaveSpawnEntry(BalloonTier.Shielded, 42, 0.19f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 2.4f, 13200f, 2, 600)),
            new WaveDefinition(46, false, 330,
                new WaveSpawnEntry(BalloonTier.Lead, 52, 0.17f),
                new WaveSpawnEntry(BalloonTier.Regrow, 52, 0.17f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Shielded, 48, 0.18f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Moab, 5, 1.7f, 1.6f, 1050f, 4, 150)),
            new WaveDefinition(47, false, 350,
                new WaveSpawnEntry(BalloonTier.Turbo, 62, 0.15f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 54, 0.16f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 2.5f, 1.8f, 4400f, 3, 340)),
            new WaveDefinition(48, false, 370,
                new WaveSpawnEntry(BalloonTier.Shielded, 56, 0.15f),
                new WaveSpawnEntry(BalloonTier.Turbo, 62, 0.14f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 2.3f, 13800f, 2, 550)),
            new WaveDefinition(49, false, 400,
                new WaveSpawnEntry(BalloonTier.Lead, 56, 0.15f),
                new WaveSpawnEntry(BalloonTier.Regrow, 56, 0.15f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Shielded, 54, 0.15f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Turbo, 66, 0.14f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 2.3f, 1.5f, 4600f, 3, 350)),
            new WaveDefinition(50, true, 700,
                new WaveSpawnEntry(BalloonTier.Shielded, 52, 0.15f),
                new WaveSpawnEntry(BalloonTier.Turbo, 60, 0.14f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.2f, 1.8f, 4500f, 3, 350),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 3.2f, 19200f, 2, 800)),

            // Act 6: Apex Challenge (Wave 51 - 60)
            new WaveDefinition(51, false, 650,
                new WaveSpawnEntry(BalloonTier.Lead, 38, 0.17f),
                new WaveSpawnEntry(BalloonTier.Regrow, 38, 0.16f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Shielded, 44, 0.15f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Turbo, 52, 0.14f, 0.7f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 3.0f, 1.8f, 5000f, 3, 500)),
            new WaveDefinition(52, false, 700,
                new WaveSpawnEntry(BalloonTier.Ceramic, 46, 0.15f),
                new WaveSpawnEntry(BalloonTier.Shielded, 50, 0.15f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Turbo, 58, 0.13f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 2.7f, 1.6f, 5200f, 3, 500)),
            new WaveDefinition(53, false, 740,
                new WaveSpawnEntry(BalloonTier.Lead, 44, 0.15f),
                new WaveSpawnEntry(BalloonTier.Regrow, 46, 0.15f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Shielded, 52, 0.14f, 0.5f),
                new WaveSpawnEntry(BalloonTier.Turbo, 62, 0.13f, 0.6f),
                new WaveSpawnEntry(BalloonTier.Bfb, 3, 2.7f, 1.6f, 5500f, 3, 500)),
            new WaveDefinition(54, false, 780,
                new WaveSpawnEntry(BalloonTier.Shielded, 58, 0.14f),
                new WaveSpawnEntry(BalloonTier.Turbo, 66, 0.12f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 2.5f, 1.5f, 5700f, 3, 500)),
            new WaveDefinition(55, true, 1200,
                new WaveSpawnEntry(BalloonTier.Shielded, 56, 0.14f),
                new WaveSpawnEntry(BalloonTier.Turbo, 62, 0.12f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Zomg, 2, 4.2f, 2.2f, 19500f, 2, 1200)),
            new WaveDefinition(56, false, 840,
                new WaveSpawnEntry(BalloonTier.Lead, 46, 0.14f),
                new WaveSpawnEntry(BalloonTier.Shielded, 60, 0.13f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Turbo, 72, 0.11f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 2.4f, 1.4f, 5900f, 3, 500)),
            new WaveDefinition(57, false, 880,
                new WaveSpawnEntry(BalloonTier.Regrow, 52, 0.13f),
                new WaveSpawnEntry(BalloonTier.Shielded, 62, 0.13f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Turbo, 76, 0.11f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 2.7f, 1.4f, 6100f, 3, 500),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 2.8f, 21500f, 2, 1200)),
            new WaveDefinition(58, false, 920,
                new WaveSpawnEntry(BalloonTier.Lead, 52, 0.13f),
                new WaveSpawnEntry(BalloonTier.Shielded, 66, 0.12f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Turbo, 78, 0.11f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4, 2.3f, 1.4f, 6400f, 3, 500)),
            new WaveDefinition(59, false, 980,
                new WaveSpawnEntry(BalloonTier.Regrow, 56, 0.13f),
                new WaveSpawnEntry(BalloonTier.Shielded, 68, 0.12f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Turbo, 82, 0.11f, 0.4f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 2.5f, 1.3f, 6600f, 3, 500),
                new WaveSpawnEntry(BalloonTier.Zomg, 2, 4.0f, 2.4f, 23000f, 2, 1200)),
            new WaveDefinition(60, true, 2000,
                new WaveSpawnEntry(BalloonTier.Shielded, 68, 0.12f),
                new WaveSpawnEntry(BalloonTier.Turbo, 84, 0.11f, 0.3f),
                new WaveSpawnEntry(BalloonTier.Bfb, 2, 2.8f, 1.3f, 5800f, 3, 500),
                new WaveSpawnEntry(BalloonTier.Zomg, 2, 4.0f, 2.2f, 23500f, 2, 1200),
                new WaveSpawnEntry(BalloonTier.Zomg, 1, 1.0f, 6.2f, 37000f, 3, 2000))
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
            int turboCount = 72 + extra * 8;
            int shieldedCount = 62 + extra * 6;
            float interval = Math.Max(0.09f, 0.13f - extra * 0.004f);

            if (isBoss)
            {
                int zomgCount = 2 + (extra / 5);
                float zomgHp = 48000f + extra * 5000f;
                return new WaveDefinition(
                    w,
                    true,
                    1200 + extra * 60,
                    new WaveSpawnEntry(BalloonTier.Shielded, shieldedCount, interval),
                    new WaveSpawnEntry(BalloonTier.Turbo, turboCount, interval, 0.4f),
                    new WaveSpawnEntry(BalloonTier.Zomg, zomgCount, 3.6f, 2.2f, zomgHp, 2, 1200));
            }

            return new WaveDefinition(
                w,
                false,
                850 + extra * 40,
                new WaveSpawnEntry(BalloonTier.Shielded, shieldedCount, interval),
                new WaveSpawnEntry(BalloonTier.Turbo, turboCount, interval, 0.3f),
                new WaveSpawnEntry(BalloonTier.Bfb, 4 + (extra / 3), 2.3f, 1.5f, 9200f + extra * 650f, 3, 500));
        }
    }
}
