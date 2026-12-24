using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// The boards of the difficulties, kept in one list: runs are ranked among those of their own
    /// difficulty and pushed off the board by them alone. Engine-free.
    /// </summary>
    public static class LeaderboardRules
    {
        /// <summary>Runs kept of each difficulty on a board.</summary>
        public const int Most = 100;

        /// <summary>
        /// Add a run to the list, best first, and keep no more than most of its difficulty. Returns its
        /// rank among them, 1 the best, or 0 when it did not make the board. A run as good as an older
        /// one goes under it.
        /// </summary>
        public static int Add(List<LeaderboardEntry> entries, LeaderboardEntry entry, int most)
        {
            int at = entries.Count;
            while (at > 0 && entry.Score.CompareTo(entries[at - 1].Score) > 0) at--;
            entries.Insert(at, entry);

            int rank = 0;
            int kept = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Difficulty != entry.Difficulty) continue;
                if (kept == most)
                {
                    entries.RemoveAt(i--);
                    continue;
                }
                kept++;
                if (entries[i] == entry) rank = kept;
            }
            return rank;
        }

        /// <summary>The best runs of a difficulty, at most count of them, best first and with their Rank filled in.</summary>
        public static List<LeaderboardEntry> Top(List<LeaderboardEntry> entries, Difficulty difficulty, int count)
        {
            var top = new List<LeaderboardEntry>(Math.Max(0, Math.Min(count, entries.Count)));
            for (int i = 0; i < entries.Count && top.Count < count; i++)
            {
                if (entries[i].Difficulty != difficulty) continue;
                entries[i].Rank = top.Count + 1;
                top.Add(entries[i]);
            }
            return top;
        }
    }
}
