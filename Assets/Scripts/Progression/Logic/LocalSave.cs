using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Progression
{
    /// <summary>What this device has saved, of that which is the player's: what PlayerPrefs holds, read out (AccountShelf).</summary>
    public sealed class LocalSave
    {
        public PlayerProgress Progress = new PlayerProgress();
        public AchievementSaveData Achievements = new AchievementSaveData();
        public LocalLeaderboardData Board = new LocalLeaderboardData();

        /// <summary>By Difficulty, base64; empty where there is none.</summary>
        public string[] Tapes = { string.Empty, string.Empty, string.Empty };

        /// <summary>The keys of the hints that were shown.</summary>
        public List<string> Hints = new List<string>();

        /// <summary>The looks that were picked, by their keys (SaveLooks.Keys).</summary>
        public Dictionary<string, int> Looks = new Dictionary<string, int>();

        /// <summary>This device's id, and its link. Empty and null until it is linked to an account.</summary>
        public string DeviceId = string.Empty;
        public SaveLink Link;

        public DeviceCounts Counts => DeviceCounts.Read(Progress, Achievements);

        /// <summary>All of it as a file. The link has to have been advanced to it.</summary>
        public SaveFile ToFile()
        {
            var file = new SaveFile
            {
                Progress = Progress,
                Devices = Link.Devices,
                Achievements = Achievements.UnlockedIdValues,
                Board = Board,
                Tapes = Tapes,
                Hints = Hints,
                LooksStamp = Link.LooksStamp,
                Looks = Link.Looks
            };
            return SaveMerge.Normal(file);
        }

        /// <summary>
        /// Make this the save the game goes on from. What the file does not speak of stays: a tape or the end of a
        /// board that was too long to send is in the file all the same, as it was merged with this one.
        /// </summary>
        public void Take(SaveFile merged)
        {
            merged = SaveMerge.Normal(merged);
            DeviceCounts sum = DeviceCounts.Sum(merged.Devices);

            // In the order they were unlocked here, and what has come in after them
            var achievements = new AchievementSaveData();
            foreach (List<int> ids in new[] { Achievements.UnlockedIdValues, merged.Achievements })
            {
                foreach (int id in ids ?? new List<int>()) achievements.Add((AchievementId)id);
            }
            sum.Write(merged.Progress, achievements);

            Progress = merged.Progress;
            Achievements = achievements;
            Board = merged.Board;
            Tapes = merged.Tapes;
            Hints = merged.Hints;
            if (merged.LooksStamp > 0) SaveLooks.Lay(merged.Looks, Looks);
            Link.Take(merged, Counts, SaveLooks.Write(Looks));
        }
    }
}
