using System;
using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// The best recorded run's tape in PlayerPrefs, beside the player's progress: one tape, as text (some
    /// 10 KB for each hour). A tape that cannot be saved or read back costs the tape and nothing else.
    /// </summary>
    public static class GhostTapeStore
    {
        /// <summary>Where it is kept.</summary>
        public const string Key = "RunTape";

        /// <summary>Keep this tape in place of the last one. PlayerPrefs.Save is the caller's. False when it could not be.</summary>
        public static bool Save(GhostTape tape)
        {
            if (tape == null) return false;
            try
            {
                PlayerPrefs.SetString(Key, Convert.ToBase64String(GhostCodec.Encode(tape)));
                return true;
            }
            catch (Exception ex)
            {
                // The browser's store is small and can be full
                Debug.LogWarning("[GhostTapeStore] Could not save the run's tape: " + ex.Message);
                return false;
            }
        }

        /// <summary>The tape kept, or null when there is none (or none that can be read).</summary>
        public static GhostTape Load()
        {
            string text = PlayerPrefs.GetString(Key, string.Empty);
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
