using System;
using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// The one kept run, in PlayerPrefs beside the player's progress. PlayerPrefs.Save is the caller's, so that a run
    /// banked and its copy dropped, or a purchase and the coins it took, reach the disk together. In a browser
    /// PlayerPrefs reaches the disk only a moment after Save, and not at all when the page closes first, so there
    /// a second copy goes into the page's own storage (KeptRun.jslib), at once. KeptRunRules chooses between them.
    /// </summary>
    public static class KeptRunStore
    {
        public const string Key = "KeptRun";

        /// <summary>The runs counted last (KeptRunRules.AddBanked): a page's copy of one of these is old news.</summary>
        public const string BankedKey = "LastBankedRun";

        /// <summary>Off in the tests, but for those of this: a run cut short by the end of a test is nobody's to ride on.</summary>
        public static bool Enabled = true;

        private static bool s_warned;

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int KeptRunWrite(string text);

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern string KeptRunRead();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void KeptRunDrop();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void KeptRunWatch(string objectName);

        private const bool HasPage = true;

        /// <summary>The page's copy: empty when there is none, or the browser keeps nothing.</summary>
        private static string PageText
        {
            get => KeptRunRead() ?? string.Empty;
            set
            {
                if (string.IsNullOrEmpty(value)) KeptRunDrop();
                else KeptRunWrite(value);
            }
        }
#else
        /// <summary>There is no page here, unless a test of what the page keeps plays one.</summary>
        public static bool HasPage;

        /// <summary>What that page keeps.</summary>
        public static string PageText = string.Empty;
#endif

        // With domain reload off in the editor, statics outlive the game that set them
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_warned = false;
#if !UNITY_WEBGL || UNITY_EDITOR
            HasPage = false;
            PageText = string.Empty;
#endif
        }

        /// <summary>Have the page call PageHidden() on this object as it is hidden or closed. Nothing outside a web build.</summary>
        public static void WatchPage(string objectName)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            KeptRunWatch(objectName);
#endif
        }

        /// <summary>Both copies.</summary>
        public static void Write(KeptRun run)
        {
            if (!Enabled || run == null) return;
            string text = JsonUtility.ToJson(run);
            if (HasPage) PageText = text;
            WriteFile(run, text);
        }

        /// <summary>Whether WritePage does anything.</summary>
        public static bool KeepsEnds => Enabled && HasPage;

        /// <summary>
        /// The page's copy alone, of a run as it ended. Its end is counted in the file, but should the page close
        /// before the file is on the disk, this is what the next start counts it from.
        /// </summary>
        public static void WritePage(KeptRun run)
        {
            if (KeepsEnds && run != null) PageText = JsonUtility.ToJson(run);
        }

        private static void WriteFile(KeptRun run, string text)
        {
            try
            {
                PlayerPrefs.SetString(Key, text);
            }
            catch (PlayerPrefsException)
            {
                // The browser's store is small and can be full. The tape is most of a long run's text
                string tape = run.Tape;
                try
                {
                    run.Tape = string.Empty;
                    PlayerPrefs.SetString(Key, JsonUtility.ToJson(run));
                }
                catch (PlayerPrefsException ex)
                {
                    if (!s_warned) Debug.LogWarning("[KeptRunStore] The run cannot be kept: " + ex.Message);
                    s_warned = true;
                }
                finally
                {
                    run.Tape = tape;
                }
            }
        }

        /// <summary>The run that was cut off. Null when there is none, or none that can be read.</summary>
        public static KeptRun Read() => Read(out _);

        /// <summary>The same; also: another one cut off before it, which can only be counted.</summary>
        public static KeptRun Read(out KeptRun also)
        {
            also = null;
            if (!Enabled) return null;
            string page = HasPage ? PageText : string.Empty;
            string banked = PlayerPrefs.GetString(BankedKey, string.Empty);
            KeptRun run = KeptRunRules.Pick(Parse(PlayerPrefs.GetString(Key, string.Empty)), Parse(page), banked, out also);
            if (run == null && !string.IsNullOrEmpty(page)) PageText = string.Empty;
            return run;
        }

        private static KeptRun Parse(string text)
        {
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

        /// <summary>
        /// A run is counted in the progress that is being written: its copy in the file goes, and its name is
        /// remembered. In its place stands the one that is still to be counted, if there is one.
        /// </summary>
        public static void Settle(string runId, KeptRun still)
        {
            if (!Enabled) return;
            if (!string.IsNullOrEmpty(runId))
            {
                PlayerPrefs.SetString(BankedKey, KeptRunRules.AddBanked(PlayerPrefs.GetString(BankedKey, string.Empty), runId));
            }
            if (still != null) WriteFile(still, JsonUtility.ToJson(still));
            else PlayerPrefs.DeleteKey(Key);
        }

        /// <summary>Both copies, whatever is in them.</summary>
        public static void Drop()
        {
            if (!Enabled) return;
            PlayerPrefs.DeleteKey(Key);
            if (HasPage) PageText = string.Empty;
        }
    }
}
