using UnityEngine;
using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// Manages local leaderboard submissions and retrieval.
    /// </summary>
    // TODO: Platform integration (Steam, itch.io) is not implemented — currently local-only via PlayerPrefs
    public class LeaderboardManager : MonoBehaviour
    {
        public static LeaderboardManager Instance { get; private set; }

        [Header("Settings")]
        [SerializeField] private bool _autoSubmitOnGameOver = true;

        [Header("Leaderboard Names")]
        [SerializeField] private string _distanceLeaderboardId = "shredsquatch_distance";
        [SerializeField] private string _trickScoreLeaderboardId = "shredsquatch_tricks";
        [SerializeField] private string _dailyLeaderboardId = "shredsquatch_daily";

        // Local leaderboard storage
        private LocalLeaderboardData _localData;
        private const int MaxLocalEntries = LeaderboardRules.Most;    // of each difficulty

        // Status
        public bool IsConnected { get; private set; }

        // Events
        public event Action<LeaderboardEntry[]> OnLeaderboardLoaded;
        public event Action<int> OnRankReceived;
        public event Action<string> OnError;
        public event Action OnScoreSubmitted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            LoadLocalLeaderboard();
            IsConnected = true;
        }

        private void Start()
        {
            if (GameManager.Instance != null && _autoSubmitOnGameOver)
            {
                GameManager.Instance.OnRunRecorded += OnRunRecorded;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunRecorded -= OnRunRecorded;
            }
        }

        private void OnRunRecorded()
        {
            if (GameManager.Instance == null) return;

            // A ski rescue is measured in skiers: it has its own bests (PlayerProgress), and no place on these boards
            if (!GameModes.CountsForBests(GameManager.Instance.CurrentMode)) return;

            var run = GameManager.Instance.CurrentRun;
            DateTime ended = GameManager.Instance.RunEndedAt;
            Submit(LeaderboardType.Distance, run.Distance, ended);
            Submit(LeaderboardType.TrickScore, run.TrickScore, ended);
        }

        /// <summary>
        /// Submit a score to the specified leaderboard.
        /// </summary>
        public void SubmitScore(LeaderboardType type, float score)
        {
            Submit(type, score, DateTime.Now);
        }

        private void Submit(LeaderboardType type, float score, DateTime at)
        {
            var entry = new LeaderboardEntry
            {
                PlayerName = GetLocalPlayerName(),
                Score = score,
                Timestamp = at,
                GameMode = GameManager.Instance?.CurrentMode ?? GameMode.Standard,
                Difficulty = GameManager.Instance?.CurrentDifficulty ?? Difficulty.Normal
            };

            int rank = LeaderboardRules.Add(GetLocalEntries(type), entry, MaxLocalEntries);

            SaveLocalLeaderboard();

            Debug.Log($"[Leaderboard] Local submit: {type} = {score:F2}, Rank #{rank}");
            OnScoreSubmitted?.Invoke();
            OnRankReceived?.Invoke(rank);
        }

        /// <summary>
        /// Load top scores from a difficulty's leaderboard.
        /// </summary>
        public void LoadLeaderboard(LeaderboardType type, int count = 10, Difficulty difficulty = Difficulty.Normal)
        {
            OnLeaderboardLoaded?.Invoke(GetTopEntries(type, count, difficulty).ToArray());
        }

        /// <summary>
        /// The best local entries of a difficulty, highest score first. The list is a copy; Rank is filled in.
        /// </summary>
        public List<LeaderboardEntry> GetTopEntries(LeaderboardType type, int count = 5, Difficulty difficulty = Difficulty.Normal)
        {
            return LeaderboardRules.Top(GetLocalEntries(type), difficulty, count);
        }

        /// <summary>
        /// Get the player's rank on a difficulty's leaderboard.
        /// </summary>
        public void GetPlayerRank(LeaderboardType type, Difficulty difficulty = Difficulty.Normal)
        {
            var entries = GetTopEntries(type, MaxLocalEntries, difficulty);
            string playerName = GetLocalPlayerName();
            int rank = entries.FindIndex(e => e.PlayerName == playerName) + 1;
            OnRankReceived?.Invoke(rank > 0 ? rank : -1);
        }

        /// <summary>
        /// Report an achievement unlock (stub for future platform integration).
        /// </summary>
        public void ReportAchievement(string achievementId)
        {
            Debug.Log($"[Leaderboard] Achievement reported: {achievementId}");
        }

        #region Helpers

        private string GetLeaderboardId(LeaderboardType type)
        {
            return type switch
            {
                LeaderboardType.Distance => _distanceLeaderboardId,
                LeaderboardType.TrickScore => _trickScoreLeaderboardId,
                LeaderboardType.Daily => _dailyLeaderboardId,
                _ => _distanceLeaderboardId
            };
        }

        private List<LeaderboardEntry> GetLocalEntries(LeaderboardType type)
        {
            return type switch
            {
                LeaderboardType.Distance => _localData.DistanceEntries,
                LeaderboardType.TrickScore => _localData.TrickScoreEntries,
                LeaderboardType.Daily => _localData.DailyEntries,
                _ => _localData.DistanceEntries
            };
        }

        private string GetLocalPlayerName()
        {
            return PlayerPrefs.GetString("PlayerName", "Player");
        }

        /// <summary>
        /// Set the local player name.
        /// </summary>
        public void SetPlayerName(string name)
        {
            PlayerPrefs.SetString("PlayerName", name);
            PlayerPrefs.Save();
        }

        private void SaveLocalLeaderboard()
        {
            string json = JsonUtility.ToJson(_localData);
            PlayerPrefs.SetString("LocalLeaderboard", json);
            PlayerPrefs.Save();
        }

        private void LoadLocalLeaderboard()
        {
            if (PlayerPrefs.HasKey("LocalLeaderboard"))
            {
                try
                {
                    string json = PlayerPrefs.GetString("LocalLeaderboard");
                    _localData = JsonUtility.FromJson<LocalLeaderboardData>(json) ?? new LocalLeaderboardData();
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[LeaderboardManager] Corrupt leaderboard data, resetting: {ex.Message}");
                    _localData = new LocalLeaderboardData();
                }
            }
            else
            {
                _localData = new LocalLeaderboardData();
            }
        }

        /// <summary>Read the boards from PlayerPrefs again, for whoever changed them there (AccountSave).</summary>
        internal void Reload()
        {
            LoadLocalLeaderboard();
        }

        /// <summary>
        /// Clear local leaderboard (for testing).
        /// </summary>
        public void ClearLocalLeaderboard()
        {
            _localData = new LocalLeaderboardData();
            SaveLocalLeaderboard();
            Debug.Log("[Leaderboard] Local leaderboard cleared");
        }

        #endregion
    }
}
