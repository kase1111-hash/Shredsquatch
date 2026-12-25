using System;
using System.Globalization;

namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// How numbers are written on screen: the same on the HUD and in the menus, whatever the
    /// machine's region settings (no "3,42 km" in one place and "3.42 km" in another).
    /// </summary>
    public static class UiText
    {
        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        /// <summary>
        /// Whole hundredths of a kilometre in a distance, rounded down: a milestone must never
        /// show on screen before the rider has actually reached it.
        /// </summary>
        public static int Hundredths(float km)
        {
            if (float.IsNaN(km) || km <= 0f) return 0;

            // The nudge keeps a stored 5.1 (really 5.0999999) from reading as 5.09
            double hundredths = Math.Floor(km * 100.0 + 1e-4);
            return hundredths >= int.MaxValue ? int.MaxValue : (int)hundredths;
        }

        /// <summary>"3.42 km", rounded down.</summary>
        public static string Km(float km)
        {
            return KmFromHundredths(Hundredths(km));
        }

        /// <summary>"3.42 km" from a count of hundredths, for callers that cache the count.</summary>
        public static string KmFromHundredths(int hundredths)
        {
            if (hundredths < 0) hundredths = 0;
            return (hundredths / 100).ToString(Culture) + "." + (hundredths % 100).ToString("00", Culture) + " km";
        }

        /// <summary>"128,450".</summary>
        public static string Number(int value)
        {
            return value.ToString("N0", Culture);
        }

        /// <summary>"118": a value rounded to the nearest whole number, no separators.</summary>
        public static string Whole(float value)
        {
            if (float.IsNaN(value)) value = 0f;
            return Math.Round(value, MidpointRounding.AwayFromZero).ToString("0", Culture);
        }

        /// <summary>"38.2": a value rounded to one decimal.</summary>
        public static string Tenths(float value)
        {
            if (float.IsNaN(value)) value = 0f;
            return Math.Round(value, 1, MidpointRounding.AwayFromZero).ToString("0.0", Culture);
        }

        /// <summary>"x1.5", "x2": a multiplier to one decimal, without a trailing ".0".</summary>
        public static string Times(float multiplier)
        {
            if (float.IsNaN(multiplier)) multiplier = 1f;
            return "x" + Math.Round(multiplier, 1, MidpointRounding.AwayFromZero).ToString("0.#", Culture);
        }

        /// <summary>"5:12" from seconds.</summary>
        public static string Clock(float seconds)
        {
            int whole = float.IsNaN(seconds) || seconds <= 0f ? 0 : (int)Math.Min(seconds, 359999f);
            return (whole / 60).ToString(Culture) + ":" + (whole % 60).ToString("00", Culture);
        }

        /// <summary>
        /// "71:04.382": minutes, seconds and milliseconds from seconds, rounded down like Clock.
        /// Counted in whole milliseconds, so the parts never disagree ("0:59.1000").
        /// </summary>
        public static string ClockMs(double seconds)
        {
            // The nudge keeps a sum of frames that is a hair short of a millisecond from losing it
            long ms = double.IsNaN(seconds) || seconds <= 0.0 ? 0L : (long)Math.Floor(Math.Min(seconds, 359999.999) * 1000.0 + 1e-3);
            return (ms / 60000L).ToString(Culture) + ":" + (ms / 1000L % 60L).ToString("00", Culture)
                + "." + (ms % 1000L).ToString("000", Culture);
        }

        /// <summary>"3.42 s".</summary>
        public static string Seconds(float seconds)
        {
            if (float.IsNaN(seconds) || seconds < 0f) seconds = 0f;
            return Math.Round(seconds, 2, MidpointRounding.AwayFromZero).ToString("0.00", Culture) + " s";
        }

        /// <summary>"4.25 kg" from grams, rounded down: no fish is heavier than it was.</summary>
        public static string Kilos(int grams)
        {
            int hundredths = Math.Max(0, grams) / 10;
            return (hundredths / 100).ToString(Culture) + "." + (hundredths % 100).ToString("00", Culture) + " kg";
        }

        /// <summary>"70%" from a 0-1 value.</summary>
        public static string Percent(float value01)
        {
            if (float.IsNaN(value01)) value01 = 0f;
            return Math.Round(value01 * 100.0, MidpointRounding.AwayFromZero).ToString("0", Culture) + "%";
        }
    }
}
