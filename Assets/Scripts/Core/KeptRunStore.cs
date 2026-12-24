using System;
using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// The one kept run, in PlayerPrefs beside the player's progress. PlayerPrefs.Save is the caller's, so that a run
    /// banked and its copy dropped, or a purchase and the coins it took, reach the disk together.
    /// </summary>
    public static class KeptRunStore
    {
        public const string Key = "KeptRun";

        /// <summary>Off in the tests, but for those of this: a run cut short by the end of a test is nobody's to ride on.</summary>
        public static bool Enabled = true;

        public static void Write(KeptRun run)
        {
            if (!Enabled || run == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(run));
        }

        /// <summary>Null when there is none, or none that can be read.</summary>
        public static KeptRun Read()
        {
            if (!Enabled) return null;
            string text = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(text)) return null;
            try
            {
                return JsonUtility.FromJson<KeptRun>(text);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[KeptRunStore] The kept run cannot be read: " + ex.Message);
                return null;
            }
        }

        public static void Drop()
        {
            if (Enabled) PlayerPrefs.DeleteKey(Key);
        }
    }
}
