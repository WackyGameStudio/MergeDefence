using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MergeDefence.Core;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Scripting;

namespace MergeDefence.Gameplay.Leaderboard
{
    [Preserve]
    [Serializable]
    internal sealed class LeaderboardSubmitPayload
    {
        public string appKey;
        public string id;
        public string nickname;
        public long score;
        public int clearedWave;
        public string modeBadge;
        public int remainingLives;
        public int maxPip;
        public int totalSpEarned;
        public float playTimeSec;
    }

    [Preserve]
    [Serializable]
    internal sealed class LeaderboardResponseDto
    {
        public bool ok;
        public int rank;
        public string entryId;
        public string error;
        public LeaderboardEntry[] entries;
    }

    [Preserve]
    [Serializable]
    internal sealed class LocalLeaderboardCacheDto
    {
        public LeaderboardEntry[] entries;
    }

    public sealed class LeaderboardService : MonoBehaviour
    {
        private const string PrefLastNickname = "MergeDefence.LastNickname";

        [SerializeField] private LeaderboardConfig config;

        private readonly List<LeaderboardEntry> _entries = new List<LeaderboardEntry>(32);

        public IReadOnlyList<LeaderboardEntry> Entries => _entries;
        public bool IsBusy { get; private set; }
        public bool LastSyncWasOnline { get; private set; }
        public string LastStatusMessage { get; private set; } = "LOCAL ARCADE";
        public string LastHighlightedEntryId { get; private set; }
        public int LastRegisteredRank { get; private set; } = -1;
        public LeaderboardEntry LastSubmittedEntry { get; private set; }

        public event Action OnEntriesUpdated;

        private string LocalCachePath => Path.Combine(Application.persistentDataPath, "leaderboard.json");

        public static string GetSavedNickname()
        {
            return PlayerPrefs.GetString(PrefLastNickname, "DICEHERO");
        }

        public static void SaveNickname(string raw)
        {
            string clean = LeaderboardScoreCalculator.SanitizeNickname(raw);
            PlayerPrefs.SetString(PrefLastNickname, clean);
            PlayerPrefs.Save();
        }

        private void Awake()
        {
            EnsureConfig();
            LoadLocalCache();
        }

        public void SetConfig(LeaderboardConfig cfg)
        {
            config = cfg;
        }

        public void ClearHighlight()
        {
            LastHighlightedEntryId = null;
            LastRegisteredRank = -1;
            LastSubmittedEntry = null;
        }

        public void FetchTop(Action<bool> onComplete = null)
        {
            EnsureConfig();
            if (!gameObject.activeInHierarchy)
            {
                LoadLocalCache();
                LastSyncWasOnline = false;
                LastStatusMessage = "LOCAL ARCADE";
                OnEntriesUpdated?.Invoke();
                onComplete?.Invoke(true);
                return;
            }

            if (config != null && config.HasValidWebAppUrl)
            {
                StartCoroutine(FetchTopCoroutine(onComplete));
            }
            else
            {
                LoadLocalCache();
                LastSyncWasOnline = false;
                LastStatusMessage = "LOCAL ARCADE";
                OnEntriesUpdated?.Invoke();
                onComplete?.Invoke(true);
            }
        }

        public void SubmitScore(
            string rawNickname,
            int clearedWave,
            bool isChallengeMode,
            bool isEndless,
            int remainingLives,
            int maxPip,
            int totalSpEarned,
            float playTimeSec,
            Action<bool, int, bool> onComplete = null)
        {
            EnsureConfig();

            string nickname = LeaderboardScoreCalculator.SanitizeNickname(rawNickname);
            SaveNickname(nickname);

            int clampedLives = Mathf.Clamp(remainingLives, 0, EconomyState.StartingLives);
            int clampedPip = Mathf.Clamp(maxPip, 1, BoardState.MaxPip);
            int cleanSp = Mathf.Max(0, totalSpEarned);
            float cleanTime = Mathf.Max(0f, Mathf.Round(playTimeSec * 10f) / 10f);
            string badge = LeaderboardScoreCalculator.GetModeBadge(clearedWave, isChallengeMode, isEndless);
            long score = LeaderboardScoreCalculator.CalculateScore(clearedWave, clampedLives, cleanSp);

            var newEntry = new LeaderboardEntry
            {
                id = Guid.NewGuid().ToString("N"),
                nickname = nickname,
                score = score,
                clearedWave = Mathf.Max(0, clearedWave),
                modeBadge = badge,
                remainingLives = clampedLives,
                maxPip = clampedPip,
                totalSpEarned = cleanSp,
                playTimeSec = cleanTime,
                createdAtUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
            };

            // Always persist locally immediately so progress is never lost
            if (_entries.Count == 0) LoadLocalCache();
            _entries.Add(newEntry);
            LeaderboardScoreCalculator.SortEntries(_entries);
            int limit = config != null ? Mathf.Clamp(config.topLimit, 5, 500) : 20;
            if (_entries.Count > limit)
            {
                _entries.RemoveRange(limit, _entries.Count - limit);
            }
            SaveLocalCache();

            LastHighlightedEntryId = newEntry.id;
            LastRegisteredRank = LeaderboardScoreCalculator.FindRank(_entries, newEntry.id);
            LastSubmittedEntry = newEntry;

            if (config != null && config.HasValidWebAppUrl && gameObject.activeInHierarchy)
            {
                StartCoroutine(SubmitOnlineCoroutine(newEntry, onComplete));
            }
            else
            {
                LastSyncWasOnline = false;
                LastStatusMessage = "LOCAL ARCADE";
                OnEntriesUpdated?.Invoke();
                onComplete?.Invoke(true, LastRegisteredRank, false);
            }
        }

        private IEnumerator FetchTopCoroutine(Action<bool> onComplete)
        {
            IsBusy = true;
            LastStatusMessage = "SYNCING SHEETS...";
            OnEntriesUpdated?.Invoke();

            int limit = config != null ? Mathf.Clamp(config.topLimit, 5, 500) : 20;
            string sep = config.webAppUrl.Contains("?") ? "&" : "?";
            string url = $"{config.webAppUrl.Trim()}{sep}limit={limit}";

            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = config != null ? Mathf.Clamp(config.requestTimeoutSeconds, 3, 20) : 8;
                yield return req.SendWebRequest();

                IsBusy = false;

                if (req.result == UnityWebRequest.Result.Success && TryApplyServerJson(req.downloadHandler.text, out _))
                {
                    LastSyncWasOnline = true;
                    LastStatusMessage = "ONLINE · GOOGLE SHEETS";
                    SaveLocalCache();
                    OnEntriesUpdated?.Invoke();
                    onComplete?.Invoke(true);
                    yield break;
                }

                // Fallback to local cache seamlessly
                LoadLocalCache();
                LastSyncWasOnline = false;
                LastStatusMessage = "OFFLINE FALLBACK";
                OnEntriesUpdated?.Invoke();
                onComplete?.Invoke(false);
            }
        }

        private IEnumerator SubmitOnlineCoroutine(LeaderboardEntry entry, Action<bool, int, bool> onComplete)
        {
            IsBusy = true;
            LastStatusMessage = "UPLOADING RANK...";
            OnEntriesUpdated?.Invoke();

            var payload = new LeaderboardSubmitPayload
            {
                appKey = config != null ? config.appKey : "DICEPOP_V1",
                id = entry.id,
                nickname = entry.nickname,
                score = entry.score,
                clearedWave = entry.clearedWave,
                modeBadge = entry.modeBadge,
                remainingLives = entry.remainingLives,
                maxPip = entry.maxPip,
                totalSpEarned = entry.totalSpEarned,
                playTimeSec = entry.playTimeSec
            };

            string json = JsonUtility.ToJson(payload);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

            using (var req = new UnityWebRequest(config.webAppUrl.Trim(), UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "text/plain; charset=utf-8");
                req.timeout = config != null ? Mathf.Clamp(config.requestTimeoutSeconds, 3, 20) : 8;
                yield return req.SendWebRequest();

                IsBusy = false;

                if (req.result == UnityWebRequest.Result.Success && TryApplyServerJson(req.downloadHandler.text, out LeaderboardResponseDto resp))
                {
                    LastSyncWasOnline = true;
                    LastStatusMessage = "ONLINE · GOOGLE SHEETS";
                    if (resp != null && resp.rank > 0)
                    {
                        LastRegisteredRank = resp.rank;
                    }
                    else
                    {
                        LastRegisteredRank = LeaderboardScoreCalculator.FindRank(_entries, entry.id);
                    }
                    SaveLocalCache();
                    OnEntriesUpdated?.Invoke();
                    onComplete?.Invoke(true, LastRegisteredRank, true);
                    yield break;
                }

                // Offline fallback already saved entry locally above
                LastSyncWasOnline = false;
                LastStatusMessage = "SAVED LOCALLY (OFFLINE)";
                OnEntriesUpdated?.Invoke();
                onComplete?.Invoke(true, LastRegisteredRank, false);
            }
        }

        private bool TryApplyServerJson(string json, out LeaderboardResponseDto dto)
        {
            dto = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                dto = JsonUtility.FromJson<LeaderboardResponseDto>(json);
                if (dto == null || !dto.ok || dto.entries == null) return false;

                _entries.Clear();
                for (int i = 0; i < dto.entries.Length; i++)
                {
                    if (dto.entries[i] != null)
                    {
                        _entries.Add(dto.entries[i]);
                    }
                }
                LeaderboardScoreCalculator.SortEntries(_entries);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void EnsureConfig()
        {
            if (config == null)
            {
                config = Resources.Load<LeaderboardConfig>("LeaderboardConfig");
            }
        }

        private void LoadLocalCache()
        {
            _entries.Clear();
            try
            {
                if (File.Exists(LocalCachePath))
                {
                    string json = File.ReadAllText(LocalCachePath, Encoding.UTF8);
                    LocalLeaderboardCacheDto dto = JsonUtility.FromJson<LocalLeaderboardCacheDto>(json);
                    if (dto != null && dto.entries != null)
                    {
                        for (int i = 0; i < dto.entries.Length; i++)
                        {
                            if (dto.entries[i] != null) _entries.Add(dto.entries[i]);
                        }
                    }
                }
            }
            catch
            {
                _entries.Clear();
            }

            if (_entries.Count == 0 && (config == null || config.seedLocalDefaultsIfEmpty))
            {
                _entries.AddRange(LeaderboardScoreCalculator.CreateDefaultSeedEntries());
                SaveLocalCache();
            }
            else
            {
                LeaderboardScoreCalculator.SortEntries(_entries);
            }
        }

        private void SaveLocalCache()
        {
            try
            {
                var dto = new LocalLeaderboardCacheDto
                {
                    entries = _entries.ToArray()
                };
                string json = JsonUtility.ToJson(dto, true);
                File.WriteAllText(LocalCachePath, json, new UTF8Encoding(false));
            }
            catch
            {
                // Ignore disk write issues on restricted sandboxes
            }
        }
    }
}
