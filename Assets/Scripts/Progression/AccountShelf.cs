using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// The save in PlayerPrefs as AccountCopy wants it: read out of the keys the game itself reads and writes,
    /// and put back into them all at once. The link lies beside them, so it is on disk exactly when they are.
    /// </summary>
    public sealed class AccountShelf : IAccountShelf
    {
        public const string LinkKey = "SaveLink";
        public const string DeviceKey = "SaveDevice";

        private const string ProgressKey = "PlayerProgress";
        private const string AchievementsKey = "Achievements";
        private const string BoardKey = "LocalLeaderboard";

        // The hints that have been shown, and the kinds of animal that have been seen: things that are true for good once they are true
        private static readonly string[] HintKeys = AllHintKeys();

        private static string[] AllHintKeys()
        {
            var keys = new List<string>
            {
                ToyHints.ThrowSeenKey, ToyHints.StunSeenKey, ToyHints.BearSeenKey, ToyHints.BeltSeenKey, ToyHints.SmoothSeenKey, ToyHints.SledSeenKey
            };
            keys.AddRange(SpottingRules.Keys);
            return keys.ToArray();
        }

        private readonly IAccountPipe _pipe;

        public AccountShelf(IAccountPipe pipe)
        {
            _pipe = pipe;
        }

        public LocalSave Read()
        {
            // Most of what is counted on a run is only in memory until the run is over
            if (AchievementManager.Instance != null) AchievementManager.Instance.KeepCounts();

            var save = new LocalSave
            {
                Progress = Load<PlayerProgress>(ProgressKey) ?? new PlayerProgress(),
                Achievements = Load<AchievementSaveData>(AchievementsKey) ?? new AchievementSaveData(),
                Board = Load<LocalLeaderboardData>(BoardKey) ?? new LocalLeaderboardData(),
                DeviceId = PlayerPrefs.GetString(DeviceKey, string.Empty),
                Link = Load<SaveLink>(LinkKey)
            };
            if (save.Link != null && string.IsNullOrEmpty(save.Link.Id)) save.Link = null;

            foreach (Difficulty difficulty in Difficulties.Order)
            {
                save.Tapes[(int)difficulty] = PlayerPrefs.GetString(GhostTapeStore.KeyFor(difficulty), string.Empty);
            }
            foreach (string key in HintKeys)
            {
                if (PlayerPrefs.GetInt(key, 0) != 0) save.Hints.Add(key);
            }
            foreach (string key in SaveLooks.Keys)
            {
                if (PlayerPrefs.HasKey(key)) save.Looks[key] = PlayerPrefs.GetInt(key);
            }
            return save;
        }

        public void KeepLink(LocalSave save)
        {
            PlayerPrefs.SetString(DeviceKey, save.DeviceId);
            PlayerPrefs.SetString(LinkKey, JsonUtility.ToJson(save.Link));
            PlayerPrefs.Save();
        }

        public void Keep(LocalSave save)
        {
            // The browser's store is small and can be full. The totals without the link that goes with them, or the
            // other way round, would be counted wrong, so then every text is put back as it was
            var before = new List<KeyValuePair<string, string>>();
            try
            {
                foreach (Difficulty difficulty in Difficulties.Order)
                {
                    string tape = save.Tapes[(int)difficulty];
                    if (!string.IsNullOrEmpty(tape)) Set(GhostTapeStore.KeyFor(difficulty), tape, before);
                }
                Set(BoardKey, JsonUtility.ToJson(save.Board), before);
                Set(ProgressKey, JsonUtility.ToJson(save.Progress), before);
                Set(AchievementsKey, JsonUtility.ToJson(save.Achievements), before);
                Set(DeviceKey, save.DeviceId, before);
                Set(LinkKey, JsonUtility.ToJson(save.Link), before);
            }
            catch (Exception)
            {
                foreach (KeyValuePair<string, string> old in before)
                {
                    if (old.Value == null) PlayerPrefs.DeleteKey(old.Key);
                    else PlayerPrefs.SetString(old.Key, old.Value);
                }
                throw;
            }

            // The names come from outside, and a key of another kind must not be written over
            foreach (string key in HintKeys)
            {
                if (save.Hints.Contains(key)) PlayerPrefs.SetInt(key, 1);
            }
            foreach (string key in SaveLooks.Keys)
            {
                // No key is "not picked", which 0 is not
                if (save.Looks.TryGetValue(key, out int value)) PlayerPrefs.SetInt(key, value);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        public string FirstId
        {
            get => _pipe.Note;
            set => _pipe.Note = value;
        }

        public string ToJson(SaveFile file) => JsonUtility.ToJson(file);

        public SaveFile FromJson(string json) => JsonUtility.FromJson<SaveFile>(json);

        private static void Set(string key, string value, List<KeyValuePair<string, string>> before)
        {
            string old = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            if (old == value) return;
            before.Add(new KeyValuePair<string, string>(key, old));
            PlayerPrefs.SetString(key, value);
        }

        private static T Load<T>(string key) where T : class
        {
            string text = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(text)) return null;
            try
            {
                return JsonUtility.FromJson<T>(text);
            }
            catch (Exception ex)
            {
                // The game starts such a part again from nothing, and so does this
                Debug.LogWarning($"[AccountShelf] The saved {key} cannot be read: {ex.Message}");
                return null;
            }
        }
    }
}
