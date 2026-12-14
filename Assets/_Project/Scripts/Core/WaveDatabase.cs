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
            float bossHp = BalloonLayerLogic.MoabDefaultHp,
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
    /// Built-in 20-wave campaign plus Endless Mode scaling for Wave 21+.
    /// </summary>
    public static class WaveDatabase
    {
        public const int TotalCampaignWaves = 20;

        private static readonly WaveDefinition[] CampaignWaves = new WaveDefinition[]
        {
            // W1 - W4: Onboarding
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

            // W5: Boss 1 (MOAB Mk.I)
            new WaveDefinition(5, true, 60,
                new WaveSpawnEntry(BalloonTier.Blue, 10, 0.55f),
                new WaveSpawnEntry(BalloonTier.Moab, 1, 1.0f, 2.5f, 90f, 2, 100)),

            // W6 - W9: Speed Rush
            new WaveDefinition(6, false, 40,
                new WaveSpawnEntry(BalloonTier.Green, 14, 0.50f),
                new WaveSpawnEntry(BalloonTier.Yellow, 8, 0.65f, 1.5f)),
            new WaveDefinition(7, false, 45,
                new WaveSpawnEntry(BalloonTier.Yellow, 16, 0.48f)),
            new WaveDefinition(8, false, 50,
                new WaveSpawnEntry(BalloonTier.Yellow, 12, 0.45f),
                new WaveSpawnEntry(BalloonTier.Pink, 10, 0.52f, 1.8f)),
            new WaveDefinition(9, false, 55,
                new WaveSpawnEntry(BalloonTier.Pink, 20, 0.40f)),

            // W10: Boss 2 (MOAB Mk.II)
            new WaveDefinition(10, true, 90,
                new WaveSpawnEntry(BalloonTier.Yellow, 12, 0.45f),
                new WaveSpawnEntry(BalloonTier.Pink, 10, 0.45f, 1.5f),
                new WaveSpawnEntry(BalloonTier.Moab, 1, 1.0f, 3.0f, 220f, 3, 150)),

            // W11 - W14: Armor Mix
            new WaveDefinition(11, false, 60,
                new WaveSpawnEntry(BalloonTier.Pink, 16, 0.40f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 3, 1.60f, 2.0f)),
            new WaveDefinition(12, false, 65,
                new WaveSpawnEntry(BalloonTier.Yellow, 14, 0.35f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 5, 1.35f, 1.5f)),
            new WaveDefinition(13, false, 70,
                new WaveSpawnEntry(BalloonTier.Pink, 22, 0.32f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 6, 1.15f, 1.5f)),
            new WaveDefinition(14, false, 75,
                new WaveSpawnEntry(BalloonTier.Ceramic, 10, 0.95f),
                new WaveSpawnEntry(BalloonTier.Pink, 16, 0.30f, 1.0f)),

            // W15: Boss 3 (MOAB Mk.III)
            new WaveDefinition(15, true, 120,
                new WaveSpawnEntry(BalloonTier.Ceramic, 6, 0.95f),
                new WaveSpawnEntry(BalloonTier.Moab, 1, 1.0f, 2.5f, 420f, 3, 200)),

            // W16 - W19: High-Density Rush
            new WaveDefinition(16, false, 85,
                new WaveSpawnEntry(BalloonTier.Pink, 28, 0.25f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 10, 0.80f, 1.0f)),
            new WaveDefinition(17, false, 95,
                new WaveSpawnEntry(BalloonTier.Ceramic, 14, 0.70f),
                new WaveSpawnEntry(BalloonTier.Pink, 24, 0.24f, 1.2f)),
            new WaveDefinition(18, false, 105,
                new WaveSpawnEntry(BalloonTier.Ceramic, 18, 0.60f),
                new WaveSpawnEntry(BalloonTier.Pink, 30, 0.22f, 0.8f)),
            new WaveDefinition(19, false, 115,
                new WaveSpawnEntry(BalloonTier.Pink, 36, 0.20f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 20, 0.55f, 0.5f)),

            // W20: Final Boss (MOAB Omega)
            new WaveDefinition(20, true, 200,
                new WaveSpawnEntry(BalloonTier.Pink, 25, 0.24f),
                new WaveSpawnEntry(BalloonTier.Ceramic, 12, 0.65f, 1.0f),
                new WaveSpawnEntry(BalloonTier.Moab, 1, 1.0f, 3.5f, 850f, 4, 250))
        };

        public static WaveDefinition GetWave(int waveNumber)
        {
            int w = Math.Max(1, waveNumber);
            if (w <= TotalCampaignWaves)
            {
                return CampaignWaves[w - 1];
            }

            // Endless Mode scaling (Wave 21+)
            int extra = w - TotalCampaignWaves;
            bool isBoss = (w % 5) == 0;
            int pinkCount = 24 + extra * 4;
            int ceramicCount = 10 + extra * 2;
            float interval = Math.Max(0.14f, 0.50f - extra * 0.015f);

            if (isBoss)
            {
                int bossCount = 1 + (extra / 10);
                float bossHp = 850f + extra * 180f;
                return new WaveDefinition(
                    w,
                    true,
                    150 + extra * 15,
                    new WaveSpawnEntry(BalloonTier.Pink, pinkCount, 0.20f),
                    new WaveSpawnEntry(BalloonTier.Ceramic, ceramicCount, interval, 1.0f),
                    new WaveSpawnEntry(BalloonTier.Moab, bossCount, 2.5f, 3.0f, bossHp, 4, 250));
            }

            return new WaveDefinition(
                w,
                false,
                100 + extra * 10,
                new WaveSpawnEntry(BalloonTier.Pink, pinkCount, 0.20f),
                new WaveSpawnEntry(BalloonTier.Ceramic, ceramicCount, interval, 0.8f));
        }
    }
}
