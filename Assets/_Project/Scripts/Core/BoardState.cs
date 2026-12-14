using System;
using System.Collections.Generic;

namespace MergeDefence.Core
{
    /// <summary>
    /// Manages the 66 grid tower slots, random 1-pip summon, merge, Joker copy, relocation, and shuffle.
    /// </summary>
    public sealed class BoardState
    {
        public const int SlotCount = 66;
        public const int MaxPip = 7;
        private const int TowerTypeCount = 5;

        private readonly TowerUnit[] _slots;
        private readonly Random _rng;
        private int _nextTowerId = 1;

        public BoardState(Random rng = null)
        {
            _slots = new TowerUnit[SlotCount];
            _rng = rng ?? new Random();
        }

        public TowerUnit[] Slots => _slots;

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

            int relocateCost = economy != null ? economy.GetNextRelocateCost() : 0;
            bool canAfford = economy == null || economy.Sp >= relocateCost;
            DragActionType relocAction = dest == null ? DragActionType.RelocateMove : DragActionType.RelocateSwap;
            return new DragEvaluation(relocAction, relocateCost, canAfford, canAfford);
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

        public bool TryShuffleBoard(GamePhase phase, EconomyState economy)
        {
            if (phase != GamePhase.Prep || economy == null || OccupiedCount < 2)
            {
                return false;
            }

            if (!economy.TryConsumeShuffle())
            {
                return false;
            }

            var originalIds = new int[SlotCount];
            var units = new List<TowerUnit>(OccupiedCount);
            for (int i = 0; i < SlotCount; i++)
            {
                if (_slots[i] != null)
                {
                    originalIds[i] = _slots[i].Id;
                    units.Add(_slots[i]);
                }
            }

            var indices = new int[SlotCount];
            for (int attempt = 0; attempt < 8; attempt++)
            {
                for (int i = 0; i < SlotCount; i++)
                {
                    indices[i] = i;
                }

                // Fisher-Yates shuffle
                for (int i = SlotCount - 1; i > 0; i--)
                {
                    int j = _rng.Next(i + 1);
                    int tmp = indices[i];
                    indices[i] = indices[j];
                    indices[j] = tmp;
                }

                bool changed = false;
                for (int k = 0; k < units.Count; k++)
                {
                    if (originalIds[indices[k]] != units[k].Id)
                    {
                        changed = true;
                        break;
                    }
                }

                if (changed || attempt == 7)
                {
                    Array.Clear(_slots, 0, SlotCount);
                    for (int k = 0; k < units.Count; k++)
                    {
                        _slots[indices[k]] = units[k];
                    }
                    return true;
                }
            }

            return true;
        }
    }
}
