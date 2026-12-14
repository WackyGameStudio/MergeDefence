using System;
using System.Collections.Generic;

namespace MergeDefence.Core
{
    public readonly struct AutoMergePairCandidate
    {
        public readonly int FromSlot;
        public readonly int ToSlot;
        public readonly TowerType Type;
        public readonly int Pip;

        public AutoMergePairCandidate(int fromSlot, int toSlot, TowerType type, int pip)
        {
            FromSlot = fromSlot;
            ToSlot = toSlot;
            Type = type;
            Pip = pip;
        }
    }

    public readonly struct AutoMergeRecord
    {
        public readonly int FromSlot;
        public readonly int ToSlot;
        public readonly TowerUnit ResultTower;

        public AutoMergeRecord(int fromSlot, int toSlot, TowerUnit resultTower)
        {
            FromSlot = fromSlot;
            ToSlot = toSlot;
            ResultTower = resultTower;
        }
    }

    /// <summary>
    /// Manages the 66 grid tower slots, dynamic Prime slots, random 1-pip summon, merge, Joker copy, relocation, and Prime-slot shuffle.
    /// </summary>
    public sealed class BoardState
    {
        public const int SlotCount = 66;
        public const int InitialPrimeSlotCount = 1;
        public const int MaxPip = 7;
        private const int TowerTypeCount = 5;

        private readonly TowerUnit[] _slots;
        private readonly bool[] _primeSlots;
        private readonly Random _rng;
        private readonly List<AutoMergePairCandidate> _singleBatchScratch = new List<AutoMergePairCandidate>(1);
        private int _nextTowerId = 1;

        public int PrimeSlotCount { get; private set; }

        public BoardState(Random rng = null)
        {
            _slots = new TowerUnit[SlotCount];
            _primeSlots = new bool[SlotCount];
            _rng = rng ?? new Random();
            InitializePrimeSlots(InitialPrimeSlotCount);
        }

        public TowerUnit[] Slots => _slots;

        public bool IsPrimeSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < SlotCount && _primeSlots[slotIndex];
        }

        public void ClearPrimeSlotsForTest()
        {
            Array.Clear(_primeSlots, 0, SlotCount);
            PrimeSlotCount = 0;
        }

        public void SetPrimeSlotForTest(int slotIndex, bool isPrime)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount) return;
            if (_primeSlots[slotIndex] == isPrime) return;
            _primeSlots[slotIndex] = isPrime;
            PrimeSlotCount += isPrime ? 1 : -1;
        }

        public bool TryAddRandomPrimeSlot(out int addedSlotIndex)
        {
            addedSlotIndex = -1;
            var candidates = new List<int>(SlotCount);
            for (int i = 0; i < SlotCount; i++)
            {
                if (!_primeSlots[i])
                {
                    candidates.Add(i);
                }
            }

            if (candidates.Count == 0)
            {
                return false;
            }

            addedSlotIndex = candidates[_rng.Next(candidates.Count)];
            _primeSlots[addedSlotIndex] = true;
            PrimeSlotCount++;
            return true;
        }

        private void InitializePrimeSlots(int count)
        {
            Array.Clear(_primeSlots, 0, SlotCount);
            PrimeSlotCount = 0;
            int target = Math.Min(Math.Max(0, count), SlotCount);
            for (int i = 0; i < target; i++)
            {
                TryAddRandomPrimeSlot(out _);
            }
        }

        public TowerUnit GetSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount)
            {
                return null;
            }
            return _slots[slotIndex];
        }

        public int OccupiedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i] != null)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public bool HasEmptySlot => OccupiedCount < SlotCount;

        public void SetSlotForTest(int slotIndex, TowerType type, int pip, TargetingMode targeting = TargetingMode.First)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }
            if (pip < 1 || pip > MaxPip)
            {
                throw new ArgumentOutOfRangeException(nameof(pip));
            }
            _slots[slotIndex] = new TowerUnit(_nextTowerId++, type, pip, targeting);
        }

        public void ClearSlotForTest(int slotIndex)
        {
            if (slotIndex >= 0 && slotIndex < SlotCount)
            {
                _slots[slotIndex] = null;
            }
        }

        public bool TrySummonRandom(EconomyState economy, out int slotIndex, out TowerUnit spawned)
        {
            slotIndex = -1;
            spawned = null;
            if (economy == null)
            {
                return false;
            }

            var emptyIndices = new List<int>(SlotCount);
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null)
                {
                    emptyIndices.Add(i);
                }
            }

            if (emptyIndices.Count == 0)
            {
                return false;
            }

            int cost = economy.GetSummonCost();
            if (!economy.TrySpendSp(cost))
            {
                return false;
            }

            economy.RecordSummon();
            slotIndex = emptyIndices[_rng.Next(emptyIndices.Count)];
            var type = (TowerType)_rng.Next(TowerTypeCount);
            spawned = new TowerUnit(_nextTowerId++, type, 1);
            _slots[slotIndex] = spawned;
            return true;
        }

        public DragEvaluation EvaluateDrag(int fromSlot, int toSlot, GamePhase phase, EconomyState economy)
        {
            if (fromSlot < 0 || fromSlot >= SlotCount || toSlot < 0 || toSlot >= SlotCount || fromSlot == toSlot)
            {
                return new DragEvaluation(DragActionType.None, 0, false, false);
            }

            if (phase != GamePhase.Combat && phase != GamePhase.Prep)
            {
                return new DragEvaluation(DragActionType.None, 0, false, false);
            }

            TowerUnit source = _slots[fromSlot];
            if (source == null)
            {
                return new DragEvaluation(DragActionType.None, 0, false, false);
            }

            TowerUnit dest = _slots[toSlot];

            if (dest != null)
            {
                // Joker Copy: Joker(N) dragged onto any non-Joker(N) (Pip 1..7)
                if (source.Type == TowerType.Joker && dest.Type != TowerType.Joker && source.Pip == dest.Pip)
                {
                    return new DragEvaluation(DragActionType.JokerCopy, 0, true, true);
                }

                // Standard Merge: same type (including Joker+Joker) and same Pip < 7
                if (source.Type == dest.Type && source.Pip == dest.Pip && source.Pip < MaxPip)
                {
                    return new DragEvaluation(DragActionType.StandardMerge, 0, true, true);
                }
            }

            // Relocation is strictly restricted to Prep Phase
            if (phase != GamePhase.Prep)
            {
                return new DragEvaluation(DragActionType.None, 0, false, false);
            }

            bool canRelocate = economy == null || economy.CanRelocate;
            DragActionType relocAction = dest == null ? DragActionType.RelocateMove : DragActionType.RelocateSwap;
            return new DragEvaluation(relocAction, 0, canRelocate, canRelocate);
        }

        public bool TryExecuteDrag(
            int fromSlot,
            int toSlot,
            GamePhase phase,
            EconomyState economy,
            out DragActionType performed,
            out TowerUnit affectedTower)
        {
            performed = DragActionType.None;
            affectedTower = null;

            DragEvaluation eval = EvaluateDrag(fromSlot, toSlot, phase, economy);
            if (!eval.IsAllowed || !eval.CanAfford)
            {
                return false;
            }

            TowerUnit source = _slots[fromSlot];
            TowerUnit dest = _slots[toSlot];

            switch (eval.Action)
            {
                case DragActionType.StandardMerge:
                    _slots[fromSlot] = null;
                    var mergedType = (TowerType)_rng.Next(TowerTypeCount);
                    var merged = new TowerUnit(_nextTowerId++, mergedType, source.Pip + 1, dest.Targeting);
                    _slots[toSlot] = merged;
                    performed = DragActionType.StandardMerge;
                    affectedTower = merged;
                    return true;

                case DragActionType.JokerCopy:
                    source.Type = dest.Type;
                    performed = DragActionType.JokerCopy;
                    affectedTower = source;
                    return true;

                case DragActionType.RelocateMove:
                    if (economy != null && !economy.TryConsumeRelocate())
                    {
                        return false;
                    }
                    _slots[toSlot] = source;
                    _slots[fromSlot] = null;
                    performed = DragActionType.RelocateMove;
                    affectedTower = source;
                    return true;

                case DragActionType.RelocateSwap:
                    if (economy != null && !economy.TryConsumeRelocate())
                    {
                        return false;
                    }
                    _slots[toSlot] = source;
                    _slots[fromSlot] = dest;
                    performed = DragActionType.RelocateSwap;
                    affectedTower = source;
                    return true;

                default:
                    return false;
            }
        }

        public bool TryShufflePrimeSlots(GamePhase phase, EconomyState economy)
        {
            if (phase != GamePhase.Prep || economy == null || PrimeSlotCount < 1 || PrimeSlotCount >= SlotCount)
            {
                return false;
            }

            if (!economy.TryConsumeShuffle())
            {
                return false;
            }

            int targetCount = PrimeSlotCount;
            var indices = new int[SlotCount];
            for (int attempt = 0; attempt < 8; attempt++)
            {
                for (int i = 0; i < SlotCount; i++)
                {
                    indices[i] = i;
                }

                // Fisher-Yates shuffle across all slot indices
                for (int i = SlotCount - 1; i > 0; i--)
                {
                    int j = _rng.Next(i + 1);
                    int tmp = indices[i];
                    indices[i] = indices[j];
                    indices[j] = tmp;
                }

                bool changed = false;
                for (int k = 0; k < targetCount; k++)
                {
                    if (!_primeSlots[indices[k]])
                    {
                        changed = true;
                        break;
                    }
                }

                if (changed || attempt == 7)
                {
                    Array.Clear(_primeSlots, 0, SlotCount);
                    for (int k = 0; k < targetCount; k++)
                    {
                        _primeSlots[indices[k]] = true;
                    }
                    PrimeSlotCount = targetCount;
                    return true;
                }
            }

            return true;
        }

        public int CountAutoMergePairs(int maxSourcePip = 2)
        {
            if (maxSourcePip < 1) return 0;

            int capped = Math.Min(maxSourcePip, MaxPip - 1);
            int totalPairs = 0;
            int[] counts = new int[TowerTypeCount];

            for (int pip = 1; pip <= capped; pip++)
            {
                Array.Clear(counts, 0, TowerTypeCount);
                for (int i = 0; i < SlotCount; i++)
                {
                    TowerUnit u = _slots[i];
                    if (u != null && u.Pip == pip)
                    {
                        int t = (int)u.Type;
                        if (t >= 0 && t < TowerTypeCount)
                        {
                            counts[t]++;
                        }
                    }
                }

                for (int t = 0; t < TowerTypeCount; t++)
                {
                    totalPairs += counts[t] / 2;
                }
            }

            return totalPairs;
        }

        public int FindAutoMergeBatchBelowPip(int maxResultPip, GamePhase phase, int maxPairs, List<AutoMergePairCandidate> batch)
        {
            if (batch == null) return 0;
            batch.Clear();
            if (maxPairs < 1 || (phase != GamePhase.Prep && phase != GamePhase.Combat)) return 0;

            int maxSourcePip = Math.Min(maxResultPip - 1, MaxPip - 1);
            if (maxSourcePip < 1) return 0;

            bool[] used = new bool[SlotCount];
            var candidates = new List<int>(16);

            for (int pip = 1; pip <= maxSourcePip && batch.Count < maxPairs; pip++)
            {
                for (int t = 0; t < TowerTypeCount && batch.Count < maxPairs; t++)
                {
                    var type = (TowerType)t;
                    candidates.Clear();

                    for (int i = 0; i < SlotCount; i++)
                    {
                        if (used[i]) continue;
                        TowerUnit u = _slots[i];
                        if (u != null && u.Type == type && u.Pip == pip)
                        {
                            candidates.Add(i);
                        }
                    }

                    if (candidates.Count < 2) continue;

                    for (int aIdx = 0; aIdx < candidates.Count && batch.Count < maxPairs; aIdx++)
                    {
                        int slotA = candidates[aIdx];
                        if (used[slotA]) continue;

                        GridCoord coordA = GridMapDefinition.GetSlotCoord(slotA);
                        int bestPartner = -1;
                        int bestDistSq = int.MaxValue;

                        for (int bIdx = aIdx + 1; bIdx < candidates.Count; bIdx++)
                        {
                            int slotB = candidates[bIdx];
                            if (used[slotB]) continue;

                            GridCoord coordB = GridMapDefinition.GetSlotCoord(slotB);
                            int dx = coordA.X - coordB.X;
                            int dy = coordA.Y - coordB.Y;
                            int distSq = dx * dx + dy * dy;
                            if (distSq < bestDistSq)
                            {
                                bestDistSq = distSq;
                                bestPartner = slotB;
                            }
                        }

                        if (bestPartner < 0) continue;

                        int destSlot = IsPrimeSlot(slotA) && !IsPrimeSlot(bestPartner) ? slotA : bestPartner;
                        int srcSlot = destSlot == slotA ? bestPartner : slotA;

                        used[srcSlot] = true;
                        used[destSlot] = true;
                        batch.Add(new AutoMergePairCandidate(srcSlot, destSlot, type, pip));
                    }
                }
            }

            return batch.Count;
        }

        public bool TryExecuteAutoMergePair(int fromSlot, int toSlot, int maxResultPip, GamePhase phase, out AutoMergeRecord record)
        {
            record = default;
            if (phase != GamePhase.Prep && phase != GamePhase.Combat) return false;
            if (fromSlot < 0 || fromSlot >= SlotCount || toSlot < 0 || toSlot >= SlotCount || fromSlot == toSlot) return false;

            TowerUnit src = _slots[fromSlot];
            TowerUnit dest = _slots[toSlot];
            if (src == null || dest == null) return false;
            if (src.Type != dest.Type || src.Pip != dest.Pip) return false;
            if (src.Pip >= maxResultPip || src.Pip >= MaxPip) return false;

            var resultType = (TowerType)_rng.Next(TowerTypeCount);
            var merged = new TowerUnit(_nextTowerId++, resultType, src.Pip + 1)
            {
                Targeting = dest.Targeting
            };
            _slots[toSlot] = merged;
            _slots[fromSlot] = null;

            record = new AutoMergeRecord(fromSlot, toSlot, merged);
            return true;
        }

        public bool TryAutoMergeOnePairBelowPip(int maxResultPip, GamePhase phase, out AutoMergeRecord record)
        {
            record = default;
            if (FindAutoMergeBatchBelowPip(maxResultPip, phase, 1, _singleBatchScratch) == 0)
            {
                return false;
            }
            AutoMergePairCandidate pair = _singleBatchScratch[0];
            return TryExecuteAutoMergePair(pair.FromSlot, pair.ToSlot, maxResultPip, phase, out record);
        }

        public int AutoMergeBelowPip(int maxResultPip, GamePhase phase, List<AutoMergeRecord> results = null)
        {
            results?.Clear();
            int totalMerges = 0;
            while (TryAutoMergeOnePairBelowPip(maxResultPip, phase, out AutoMergeRecord rec))
            {
                results?.Add(rec);
                totalMerges++;
            }
            return totalMerges;
        }
    }
}
