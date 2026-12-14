using System;
using System.Collections.Generic;
using MergeDefence.Core;

namespace MergeDefence.Tests.EditMode
{
    public enum BotProfile
    {
        Casual = 0,
        Standard = 1,
        Optimal = 2,
        AblationNoRelocate = 3,
        AblationSpreadUpgrade = 4,
        AblationAllFirst = 5,
        AblationNoSkills = 6
    }

    public sealed class BotConfig
    {
        public BotProfile Profile;
        public string Name;
        public bool RelocateToPrime;
        public bool AllowPaidRelocate;
        public bool FocusUpgrades;
        public bool UseRoleTargeting;
        public bool SmartJokerMerge;
        public bool EnableSkills;
        public int TargetOpenSlots;

        public static BotConfig Create(BotProfile profile)
        {
            switch (profile)
            {
                case BotProfile.Casual:
                    return new BotConfig
                    {
                        Profile = profile,
                        Name = "Casual",
                        RelocateToPrime = false,
                        AllowPaidRelocate = false,
                        FocusUpgrades = false,
                        UseRoleTargeting = false,
                        SmartJokerMerge = false,
                        EnableSkills = true,
                        TargetOpenSlots = 2
                    };
                case BotProfile.Standard:
                    return new BotConfig
                    {
                        Profile = profile,
                        Name = "Standard",
                        RelocateToPrime = true,
                        AllowPaidRelocate = false,
                        FocusUpgrades = false,
                        UseRoleTargeting = true,
                        SmartJokerMerge = true,
                        EnableSkills = true,
                        TargetOpenSlots = 2
                    };
                case BotProfile.Optimal:
                    return new BotConfig
                    {
                        Profile = profile,
                        Name = "Optimal",
                        RelocateToPrime = true,
                        AllowPaidRelocate = true,
                        FocusUpgrades = true,
                        UseRoleTargeting = true,
                        SmartJokerMerge = true,
                        EnableSkills = true,
                        TargetOpenSlots = 2
                    };
                case BotProfile.AblationNoRelocate:
                    return new BotConfig
                    {
                        Profile = profile,
                        Name = "Ablation_NoRelocate",
                        RelocateToPrime = false,
                        AllowPaidRelocate = false,
                        FocusUpgrades = true,
                        UseRoleTargeting = true,
                        SmartJokerMerge = true,
                        EnableSkills = true,
                        TargetOpenSlots = 2
                    };
                case BotProfile.AblationSpreadUpgrade:
                    return new BotConfig
                    {
                        Profile = profile,
                        Name = "Ablation_SpreadUpgrade",
                        RelocateToPrime = true,
                        AllowPaidRelocate = true,
                        FocusUpgrades = false,
                        UseRoleTargeting = true,
                        SmartJokerMerge = true,
                        EnableSkills = true,
                        TargetOpenSlots = 2
                    };
                case BotProfile.AblationAllFirst:
                    return new BotConfig
                    {
                        Profile = profile,
                        Name = "Ablation_AllFirst",
                        RelocateToPrime = true,
                        AllowPaidRelocate = true,
                        FocusUpgrades = true,
                        UseRoleTargeting = false,
                        SmartJokerMerge = true,
                        EnableSkills = true,
                        TargetOpenSlots = 2
                    };
                case BotProfile.AblationNoSkills:
                    return new BotConfig
                    {
                        Profile = profile,
                        Name = "Ablation_NoSkills",
                        RelocateToPrime = true,
                        AllowPaidRelocate = true,
                        FocusUpgrades = true,
                        UseRoleTargeting = true,
                        SmartJokerMerge = true,
                        EnableSkills = false,
                        TargetOpenSlots = 2
                    };
                default:
                    throw new ArgumentOutOfRangeException(nameof(profile));
            }
        }
    }

    public struct WaveCheckpointStat
    {
        public bool Reached;
        public int SpEarnedSoFar;
        public int TotalBoardPips;
        public int MaxPip;
        public int UpgradeSum;
        public int LivesRemaining;
    }

    public sealed class SimMatchResult
    {
        public BotProfile Profile;
        public int Seed;
        public int MaxWaveCleared;
        public int FailedWave;
        public bool ClearedW50 => MaxWaveCleared >= WaveDatabase.TotalCampaignWaves;
        public bool ClearedW60 => MaxWaveCleared >= WaveDatabase.TotalChallengeWaves;
        public int RemainingLives;
        public int TotalSpEarned;
        public int FinalUnspentSp;
        public int TotalSummons;
        public int TotalMerges;
        public int TotalRelocates;
        public int TotalPowerUps;
        public int PeakMaxPip;
        public int PeakMaxPipByW50;
        public int SummonsByW50;
        public int PeakPrimePips;
        public readonly float[] DamageByTower = new float[5];
        public float SkillDamageTotal;
        public int SkillCastsTotal;
        public readonly int[] SkillCastsByTower = new int[5];
        public int MoabSpawns;
        public int MoabKills;
        public int BfbSpawns;
        public int BfbKills;
        public int ZomgSpawns;
        public int ZomgKills;
        public readonly int[] LivesLostOnWave = new int[WaveDatabase.TotalChallengeWaves + 1];
        public readonly WaveCheckpointStat[] Checkpoints = new WaveCheckpointStat[7]; // idx 1..6 = W10,W20,W30,W40,W50,W60
    }

    public sealed class BalanceSimulator
    {
        private const float FixedDt = 0.10f;
        private const float WaveTimeoutSeconds = 180f;

        private struct SimBalloon
        {
            public int Id;
            public BalloonTier Tier;
            public float CurrentHp;
            public float MaxHp;
            public float BaseSpeed;
            public float X;
            public float Y;
            public int WaypointIdx;
            public float PathDistance;
            public float SlowFactor;
            public float SlowTimer;
            public float DamageAmpBonus;
            public float DamageAmpTimer;
            public float RegenAccum;
            public int SplitCount;
            public int SpReward;
        }

        private struct SimSpawnJob
        {
            public float SpawnTime;
            public BalloonTier Tier;
            public float CustomBossHp;
            public int SplitCount;
            public int SpReward;
        }

        private struct SimProjectile
        {
            public TowerType SourceType;
            public int TowerOwnerIdx;
            public int PowerUpLevel;
            public float Damage;
            public float RadiusMultiplier;
            public bool ForceArmorBonus;
            public float X;
            public float Y;
            public float LastTargetX;
            public float LastTargetY;
            public float Speed;
            public int TargetBalloonId;
            public bool IsFromSkill;
        }

        private struct TowerRuntimeState
        {
            public int LastTowerId;
            public float CooldownTimer;
            public float Skill0Timer;
            public float Skill1Timer;
            public float Skill2Timer;
            public float SpeedBuffBonus;
            public float SpeedBuffTimer;
        }

        private readonly float[] _wpX;
        private readonly float[] _wpY;
        private readonly float[] _slotX = new float[GridMapDefinition.SlotCount];
        private readonly float[] _slotY = new float[GridMapDefinition.SlotCount];

        // Reusable simulation buffers (reset per match)
        private readonly List<SimBalloon> _balloons = new List<SimBalloon>(256);
        private readonly List<SimSpawnJob> _spawnQueue = new List<SimSpawnJob>(256);
        private readonly List<SimProjectile> _projectiles = new List<SimProjectile>(256);
        private readonly List<int> _queryIndices = new List<int>(256);
        private readonly List<int> _scratchIds = new List<int>(256);
        private readonly HashSet<int> _chainVisited = new HashSet<int>();
        private readonly TowerRuntimeState[] _towerStates = new TowerRuntimeState[GridMapDefinition.SlotCount];

        private int _nextBalloonId = 1;
        private EconomyState _economy;
        private BoardState _board;
        private SimMatchResult _result;
        private int _totalSpEarned;

        public BalanceSimulator()
        {
            IReadOnlyList<GridCoord> corners = GridMapDefinition.WaypointCorners;
            _wpX = new float[corners.Count];
            _wpY = new float[corners.Count];
            for (int i = 0; i < corners.Count; i++)
            {
                (float wx, float wy) = GridMapDefinition.CellToWorld(corners[i]);
                _wpX[i] = wx;
                _wpY[i] = wy;
            }
            _wpX[0] -= 0.6f;
            _wpX[_wpX.Length - 1] += 0.6f;

            for (int s = 0; s < GridMapDefinition.SlotCount; s++)
            {
                GridCoord c = GridMapDefinition.GetSlotCoord(s);
                (float sx, float sy) = GridMapDefinition.CellToWorld(c);
                _slotX[s] = sx;
                _slotY[s] = sy;
            }
        }

        public SimMatchResult SimulateMatch(BotConfig bot, int seed, int maxWave = WaveDatabase.TotalChallengeWaves)
        {
            var boardRng = new Random(seed);
            var decisionRng = new Random(seed + 99999);

            _economy = new EconomyState();
            _board = new BoardState(boardRng);
            _result = new SimMatchResult
            {
                Profile = bot.Profile,
                Seed = seed
            };

            _totalSpEarned = EconomyState.StartingSp;
            _nextBalloonId = 1;
            Array.Clear(_towerStates, 0, _towerStates.Length);

            int targetWave = Math.Min(maxWave, WaveDatabase.TotalChallengeWaves);

            for (int w = 1; w <= targetWave; w++)
            {
                if (w >= 10 && w % 10 == 0)
                {
                    _board.TryAddRandomPrimeSlot(out _);
                }

                _economy.ResetPrepPhaseCounters();
                ExecutePrepDecisions(bot, w, decisionRng);
                ApplyBotTargeting(bot, w);

                bool waveOk = SimulateWave(bot, w, decisionRng);
                RecordBoardPeaks();

                if (!waveOk)
                {
                    _result.FailedWave = w;
                    break;
                }

                _result.MaxWaveCleared = w;
                WaveDefinition def = WaveDatabase.GetWave(w);
                AddSp(def.ClearBonusSp);

                if (w == WaveDatabase.TotalCampaignWaves)
                {
                    _result.PeakMaxPipByW50 = _result.PeakMaxPip;
                    _result.SummonsByW50 = _result.TotalSummons;
                }

                if (w % 10 == 0)
                {
                    int cpIdx = w / 10;
                    if (cpIdx >= 1 && cpIdx < _result.Checkpoints.Length)
                    {
                        _result.Checkpoints[cpIdx] = CaptureCheckpoint();
                    }
                }
            }

            if (_result.MaxWaveCleared < WaveDatabase.TotalCampaignWaves)
            {
                _result.PeakMaxPipByW50 = _result.PeakMaxPip;
                _result.SummonsByW50 = _result.TotalSummons;
            }

            _result.RemainingLives = _economy.Lives;
            _result.TotalSpEarned = _totalSpEarned;
            _result.FinalUnspentSp = _economy.Sp;
            return _result;
        }

        private void AddSp(int amount)
        {
            if (amount <= 0) return;
            _economy.AddSp(amount);
            _totalSpEarned += amount;
        }

        private void ExecutePrepDecisions(BotConfig bot, int wave, Random rng)
        {
            // During Prep: try upgrade -> merge -> summon -> relocate
            ExecuteEconomyAndMergeLoop(bot, wave, GamePhase.Prep, rng);

            if (bot.RelocateToPrime)
            {
                PerformStrategicRelocate(bot, wave);
            }

            // Re-try summon/merge in case free slot opened or reserve used
            ExecuteEconomyAndMergeLoop(bot, wave, GamePhase.Prep, rng);
        }

        private void ExecuteEconomyAndMergeLoop(BotConfig bot, int wave, GamePhase phase, Random rng)
        {
            for (int guard = 0; guard < 128; guard++)
            {
                bool didAnything = false;

                if (wave >= 4 && _board.OccupiedCount >= 10 && TrySelectDesiredUpgrade(bot, wave, out TowerType upgType, out int upgCost))
                {
                    if (_economy.Sp >= upgCost)
                    {
                        if (_economy.TryPowerUp(upgType))
                        {
                            _result.TotalPowerUps++;
                            didAnything = true;
                            continue;
                        }
                    }
                    else if (bot.Profile != BotProfile.Casual
                        && upgCost <= _economy.GetSummonCost() * 3
                        && _board.OccupiedCount >= 12)
                    {
                        // Save SP for higher-tier upgrades while still merging existing towers
                        if (TryBotMerge(bot, wave, phase, rng))
                        {
                            _result.TotalMerges++;
                            didAnything = true;
                            continue;
                        }
                        break;
                    }
                }

                // 1. Summon when affordable and open slot meets strategy
                int emptySlots = GridMapDefinition.SlotCount - _board.OccupiedCount;
                if (emptySlots > 0 && _economy.Sp >= _economy.GetSummonCost())
                {
                    if (_board.TrySummonRandom(_economy, out int _, out TowerUnit _))
                    {
                        _result.TotalSummons++;
                        didAnything = true;
                        continue;
                    }
                }

                // 2. Try Smart / Standard Merge
                if (TryBotMerge(bot, wave, phase, rng))
                {
                    _result.TotalMerges++;
                    didAnything = true;
                    continue;
                }

                // 3. Try Upgrade
                if (TryBotUpgrade(bot, wave))
                {
                    _result.TotalPowerUps++;
                    didAnything = true;
                    continue;
                }

                if (!didAnything) break;
            }
        }

        private bool TryBotMerge(BotConfig bot, int wave, GamePhase phase, Random rng)
        {
            int occupied = _board.OccupiedCount;
            int empty = GridMapDefinition.SlotCount - occupied;
            bool boardTight = empty <= bot.TargetOpenSlots;

            int bestFrom = -1;
            int bestTo = -1;
            float bestScore = float.MinValue;

            for (int from = 0; from < GridMapDefinition.SlotCount; from++)
            {
                TowerUnit a = _board.GetSlot(from);
                if (a == null) continue;

                for (int to = 0; to < GridMapDefinition.SlotCount; to++)
                {
                    if (from == to) continue;
                    TowerUnit b = _board.GetSlot(to);
                    if (b == null || a.Pip != b.Pip) continue;

                    bool canNormal = a.Type == b.Type && a.Pip < BoardState.MaxPip;
                    bool canJoker = a.Type == TowerType.Joker && b.Type != TowerType.Joker;
                    if (!canNormal && !canJoker) continue;

                    if (bot.Profile == BotProfile.Casual)
                    {
                        if (!boardTight && rng.NextDouble() < 0.65) continue;
                        // Casual blindly picks first valid merge
                        if (_board.TryExecuteDrag(from, to, phase, _economy, out DragActionType _, out TowerUnit _))
                        {
                            return true;
                        }
                        continue;
                    }

                    // Smart Joker hold check: avoid wasting Joker on weak 1-pip unless board full or great carry target
                    if (canJoker && bot.SmartJokerMerge)
                    {
                        if (!boardTight && a.Pip == 1 && !IsStrongCarryTarget(b.Type, wave))
                        {
                            continue;
                        }
                    }

                    // Non-tight board: preserve early DPS count until at least 10 towers unless merging low pips (1-2) or consolidating 14+ towers
                    bool shouldConsolidate = boardTight || occupied >= 14;
                    if (!shouldConsolidate && occupied < 10 && a.Pip >= 3 && !canJoker)
                    {
                        continue;
                    }

                    float score = 0f;
                    // Prefer keeping destination in a Prime Slot
                    if (_board.IsPrimeSlot(to)) score += 40f;
                    else if (_board.IsPrimeSlot(from)) score -= 20f;

                    // Prefer merging into stronger DPS/utility when using Joker
                    if (canJoker && bot.SmartJokerMerge)
                    {
                        int lv = _economy.GetPowerUpLevel(b.Type);
                        score += lv * 18f + GetCarryPriority(b.Type, wave) * 15f;
                        if (a.Pip >= 4) score += 38f;
                    }

                    // Reaching 3/5/7 skill breakpoints unlocks signature spikes
                    if (a.Pip == 2 || a.Pip == 4) score += 32f;
                    else if (a.Pip == 6) score += 48f;
                    else if (a.Pip == 3 || a.Pip == 5) score += 20f;
                    score -= a.Pip * 2f;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestFrom = from;
                        bestTo = to;
                    }
                }
            }

            if (bestFrom >= 0 && bestTo >= 0)
            {
                return _board.TryExecuteDrag(bestFrom, bestTo, phase, _economy, out DragActionType _, out TowerUnit _);
            }

            return false;
        }

        private bool TrySelectDesiredUpgrade(BotConfig bot, int wave, out TowerType desiredType, out int desiredCost)
        {
            desiredType = TowerType.Dart;
            desiredCost = int.MaxValue;
            if (wave <= 1) return false;

            int maxDesiredLv = bot.Profile == BotProfile.Casual
                ? Math.Min(EconomyState.MaxPowerUpLevel, 1 + (wave / 7))
                : Math.Min(EconomyState.MaxPowerUpLevel, 2 + (wave / 5));

            return TryPickBestUpgrade(bot, wave, maxDesiredLv, 0, ignoreAffordability: true, out desiredType, out desiredCost);
        }

        private bool TryBotUpgrade(BotConfig bot, int wave)
        {
            // Wave 1 is summon-only (upgrades unlock at Wave 2)
            if (wave <= 1) return false;

            // Keep modest summon buffer in early waves unless board is developed
            int minSummonReserve = _board.OccupiedCount < 7 ? _economy.GetSummonCost() : 0;
            if (TryPickBestUpgrade(bot, wave, EconomyState.MaxPowerUpLevel, minSummonReserve, ignoreAffordability: false, out TowerType bestType, out int _))
            {
                return _economy.TryPowerUp(bestType);
            }
            return false;
        }

        private bool TryPickBestUpgrade(
            BotConfig bot,
            int wave,
            int maxDesiredLv,
            int minSummonReserve,
            bool ignoreAffordability,
            out TowerType pickedType,
            out int pickedCost)
        {
            pickedType = TowerType.Dart;
            pickedCost = int.MaxValue;

            if (!bot.FocusUpgrades)
            {
                // Casual / Spread upgrade: level lowest-level tower type first (spreading SP evenly)
                TowerType? cheapestType = null;
                int lowestLv = int.MaxValue;
                int lowestCost = int.MaxValue;

                for (int t = 0; t < 5; t++)
                {
                    TowerType type = (TowerType)t;
                    int lv = _economy.GetPowerUpLevel(type);
                    if (lv >= maxDesiredLv || lv >= EconomyState.MaxPowerUpLevel) continue;
                    int cost = _economy.GetPowerUpCost(type);
                    if (cost < 0) continue;
                    if (!ignoreAffordability && _economy.Sp - cost < minSummonReserve) continue;

                    if (lv < lowestLv || (lv == lowestLv && cost < lowestCost))
                    {
                        lowestLv = lv;
                        lowestCost = cost;
                        cheapestType = type;
                    }
                }

                if (cheapestType.HasValue)
                {
                    pickedType = cheapestType.Value;
                    pickedCost = lowestCost;
                    return true;
                }
                return false;
            }

            // Focused Upgrade Strategy: compute true marginal DPS+utility value per SP on board
            TowerType? bestType = null;
            int bestCost = int.MaxValue;
            float bestValuePerSp = 0f;

            bool anyCombatAvailable = false;
            for (int c = 0; c < 4; c++)
            {
                TowerType combatType = (TowerType)c;
                int clv = _economy.GetPowerUpLevel(combatType);
                if (clv >= maxDesiredLv || clv >= EconomyState.MaxPowerUpLevel) continue;
                int ccost = _economy.GetPowerUpCost(combatType);
                if (ccost < 0) continue;
                if (!ignoreAffordability && _economy.Sp - ccost < minSummonReserve) continue;
                for (int s = 0; s < GridMapDefinition.SlotCount; s++)
                {
                    TowerUnit u = _board.GetSlot(s);
                    if (u != null && u.Type == combatType)
                    {
                        anyCombatAvailable = true;
                        break;
                    }
                }
                if (anyCombatAvailable) break;
            }

            for (int t = 0; t < 5; t++)
            {
                TowerType type = (TowerType)t;
                if (type == TowerType.Joker && anyCombatAvailable) continue;
                int lv = _economy.GetPowerUpLevel(type);
                if (lv >= maxDesiredLv || lv >= EconomyState.MaxPowerUpLevel) continue;

                int cost = _economy.GetPowerUpCost(type);
                if (cost < 0) continue;
                if (!ignoreAffordability && _economy.Sp - cost < minSummonReserve) continue;

                float boardDpsWeight = 0f;
                int count = 0;
                int maxTypePip = 0;
                for (int s = 0; s < GridMapDefinition.SlotCount; s++)
                {
                    TowerUnit u = _board.GetSlot(s);
                    if (u != null && u.Type == type)
                    {
                        count++;
                        if (u.Pip > maxTypePip) maxTypePip = u.Pip;
                        float primeBonus = _board.IsPrimeSlot(s) ? 1.30f : 1.0f;
                        boardDpsWeight += (float)Math.Pow(u.Pip, 1.75) * primeBonus;
                    }
                }

                if (count == 0) continue;

                float stabilityBonus = maxTypePip >= 4 ? 1.35f : (maxTypePip == 3 ? 1.15f : 1.0f);
                float roleWeight = GetCarryPriority(type, wave);
                float curPow = GetEffectiveUpgradeUtility(type, lv);
                float nextPow = GetEffectiveUpgradeUtility(type, lv + 1);
                float valuePerSp = (boardDpsWeight * stabilityBonus * roleWeight * (nextPow - curPow)) / cost;

                if (valuePerSp > bestValuePerSp)
                {
                    bestValuePerSp = valuePerSp;
                    bestType = type;
                    bestCost = cost;
                }
            }

            if (bestType.HasValue)
            {
                pickedType = bestType.Value;
                pickedCost = bestCost;
                return true;
            }

            return false;
        }

        private static float GetEffectiveUpgradeUtility(TowerType type, int lv)
        {
            float basePow = TowerStatsTable.GetLevelPowerMultiplier(lv);
            if (type == TowerType.Lightning)
            {
                // Lightning also gains extra chain targets per level
                return basePow * (TowerStatsTable.GetChainTargets(lv) / 3.0f);
            }
            if (type == TowerType.Ice)
            {
                // Ice gains stronger slow factor & splash radius for team-wide CC
                return basePow * (1f + 0.06f * (lv - 1));
            }
            if (type == TowerType.Bomb)
            {
                // Bomb gains larger blast radius per level
                return basePow * (1f + 0.05f * (lv - 1));
            }
            return basePow;
        }

        private float ComputeTowerSlotValue(TowerUnit u)
        {
            return u.Pip * 20f
                + _economy.GetPowerUpLevel(u.Type) * 8f
                + (u.Type == TowerType.Bomb || u.Type == TowerType.Ice ? 12f : 5f);
        }

        private void PerformStrategicRelocate(BotConfig bot, int wave)
        {
            // Move highest-value outer-slot towers into empty or weaker prime slots (0..7)
            for (int attempt = 0; attempt < 2; attempt++)
            {
                int relocCost = _economy.GetNextRelocateCost();
                if (relocCost < 0) break;
                if (relocCost > 0)
                {
                    if (!bot.AllowPaidRelocate || wave < 12 || relocCost > 20 || _economy.Sp < relocCost + 140)
                    {
                        break;
                    }
                }

                int bestOuterSlot = -1;
                float bestOuterValue = 0f;
                for (int s = 0; s < GridMapDefinition.SlotCount; s++)
                {
                    if (_board.IsPrimeSlot(s)) continue;
                    TowerUnit u = _board.GetSlot(s);
                    if (u == null) continue;

                    float val = ComputeTowerSlotValue(u);
                    if (val > bestOuterValue)
                    {
                        bestOuterValue = val;
                        bestOuterSlot = s;
                    }
                }

                if (bestOuterSlot < 0 || (relocCost > 0 && bestOuterValue < 55f)) break;

                // Prefer empty central prime slots (2..5), else empty any prime slot
                int targetPrimeSlot = -1;
                for (int s = 0; s < GridMapDefinition.SlotCount; s++)
                {
                    if (_board.IsPrimeSlot(s) && _board.GetSlot(s) == null)
                    {
                        targetPrimeSlot = s;
                        if (s >= 2 && s <= 5) break;
                    }
                }

                // If all prime slots occupied, allow swapping with weakest occupied prime slot when gain >= 25
                if (targetPrimeSlot < 0)
                {
                    float weakestPrimeValue = float.MaxValue;
                    for (int s = 0; s < GridMapDefinition.SlotCount; s++)
                    {
                        if (!_board.IsPrimeSlot(s)) continue;
                        TowerUnit occ = _board.GetSlot(s);
                        if (occ == null) continue;
                        float occVal = ComputeTowerSlotValue(occ);
                        if (occVal < weakestPrimeValue)
                        {
                            weakestPrimeValue = occVal;
                            targetPrimeSlot = s;
                        }
                    }

                    if (targetPrimeSlot < 0 || (bestOuterValue - weakestPrimeValue) < 25f)
                    {
                        break;
                    }
                }

                if (_board.TryExecuteDrag(bestOuterSlot, targetPrimeSlot, GamePhase.Prep, _economy, out DragActionType act, out TowerUnit _))
                {
                    if (act == DragActionType.RelocateMove || act == DragActionType.RelocateSwap)
                    {
                        _result.TotalRelocates++;
                    }
                }
                else
                {
                    break;
                }
            }
        }

        private void ApplyBotTargeting(BotConfig bot, int wave)
        {
            for (int s = 0; s < GridMapDefinition.SlotCount; s++)
            {
                TowerUnit u = _board.GetSlot(s);
                if (u == null) continue;

                if (!bot.UseRoleTargeting)
                {
                    u.Targeting = TargetingMode.First;
                    continue;
                }

                switch (u.Type)
                {
                    case TowerType.Bomb:
                        u.Targeting = (wave >= 8) ? TargetingMode.Strong : TargetingMode.First;
                        break;
                    case TowerType.Dart:
                        u.Targeting = (u.Pip >= 4 && wave >= 15) ? TargetingMode.Strong : TargetingMode.First;
                        break;
                    case TowerType.Ice:
                        u.Targeting = _board.IsPrimeSlot(s) ? TargetingMode.Close : TargetingMode.First;
                        break;
                    case TowerType.Lightning:
                        u.Targeting = TargetingMode.First;
                        break;
                    default:
                        u.Targeting = (wave >= 25 && u.Pip >= 4) ? TargetingMode.Strong : TargetingMode.First;
                        break;
                }
            }
        }

        private static float GetCarryPriority(TowerType type, int wave)
        {
            switch (type)
            {
                case TowerType.Dart: return wave >= 20 ? 1.40f : 1.20f;
                case TowerType.Bomb: return wave >= 15 ? 1.55f : 1.20f; // counters Lead + Shielded + Splash + Boss
                case TowerType.Lightning: return wave >= 15 ? 1.35f : 1.15f; // counters Regrow + crowds
                case TowerType.Ice: return 0.95f; // utility control; upgrades improve slow & frost dmg
                case TowerType.Joker: return 0.05f; // never waste carry upgrade SP on Joker early/mid
                default: return 1.0f;
            }
        }

        private static bool IsStrongCarryTarget(TowerType type, int wave)
        {
            if (type == TowerType.Bomb || type == TowerType.Dart || type == TowerType.Lightning) return true;
            return wave < 15 && type == TowerType.Ice;
        }

        private bool SimulateWave(BotConfig bot, int waveNumber, Random decisionRng)
        {
            _balloons.Clear();
            _spawnQueue.Clear();
            _projectiles.Clear();

            WaveDefinition wave = WaveDatabase.GetWave(waveNumber);
            for (int i = 0; i < wave.Entries.Count; i++)
            {
                WaveSpawnEntry entry = wave.Entries[i];
                for (int c = 0; c < entry.Count; c++)
                {
                    _spawnQueue.Add(new SimSpawnJob
                    {
                        SpawnTime = entry.StartDelaySeconds + c * entry.IntervalSeconds,
                        Tier = entry.Tier,
                        CustomBossHp = entry.BossHp,
                        SplitCount = entry.BossSplitCount,
                        SpReward = entry.BossSpReward
                    });
                }
            }

            _spawnQueue.Sort((a, b) => a.SpawnTime.CompareTo(b.SpawnTime));
            int spawnCursor = 0;
            float elapsed = 0f;
            float botThinkTimer = 0f;

            while (spawnCursor < _spawnQueue.Count || _balloons.Count > 0)
            {
                if (elapsed >= WaveTimeoutSeconds)
                {
                    return false;
                }

                // 1. Spawn scheduled balloons
                while (spawnCursor < _spawnQueue.Count && _spawnQueue[spawnCursor].SpawnTime <= elapsed)
                {
                    SimSpawnJob job = _spawnQueue[spawnCursor++];
                    SpawnSimBalloon(job.Tier, job.CustomBossHp, job.SplitCount, job.SpReward, 1, _wpX[0], _wpY[0], 0f);
                }

                // 2. Periodic mid-wave combat economy decisions (every 0.64s)
                botThinkTimer += FixedDt;
                if (botThinkTimer >= 0.64f)
                {
                    botThinkTimer = 0f;
                    ExecuteEconomyAndMergeLoop(bot, waveNumber, GamePhase.Combat, decisionRng);
                    ApplyBotTargeting(bot, waveNumber);
                }

                // 3. Tick Balloons
                TickSimBalloons(waveNumber);
                if (_economy.Lives <= 0)
                {
                    return false;
                }

                // 4. Tick Towers & Skills
                TickSimTowers(bot, decisionRng);

                // 5. Tick Projectiles
                TickSimProjectiles();

                elapsed += FixedDt;
            }

            return _economy.Lives > 0;
        }

        private void SpawnSimBalloon(
            BalloonTier tier,
            float customBossHp,
            int splitCount,
            int spReward,
            int waypointIdx,
            float x,
            float y,
            float pathDist)
        {
            float hp = BalloonLayerLogic.GetInitialHp(tier, customBossHp);
            _balloons.Add(new SimBalloon
            {
                Id = _nextBalloonId++,
                Tier = tier,
                CurrentHp = hp,
                MaxHp = hp,
                BaseSpeed = BalloonLayerLogic.GetMoveSpeed(tier),
                X = x,
                Y = y,
                WaypointIdx = waypointIdx,
                PathDistance = pathDist,
                SplitCount = splitCount,
                SpReward = spReward
            });

            if (tier == BalloonTier.Moab) _result.MoabSpawns++;
            else if (tier == BalloonTier.Bfb) _result.BfbSpawns++;
            else if (tier == BalloonTier.Zomg) _result.ZomgSpawns++;
        }

        private void TickSimBalloons(int waveNumber)
        {
            for (int i = _balloons.Count - 1; i >= 0; i--)
            {
                SimBalloon b = _balloons[i];

                if (b.SlowTimer > 0f)
                {
                    b.SlowTimer -= FixedDt;
                    if (b.SlowTimer <= 0f)
                    {
                        b.SlowTimer = 0f;
                        b.SlowFactor = 0f;
                    }
                }

                if (b.DamageAmpTimer > 0f)
                {
                    b.DamageAmpTimer -= FixedDt;
                    if (b.DamageAmpTimer <= 0f)
                    {
                        b.DamageAmpTimer = 0f;
                        b.DamageAmpBonus = 0f;
                    }
                }

                float regenRate = BalloonLayerLogic.GetRegenRatePerSecond(b.Tier, b.SlowTimer > 0f);
                if (regenRate > 0f && b.CurrentHp < b.MaxHp)
                {
                    b.RegenAccum += regenRate * FixedDt;
                    if (b.RegenAccum >= 1f)
                    {
                        int heal = (int)Math.Floor(b.RegenAccum);
                        b.RegenAccum -= heal;
                        b.CurrentHp = Math.Min(b.MaxHp, b.CurrentHp + heal);
                    }
                }

                float speed = b.BaseSpeed * (1f - b.SlowFactor);
                float remainingDist = speed * FixedDt;

                while (remainingDist > 0.0001f && b.WaypointIdx < _wpX.Length)
                {
                    float tx = _wpX[b.WaypointIdx];
                    float ty = _wpY[b.WaypointIdx];
                    float dx = tx - b.X;
                    float dy = ty - b.Y;
                    float segDist = (float)Math.Sqrt(dx * dx + dy * dy);

                    if (segDist <= 0.0001f)
                    {
                        b.WaypointIdx++;
                        continue;
                    }

                    if (remainingDist >= segDist)
                    {
                        b.X = tx;
                        b.Y = ty;
                        b.PathDistance += segDist;
                        remainingDist -= segDist;
                        b.WaypointIdx++;
                    }
                    else
                    {
                        float inv = 1f / segDist;
                        b.X += dx * inv * remainingDist;
                        b.Y += dy * inv * remainingDist;
                        b.PathDistance += remainingDist;
                        remainingDist = 0f;
                    }
                }

                if (b.WaypointIdx >= _wpX.Length)
                {
                    int lifeDmg = BalloonLayerLogic.GetLifeDamage(b.Tier);
                    _balloons.RemoveAt(i);
                    _economy.ApplyLifeDamage(lifeDmg);
                    if (waveNumber >= 0 && waveNumber < _result.LivesLostOnWave.Length)
                    {
                        _result.LivesLostOnWave[waveNumber] += lifeDmg;
                    }
                }
                else
                {
                    _balloons[i] = b;
                }
            }
        }

        private void TickSimTowers(BotConfig bot, Random rng)
        {
            for (int s = 0; s < GridMapDefinition.SlotCount; s++)
            {
                TowerUnit unit = _board.GetSlot(s);
                if (unit == null)
                {
                    _towerStates[s].LastTowerId = 0;
                    continue;
                }

                if (_towerStates[s].LastTowerId != unit.Id)
                {
                    _towerStates[s] = new TowerRuntimeState
                    {
                        LastTowerId = unit.Id,
                        CooldownTimer = 0f,
                        Skill0Timer = TowerSkillDatabase.GetEffectiveCooldown(unit.Type, 0, unit.Pip) * 0.4f,
                        Skill1Timer = TowerSkillDatabase.GetEffectiveCooldown(unit.Type, 1, unit.Pip) * 0.5f,
                        Skill2Timer = TowerSkillDatabase.GetEffectiveCooldown(unit.Type, 2, unit.Pip) * 0.6f,
                        SpeedBuffBonus = 0f,
                        SpeedBuffTimer = 0f
                    };
                }

                TowerRuntimeState st = _towerStates[s];
                if (st.SpeedBuffTimer > 0f)
                {
                    st.SpeedBuffTimer -= FixedDt;
                    if (st.SpeedBuffTimer <= 0f)
                    {
                        st.SpeedBuffTimer = 0f;
                        st.SpeedBuffBonus = 0f;
                    }
                }

                bool isPrime = _board.IsPrimeSlot(s);
                float speedFactor = 1f + (isPrime ? TowerStatsTable.PrimeAttackSpeedBonus : 0f) + st.SpeedBuffBonus;
                int lv = _economy.GetPowerUpLevel(unit.Type);
                float range = TowerStatsTable.GetRange(unit.Type, lv, isPrime);
                float baseDmg = TowerStatsTable.GetDamage(unit.Type, lv, unit.Pip, isPrime);
                float ox = _slotX[s];
                float oy = _slotY[s];

                // 1. Skills
                if (bot.EnableSkills)
                {
                    int unlocked = TowerSkillDatabase.GetUnlockedSkillCount(unit.Pip);
                    for (int k = 0; k < unlocked; k++)
                    {
                        float timer = k == 0 ? st.Skill0Timer : (k == 1 ? st.Skill1Timer : st.Skill2Timer);
                        if (timer > 0f) timer = Math.Max(0f, timer - FixedDt);

                        if (timer <= 0f)
                        {
                            if (TryCastSimSkill(s, unit, k, lv, range, baseDmg, ox, oy, ref st, rng))
                            {
                                timer = TowerSkillDatabase.GetEffectiveCooldown(unit.Type, k, unit.Pip);
                                _result.SkillCastsTotal++;
                                _result.SkillCastsByTower[(int)unit.Type]++;
                            }
                        }

                        if (k == 0) st.Skill0Timer = timer;
                        else if (k == 1) st.Skill1Timer = timer;
                        else st.Skill2Timer = timer;
                    }
                }

                // 2. Basic Attack
                st.CooldownTimer -= FixedDt * speedFactor;
                if (st.CooldownTimer <= 0f)
                {
                    int targetIdx = FindTargetIndex(ox, oy, range, unit.Targeting);
                    if (targetIdx >= 0)
                    {
                        st.CooldownTimer = TowerStatsTable.GetCooldown(unit.Type, lv, unit.Pip);
                        if (unit.Type == TowerType.Lightning)
                        {
                            FireLightningChain(ox, oy, targetIdx, baseDmg, TowerStatsTable.GetChainTargets(lv), (int)unit.Type, false);
                        }
                        else
                        {
                            SpawnProjectile(unit.Type, (int)unit.Type, lv, baseDmg, ox, oy, targetIdx, 1f, false, false);
                        }
                    }
                }

                _towerStates[s] = st;
            }
        }

        private bool TryCastSimSkill(
            int slotIndex,
            TowerUnit unit,
            int skillSlot,
            int lv,
            float range,
            float baseDmg,
            float ox,
            float oy,
            ref TowerRuntimeState st,
            Random rng)
        {
            int owner = (int)unit.Type;

            switch (unit.Type)
            {
                case TowerType.Dart:
                {
                    if (skillSlot == 0)
                    {
                        FindStrongestTargets(ox, oy, range, 3, _queryIndices);
                        if (_queryIndices.Count == 0) return false;
                        for (int i = 0; i < TowerSkillDatabase.DartTripleVolleyCount; i++)
                            SpawnProjectile(TowerType.Dart, owner, lv, baseDmg * TowerSkillDatabase.DartTripleVolleyDmgMult, ox, oy, _queryIndices[i % _queryIndices.Count], 1f, false, true);
                        return true;
                    }
                    if (skillSlot == 1)
                    {
                        FindStrongestTargets(ox, oy, range * 1.25f, 1, _queryIndices);
                        if (_queryIndices.Count == 0) return false;
                        int tIdx = _queryIndices[0];
                        SimBalloon b = _balloons[tIdx];
                        bool execute = b.MaxHp > 0f && (b.CurrentHp / b.MaxHp) <= TowerSkillDatabase.DartExecuteThreshold;
                        float snipeDmg = baseDmg * TowerSkillDatabase.DartPiercingCritDmgMult * (execute ? TowerSkillDatabase.DartExecuteBonusMult : 1f);
                        DamageBalloonAt(tIdx, snipeDmg, DamageSourceType.Piercing, owner, true, 0f, 0f);
                        return true;
                    }

                    FindStrongestTargets(ox, oy, range * 1.40f, TowerSkillDatabase.DartArrowRainCount, _queryIndices);
                    if (_queryIndices.Count == 0) return false;
                    for (int i = 0; i < TowerSkillDatabase.DartArrowRainCount; i++)
                        SpawnProjectile(TowerType.Dart, owner, lv, baseDmg * TowerSkillDatabase.DartArrowRainDmgMult, ox, oy, _queryIndices[i % _queryIndices.Count], 1f, true, true);
                    st.SpeedBuffBonus = Math.Max(st.SpeedBuffBonus, TowerSkillDatabase.DartUltimateSpeedBonus);
                    st.SpeedBuffTimer = Math.Max(st.SpeedBuffTimer, TowerSkillDatabase.DartUltimateSpeedDuration);
                    return true;
                }

                case TowerType.Bomb:
                {
                    if (skillSlot == 0)
                    {
                        int t = FindTargetIndex(ox, oy, range, unit.Targeting);
                        if (t < 0) return false;
                        float cx = _balloons[t].X;
                        float cy = _balloons[t].Y;
                        SpawnProjectile(TowerType.Bomb, owner, lv, baseDmg * TowerSkillDatabase.BombClusterMineDmgMult, ox, oy, t, 1.30f, true, true);
                        for (int c = 0; c < TowerSkillDatabase.BombClusterSubCount; c++)
                        {
                            double ang = (c * 120.0 + 30.0) * Math.PI / 180.0;
                            float sx = cx + (float)Math.Cos(ang) * 0.75f;
                            float sy = cy + (float)Math.Sin(ang) * 0.75f;
                            FindBalloonsInRadius(sx, sy, TowerSkillDatabase.BombClusterSubRadius, _queryIndices);
                            ApplyDamageToIndices(_queryIndices, baseDmg * TowerSkillDatabase.BombClusterSubDmgMult, DamageSourceType.Explosive, owner, true, 0f, 0f);
                        }
                        return true;
                    }
                    if (skillSlot == 1)
                    {
                        FindStrongestTargets(ox, oy, range * 1.1f, 1, _queryIndices);
                        if (_queryIndices.Count == 0) return false;
                        SimBalloon main = _balloons[_queryIndices[0]];
                        FindBalloonsInRadius(main.X, main.Y, 1.45f, _queryIndices);
                        ApplyDamageToIndices(
                            _queryIndices,
                            baseDmg * TowerSkillDatabase.BombArmorBreakerDmgMult,
                            DamageSourceType.Explosive,
                            owner,
                            true,
                            0f, 0f,
                            TowerSkillDatabase.BombArmorShatterAmp,
                            TowerSkillDatabase.BombArmorShatterDuration);
                        return true;
                    }

                    FindStrongestTargets(ox, oy, range * 1.25f, 1, _queryIndices);
                    if (_queryIndices.Count == 0) return false;
                    SimBalloon nukeTarget = _balloons[_queryIndices[0]];
                    FindBalloonsInRadius(nukeTarget.X, nukeTarget.Y, TowerSkillDatabase.BombMegaNukeRadius, _queryIndices);
                    ApplyDamageToIndices(
                        _queryIndices,
                        baseDmg * TowerSkillDatabase.BombMegaNukeDmgMult,
                        DamageSourceType.Explosive,
                        owner,
                        true,
                        0f, 0f,
                        TowerSkillDatabase.BombMegaNukeAmp,
                        TowerSkillDatabase.BombMegaNukeAmpDuration);
                    return true;
                }

                case TowerType.Ice:
                {
                    if (skillSlot == 0)
                    {
                        FindBalloonsInRadius(ox, oy, range, _queryIndices);
                        if (_queryIndices.Count == 0) return false;
                        ApplyFrostSkill(_queryIndices, baseDmg * TowerSkillDatabase.IceFrostNovaDmgMult, TowerSkillDatabase.IceFrostNovaSlow, TowerSkillDatabase.IceFrostNovaDuration, owner);
                        return true;
                    }
                    if (skillSlot == 1)
                    {
                        FindStrongestTargets(ox, oy, range, 1, _queryIndices);
                        if (_queryIndices.Count == 0) return false;
                        SimBalloon main = _balloons[_queryIndices[0]];
                        FindBalloonsInRadius(main.X, main.Y, TowerSkillDatabase.IceDeepFreezeRadius, _queryIndices);
                        ApplyFrostSkill(
                            _queryIndices,
                            baseDmg * TowerSkillDatabase.IceDeepFreezeDmgMult,
                            TowerSkillDatabase.IceDeepFreezeSlow,
                            TowerSkillDatabase.IceDeepFreezeDuration,
                            owner,
                            TowerSkillDatabase.IceDeepFreezeAmp,
                            TowerSkillDatabase.IceDeepFreezeAmpDuration);
                        return true;
                    }

                    if (_balloons.Count == 0) return false;
                    _queryIndices.Clear();
                    for (int i = 0; i < _balloons.Count; i++) _queryIndices.Add(i);
                    ApplyFrostSkill(
                        _queryIndices,
                        baseDmg * TowerSkillDatabase.IceBlizzardStormDmgMult,
                        TowerSkillDatabase.IceBlizzardSlow,
                        TowerSkillDatabase.IceBlizzardDuration,
                        owner,
                        TowerSkillDatabase.IceBlizzardAmp,
                        TowerSkillDatabase.IceBlizzardAmpDuration);
                    return true;
                }

                case TowerType.Lightning:
                {
                    if (skillSlot == 0)
                    {
                        int t = FindTargetIndex(ox, oy, range, unit.Targeting);
                        if (t < 0) return false;
                        FireLightningChain(ox, oy, t, baseDmg * TowerSkillDatabase.LightningForkedArcDmgMult, TowerStatsTable.GetChainTargets(lv) + TowerSkillDatabase.LightningForkedExtraChains, owner, true);
                        return true;
                    }
                    if (skillSlot == 1)
                    {
                        if (_balloons.Count == 0) return false;
                        st.SpeedBuffBonus = Math.Max(st.SpeedBuffBonus, TowerSkillDatabase.LightningOverchargeSelfSpd);
                        st.SpeedBuffTimer = Math.Max(st.SpeedBuffTimer, TowerSkillDatabase.LightningOverchargeDuration);
                        float allyRSq = TowerSkillDatabase.LightningOverchargeAllyRadius * TowerSkillDatabase.LightningOverchargeAllyRadius;
                        for (int other = 0; other < GridMapDefinition.SlotCount; other++)
                        {
                            if (other == slotIndex || _board.GetSlot(other) == null) continue;
                            float dx = _slotX[other] - ox;
                            float dy = _slotY[other] - oy;
                            if (dx * dx + dy * dy <= allyRSq)
                            {
                                _towerStates[other].SpeedBuffBonus = Math.Max(_towerStates[other].SpeedBuffBonus, TowerSkillDatabase.LightningOverchargeAllySpd);
                                _towerStates[other].SpeedBuffTimer = Math.Max(_towerStates[other].SpeedBuffTimer, TowerSkillDatabase.LightningOverchargeDuration);
                            }
                        }
                        FindBalloonsInRadius(ox, oy, range, _queryIndices);
                        ApplyDamageToIndices(_queryIndices, baseDmg * TowerSkillDatabase.LightningOverchargePulseDmgMult, DamageSourceType.Electric, owner, true, 0f, 0f);
                        return true;
                    }

                    FindStrongestTargets(ox, oy, 50f, TowerSkillDatabase.LightningThunderstormCount, _queryIndices);
                    if (_queryIndices.Count == 0) return false;
                    _scratchIds.Clear();
                    for (int i = 0; i < _queryIndices.Count; i++) _scratchIds.Add(_balloons[_queryIndices[i]].Id);
                    for (int i = 0; i < _scratchIds.Count; i++)
                    {
                        int idx = FindBalloonIndexById(_scratchIds[i]);
                        if (idx < 0) continue;
                        float sx = _balloons[idx].X;
                        float sy = _balloons[idx].Y;
                        int mainId = _scratchIds[i];
                        DamageBalloonAt(idx, baseDmg * TowerSkillDatabase.LightningThunderstormDmgMult, DamageSourceType.Electric, owner, true, 0f, 0f);
                        FindBalloonsInRadius(sx, sy, TowerSkillDatabase.LightningThunderstormSplashRadius, _queryIndices);
                        for (int k = _queryIndices.Count - 1; k >= 0; k--)
                        {
                            int sIdx = _queryIndices[k];
                            if (sIdx < _balloons.Count && _balloons[sIdx].Id != mainId)
                            {
                                DamageBalloonAt(
                                    sIdx,
                                    baseDmg * TowerSkillDatabase.LightningThunderstormDmgMult * TowerSkillDatabase.LightningThunderstormSplashMult,
                                    DamageSourceType.Electric,
                                    owner,
                                    true,
                                    0f, 0f);
                            }
                        }
                    }
                    return true;
                }

                case TowerType.Joker:
                {
                    if (skillSlot == 0)
                    {
                        if (_balloons.Count == 0) return false;
                        AddSp(TowerSkillDatabase.JokerLuckyCoinBaseSp + (lv - 1) * TowerSkillDatabase.JokerLuckyCoinSpPerLv);
                        return true;
                    }
                    if (skillSlot == 1)
                    {
                        int roll = rng.Next(0, 3);
                        if (roll == 0)
                        {
                            int t = FindTargetIndex(ox, oy, range, unit.Targeting);
                            if (t < 0) return false;
                            SpawnProjectile(TowerType.Bomb, owner, lv, baseDmg * TowerSkillDatabase.JokerWildBombDmgMult, ox, oy, t, 1.35f, true, true);
                            return true;
                        }
                        if (roll == 1)
                        {
                            FindBalloonsInRadius(ox, oy, range * 1.15f, _queryIndices);
                            if (_queryIndices.Count == 0) return false;
                            ApplyFrostSkill(_queryIndices, baseDmg * TowerSkillDatabase.JokerWildIceDmgMult, 0.75f, 3.2f, owner);
                            return true;
                        }

                        int lt = FindTargetIndex(ox, oy, range, unit.Targeting);
                        if (lt < 0) return false;
                        FireLightningChain(ox, oy, lt, baseDmg * TowerSkillDatabase.JokerWildLightningDmgMult, TowerSkillDatabase.JokerWildChainTargets, owner, true);
                        return true;
                    }

                    if (_balloons.Count == 0) return false;
                    int spBonus = TowerSkillDatabase.JokerJackpotAuraSp + (lv - 1) * TowerSkillDatabase.JokerJackpotAuraSpPerLv;
                    AddSp(spBonus);
                    float rSq = TowerSkillDatabase.JokerJackpotAuraRadius * TowerSkillDatabase.JokerJackpotAuraRadius;
                    for (int other = 0; other < GridMapDefinition.SlotCount; other++)
                    {
                        if (_board.GetSlot(other) == null) continue;
                        float dx = _slotX[other] - ox;
                        float dy = _slotY[other] - oy;
                        if (dx * dx + dy * dy <= rSq)
                        {
                            if (other == slotIndex)
                            {
                                st.SpeedBuffBonus = Math.Max(st.SpeedBuffBonus, TowerSkillDatabase.JokerJackpotAuraSpd);
                                st.SpeedBuffTimer = Math.Max(st.SpeedBuffTimer, TowerSkillDatabase.JokerJackpotAuraDuration);
                            }
                            else
                            {
                                _towerStates[other].SpeedBuffBonus = Math.Max(_towerStates[other].SpeedBuffBonus, TowerSkillDatabase.JokerJackpotAuraSpd);
                                _towerStates[other].SpeedBuffTimer = Math.Max(_towerStates[other].SpeedBuffTimer, TowerSkillDatabase.JokerJackpotAuraDuration);
                            }
                        }
                    }
                    FindBalloonsInRadius(ox, oy, range * 1.15f, _queryIndices);
                    ApplyDamageToIndices(_queryIndices, baseDmg * TowerSkillDatabase.JokerJackpotBurstDmgMult, DamageSourceType.Piercing, owner, true, 0f, 0f);
                    return true;
                }
            }

            return false;
        }

        private void SpawnProjectile(
            TowerType sourceType,
            int ownerIdx,
            int lv,
            float damage,
            float startX,
            float startY,
            int targetIdx,
            float radiusMult,
            bool forceArmorBonus,
            bool isFromSkill)
        {
            SimBalloon target = _balloons[targetIdx];
            float speed = sourceType == TowerType.Dart ? (isFromSkill ? 18f : 14f) : (sourceType == TowerType.Bomb ? 9.5f : 11.5f);

            _projectiles.Add(new SimProjectile
            {
                SourceType = sourceType,
                TowerOwnerIdx = ownerIdx,
                PowerUpLevel = lv,
                Damage = damage,
                RadiusMultiplier = radiusMult,
                ForceArmorBonus = forceArmorBonus,
                X = startX,
                Y = startY,
                LastTargetX = target.X,
                LastTargetY = target.Y,
                Speed = speed,
                TargetBalloonId = target.Id,
                IsFromSkill = isFromSkill
            });
        }

        private void TickSimProjectiles()
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                SimProjectile p = _projectiles[i];
                int tIdx = FindBalloonIndexById(p.TargetBalloonId);
                if (tIdx >= 0)
                {
                    p.LastTargetX = _balloons[tIdx].X;
                    p.LastTargetY = _balloons[tIdx].Y;
                }

                float dx = p.LastTargetX - p.X;
                float dy = p.LastTargetY - p.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                float step = p.Speed * FixedDt;

                if (dist <= step || dist <= 0.18f)
                {
                    ImpactProjectile(p, tIdx);
                    _projectiles.RemoveAt(i);
                }
                else
                {
                    float inv = 1f / dist;
                    p.X += dx * inv * step;
                    p.Y += dy * inv * step;
                    _projectiles[i] = p;
                }
            }
        }

        private void ImpactProjectile(SimProjectile p, int directTargetIdx)
        {
            if (p.SourceType == TowerType.Bomb)
            {
                float radius = TowerStatsTable.GetSplashRadius(TowerType.Bomb, p.PowerUpLevel) * p.RadiusMultiplier;
                FindBalloonsInRadius(p.LastTargetX, p.LastTargetY, radius, _queryIndices);
                ApplyDamageToIndices(_queryIndices, p.Damage, DamageSourceType.Explosive, p.TowerOwnerIdx, p.IsFromSkill, 0f, 0f);
            }
            else if (p.SourceType == TowerType.Ice)
            {
                float radius = TowerStatsTable.GetSplashRadius(TowerType.Ice, p.PowerUpLevel) * p.RadiusMultiplier;
                float slowDur = TowerStatsTable.GetSlowDuration(p.PowerUpLevel);
                FindBalloonsInRadius(p.LastTargetX, p.LastTargetY, radius, _queryIndices);
                // Iterate descending by ID or snapshot indices carefully since DamageBalloonByIndex may swap/remove
                ApplyIceBasicToIndices(_queryIndices, p.Damage, p.PowerUpLevel, slowDur, p.TowerOwnerIdx, p.IsFromSkill);
            }
            else
            {
                if (directTargetIdx >= 0)
                {
                    DamageSourceType src = p.ForceArmorBonus ? DamageSourceType.Piercing : DamageSourceType.Physical;
                    DamageBalloonAt(directTargetIdx, p.Damage, src, p.TowerOwnerIdx, p.IsFromSkill, 0f, 0f);
                }
            }
        }

        private void FireLightningChain(float ox, float oy, int firstIdx, float damage, int maxTargets, int ownerIdx, bool isFromSkill)
        {
            float chainRadius = TowerStatsTable.GetChainRadius();
            _chainVisited.Clear();
            _scratchIds.Clear();

            int currentIdx = firstIdx;
            for (int step = 0; step < maxTargets && currentIdx >= 0; step++)
            {
                SimBalloon cur = _balloons[currentIdx];
                _chainVisited.Add(cur.Id);
                _scratchIds.Add(cur.Id);

                int nextIdx = -1;
                if (step + 1 < maxTargets)
                {
                    float rSq = chainRadius * chainRadius;
                    float bestDSq = float.MaxValue;
                    for (int i = 0; i < _balloons.Count; i++)
                    {
                        SimBalloon cand = _balloons[i];
                        if (_chainVisited.Contains(cand.Id)) continue;
                        float dx = cand.X - cur.X;
                        float dy = cand.Y - cur.Y;
                        float dSq = dx * dx + dy * dy;
                        if (dSq <= rSq && dSq < bestDSq)
                        {
                            bestDSq = dSq;
                            nextIdx = i;
                        }
                    }
                }
                currentIdx = nextIdx;
            }

            for (int i = 0; i < _scratchIds.Count; i++)
            {
                int idx = FindBalloonIndexById(_scratchIds[i]);
                if (idx >= 0)
                {
                    DamageBalloonAt(idx, damage, DamageSourceType.Electric, ownerIdx, isFromSkill, 0f, 0f);
                }
            }
        }

        private void ApplyIceBasicToIndices(List<int> indices, float rawDmg, int powerUpLv, float slowDur, int ownerIdx, bool isFromSkill)
        {
            if (indices.Count == 0) return;
            _scratchIds.Clear();
            for (int i = 0; i < indices.Count; i++) _scratchIds.Add(_balloons[indices[i]].Id);

            for (int i = 0; i < _scratchIds.Count; i++)
            {
                int idx = FindBalloonIndexById(_scratchIds[i]);
                if (idx >= 0)
                {
                    float slow = TowerStatsTable.GetSlowFactor(powerUpLv, _balloons[idx].Tier);
                    DamageBalloonAt(idx, rawDmg, DamageSourceType.Frost, ownerIdx, isFromSkill, slow, slowDur);
                }
            }
        }

        private void ApplyFrostSkill(List<int> indices, float rawDmg, float baseSlow, float slowDur, int ownerIdx, float damageAmpBonus = 0f, float damageAmpDur = 0f)
        {
            if (indices.Count == 0) return;
            _scratchIds.Clear();
            for (int i = 0; i < indices.Count; i++) _scratchIds.Add(_balloons[indices[i]].Id);

            for (int i = 0; i < _scratchIds.Count; i++)
            {
                int idx = FindBalloonIndexById(_scratchIds[i]);
                if (idx >= 0)
                {
                    float slow = baseSlow * (1f - BalloonLayerLogic.GetSlowResistance(_balloons[idx].Tier));
                    DamageBalloonAt(idx, rawDmg, DamageSourceType.Frost, ownerIdx, true, slow, slowDur, damageAmpBonus, damageAmpDur);
                }
            }
        }

        private void ApplyDamageToIndices(List<int> indices, float rawDmg, DamageSourceType src, int ownerIdx, bool isFromSkill, float slowFactor, float slowDur, float damageAmpBonus = 0f, float damageAmpDur = 0f)
        {
            if (indices.Count == 0) return;
            _scratchIds.Clear();
            for (int i = 0; i < indices.Count; i++) _scratchIds.Add(_balloons[indices[i]].Id);

            for (int i = 0; i < _scratchIds.Count; i++)
            {
                int idx = FindBalloonIndexById(_scratchIds[i]);
                if (idx >= 0)
                {
                    DamageBalloonAt(idx, rawDmg, src, ownerIdx, isFromSkill, slowFactor, slowDur, damageAmpBonus, damageAmpDur);
                }
            }
        }

        private void DamageBalloonAt(int idx, float rawDamage, DamageSourceType source, int ownerIdx, bool isFromSkill, float slowFactor, float slowDur, float damageAmpBonus = 0f, float damageAmpDur = 0f)
        {
            SimBalloon b = _balloons[idx];
            BalloonTier prevTier = b.Tier;
            float amplifiedRaw = rawDamage * (1f + Math.Max(0f, b.DamageAmpBonus));

            DamageOutcome outcome = BalloonLayerLogic.ApplyDamage(
                b.Tier,
                b.CurrentHp,
                amplifiedRaw,
                source,
                b.SplitCount,
                b.SpReward);

            float actualMult = BalloonLayerLogic.GetDamageMultiplier(prevTier, source);
            float effectiveDmg = amplifiedRaw * actualMult;
            if (effectiveDmg > 0f && ownerIdx >= 0 && ownerIdx < 5)
            {
                _result.DamageByTower[ownerIdx] += effectiveDmg;
                if (isFromSkill) _result.SkillDamageTotal += effectiveDmg;
            }

            if (outcome.SpEarned > 0)
            {
                AddSp(outcome.SpEarned);
            }

            if (outcome.IsDestroyed)
            {
                if (prevTier == BalloonTier.Moab) _result.MoabKills++;
                else if (prevTier == BalloonTier.Bfb) _result.BfbKills++;
                else if (prevTier == BalloonTier.Zomg) _result.ZomgKills++;

                int wpIdx = b.WaypointIdx;
                float dist = b.PathDistance;
                float bx = b.X;
                float by = b.Y;
                int childCount = outcome.SplitChildCount;
                BalloonTier childTier = outcome.SplitChildTier;

                _balloons.RemoveAt(idx);

                if (childCount > 0)
                {
                    float backX = -1f;
                    float backY = 0f;
                    if (wpIdx > 0 && wpIdx < _wpX.Length)
                    {
                        float dx = _wpX[wpIdx] - _wpX[wpIdx - 1];
                        float dy = _wpY[wpIdx] - _wpY[wpIdx - 1];
                        float len = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (len > 0.0001f)
                        {
                            backX = -dx / len;
                            backY = -dy / len;
                        }
                    }

                    float childBossHp = childTier == BalloonTier.Bfb ? BalloonLayerLogic.SplitBfbHp : (childTier == BalloonTier.Moab ? BalloonLayerLogic.SplitMoabHp : -1f);
                    int childSplit = childTier == BalloonTier.Bfb ? 2 : (childTier == BalloonTier.Moab ? 2 : 0);
                    int childReward = childTier == BalloonTier.Bfb ? 300 : (childTier == BalloonTier.Moab ? 100 : 0);

                    for (int c = 0; c < childCount; c++)
                    {
                        float stagger = (c - (childCount - 1) * 0.5f) * 0.30f;
                        float cx = bx + backX * Math.Abs(stagger);
                        float cy = by + backY * Math.Abs(stagger) + stagger * 0.25f;
                        SpawnSimBalloon(childTier, childBossHp, childSplit, childReward, wpIdx, cx, cy, dist - Math.Abs(stagger));
                        if (slowFactor > 0f || damageAmpBonus > 0f)
                        {
                            SimBalloon child = _balloons[_balloons.Count - 1];
                            if (slowFactor > 0f && slowFactor >= child.SlowFactor)
                            {
                                child.SlowFactor = slowFactor;
                                child.SlowTimer = Math.Max(child.SlowTimer, slowDur);
                            }
                            if (damageAmpBonus > 0f && damageAmpDur > 0f)
                            {
                                if (damageAmpBonus >= child.DamageAmpBonus)
                                {
                                    child.DamageAmpBonus = damageAmpBonus;
                                    child.DamageAmpTimer = Math.Max(child.DamageAmpTimer, damageAmpDur);
                                }
                                else
                                {
                                    child.DamageAmpTimer = Math.Max(child.DamageAmpTimer, damageAmpDur * 0.5f);
                                }
                            }
                            _balloons[_balloons.Count - 1] = child;
                        }
                    }
                }
            }
            else
            {
                if (outcome.ResultingTier != b.Tier)
                {
                    b.Tier = outcome.ResultingTier;
                    b.BaseSpeed = BalloonLayerLogic.GetMoveSpeed(b.Tier);
                }
                b.CurrentHp = outcome.RemainingHp;
                if (b.CurrentHp > b.MaxHp) b.MaxHp = b.CurrentHp;

                if (slowFactor > 0f && slowFactor >= b.SlowFactor)
                {
                    b.SlowFactor = slowFactor;
                    b.SlowTimer = Math.Max(b.SlowTimer, slowDur);
                }
                if (damageAmpBonus > 0f && damageAmpDur > 0f)
                {
                    if (damageAmpBonus >= b.DamageAmpBonus)
                    {
                        b.DamageAmpBonus = damageAmpBonus;
                        b.DamageAmpTimer = Math.Max(b.DamageAmpTimer, damageAmpDur);
                    }
                    else
                    {
                        b.DamageAmpTimer = Math.Max(b.DamageAmpTimer, damageAmpDur * 0.5f);
                    }
                }
                _balloons[idx] = b;
            }
        }

        private int FindBalloonIndexById(int id)
        {
            for (int i = 0; i < _balloons.Count; i++)
            {
                if (_balloons[i].Id == id) return i;
            }
            return -1;
        }

        private int FindTargetIndex(float ox, float oy, float range, TargetingMode mode)
        {
            float rangeSq = range * range;
            int bestIdx = -1;
            float bestScore = float.MinValue;

            for (int i = 0; i < _balloons.Count; i++)
            {
                SimBalloon b = _balloons[i];
                float dx = b.X - ox;
                float dy = b.Y - oy;
                float dSq = dx * dx + dy * dy;
                if (dSq > rangeSq) continue;

                float score;
                switch (mode)
                {
                    case TargetingMode.Strong:
                        score = BalloonLayerLogic.GetThreatRank(b.Tier) * 100000f + b.CurrentHp * 10f + b.PathDistance;
                        break;
                    case TargetingMode.Close:
                        score = -dSq;
                        break;
                    default:
                        score = b.PathDistance;
                        break;
                }

                if (bestIdx < 0 || score > bestScore)
                {
                    bestIdx = i;
                    bestScore = score;
                }
            }

            return bestIdx;
        }

        private void FindBalloonsInRadius(float cx, float cy, float radius, List<int> results)
        {
            results.Clear();
            float rSq = radius * radius;
            for (int i = 0; i < _balloons.Count; i++)
            {
                float dx = _balloons[i].X - cx;
                float dy = _balloons[i].Y - cy;
                if (dx * dx + dy * dy <= rSq)
                {
                    results.Add(i);
                }
            }
        }

        private void FindStrongestTargets(float ox, float oy, float range, int maxCount, List<int> results)
        {
            results.Clear();
            if (maxCount <= 0) return;

            float rangeSq = range * range;
            for (int i = 0; i < _balloons.Count; i++)
            {
                float dx = _balloons[i].X - ox;
                float dy = _balloons[i].Y - oy;
                if (dx * dx + dy * dy <= rangeSq)
                {
                    results.Add(i);
                }
            }

            results.Sort((ia, ib) =>
            {
                SimBalloon a = _balloons[ia];
                SimBalloon b = _balloons[ib];
                float sa = BalloonLayerLogic.GetThreatRank(a.Tier) * 100000f + a.CurrentHp * 10f + a.PathDistance;
                float sb = BalloonLayerLogic.GetThreatRank(b.Tier) * 100000f + b.CurrentHp * 10f + b.PathDistance;
                return sb.CompareTo(sa);
            });

            if (results.Count > maxCount)
            {
                results.RemoveRange(maxCount, results.Count - maxCount);
            }
        }

        private void RecordBoardPeaks()
        {
            int primePips = 0;
            for (int s = 0; s < GridMapDefinition.SlotCount; s++)
            {
                TowerUnit u = _board.GetSlot(s);
                if (u == null) continue;
                if (u.Pip > _result.PeakMaxPip) _result.PeakMaxPip = u.Pip;
                if (_board.IsPrimeSlot(s)) primePips += u.Pip;
            }
            if (primePips > _result.PeakPrimePips) _result.PeakPrimePips = primePips;
        }

        private WaveCheckpointStat CaptureCheckpoint()
        {
            int totalPips = 0;
            int maxPip = 0;
            for (int s = 0; s < GridMapDefinition.SlotCount; s++)
            {
                TowerUnit u = _board.GetSlot(s);
                if (u == null) continue;
                totalPips += u.Pip;
                if (u.Pip > maxPip) maxPip = u.Pip;
            }

            int upgradeSum = 0;
            for (int t = 0; t < 5; t++)
            {
                upgradeSum += _economy.GetPowerUpLevel((TowerType)t);
            }

            return new WaveCheckpointStat
            {
                Reached = true,
                SpEarnedSoFar = _totalSpEarned,
                TotalBoardPips = totalPips,
                MaxPip = maxPip,
                UpgradeSum = upgradeSum,
                LivesRemaining = _economy.Lives
            };
        }
    }
}
