using System;

namespace MergeDefence.Core
{
    /// <summary>
    /// Tracks SP, Lives, Summon count, Power-Up levels, and Prep-phase relocation/shuffle costs.
    /// </summary>
    public sealed class EconomyState
    {
        public const int StartingSp = 100;
        public const int StartingLives = 20;
        public const int BaseSummonCost = 10;
        public const int SummonCostStep = 10;
        public const int MaxPowerUpLevel = 5;
        public const int RelocateBaseCost = 20;
        public const int RelocateCostStep = 20;
        public const int ShuffleBaseCost = 15;
        public const int ShuffleCostStep = 10;

        private static readonly int[] PowerUpCosts = new int[] { 100, 200, 400, 700 };

        private readonly int[] _powerUpLevels;

        public int Sp { get; private set; }
        public int Lives { get; private set; }
        public int TotalSummons { get; private set; }
        public int FreeRelocatesRemaining { get; private set; }
        public int PaidRelocatesThisPrep { get; private set; }
        public int ShufflesThisPrep { get; private set; }

        public EconomyState(int startingSp = StartingSp, int startingLives = StartingLives)
        {
            Sp = Math.Max(0, startingSp);
            Lives = Math.Max(0, startingLives);
            TotalSummons = 0;
            FreeRelocatesRemaining = 1;
            PaidRelocatesThisPrep = 0;
            ShufflesThisPrep = 0;

            _powerUpLevels = new int[5];
            for (int i = 0; i < _powerUpLevels.Length; i++)
            {
                _powerUpLevels[i] = 1;
            }
        }

        public int GetSummonCost()
        {
            return BaseSummonCost + TotalSummons * SummonCostStep;
        }

        internal void RecordSummon()
        {
            TotalSummons++;
        }

        public bool TrySpendSp(int amount)
        {
            if (amount < 0 || Sp < amount)
            {
                return false;
            }
            Sp -= amount;
            return true;
        }

        public void AddSp(int amount)
        {
            if (amount > 0)
            {
                Sp += amount;
            }
        }

        public int GetPowerUpLevel(TowerType type)
        {
            return _powerUpLevels[(int)type];
        }

        public int GetPowerUpCost(TowerType type)
        {
            int level = GetPowerUpLevel(type);
            if (level >= MaxPowerUpLevel)
            {
                return -1;
            }
            return PowerUpCosts[level - 1];
        }

        public bool TryPowerUp(TowerType type)
        {
            int cost = GetPowerUpCost(type);
            if (cost < 0 || !TrySpendSp(cost))
            {
                return false;
            }
            _powerUpLevels[(int)type]++;
            return true;
        }

        public int GetNextRelocateCost()
        {
            if (FreeRelocatesRemaining > 0)
            {
                return 0;
            }
            return RelocateBaseCost + PaidRelocatesThisPrep * RelocateCostStep;
        }

        public bool TryConsumeRelocate()
        {
            if (FreeRelocatesRemaining > 0)
            {
                FreeRelocatesRemaining--;
                return true;
            }

            int cost = GetNextRelocateCost();
            if (!TrySpendSp(cost))
            {
                return false;
            }
            PaidRelocatesThisPrep++;
            return true;
        }

        public int GetNextShuffleCost()
        {
            return ShuffleBaseCost + ShufflesThisPrep * ShuffleCostStep;
        }

        public bool TryConsumeShuffle()
        {
            int cost = GetNextShuffleCost();
            if (!TrySpendSp(cost))
            {
                return false;
            }
            ShufflesThisPrep++;
            return true;
        }

        public void ResetPrepPhaseCounters()
        {
            FreeRelocatesRemaining = 1;
            PaidRelocatesThisPrep = 0;
            ShufflesThisPrep = 0;
        }

        public void ApplyLifeDamage(int damage)
        {
            if (damage <= 0)
            {
                return;
            }
            Lives = Math.Max(0, Lives - damage);
        }
    }
}
