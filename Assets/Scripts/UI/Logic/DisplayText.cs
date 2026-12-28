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
        public const string PageHint = "The view, camera motion, frame rate, edges and weather";

        /// <summary>The weather row's value: "&lt;  SNOWSTORM  &gt;".</summary>
        public static string Weather(WeatherChoice weather) => SettingsText.Choice(NameOf(weather), true);

        private static string NameOf(WeatherChoice weather)
        {
            switch (weather)
            {
                case WeatherChoice.Clear: return "CLEAR";
                case WeatherChoice.Snowfall: return "SNOWFALL";
                case WeatherChoice.Fog: return "FOG";
                case WeatherChoice.Snowstorm: return "SNOWSTORM";
                default: return "NATURAL";
            }
        }

        /// <summary>The fog row's value: "&lt;  THICK  &gt;".</summary>
        public static string Fog(FogChoice fog) => SettingsText.Choice(NameOf(fog), true);

        private static string NameOf(FogChoice fog)
        {
            switch (fog)
            {
                case FogChoice.Light: return "LIGHT";
                case FogChoice.Thick: return "THICK";
                case FogChoice.Dense: return "DENSE";
                default: return "NATURAL";
            }
        }

        public const string NaturalHint = "The mountain's own weather: it changes on the way down";
        public const string ClearHint = "Clear air all the way, and the snowflakes that always fall";
        public const string SnowfallHint = "Much more snow in the air, under a light grey sky";
        public const string FogWeatherHint = "The mountain is wrapped in fog from top to bottom";
        public const string SnowstormHint = "A snowstorm all around you, with no wind pushing you";
        public const string StormModeHint = "Storm Mode always has its own blizzard";

        /// <summary>The line while the cursor is on the weather row: what is chosen looks like. In a run of Storm Mode it changes nothing.</summary>
        public static string WeatherHint(WeatherChoice weather, bool inStormMode)
        {
            if (inStormMode) return StormModeHint;
            switch (weather)
            {
                case WeatherChoice.Clear: return ClearHint;
                case WeatherChoice.Snowfall: return SnowfallHint;
                case WeatherChoice.Fog: return FogWeatherHint;
                case WeatherChoice.Snowstorm: return SnowstormHint;
                default: return NaturalHint;
            }
        }

        /// <summary>The line while the cursor is on the fog row.</summary>
        public const string FogHint = "Thicker fog also draws less: it can run faster on a slow machine";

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
