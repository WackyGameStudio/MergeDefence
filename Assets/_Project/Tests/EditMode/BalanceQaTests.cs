using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using MergeDefence.Core;
using NUnit.Framework;
using UnityEngine;

namespace MergeDefence.Tests.EditMode
{
    public sealed class BalanceQaTests
    {
        private const int PairedSeedCount = 100;
        private const int SeedStart = 1001;

        private static string GetProjectRoot()
        {
            return Directory.GetParent(Application.dataPath).FullName;
        }

        private static float EstimateWaveHpBudget(int waveNumber)
        {
            WaveDefinition wave = WaveDatabase.GetWave(waveNumber);
            float total = 0f;
            for (int i = 0; i < wave.Entries.Count; i++)
            {
                WaveSpawnEntry e = wave.Entries[i];
                float hp = BalloonLayerLogic.GetInitialHp(e.Tier, e.BossHp);
                if (e.Tier == BalloonTier.Zomg)
                {
                    hp += e.BossSplitCount * (1200f + 2f * 220f);
                }
                else if (e.Tier == BalloonTier.Bfb)
                {
                    hp += e.BossSplitCount * 220f;
                }
                else if (e.Tier == BalloonTier.Moab)
                {
                    hp += e.BossSplitCount * 10f;
                }
                total += hp * e.Count;
            }
            return total;
        }

        [Test]
        public void StaticBudget_Waves1To60_AreValidAndMonotonic()
        {
            float act1Budget = 0f;
            float act5Budget = 0f;
            float act6Budget = 0f;

            for (int w = 1; w <= WaveDatabase.TotalChallengeWaves; w++)
            {
                WaveDefinition def = WaveDatabase.GetWave(w);
                Assert.AreEqual(w, def.WaveNumber);
                Assert.Greater(def.Entries.Count, 0, $"Wave {w} has no spawn entries");
                Assert.Greater(def.ClearBonusSp, 0, $"Wave {w} clear bonus must be positive");
                Assert.AreEqual((w % 5) == 0, def.IsBossWave, $"Wave {w} boss flag mismatch");

                float budget = EstimateWaveHpBudget(w);
                Assert.Greater(budget, 0f, $"Wave {w} HP budget must be positive");

                if (w <= 10) act1Budget += budget;
                else if (w >= 41 && w <= 50) act5Budget += budget;
                else if (w >= 51) act6Budget += budget;
            }

            Assert.Greater(act5Budget, act1Budget * 20f, "Act 5 (W41-50) should greatly exceed Act 1 HP budget");
            Assert.Greater(act6Budget, act5Budget * 1.5f, "Act 6 Apex (W51-60) should escalate sharply beyond Act 5");
            Assert.Greater(EstimateWaveHpBudget(60), EstimateWaveHpBudget(50) * 1.8f, "Wave 60 Apex boss budget must dwarf Wave 50");

            for (int t = 0; t < 5; t++)
            {
                TowerType type = (TowerType)t;
                for (int slot = 0; slot < TowerSkillDatabase.SkillSlotsPerTower; slot++)
                {
                    TowerSkillDefinition s = TowerSkillDatabase.GetSkill(type, slot);
                    Assert.IsFalse(string.IsNullOrEmpty(s.Name));
                    Assert.Greater(s.CooldownSeconds, 0f);
                    Assert.Less(
                        TowerSkillDatabase.GetEffectiveCooldown(type, slot, 7),
                        TowerSkillDatabase.GetEffectiveCooldown(type, slot, 3));
                }
            }

            Assert.AreEqual(0.5f, BalloonLayerLogic.GetDamageMultiplier(BalloonTier.Lead, DamageSourceType.Physical));
            Assert.AreEqual(2.0f, BalloonLayerLogic.GetDamageMultiplier(BalloonTier.Lead, DamageSourceType.Explosive));
            Assert.AreEqual(1.5f, BalloonLayerLogic.GetDamageMultiplier(BalloonTier.Lead, DamageSourceType.Electric));
            Assert.AreEqual(0.6f, BalloonLayerLogic.GetDamageMultiplier(BalloonTier.Shielded, DamageSourceType.Explosive));
            Assert.AreEqual(2.2f, BalloonLayerLogic.GetDamageMultiplier(BalloonTier.Shielded, DamageSourceType.Electric));
        }

        [Test]
        public void RunPairedSeedBalanceSuite_AndWriteReport()
        {
            var simulator = new BalanceSimulator();
            BotProfile[] profiles = (BotProfile[])Enum.GetValues(typeof(BotProfile));
            var resultsByBot = new Dictionary<BotProfile, List<SimMatchResult>>();

            for (int p = 0; p < profiles.Length; p++)
            {
                BotProfile profile = profiles[p];
                BotConfig cfg = BotConfig.Create(profile);
                var list = new List<SimMatchResult>(PairedSeedCount);
                for (int i = 0; i < PairedSeedCount; i++)
                {
                    int seed = SeedStart + i;
                    list.Add(simulator.SimulateMatch(cfg, seed, WaveDatabase.TotalChallengeWaves));
                }
                resultsByBot[profile] = list;
            }

            string logsDir = Path.Combine(GetProjectRoot(), "Logs");
            Directory.CreateDirectory(logsDir);

            string reportPath = Path.Combine(logsDir, "balance_report.md");
            string csvPath = Path.Combine(logsDir, "balance_waves.csv");

            WriteCsv(csvPath, profiles, resultsByBot);
            WriteMarkdownReport(reportPath, profiles, resultsByBot);

            Assert.IsTrue(File.Exists(reportPath), "Expected balance_report.md to be generated");
            Assert.IsTrue(File.Exists(csvPath), "Expected balance_waves.csv to be generated");
        }

        private static void WriteCsv(
            string csvPath,
            BotProfile[] profiles,
            Dictionary<BotProfile, List<SimMatchResult>> resultsByBot)
        {
            var sb = new StringBuilder(16384);
            sb.AppendLine("bot,seed,max_wave,failed_wave,cleared_w50,cleared_w60,lives_left,total_sp,unspent_sp,summons,merges,relocates,powerups,peak_max_pip,peak_prime_pips,moab_kills,moab_spawns,bfb_kills,bfb_spawns,zomg_kills,zomg_spawns,skill_casts,skill_dmg_share,dart_dmg,bomb_dmg,ice_dmg,lightning_dmg,joker_dmg");

            for (int p = 0; p < profiles.Length; p++)
            {
                List<SimMatchResult> list = resultsByBot[profiles[p]];
                string botName = BotConfig.Create(profiles[p]).Name;
                for (int i = 0; i < list.Count; i++)
                {
                    SimMatchResult r = list[i];
                    float totalDmg = 0f;
                    for (int t = 0; t < 5; t++) totalDmg += r.DamageByTower[t];
                    float skillShare = totalDmg > 0f ? r.SkillDamageTotal / totalDmg : 0f;

                    sb.AppendFormat(
                        CultureInfo.InvariantCulture,
                        "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16},{17},{18},{19},{20},{21},{22:F4},{23:F1},{24:F1},{25:F1},{26:F1},{27:F1}\n",
                        botName, r.Seed, r.MaxWaveCleared, r.FailedWave,
                        r.ClearedW50 ? 1 : 0, r.ClearedW60 ? 1 : 0,
                        r.RemainingLives, r.TotalSpEarned, r.FinalUnspentSp,
                        r.TotalSummons, r.TotalMerges, r.TotalRelocates, r.TotalPowerUps,
                        r.PeakMaxPip, r.PeakPrimePips,
                        r.MoabKills, r.MoabSpawns, r.BfbKills, r.BfbSpawns, r.ZomgKills, r.ZomgSpawns,
                        r.SkillCastsTotal, skillShare,
                        r.DamageByTower[0], r.DamageByTower[1], r.DamageByTower[2], r.DamageByTower[3], r.DamageByTower[4]);
                }
            }

            File.WriteAllText(csvPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static void WriteMarkdownReport(
            string reportPath,
            BotProfile[] profiles,
            Dictionary<BotProfile, List<SimMatchResult>> resultsByBot)
        {
            var sb = new StringBuilder(16384);
            sb.AppendLine("# MergeDefence Paired-Seed Balance QA Report");
            sb.AppendLine();
            sb.AppendLine($"- **Generated (UTC)**: `{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}`");
            sb.AppendLine($"- **Paired Seeds**: `{SeedStart}..{SeedStart + PairedSeedCount - 1}` (`{PairedSeedCount}` seeds × `{profiles.Length}` bots = `{PairedSeedCount * profiles.Length}` full 60-wave simulations)");
            sb.AppendLine($"- **Modes Covered**: Campaign `W1..{WaveDatabase.TotalCampaignWaves}`, Apex Challenge `W51..{WaveDatabase.TotalChallengeWaves}`");
            sb.AppendLine();

            // 1. Persona Summary
            sb.AppendLine("## 1. Bot Persona Summary (W1-60)");
            sb.AppendLine();
            sb.AppendLine("| Bot | Mean Wave | P10 / P50 / P90 | W50 Clear % | W60 Apex % | Avg Lives | Avg Total SP | Summons (W50) | W50 ★7 % | Peak Max Pip | Relocates | PowerUps |");
            sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");

            for (int p = 0; p < profiles.Length; p++)
            {
                BotProfile prof = profiles[p];
                List<SimMatchResult> list = resultsByBot[prof];
                string name = BotConfig.Create(prof).Name;
                BotAggregates agg = Aggregate(list);

                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "| `{0}` | {1:F1} | {2:F0} / {3:F0} / {4:F0} | **{5:F1}%** | **{6:F1}%** | {7:F1} | {8:F0} | {9:F1} | **{10:F1}%** | {11:F1} | {12:F1} | {13:F1} |\n",
                    name, agg.MeanWave, agg.P10Wave, agg.P50Wave, agg.P90Wave,
                    agg.W50Rate * 100f, agg.W60Rate * 100f, agg.AvgLives, agg.AvgSp,
                    agg.AvgSummonsW50, agg.W50Star7Rate * 100f,
                    agg.AvgMaxPip, agg.AvgRelocates, agg.AvgPowerUps);
            }

            // 2. Skill-vs-Luck Decomposition
            sb.AppendLine();
            sb.AppendLine("## 2. Non-RNG Skill vs. Luck Decomposition (Paired-Seed vs. `Optimal`)");
            sb.AppendLine();
            sb.AppendLine("| Comparison vs Optimal | Mean Wave Δ | W50 Clear Δ | W60 Apex Δ | Paired W/T/L (Optimal vs Other) |");
            sb.AppendLine("|---|---:|---:|---:|---:|");

            List<SimMatchResult> optList = resultsByBot[BotProfile.Optimal];
            BotAggregates optAgg = Aggregate(optList);

            BotProfile[] compareTargets =
            {
                BotProfile.Casual,
                BotProfile.Standard,
                BotProfile.AblationNoRelocate,
                BotProfile.AblationSpreadUpgrade,
                BotProfile.AblationAllFirst,
                BotProfile.AblationNoSkills
            };

            for (int c = 0; c < compareTargets.Length; c++)
            {
                BotProfile otherProf = compareTargets[c];
                List<SimMatchResult> otherList = resultsByBot[otherProf];
                BotAggregates otherAgg = Aggregate(otherList);
                string otherName = BotConfig.Create(otherProf).Name;

                int wins = 0;
                int ties = 0;
                int losses = 0;
                for (int i = 0; i < optList.Count; i++)
                {
                    int diff = optList[i].MaxWaveCleared - otherList[i].MaxWaveCleared;
                    if (diff > 0) wins++;
                    else if (diff < 0) losses++;
                    else ties++;
                }

                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "| `Optimal` - `{0}` | {1:+0.0;-0.0;0.0} | {2:+0.0;-0.0;0.0}%p | {3:+0.0;-0.0;0.0}%p | {4}W / {5}T / {6}L |\n",
                    otherName,
                    optAgg.MeanWave - otherAgg.MeanWave,
                    (optAgg.W50Rate - otherAgg.W50Rate) * 100f,
                    (optAgg.W60Rate - otherAgg.W60Rate) * 100f,
                    wins, ties, losses);
            }

            // 3. Boss Kill Progress & Wall Spikes
            sb.AppendLine();
            sb.AppendLine("## 3. Boss Kill Rates & Wall-Spike Failure Waves");
            sb.AppendLine();
            sb.AppendLine("| Bot | MOAB Kill % | BFB Kill % | ZOMG Kill % | Top 3 Fail Waves |");
            sb.AppendLine("|---|---:|---:|---:|---|");

            BotProfile[] coreBots = { BotProfile.Casual, BotProfile.Standard, BotProfile.Optimal };
            for (int b = 0; b < coreBots.Length; b++)
            {
                BotProfile prof = coreBots[b];
                List<SimMatchResult> list = resultsByBot[prof];
                string name = BotConfig.Create(prof).Name;

                int moabK = 0, moabS = 0, bfbK = 0, bfbS = 0, zomgK = 0, zomgS = 0;
                var failCounts = new Dictionary<int, int>();
                for (int i = 0; i < list.Count; i++)
                {
                    SimMatchResult r = list[i];
                    moabK += r.MoabKills; moabS += r.MoabSpawns;
                    bfbK += r.BfbKills; bfbS += r.BfbSpawns;
                    zomgK += r.ZomgKills; zomgS += r.ZomgSpawns;
                    if (r.FailedWave > 0)
                    {
                        failCounts.TryGetValue(r.FailedWave, out int cur);
                        failCounts[r.FailedWave] = cur + 1;
                    }
                }

                var sortedFails = new List<KeyValuePair<int, int>>(failCounts);
                sortedFails.Sort((x, y) => y.Value.CompareTo(x.Value));
                string topFails = sortedFails.Count == 0
                    ? "None"
                    : string.Join(", ", sortedFails.GetRange(0, Math.Min(3, sortedFails.Count)).ConvertAll(kv => $"W{kv.Key}({kv.Value})"));

                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "| `{0}` | {1:F1}% ({2}/{3}) | {4:F1}% ({5}/{6}) | {7:F1}% ({8}/{9}) | {10} |\n",
                    name,
                    moabS > 0 ? 100f * moabK / moabS : 0f, moabK, moabS,
                    bfbS > 0 ? 100f * bfbK / bfbS : 0f, bfbK, bfbS,
                    zomgS > 0 ? 100f * zomgK / zomgS : 0f, zomgK, zomgS,
                    topFails);
            }

            // 4. Tower & Skill Share (Optimal)
            sb.AppendLine();
            sb.AppendLine("## 4. Tower Damage & 3-5 Pip Skill Share (`Optimal`)");
            sb.AppendLine();
            double[] towerDmg = new double[5];
            double totalSkillDmg = 0d;
            int totalSkillCasts = 0;
            for (int i = 0; i < optList.Count; i++)
            {
                SimMatchResult r = optList[i];
                for (int t = 0; t < 5; t++) towerDmg[t] += r.DamageByTower[t];
                totalSkillDmg += r.SkillDamageTotal;
                totalSkillCasts += r.SkillCastsTotal;
            }
            double grandTotalDmg = 0d;
            for (int t = 0; t < 5; t++) grandTotalDmg += towerDmg[t];
            double skillDmgShare = grandTotalDmg > 0d ? totalSkillDmg / grandTotalDmg : 0d;

            sb.AppendLine("| Tower Type | Damage Share % | Avg Damage / Run | Avg Skill Casts / Run |");
            sb.AppendLine("|---|---:|---:|---:|");
            for (int t = 0; t < 5; t++)
            {
                int castsSum = 0;
                for (int i = 0; i < optList.Count; i++) castsSum += optList[i].SkillCastsByTower[t];
                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "| `{0}` | {1:F1}% | {2:F0} | {3:F1} |\n",
                    (TowerType)t,
                    grandTotalDmg > 0d ? 100d * towerDmg[t] / grandTotalDmg : 0d,
                    towerDmg[t] / optList.Count,
                    (double)castsSum / optList.Count);
            }
            sb.AppendLine();
            sb.AppendFormat(
                CultureInfo.InvariantCulture,
                "- **Total Skill Damage Share (`Optimal`)**: `{0:F1}%` ({1:F1} casts/run)\n",
                skillDmgShare * 100d,
                (double)totalSkillCasts / optList.Count);

            // 5. Economy Checkpoints (Optimal)
            sb.AppendLine();
            sb.AppendLine("## 5. Economy & Power Checkpoints (`Optimal`)");
            sb.AppendLine();
            sb.AppendLine("| Checkpoint | Reached | Avg Total SP | Avg Board Pips | Avg Max Pip | Avg Upgrade Sum | Avg Lives Left |");
            sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|");
            for (int cp = 1; cp <= 6; cp++)
            {
                int reached = 0;
                double spSum = 0, pipSum = 0, maxPipSum = 0, upgSum = 0, livesSum = 0;
                for (int i = 0; i < optList.Count; i++)
                {
                    WaveCheckpointStat st = optList[i].Checkpoints[cp];
                    if (!st.Reached) continue;
                    reached++;
                    spSum += st.SpEarnedSoFar;
                    pipSum += st.TotalBoardPips;
                    maxPipSum += st.MaxPip;
                    upgSum += st.UpgradeSum;
                    livesSum += st.LivesRemaining;
                }

                int wNum = cp * 10;
                if (reached == 0)
                {
                    sb.AppendLine($"| `W{wNum}` | 0/{optList.Count} | - | - | - | - | - |");
                }
                else
                {
                    sb.AppendFormat(
                        CultureInfo.InvariantCulture,
                        "| `W{0}` | {1}/{2} | {3:F0} | {4:F1} | {5:F1} | {6:F1} | {7:F1} |\n",
                        wNum, reached, optList.Count,
                        spSum / reached, pipSum / reached, maxPipSum / reached, upgSum / reached, livesSum / reached);
                }
            }

            // 6. KPI Scorecard
            sb.AppendLine();
            sb.AppendLine("## 6. KPI Scorecard (Target Gates for Phase C Tuning)");
            sb.AppendLine();
            sb.AppendLine("| KPI Metric | Observed | Target Gate | Status |");
            sb.AppendLine("|---|---:|---:|---|");

            BotAggregates stdAgg = Aggregate(resultsByBot[BotProfile.Standard]);
            BotAggregates casAgg = Aggregate(resultsByBot[BotProfile.Casual]);
            float skillGap = (optAgg.W50Rate - casAgg.W50Rate) * 100f;

            bool ablRelocOk = optAgg.MeanWave > Aggregate(resultsByBot[BotProfile.AblationNoRelocate]).MeanWave;
            bool ablUpgOk = optAgg.MeanWave > Aggregate(resultsByBot[BotProfile.AblationSpreadUpgrade]).MeanWave;
            bool ablTgtOk = optAgg.MeanWave > Aggregate(resultsByBot[BotProfile.AblationAllFirst]).MeanWave;
            bool ablSkillOk = optAgg.MeanWave > Aggregate(resultsByBot[BotProfile.AblationNoSkills]).MeanWave;
            int ablPassed = (ablRelocOk ? 1 : 0) + (ablUpgOk ? 1 : 0) + (ablTgtOk ? 1 : 0) + (ablSkillOk ? 1 : 0);

            AppendKpiRow(sb, "Optimal Avg Summons (W1-50)", $"{optAgg.AvgSummonsW50:F1}", ">= 160.0", optAgg.AvgSummonsW50 >= 160f);
            AppendKpiRow(sb, "Optimal W50 ★7 Achieved %", $"{optAgg.W50Star7Rate * 100f:F1}%", ">= 70.0%", optAgg.W50Star7Rate >= 0.70f);
            AppendKpiRow(sb, "Optimal W50 Clear %", $"{optAgg.W50Rate * 100f:F1}%", "70.0% ~ 95.0%", optAgg.W50Rate >= 0.70f && optAgg.W50Rate <= 0.95f);
            AppendKpiRow(sb, "Optimal W60 Apex Clear %", $"{optAgg.W60Rate * 100f:F1}%", "10.0% ~ 40.0%", optAgg.W60Rate >= 0.10f && optAgg.W60Rate <= 0.40f);
            AppendKpiRow(sb, "Standard W50 Clear %", $"{stdAgg.W50Rate * 100f:F1}%", "45.0% ~ 82.0%", stdAgg.W50Rate >= 0.45f && stdAgg.W50Rate <= 0.82f);
            AppendKpiRow(sb, "Casual W50 Clear %", $"{casAgg.W50Rate * 100f:F1}%", "< 30.0%", casAgg.W50Rate < 0.30f);
            AppendKpiRow(sb, "Skill Gap (Opt - Cas W50)", $"{skillGap:+0.0;-0.0;0.0}%p", ">= +40.0%p", skillGap >= 40f);
            AppendKpiRow(sb, "Ablation Axes Positive", $"{ablPassed}/4", ">= 3/4", ablPassed >= 3);
            AppendKpiRow(sb, "Skill Damage Share (Opt)", $"{skillDmgShare * 100d:F1}%", "15.0% ~ 42.0%", skillDmgShare >= 0.15d && skillDmgShare <= 0.42d);

            File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static void AppendKpiRow(StringBuilder sb, string metric, string observed, string target, bool pass)
        {
            string badge = pass ? "PASS" : "TUNE";
            sb.AppendLine($"| {metric} | {observed} | {target} | **{badge}** |");
        }

        private struct BotAggregates
        {
            public float MeanWave;
            public float P10Wave;
            public float P50Wave;
            public float P90Wave;
            public float W50Rate;
            public float W60Rate;
            public float AvgLives;
            public float AvgSp;
            public float AvgSummonsW50;
            public float W50Star7Rate;
            public float AvgMaxPip;
            public float AvgRelocates;
            public float AvgPowerUps;
        }

        private static BotAggregates Aggregate(List<SimMatchResult> list)
        {
            int n = list.Count;
            var waves = new List<int>(n);
            double waveSum = 0, livesSum = 0, spSum = 0, summonsW50Sum = 0, maxPipSum = 0, relocSum = 0, upgSum = 0;
            int w50 = 0, w60 = 0, w50Star7 = 0;

            for (int i = 0; i < n; i++)
            {
                SimMatchResult r = list[i];
                waves.Add(r.MaxWaveCleared);
                waveSum += r.MaxWaveCleared;
                if (r.ClearedW50) w50++;
                if (r.ClearedW60) w60++;
                if (r.PeakMaxPipByW50 >= 7) w50Star7++;
                livesSum += r.RemainingLives;
                spSum += r.TotalSpEarned;
                summonsW50Sum += r.SummonsByW50;
                maxPipSum += r.PeakMaxPip;
                relocSum += r.TotalRelocates;
                upgSum += r.TotalPowerUps;
            }

            waves.Sort();
            return new BotAggregates
            {
                MeanWave = (float)(waveSum / n),
                P10Wave = Percentile(waves, 0.10f),
                P50Wave = Percentile(waves, 0.50f),
                P90Wave = Percentile(waves, 0.90f),
                W50Rate = (float)w50 / n,
                W60Rate = (float)w60 / n,
                AvgLives = (float)(livesSum / n),
                AvgSp = (float)(spSum / n),
                AvgSummonsW50 = (float)(summonsW50Sum / n),
                W50Star7Rate = (float)w50Star7 / n,
                AvgMaxPip = (float)(maxPipSum / n),
                AvgRelocates = (float)(relocSum / n),
                AvgPowerUps = (float)(upgSum / n)
            };
        }

        private static float Percentile(List<int> sorted, float p)
        {
            if (sorted.Count == 0) return 0f;
            float idx = p * (sorted.Count - 1);
            int lo = (int)Math.Floor(idx);
            int hi = (int)Math.Ceiling(idx);
            if (lo == hi) return sorted[lo];
            float t = idx - lo;
            return sorted[lo] * (1f - t) + sorted[hi] * t;
        }
    }
}
