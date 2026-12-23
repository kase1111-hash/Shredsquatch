using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// Leaderboard types.
    /// </summary>
    public enum LeaderboardType
    {
        Distance,
        TrickScore,
        Daily
    }

    /// <summary>
    /// A single leaderboard entry.
    /// </summary>
    [Serializable]
    public class LeaderboardEntry
    {
        public string PlayerName;
        public float Score;
        public int Rank;
        // JsonUtility cannot serialize DateTime. Store as ticks (long) and reconstruct.
        public long TimestampTicks;
        public GameMode GameMode;
        public Difficulty Difficulty;       // an entry from before there was a choice reads as Normal

        [NonSerialized]
        private DateTime? _timestamp;

        public DateTime Timestamp
        {
            get => _timestamp ?? (_timestamp = new DateTime(TimestampTicks)).Value;
            set
            {
                _timestamp = value;
                TimestampTicks = value.Ticks;
            }
        }
    }

    /// <summary>
    /// Local leaderboard storage. The runs of every difficulty share a list, best first; LeaderboardRules
    /// tells them apart.
    /// </summary>
    [Serializable]
    public class LocalLeaderboardData
    {
        public List<LeaderboardEntry> DistanceEntries = new List<LeaderboardEntry>();
        public List<LeaderboardEntry> TrickScoreEntries = new List<LeaderboardEntry>();
        public List<LeaderboardEntry> DailyEntries = new List<LeaderboardEntry>();
    }
}
