using Shredsquatch.Core;

namespace Shredsquatch.UI
{
    /// <summary>The display page's words: what its rows show and the line under them. No UnityEngine.</summary>
    public static class DisplayText
    {
        /// <summary>The limit row's value: "&lt;  60  &gt;".</summary>
        public static string Limit(int limit) => SettingsText.Choice(limit.ToString(), FrameRateRules.Limits.Length > 1);

        /// <summary>The counter row's value.</summary>
        public static string Counter(bool shown) => OnOff(shown);

        /// <summary>The value of a row that is on or off.</summary>
        public static string OnOff(bool shown) => shown ? "ON" : "OFF";

        /// <summary>The line on the settings page while the cursor is on DISPLAY.</summary>
        public const string PageHint = "The view, camera motion, frame rate and smooth edges";

        public const string DefaultLimitHint = "The easiest on the battery and the fans";
        public const string BrowserHint = "A browser draws no more than your screen shows";
        public const string FastHint = "Smoother, on a screen and a computer that keep up";
        public const string CounterHint = "Shows how many frames are drawn each second";

        public const string EdgesOnHint = "Turn this off if the game runs slowly";
        public const string EdgesOffHint = "Turn this on for smoother, sharper edges";

        /// <summary>The line while the cursor is on the smooth edges row: what the other choice is for.</summary>
        public static string EdgesHint(bool on) => on ? EdgesOnHint : EdgesOffHint;

        /// <summary>The view row's value: "&lt;  OWN EYES  &gt;".</summary>
        public static string View(bool behind) => SettingsText.Choice(behind ? "BEHIND THE RIDER" : "OWN EYES", true);

        /// <summary>The camera motion row's value: "&lt;  FULL  &gt;".</summary>
        public static string Motion(bool calm) => SettingsText.Choice(calm ? "CALM" : "FULL", true);

        public const string ViewKeysHint = "V, or Back on a gamepad, changes it as you ride";
        public const string ViewTouchHint = "VIEW changes it as you ride";

        /// <summary>The line while the cursor is on the view row: what else changes it.</summary>
        public static string ViewHint(bool touch) => touch ? ViewTouchHint : ViewKeysHint;

        public const string MotionFullHint = "The picture shakes and leans with the ride";
        public const string MotionCalmHint = "The picture stays steady: no shaking, leaning or widening";

        /// <summary>The line while the cursor is on the camera motion row: what is chosen does.</summary>
        public static string MotionHint(bool calm) => calm ? MotionCalmHint : MotionFullHint;

        /// <summary>
        /// The line while the cursor is on the limit row, for a screen of this rate (frames a second,
        /// 0 when it is not known, as in a browser).
        /// </summary>
        public static string LimitHint(int limit, double screenRate, bool inBrowser)
        {
            if (limit <= FrameRateRules.Default) return DefaultLimitHint;
            if (inBrowser) return BrowserHint;
            if (screenRate >= 1.0 && screenRate < 10000.0 && limit > screenRate * (1.0 + FrameRateRules.Tolerance))
            {
                return "Your screen shows " + (int)System.Math.Round(screenRate) + " a second, so you will see no more";
            }
            return FastHint;
        }
    }
}
