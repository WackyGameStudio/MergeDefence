using System;
using System.Collections.Generic;
using System.Text;

namespace MergeDefence.Core
{
    [Serializable]
    public sealed class LeaderboardEntry
    {
        public string id;
        public string nickname;
        public long score;
        public int clearedWave;
        public string modeBadge;
        public int remainingLives;
        public int maxPip;
        public int totalSpEarned;
        public float playTimeSec;
        public string createdAtUtc;
    }

    public readonly struct LeaderboardDisplayRow
    {
        public readonly bool IsEllipsis;
        public readonly int Rank;
        public readonly int SkippedCount;
        public readonly LeaderboardEntry Entry;
        public readonly bool IsHighlighted;

        private LeaderboardDisplayRow(
            bool isEllipsis,
            int rank,
            int skippedCount,
            LeaderboardEntry entry,
            bool isHighlighted)
        {
            IsEllipsis = isEllipsis;
            Rank = rank;
            SkippedCount = skippedCount;
            Entry = entry;
            IsHighlighted = isHighlighted;
        }

        public static LeaderboardDisplayRow ForEntry(int rank, LeaderboardEntry entry, bool isHighlighted)
        {
            return new LeaderboardDisplayRow(false, rank, 0, entry, isHighlighted);
        }

        public static LeaderboardDisplayRow ForEllipsis(int skippedCount)
        {
            return new LeaderboardDisplayRow(true, 0, Math.Max(1, skippedCount), null, false);
        }
    }

    public static class LeaderboardScoreCalculator
    {
        public static long CalculateScore(int clearedWave, int remainingLives, int totalSpEarned)
        {
            int w = Math.Max(0, clearedWave);
            int lives = Math.Max(0, Math.Min(EconomyState.StartingLives, remainingLives));
            int sp = Math.Max(0, totalSpEarned);
            int spTieBreaker = Math.Min(999, sp / 500);
            return (long)w * 100000L + (long)lives * 1000L + spTieBreaker;
        }

        public static string GetModeBadge(int clearedWave, bool isChallengeMode, bool isEndless)
        {
            if (isEndless || clearedWave >= WaveDatabase.TotalChallengeWaves + 1)
            {
                return "ENDLESS";
            }
            if (clearedWave >= WaveDatabase.TotalChallengeWaves)
            {
                return "APEX MASTER";
            }
            if (isChallengeMode || clearedWave > WaveDatabase.TotalCampaignWaves)
            {
                return "APEX";
            }
            if (clearedWave >= WaveDatabase.TotalCampaignWaves)
            {
                return "CLEAR";
            }
            return "DEFENSE";
        }

        public static string SanitizeNickname(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return "PLAYER";
            }

            var sb = new StringBuilder(12);
            string trimmed = raw.Trim();
            for (int i = 0; i < trimmed.Length && sb.Length < 12; i++)
            {
                char c = trimmed[i];
                if (char.IsControl(c) || c == ',' || c == '<' || c == '>' || c == '"' || c == '\r' || c == '\n')
                {
                    continue;
                }
                sb.Append(c);
            }

            string cleaned = sb.ToString().Trim();
            return cleaned.Length < 2 ? "PLAYER" : cleaned;
        }

        public static void SortEntries(List<LeaderboardEntry> entries)
        {
            if (entries == null || entries.Count <= 1) return;

            entries.Sort((a, b) =>
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;

                int cmp = b.score.CompareTo(a.score);
                if (cmp != 0) return cmp;

                cmp = b.clearedWave.CompareTo(a.clearedWave);
                if (cmp != 0) return cmp;

                return a.playTimeSec.CompareTo(b.playTimeSec);
            });
        }

        public static int FindRank(IReadOnlyList<LeaderboardEntry> sortedEntries, string entryId)
        {
            if (sortedEntries == null || string.IsNullOrEmpty(entryId)) return -1;
            for (int i = 0; i < sortedEntries.Count; i++)
            {
                if (sortedEntries[i] != null && sortedEntries[i].id == entryId)
                {
                    return i + 1;
                }
            }
            return -1;
        }

        public static List<LeaderboardDisplayRow> BuildSummaryRows(
            IReadOnlyList<LeaderboardEntry> entries,
            string highlightId,
            int registeredRank,
            LeaderboardEntry fallbackMyEntry = null,
            int maxVisibleRows = 8)
        {
            var result = new List<LeaderboardDisplayRow>(maxVisibleRows);
            if (entries == null || entries.Count == 0)
            {
                return result;
            }

            int myIndex = -1;
            if (!string.IsNullOrEmpty(highlightId))
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i] != null && entries[i].id == highlightId)
                    {
                        myIndex = i;
                        break;
                    }
                }
            }

            int effectiveRank = myIndex >= 0 ? (myIndex + 1) : registeredRank;

            // Within top window or unranked -> contiguous #1..#N
            if (effectiveRank <= 0 || (myIndex >= 0 && effectiveRank <= maxVisibleRows))
            {
                int count = Math.Min(maxVisibleRows, entries.Count);
                for (int i = 0; i < count; i++)
                {
                    result.Add(LeaderboardDisplayRow.ForEntry(i + 1, entries[i], i == myIndex));
                }
                return result;
            }

            // Pin Top 3
            int topPinned = Math.Min(3, entries.Count);
            for (int i = 0; i < topPinned; i++)
            {
                result.Add(LeaderboardDisplayRow.ForEntry(i + 1, entries[i], false));
            }

            // Show ellipsis + 4-row neighborhood around player when inside loaded list
            if (myIndex >= 0)
            {
                const int windowSize = 4;
                int winStart = myIndex - 1;
                winStart = Math.Min(winStart, entries.Count - windowSize);
                winStart = Math.Max(topPinned, winStart);

                int skipped = winStart - topPinned;
                if (skipped > 0)
                {
                    result.Add(LeaderboardDisplayRow.ForEllipsis(skipped));
                }

                int winEnd = Math.Min(entries.Count, winStart + windowSize);
                for (int i = winStart; i < winEnd; i++)
                {
                    result.Add(LeaderboardDisplayRow.ForEntry(i + 1, entries[i], i == myIndex));
                }
                return result;
            }

            // Player rank falls outside loaded window but fallback entry is available
            if (effectiveRank > entries.Count && fallbackMyEntry != null)
            {
                int skipped = Math.Max(1, effectiveRank - 1 - topPinned);
                result.Add(LeaderboardDisplayRow.ForEllipsis(skipped));
                result.Add(LeaderboardDisplayRow.ForEntry(effectiveRank, fallbackMyEntry, true));
                return result;
            }

            // Fallback contiguous rows if no valid entry exists for effectiveRank
            result.Clear();
            int fallbackCount = Math.Min(maxVisibleRows, entries.Count);
            for (int i = 0; i < fallbackCount; i++)
            {
                result.Add(LeaderboardDisplayRow.ForEntry(i + 1, entries[i], false));
            }
            return result;
        }

        public static List<LeaderboardEntry> CreateDefaultSeedEntries()
        {
            return new List<LeaderboardEntry>
            {
                new LeaderboardEntry
                {
                    id = "seed-1", nickname = "ACE_TOWER", score = 5214240, clearedWave = 52,
                    modeBadge = "APEX", remainingLives = 14, maxPip = 7, totalSpEarned = 120000,
                    playTimeSec = 485f, createdAtUtc = "2026-12-14T00:00:00Z"
                },
                new LeaderboardEntry
                {
                    id = "seed-2", nickname = "BLITZ_KING", score = 5019210, clearedWave = 50,
                    modeBadge = "CLEAR", remainingLives = 19, maxPip = 6, totalSpEarned = 105000,
                    playTimeSec = 440f, createdAtUtc = "2026-12-14T00:00:00Z"
                },
                new LeaderboardEntry
                {
                    id = "seed-3", nickname = "BOMB_PRO", score = 4215120, clearedWave = 42,
                    modeBadge = "DEFENSE", remainingLives = 15, maxPip = 6, totalSpEarned = 60000,
                    playTimeSec = 360f, createdAtUtc = "2026-12-14T00:00:00Z"
                },
                new LeaderboardEntry
                {
                    id = "seed-4", nickname = "FROST_MAGE", score = 3018050, clearedWave = 30,
                    modeBadge = "DEFENSE", remainingLives = 18, maxPip = 5, totalSpEarned = 25000,
                    playTimeSec = 250f, createdAtUtc = "2026-12-14T00:00:00Z"
                },
                new LeaderboardEntry
                {
                    id = "seed-5", nickname = "ROOKIE_POP", score = 1812020, clearedWave = 18,
                    modeBadge = "DEFENSE", remainingLives = 12, maxPip = 4, totalSpEarned = 10000,
                    playTimeSec = 155f, createdAtUtc = "2026-12-14T00:00:00Z"
                }
            };
        }
    }
}
