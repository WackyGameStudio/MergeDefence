using System;
using System.Collections.Generic;
using MergeDefence.Core;
using NUnit.Framework;

namespace MergeDefence.Tests.EditMode
{
    public class CoreRulesTests
    {
        [Test]
        public void GridMap_DimensionsAndCounts_MatchGdd()
        {
            Assert.AreEqual(16, GridMapDefinition.Width);
            Assert.AreEqual(7, GridMapDefinition.Height);
            Assert.AreEqual(34, GridMapDefinition.PathCells.Count);
            Assert.AreEqual(66, GridMapDefinition.SlotCount);
            Assert.AreEqual(BoardState.SlotCount, GridMapDefinition.SlotCount);

            var pathSet = new HashSet<GridCoord>(GridMapDefinition.PathCells);
            var uniqueSlots = new HashSet<GridCoord>();
            int primeCount = 0;
            for (int i = 0; i < GridMapDefinition.SlotCount; i++)
            {
                GridCoord c = GridMapDefinition.GetSlotCoord(i);
                Assert.IsTrue(uniqueSlots.Add(c), $"Duplicate slot coordinate: {c}");
                Assert.IsFalse(pathSet.Contains(c), $"Slot coordinate overlaps path: {c}");
                Assert.AreEqual(TileType.TowerSlot, GridMapDefinition.GetTile(c.X, c.Y));
                Assert.AreEqual(i, GridMapDefinition.GetSlotIndex(c));
                if (GridMapDefinition.IsPrimeSlot(c))
                {
                    primeCount++;
                }

                (float wx, float wy) = GridMapDefinition.CellToWorld(c);
                Assert.IsTrue(GridMapDefinition.TryWorldToCell(wx, wy, out GridCoord roundTrip));
                Assert.AreEqual(c, roundTrip);
            }

            Assert.AreEqual(10, primeCount);
            Assert.AreEqual(new GridCoord(0, 5), GridMapDefinition.PathCells[0]);
            Assert.AreEqual(new GridCoord(15, 1), GridMapDefinition.PathCells[GridMapDefinition.PathCells.Count - 1]);
        }

        [Test]
        public void Economy_SummonPowerUpAndPrepReset_WorkAsExpected()
        {
            var eco = new EconomyState();
            Assert.AreEqual(100, eco.Sp);
            Assert.AreEqual(20, eco.Lives);
            Assert.AreEqual(10, eco.GetSummonCost());

            var board = new BoardState(new Random(42));
            Assert.IsTrue(board.TrySummonRandom(eco, out _, out TowerUnit first));
            Assert.AreEqual(1, first.Pip);
            Assert.AreEqual(90, eco.Sp);
            Assert.AreEqual(EconomyState.BaseSummonCost + EconomyState.SummonCostStep, eco.GetSummonCost());

            eco.AddSp(20000);
            int[] expectedCosts = { 100, 180, 280, 420, 600, 850, 1150, 1550, 2100 };
            for (int step = 0; step < expectedCosts.Length; step++)
            {
                Assert.AreEqual(expectedCosts[step], eco.GetPowerUpCost(TowerType.Dart));
                Assert.IsTrue(eco.TryPowerUp(TowerType.Dart));
                Assert.AreEqual(step + 2, eco.GetPowerUpLevel(TowerType.Dart));
            }
            Assert.AreEqual(EconomyState.MaxPowerUpLevel, eco.GetPowerUpLevel(TowerType.Dart));
            Assert.AreEqual(-1, eco.GetPowerUpCost(TowerType.Dart));
            Assert.IsFalse(eco.TryPowerUp(TowerType.Dart));

            float prevPow = 0f;
            for (int lv = 1; lv <= EconomyState.MaxPowerUpLevel; lv++)
            {
                float pow = TowerStatsTable.GetLevelPowerMultiplier(lv);
                Assert.Greater(pow, prevPow);
                prevPow = pow;
            }
            Assert.Less(TowerStatsTable.GetLevelPowerMultiplier(EconomyState.MaxPowerUpLevel), 6.5f);

            Assert.AreEqual(2, eco.FreeRelocatesRemaining);
            Assert.AreEqual(0, eco.GetNextRelocateCost());
            Assert.IsTrue(eco.TryConsumeRelocate());
            Assert.AreEqual(1, eco.FreeRelocatesRemaining);
            Assert.AreEqual(0, eco.GetNextRelocateCost());
            Assert.IsTrue(eco.TryConsumeRelocate());
            Assert.AreEqual(0, eco.FreeRelocatesRemaining);
            Assert.AreEqual(-1, eco.GetNextRelocateCost());
            Assert.IsFalse(eco.TryConsumeRelocate());

            Assert.AreEqual(15, eco.GetNextShuffleCost());
            Assert.IsTrue(eco.TryConsumeShuffle());
            Assert.AreEqual(25, eco.GetNextShuffleCost());

            eco.ResetPrepPhaseCounters();
            Assert.AreEqual(2, eco.FreeRelocatesRemaining);
            Assert.AreEqual(0, eco.GetNextRelocateCost());
            Assert.AreEqual(15, eco.GetNextShuffleCost());
        }

        [Test]
        public void StandardMerge_MergesIntoPipPlusOne_AndBlocksPip7()
        {
            var board = new BoardState(new Random(123));
            var eco = new EconomyState();

            board.SetSlotForTest(0, TowerType.Dart, 2);
            board.SetSlotForTest(5, TowerType.Dart, 2);

            Assert.IsTrue(board.TryExecuteDrag(0, 5, GamePhase.Combat, eco, out DragActionType action, out TowerUnit result));
            Assert.AreEqual(DragActionType.StandardMerge, action);
            Assert.IsNull(board.GetSlot(0));
            Assert.IsNotNull(board.GetSlot(5));
            Assert.AreEqual(3, result.Pip);
            Assert.AreEqual(100, eco.Sp);

            // Joker + Joker merges normally
            board.SetSlotForTest(1, TowerType.Joker, 3);
            board.SetSlotForTest(2, TowerType.Joker, 3);
            Assert.IsTrue(board.TryExecuteDrag(1, 2, GamePhase.Combat, eco, out DragActionType jokerMerge, out TowerUnit jokerRes));
            Assert.AreEqual(DragActionType.StandardMerge, jokerMerge);
            Assert.AreEqual(4, jokerRes.Pip);

            // Pip 7 cannot merge
            board.SetSlotForTest(3, TowerType.Bomb, 7);
            board.SetSlotForTest(4, TowerType.Bomb, 7);
            DragEvaluation eval7 = board.EvaluateDrag(3, 4, GamePhase.Combat, eco);
            Assert.AreEqual(DragActionType.None, eval7.Action);
            Assert.IsFalse(eval7.IsAllowed);
        }

        [Test]
        public void JokerCopy_DuplicatesTargetTypeInPlace_EvenAtPip7_AndIsOneWay()
        {
            var board = new BoardState(new Random(77));
            var eco = new EconomyState();

            board.SetSlotForTest(0, TowerType.Joker, 7);
            board.SetSlotForTest(6, TowerType.Bomb, 7);

            // Dragging Dart/Bomb onto Joker is NOT Joker Copy
            DragEvaluation reverse = board.EvaluateDrag(6, 0, GamePhase.Combat, eco);
            Assert.IsFalse(reverse.IsAllowed);

            // Dragging Joker(7) onto Bomb(7) copies Bomb onto Joker slot and leaves Bomb intact
            Assert.IsTrue(board.TryExecuteDrag(0, 6, GamePhase.Combat, eco, out DragActionType action, out TowerUnit affected));
            Assert.AreEqual(DragActionType.JokerCopy, action);
            Assert.AreEqual(TowerType.Bomb, board.GetSlot(0).Type);
            Assert.AreEqual(7, board.GetSlot(0).Pip);
            Assert.AreEqual(TowerType.Bomb, board.GetSlot(6).Type);
            Assert.AreEqual(7, board.GetSlot(6).Pip);
            Assert.AreSame(board.GetSlot(0), affected);
        }

        [Test]
        public void RelocationAndShuffle_BlockedInCombat_WorkWithRerollCostsInPrep()
        {
            var board = new BoardState(new Random(99));
            var eco = new EconomyState(startingSp: 100);

            board.SetSlotForTest(8, TowerType.Dart, 1);
            board.SetSlotForTest(9, TowerType.Bomb, 2);

            // Combat phase blocks move, swap, and prime shuffle
            Assert.IsFalse(board.EvaluateDrag(8, 0, GamePhase.Combat, eco).IsAllowed);
            Assert.IsFalse(board.EvaluateDrag(8, 9, GamePhase.Combat, eco).IsAllowed);
            Assert.IsFalse(board.TryShufflePrimeSlots(GamePhase.Combat, eco));

            // Prep phase: 1st move (8 -> 0) and 2nd swap (0 <-> 9) are free (0 SP); 3rd move is blocked
            Assert.IsTrue(board.TryExecuteDrag(8, 0, GamePhase.Prep, eco, out DragActionType moveAction, out _));
            Assert.AreEqual(DragActionType.RelocateMove, moveAction);
            Assert.IsNull(board.GetSlot(8));
            Assert.AreEqual(TowerType.Dart, board.GetSlot(0).Type);
            Assert.AreEqual(100, eco.Sp);
            Assert.AreEqual(1, eco.FreeRelocatesRemaining);

            // 2nd relocate (swap slot 0 Dart with slot 9 Bomb) is free (0 SP)
            Assert.IsTrue(board.TryExecuteDrag(0, 9, GamePhase.Prep, eco, out DragActionType swapAction, out _));
            Assert.AreEqual(DragActionType.RelocateSwap, swapAction);
            Assert.AreEqual(TowerType.Bomb, board.GetSlot(0).Type);
            Assert.AreEqual(TowerType.Dart, board.GetSlot(9).Type);
            Assert.AreEqual(100, eco.Sp);
            Assert.AreEqual(0, eco.FreeRelocatesRemaining);

            // 3rd relocate in same Prep turn is blocked
            Assert.AreEqual(-1, eco.GetNextRelocateCost());
            Assert.IsFalse(board.EvaluateDrag(9, 8, GamePhase.Prep, eco).IsAllowed);
            Assert.IsFalse(board.TryExecuteDrag(9, 8, GamePhase.Prep, eco, out _, out _));
            Assert.AreEqual(100, eco.Sp);

            // Prime slot shuffle in Prep costs 15 -> 25, keeps towers in place, and moves Prime slot
            int primeBefore = -1;
            for (int i = 0; i < BoardState.SlotCount; i++)
            {
                if (board.IsPrimeSlot(i)) { primeBefore = i; break; }
            }
            Assert.GreaterOrEqual(primeBefore, 0);
            int bombId = board.GetSlot(0).Id;
            int dartId = board.GetSlot(9).Id;

            Assert.IsTrue(board.TryShufflePrimeSlots(GamePhase.Prep, eco));
            Assert.AreEqual(85, eco.Sp);
            Assert.AreEqual(25, eco.GetNextShuffleCost());
            Assert.AreEqual(1, board.PrimeSlotCount);
            Assert.AreEqual(bombId, board.GetSlot(0).Id);
            Assert.AreEqual(dartId, board.GetSlot(9).Id);

            int primeAfter = -1;
            for (int i = 0; i < BoardState.SlotCount; i++)
            {
                if (board.IsPrimeSlot(i)) { primeAfter = i; break; }
            }
            Assert.AreNotEqual(primeBefore, primeAfter);
        }

        [Test]
        public void PrimeSlots_StartWithOne_GrowEvery10Waves_AndGrantCombatBuffs()
        {
            var board = new BoardState(new Random(123));
            Assert.AreEqual(BoardState.InitialPrimeSlotCount, board.PrimeSlotCount);
            Assert.AreEqual(1, board.PrimeSlotCount);

            var seen = new HashSet<int>();
            for (int i = 0; i < BoardState.SlotCount; i++)
            {
                if (board.IsPrimeSlot(i)) seen.Add(i);
            }
            Assert.AreEqual(1, seen.Count);

            // Simulate +1 Prime slot added at Wave 10, 20, 30
            for (int w = 1; w <= 3; w++)
            {
                Assert.IsTrue(board.TryAddRandomPrimeSlot(out int added));
                Assert.IsTrue(seen.Add(added), "Added Prime slot must not duplicate an existing Prime slot");
                Assert.IsTrue(board.IsPrimeSlot(added));
                Assert.AreEqual(1 + w, board.PrimeSlotCount);
            }

            // Combat stat multipliers on Prime slots (+15% DMG, +10% RNG)
            float baseDmg = TowerStatsTable.GetDamage(TowerType.Dart, 1, 3, false);
            float primeDmg = TowerStatsTable.GetDamage(TowerType.Dart, 1, 3, true);
            Assert.AreEqual(baseDmg * TowerStatsTable.PrimeDamageMultiplier, primeDmg, 0.0001f);

            float baseRng = TowerStatsTable.GetRange(TowerType.Dart, 1, false);
            float primeRng = TowerStatsTable.GetRange(TowerType.Dart, 1, true);
            Assert.AreEqual(baseRng * TowerStatsTable.PrimeRangeMultiplier, primeRng, 0.0001f);
        }

        [Test]
        public void BalloonDamage_HandlesAccumulationOverkillArmorAndSplits()
        {
            // 0.5 Ice damage on Red reduces layer HP to 0.5 without popping; next 0.5 pops
            DamageOutcome ice1 = BalloonLayerLogic.ApplyDamage(BalloonTier.Red, 1.0f, 0.5f, false);
            Assert.IsFalse(ice1.IsDestroyed);
            Assert.AreEqual(0, ice1.LayersPopped);
            Assert.AreEqual(0.5f, ice1.RemainingHp, 0.001f);

            DamageOutcome ice2 = BalloonLayerLogic.ApplyDamage(ice1.ResultingTier, ice1.RemainingHp, 0.5f, false);
            Assert.IsTrue(ice2.IsDestroyed);
            Assert.AreEqual(1, ice2.LayersPopped);
            Assert.AreEqual(3, ice2.SpEarned);

            // 3.0 damage on Green destroys all 3 layers (+9 SP)
            DamageOutcome greenPop = BalloonLayerLogic.ApplyDamage(BalloonTier.Green, 1.0f, 3.0f, false);
            Assert.IsTrue(greenPop.IsDestroyed);
            Assert.AreEqual(3, greenPop.LayersPopped);
            Assert.AreEqual(9, greenPop.SpEarned);

            // 2.0 damage on Pink drops to Green (+6 SP)
            DamageOutcome pinkDrop = BalloonLayerLogic.ApplyDamage(BalloonTier.Pink, 1.0f, 2.0f, false);
            Assert.IsFalse(pinkDrop.IsDestroyed);
            Assert.AreEqual(BalloonTier.Green, pinkDrop.ResultingTier);
            Assert.AreEqual(2, pinkDrop.LayersPopped);
            Assert.AreEqual(6, pinkDrop.SpEarned);

            // Ceramic takes 2x damage from Bomb (10 -> 6 -> 2 -> split into 2 Pink)
            DamageOutcome ceram1 = BalloonLayerLogic.ApplyDamage(BalloonTier.Ceramic, 10.0f, 2.0f, DamageSourceType.Explosive);
            Assert.IsFalse(ceram1.IsDestroyed);
            Assert.AreEqual(6.0f, ceram1.RemainingHp, 0.001f);

            DamageOutcome ceram2 = BalloonLayerLogic.ApplyDamage(BalloonTier.Ceramic, ceram1.RemainingHp, 3.0f, DamageSourceType.Explosive);
            Assert.IsTrue(ceram2.IsDestroyed);
            Assert.AreEqual(18, ceram2.SpEarned);
            Assert.AreEqual(BalloonTier.Pink, ceram2.SplitChildTier);
            Assert.AreEqual(2, ceram2.SplitChildCount);

            // MOAB splits into Ceramic x 3
            DamageOutcome moabKill = BalloonLayerLogic.ApplyDamage(BalloonTier.Moab, 10.0f, 10.0f, DamageSourceType.Physical, 3, 150);
            Assert.IsTrue(moabKill.IsDestroyed);
            Assert.AreEqual(150, moabKill.SpEarned);
            Assert.AreEqual(BalloonTier.Ceramic, moabKill.SplitChildTier);
            Assert.AreEqual(3, moabKill.SplitChildCount);
        }

        [Test]
        public void SpecialEnemies_CountersRegenAndBossHierarchy_WorkCorrectly()
        {
            // Lead resists Physical (0.5x) and takes 2x Explosive -> Green x 2
            DamageOutcome leadPhys = BalloonLayerLogic.ApplyDamage(BalloonTier.Lead, 6.0f, 2.0f, DamageSourceType.Physical);
            Assert.IsFalse(leadPhys.IsDestroyed);
            Assert.AreEqual(5.0f, leadPhys.RemainingHp, 0.001f);

            DamageOutcome leadBomb = BalloonLayerLogic.ApplyDamage(BalloonTier.Lead, leadPhys.RemainingHp, 2.5f, DamageSourceType.Explosive);
            Assert.IsTrue(leadBomb.IsDestroyed);
            Assert.AreEqual(14, leadBomb.SpEarned);
            Assert.AreEqual(BalloonTier.Green, leadBomb.SplitChildTier);
            Assert.AreEqual(2, leadBomb.SplitChildCount);

            // Shielded resists Explosive (0.6x) and takes 2.2x Electric -> Pink x 2
            DamageOutcome shExp = BalloonLayerLogic.ApplyDamage(BalloonTier.Shielded, 10.0f, 5.0f, DamageSourceType.Explosive);
            Assert.IsFalse(shExp.IsDestroyed);
            Assert.AreEqual(7.0f, shExp.RemainingHp, 0.001f);

            DamageOutcome shBolt = BalloonLayerLogic.ApplyDamage(BalloonTier.Shielded, shExp.RemainingHp, 3.5f, DamageSourceType.Electric);
            Assert.IsTrue(shBolt.IsDestroyed);
            Assert.AreEqual(BalloonTier.Pink, shBolt.SplitChildTier);

            // Regrow regen slows by 50% when chilled
            Assert.Greater(BalloonLayerLogic.GetRegenRatePerSecond(BalloonTier.Regrow, false), BalloonLayerLogic.GetRegenRatePerSecond(BalloonTier.Regrow, true));

            // 3-tier boss hierarchy splits: ZOMG -> BFB -> MOAB -> Ceramic
            DamageOutcome zomgKill = BalloonLayerLogic.ApplyDamage(BalloonTier.Zomg, 10.0f, 10.0f, DamageSourceType.Physical, 2, 750);
            Assert.AreEqual(BalloonTier.Bfb, zomgKill.SplitChildTier);
            DamageOutcome bfbKill = BalloonLayerLogic.ApplyDamage(BalloonTier.Bfb, 10.0f, 10.0f, DamageSourceType.Physical, 3, 350);
            Assert.AreEqual(BalloonTier.Moab, bfbKill.SplitChildTier);

            Assert.Greater(BalloonLayerLogic.GetThreatRank(BalloonTier.Zomg), BalloonLayerLogic.GetThreatRank(BalloonTier.Bfb));
            Assert.Greater(BalloonLayerLogic.GetThreatRank(BalloonTier.Bfb), BalloonLayerLogic.GetThreatRank(BalloonTier.Moab));
            Assert.Greater(BalloonLayerLogic.GetThreatRank(BalloonTier.Moab), BalloonLayerLogic.GetThreatRank(BalloonTier.Turbo));
        }

        [Test]
        public void WaveDatabase_CoversAll60WavesAndEndlessScaling()
        {
            Assert.AreEqual(50, WaveDatabase.TotalCampaignWaves);
            Assert.AreEqual(60, WaveDatabase.TotalChallengeWaves);
            for (int w = 1; w <= 65; w++)
            {
                WaveDefinition def = WaveDatabase.GetWave(w);
                Assert.AreEqual(w, def.WaveNumber);
                Assert.IsTrue(def.Entries.Count > 0);
                Assert.AreEqual((w % 5) == 0, def.IsBossWave);
            }
        }

        [Test]
        public void TowerSkills_UnlockAndCooldownScaling_MatchGdd()
        {
            int[] expectedCounts = { 0, 0, 1, 1, 2, 2, 3 };
            int[] expectedUnlockPips = { 3, 5, 7 };
            for (int pip = 1; pip <= 7; pip++)
            {
                Assert.AreEqual(expectedCounts[pip - 1], TowerSkillDatabase.GetUnlockedSkillCount(pip));
            }
            Assert.AreEqual(0, TowerSkillDatabase.GetSkillSlotUnlockedAtPip(3));
            Assert.AreEqual(1, TowerSkillDatabase.GetSkillSlotUnlockedAtPip(5));
            Assert.AreEqual(2, TowerSkillDatabase.GetSkillSlotUnlockedAtPip(7));
            Assert.AreEqual(-1, TowerSkillDatabase.GetSkillSlotUnlockedAtPip(4));

            foreach (TowerType t in Enum.GetValues(typeof(TowerType)))
            {
                TowerSkillDefinition[] skills = TowerSkillDatabase.GetSkills(t);
                Assert.AreEqual(3, skills.Length);
                Assert.IsFalse(string.IsNullOrEmpty(TowerSkillDatabase.GetTowerRoleTag(t)));

                for (int s = 0; s < 3; s++)
                {
                    Assert.AreEqual(expectedUnlockPips[s], skills[s].UnlockPip);
                    Assert.IsFalse(string.IsNullOrEmpty(skills[s].Name));
                    Assert.IsFalse(string.IsNullOrEmpty(skills[s].ShortDescription));
                    Assert.Greater(skills[s].CooldownSeconds, 0f);
                }

                float baseCd = skills[0].CooldownSeconds;
                Assert.AreEqual(baseCd, TowerSkillDatabase.GetEffectiveCooldown(t, 0, 5), 0.001f);
                Assert.AreEqual(baseCd * 0.95f, TowerSkillDatabase.GetEffectiveCooldown(t, 0, 6), 0.001f);
                Assert.AreEqual(baseCd * 0.90f, TowerSkillDatabase.GetEffectiveCooldown(t, 0, 7), 0.001f);
            }
        }

        [Test]
        public void Leaderboard_ScoreSortingBadgeAndNicknameSanitization_WorkCorrectly()
        {
            long s50HighLife = LeaderboardScoreCalculator.CalculateScore(50, 19, 100000);
            long s50LowLife = LeaderboardScoreCalculator.CalculateScore(50, 5, 200000);
            long s52 = LeaderboardScoreCalculator.CalculateScore(52, 1, 50000);
            Assert.Greater(s52, s50HighLife);
            Assert.Greater(s50HighLife, s50LowLife);

            Assert.AreEqual("DEFENSE", LeaderboardScoreCalculator.GetModeBadge(42, false, false));
            Assert.AreEqual("CLEAR", LeaderboardScoreCalculator.GetModeBadge(50, false, false));
            Assert.AreEqual("APEX", LeaderboardScoreCalculator.GetModeBadge(55, true, false));
            Assert.AreEqual("APEX MASTER", LeaderboardScoreCalculator.GetModeBadge(60, true, false));
            Assert.AreEqual("ENDLESS", LeaderboardScoreCalculator.GetModeBadge(61, false, true));

            Assert.AreEqual("PLAYER", LeaderboardScoreCalculator.SanitizeNickname("  "));
            Assert.AreEqual("PLAYER", LeaderboardScoreCalculator.SanitizeNickname("a"));
            Assert.AreEqual("DICEHERO1234", LeaderboardScoreCalculator.SanitizeNickname(" DICE,HERO123456<script> "));

            var list = LeaderboardScoreCalculator.CreateDefaultSeedEntries();
            Assert.AreEqual(5, list.Count);
            list.Add(new LeaderboardEntry { id = "me", nickname = "HERO", score = 9999999, clearedWave = 65, playTimeSec = 100f });
            LeaderboardScoreCalculator.SortEntries(list);
            Assert.AreEqual(1, LeaderboardScoreCalculator.FindRank(list, "me"));
        }

        [Test]
        public void Leaderboard_SummaryWindow_PinsTop3AndShowsMyNeighborhoodWithEllipsis()
        {
            var entries300 = new List<LeaderboardEntry>(300);
            for (int i = 0; i < 300; i++)
            {
                entries300.Add(new LeaderboardEntry
                {
                    id = $"p_{i + 1}",
                    nickname = $"P{i + 1}",
                    score = 500000 - i * 1000,
                    clearedWave = 50
                });
            }

            // 1. Rank 230 of 300 -> #1,#2,#3, Ellipsis(225), #229,#230(me),#231,#232
            List<LeaderboardDisplayRow> midRows = LeaderboardScoreCalculator.BuildSummaryRows(entries300, "p_230", 230);
            Assert.AreEqual(8, midRows.Count);
            Assert.AreEqual(1, midRows[0].Rank);
            Assert.AreEqual(2, midRows[1].Rank);
            Assert.AreEqual(3, midRows[2].Rank);
            Assert.IsTrue(midRows[3].IsEllipsis);
            Assert.AreEqual(225, midRows[3].SkippedCount);
            Assert.AreEqual(229, midRows[4].Rank);
            Assert.AreEqual(230, midRows[5].Rank);
            Assert.IsTrue(midRows[5].IsHighlighted);
            Assert.AreEqual(231, midRows[6].Rank);
            Assert.AreEqual(232, midRows[7].Rank);

            // 2. Last rank 300 of 300 -> #1,#2,#3, Ellipsis(293), #297,#298,#299,#300(me)
            List<LeaderboardDisplayRow> tailRows = LeaderboardScoreCalculator.BuildSummaryRows(entries300, "p_300", 300);
            Assert.AreEqual(8, tailRows.Count);
            Assert.IsTrue(tailRows[3].IsEllipsis);
            Assert.AreEqual(293, tailRows[3].SkippedCount);
            Assert.AreEqual(297, tailRows[4].Rank);
            Assert.AreEqual(300, tailRows[7].Rank);
            Assert.IsTrue(tailRows[7].IsHighlighted);

            // 3. Rank 5 -> contiguous #1..#8 with #5 highlighted and no ellipsis
            List<LeaderboardDisplayRow> topRows = LeaderboardScoreCalculator.BuildSummaryRows(entries300, "p_5", 5);
            Assert.AreEqual(8, topRows.Count);
            for (int i = 0; i < 8; i++)
            {
                Assert.IsFalse(topRows[i].IsEllipsis);
                Assert.AreEqual(i + 1, topRows[i].Rank);
                Assert.AreEqual(i == 4, topRows[i].IsHighlighted);
            }

            // 4. Unranked with 20 entries -> contiguous #1..#8
            List<LeaderboardDisplayRow> unrankedRows = LeaderboardScoreCalculator.BuildSummaryRows(entries300.GetRange(0, 20), null, -1);
            Assert.AreEqual(8, unrankedRows.Count);
            for (int i = 0; i < 8; i++)
            {
                Assert.IsFalse(unrankedRows[i].IsEllipsis);
                Assert.AreEqual(i + 1, unrankedRows[i].Rank);
            }

            // 5. Out-of-window rank 230 with 20 loaded entries + fallback entry -> #1,#2,#3, Ellipsis(226), #230(me)
            var fallbackMe = new LeaderboardEntry { id = "me_230", nickname = "ME", score = 12345, clearedWave = 12 };
            List<LeaderboardDisplayRow> fallbackRows = LeaderboardScoreCalculator.BuildSummaryRows(entries300.GetRange(0, 20), "me_230", 230, fallbackMe);
            Assert.AreEqual(5, fallbackRows.Count);
            Assert.IsTrue(fallbackRows[3].IsEllipsis);
            Assert.AreEqual(226, fallbackRows[3].SkippedCount);
            Assert.AreEqual(230, fallbackRows[4].Rank);
            Assert.IsTrue(fallbackRows[4].IsHighlighted);
        }

        [Test]
        public void Localization_SwitchesBetweenKoreanAndEnglish_AndCoversAllTowersAndSkills()
        {
            GameLanguage original = GameLocalization.Current;
            try
            {
                int eventCount = 0;
                void Handler(GameLanguage _) => eventCount++;
                GameLocalization.OnLanguageChanged += Handler;

                GameLocalization.SetLanguage(GameLanguage.Korean);
                Assert.AreEqual(GameLanguage.Korean, GameLocalization.Current);
                Assert.AreEqual("한국어", GameLocalization.L("한국어", "English"));

                foreach (TowerType t in Enum.GetValues(typeof(TowerType)))
                {
                    Assert.IsFalse(string.IsNullOrEmpty(GameLocalization.GetTowerName(t)));
                    Assert.IsFalse(string.IsNullOrEmpty(GameLocalization.GetTowerTitle(t)));
                    Assert.IsFalse(string.IsNullOrEmpty(GameLocalization.GetTowerRoleTag(t)));
                    for (int s = 0; s < TowerSkillDatabase.SkillSlotsPerTower; s++)
                    {
                        Assert.IsFalse(string.IsNullOrEmpty(GameLocalization.GetSkillName(t, s)));
                        Assert.IsFalse(string.IsNullOrEmpty(GameLocalization.GetSkillDescription(t, s)));
                    }
                }
                Assert.AreEqual("극한 도전", GameLocalization.GetModeBadgeLabel("APEX"));
                Assert.AreEqual("ZOMG 타이탄", GameLocalization.GetBossName(BalloonTier.Zomg));

                GameLocalization.ToggleLanguage();
                Assert.AreEqual(GameLanguage.English, GameLocalization.Current);
                Assert.AreEqual("English", GameLocalization.L("한국어", "English"));
                Assert.AreEqual("APEX", GameLocalization.GetModeBadgeLabel("APEX"));
                Assert.AreEqual("ZOMG TITAN", GameLocalization.GetBossName(BalloonTier.Zomg));
                Assert.AreEqual("FIRST", GameLocalization.GetTargetingName(TargetingMode.First));
                Assert.GreaterOrEqual(eventCount, 1);

                GameLocalization.OnLanguageChanged -= Handler;
            }
            finally
            {
                GameLocalization.SetLanguage(original);
            }
        }

        [Test]
        public void AutoMergeBelowPip3_CascadesPip1And2_PreservesPrimeAndBlocksPip3AndJokerCopy()
        {
            var board = new BoardState(new Random(7));
            board.ClearPrimeSlotsForTest();
            board.SetPrimeSlotForTest(0, true);

            // Pip 1 pair on slot 0 (Prime) and slot 1 (non-Prime): result must land on Prime slot 0
            board.SetSlotForTest(0, TowerType.Dart, 1, TargetingMode.Strong);
            board.SetSlotForTest(1, TowerType.Dart, 1, TargetingMode.First);

            // Extra pip 2 pair of same type + pip 3 pair that must NOT be merged + Joker pip 1 next to Bomb pip 1
            board.SetSlotForTest(2, TowerType.Ice, 2, TargetingMode.First);
            board.SetSlotForTest(3, TowerType.Ice, 2, TargetingMode.First);
            board.SetSlotForTest(4, TowerType.Bomb, 3, TargetingMode.First);
            board.SetSlotForTest(5, TowerType.Bomb, 3, TargetingMode.First);
            board.SetSlotForTest(6, TowerType.Joker, 1, TargetingMode.First);
            board.SetSlotForTest(7, TowerType.Bomb, 1, TargetingMode.First);

            Assert.AreEqual(2, board.CountAutoMergePairs(2));

            var records = new List<AutoMergeRecord>();
            int mergedCount = board.AutoMergeBelowPip(3, GamePhase.Prep, records);

            Assert.GreaterOrEqual(mergedCount, 2);
            Assert.AreEqual(mergedCount, records.Count);
            Assert.IsNotNull(board.Slots[0]);
            Assert.AreEqual(TargetingMode.Strong, board.Slots[0].Targeting);
            // Slot 0 became pip 2; if it happened to roll Ice it could cascade, otherwise slot 0 stays >= 2
            Assert.GreaterOrEqual(board.Slots[0].Pip, 2);
            // Pip 3 pair must remain completely untouched
            Assert.IsNotNull(board.Slots[4]);
            Assert.AreEqual(3, board.Slots[4].Pip);
            Assert.AreEqual(TowerType.Bomb, board.Slots[4].Type);
            Assert.IsNotNull(board.Slots[5]);
            Assert.AreEqual(3, board.Slots[5].Pip);
            Assert.AreEqual(TowerType.Bomb, board.Slots[5].Type);
            // Cross-type Joker + Bomb at pip 1 must NOT copy/merge
            Assert.IsNotNull(board.Slots[6]);
            Assert.AreEqual(TowerType.Joker, board.Slots[6].Type);
            Assert.IsNotNull(board.Slots[7]);
            Assert.AreEqual(TowerType.Bomb, board.Slots[7].Type);
            // No pip 1-2 pairs remain after auto-merge
            Assert.AreEqual(0, board.CountAutoMergePairs(2));
            Assert.IsFalse(board.TryAutoMergeOnePairBelowPip(3, GamePhase.Prep, out _));

            // Step-by-step verification: merges exactly 1 pair per call (pip 1 before pip 2)
            var stepBoard = new BoardState(new Random(11));
            stepBoard.SetSlotForTest(0, TowerType.Dart, 1, TargetingMode.First);
            stepBoard.SetSlotForTest(1, TowerType.Dart, 1, TargetingMode.First);
            stepBoard.SetSlotForTest(2, TowerType.Ice, 2, TargetingMode.First);
            stepBoard.SetSlotForTest(3, TowerType.Ice, 2, TargetingMode.First);
            Assert.AreEqual(2, stepBoard.CountAutoMergePairs(2));

            Assert.IsTrue(stepBoard.TryAutoMergeOnePairBelowPip(3, GamePhase.Prep, out AutoMergeRecord step1));
            Assert.AreEqual(2, step1.ResultTower.Pip);
            Assert.AreEqual(3, stepBoard.OccupiedCount);

            Assert.IsTrue(stepBoard.TryAutoMergeOnePairBelowPip(3, GamePhase.Prep, out AutoMergeRecord step2));
            Assert.AreEqual(3, step2.ResultTower.Pip);
            Assert.AreEqual(2, stepBoard.OccupiedCount);

            Assert.IsFalse(stepBoard.TryAutoMergeOnePairBelowPip(3, GamePhase.Prep, out _));

            // Max-3 disjoint batch verification: 4 pairs available -> returns 3 disjoint pairs (6 unique slots) + leaves 4th for next batch
            var batchBoard = new BoardState(new Random(29));
            batchBoard.ClearPrimeSlotsForTest();
            batchBoard.SetPrimeSlotForTest(10, true);
            batchBoard.SetSlotForTest(0, TowerType.Dart, 1, TargetingMode.First);
            batchBoard.SetSlotForTest(10, TowerType.Dart, 1, TargetingMode.Strong);
            batchBoard.SetSlotForTest(2, TowerType.Bomb, 1, TargetingMode.First);
            batchBoard.SetSlotForTest(3, TowerType.Bomb, 1, TargetingMode.First);
            batchBoard.SetSlotForTest(4, TowerType.Ice, 1, TargetingMode.First);
            batchBoard.SetSlotForTest(5, TowerType.Ice, 1, TargetingMode.First);
            batchBoard.SetSlotForTest(6, TowerType.Lightning, 2, TargetingMode.First);
            batchBoard.SetSlotForTest(7, TowerType.Lightning, 2, TargetingMode.First);

            var batch = new List<AutoMergePairCandidate>(3);
            int found = batchBoard.FindAutoMergeBatchBelowPip(3, GamePhase.Prep, 3, batch);
            Assert.AreEqual(3, found);
            Assert.AreEqual(10, batch[0].ToSlot); // Prime slot preserved as destination

            var uniqueSlots = new HashSet<int>();
            for (int i = 0; i < batch.Count; i++)
            {
                Assert.IsTrue(uniqueSlots.Add(batch[i].FromSlot));
                Assert.IsTrue(uniqueSlots.Add(batch[i].ToSlot));
                Assert.IsTrue(batchBoard.TryExecuteAutoMergePair(batch[i].FromSlot, batch[i].ToSlot, 3, GamePhase.Prep, out _));
            }
            Assert.AreEqual(6, uniqueSlots.Count);

            // Remaining 4th pair (Lightning pip 2) is picked up in the next batch
            int secondFound = batchBoard.FindAutoMergeBatchBelowPip(3, GamePhase.Prep, 3, batch);
            Assert.AreEqual(1, secondFound);
            Assert.AreEqual(TowerType.Lightning, batch[0].Type);
            Assert.AreEqual(2, batch[0].Pip);
        }
    }
}
