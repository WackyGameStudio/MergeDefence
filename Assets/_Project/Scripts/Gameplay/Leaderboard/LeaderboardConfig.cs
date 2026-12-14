using UnityEngine;

namespace MergeDefence.Gameplay.Leaderboard
{
    [CreateAssetMenu(fileName = "LeaderboardConfig", menuName = "MergeDefence/Leaderboard Config")]
    public sealed class LeaderboardConfig : ScriptableObject
    {
        [Header("Google Apps Script Web App Bridge")]
        [Tooltip("Deployed Apps Script Web App URL (https://script.google.com/macros/s/.../exec). Leave empty for Local JSON mode.")]
        public string webAppUrl = "";

        [Tooltip("Shared token checked by Apps Script doPost")]
        public string appKey = "DICEPOP_V1";

        [Header("Behavior & Offline Fallback")]
        [Range(5, 500)]
        public int topLimit = 20;

        [Range(3, 20)]
        public int requestTimeoutSeconds = 8;

        public bool seedLocalDefaultsIfEmpty = true;

        public bool HasValidWebAppUrl =>
            !string.IsNullOrWhiteSpace(webAppUrl) &&
            webAppUrl.Trim().StartsWith("https://");
    }
}
