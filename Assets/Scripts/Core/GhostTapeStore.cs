using System;
using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// The best recorded run's tape in PlayerPrefs, beside the player's progress: one for each difficulty,
    /// as text (some 10 KB for each hour). A tape that cannot be saved or read back costs the tape and nothing else.
    /// </summary>
    public static class GhostTapeStore
    {
        /// <summary>Where Normal's is kept, and was before there was a choice.</summary>
        public const string Key = "RunTape";
        public const string EasyKey = "RunTapeEasy";
        public const string HardKey = "RunTapeHard";
        public const string ExtremeKey = "RunTapeExtreme";

        /// <summary>Where a difficulty's is kept.</summary>
        public static string KeyFor(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return EasyKey;
                case Difficulty.Hard: return HardKey;
                case Difficulty.Extreme: return ExtremeKey;
                default: return Key;
            }
        }

        /// <summary>Keep this tape in place of its difficulty's last one. PlayerPrefs.Save is the caller's. False when it could not be.</summary>
        public static bool Save(GhostTape tape, Difficulty difficulty = Difficulty.Normal)
        {
            if (tape == null) return false;
            try
            {
                PlayerPrefs.SetString(KeyFor(difficulty), Convert.ToBase64String(GhostCodec.Encode(tape)));
                return true;
            }
            catch (Exception ex)
            {
                // The browser's store is small and can be full
                Debug.LogWarning("[GhostTapeStore] Could not save the run's tape: " + ex.Message);
                return false;
            }
        }

        /// <summary>The tape kept for a difficulty, or null when there is none (or none that can be read).</summary>
        public static GhostTape Load(Difficulty difficulty = Difficulty.Normal)
        {
            string text = PlayerPrefs.GetString(KeyFor(difficulty), string.Empty);
            if (string.IsNullOrEmpty(text)) return null;
            try
            {
                if (GhostCodec.TryDecode(Convert.FromBase64String(text), out GhostTape tape)) return tape;
            }
            catch (FormatException)
            {
                // Not even text of ours: the same as damaged
            }
            Debug.LogWarning("[GhostTapeStore] The saved run's tape cannot be read; the next run makes a new one");
            return null;
        }
    }
}
