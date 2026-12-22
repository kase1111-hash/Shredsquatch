using System;

namespace Shredsquatch.Core
{
    /// <summary>
    /// The frame rate limit the player picks, and how the engine keeps to it. Where the screen's own
    /// rate is a whole number of times the limit, the frames wait for the screen, which never tears
    /// a picture; elsewhere the engine keeps the time itself. No UnityEngine.
    /// </summary>
    public static class FrameRateRules
    {
        /// <summary>Frames a second until the player picks another limit.</summary>
        public const int Default = 60;

        /// <summary>The limits to pick from, slowest first.</summary>
        public static readonly int[] Limits = { 60, 120, 240 };

        /// <summary>
        /// Real screens are a little off their names (59.94, 119.88 or 143.98 a second), so a rate
        /// this near the limit (a share of it) is the limit.
        /// </summary>
        public const double Tolerance = 0.02;

        /// <summary>The most of the screen's frames the engine can wait for between two of its own.</summary>
        public const int MostVSyncs = 4;

        /// <summary>A limit as saved: one of Limits, or Default for anything else.</summary>
        public static int Resolve(int saved) => Array.IndexOf(Limits, saved) >= 0 ? saved : Default;

        /// <summary>The limit after this one in a direction (-1 or 1), round from either end to the other.</summary>
        public static int Next(int limit, int direction)
        {
            int at = Array.IndexOf(Limits, Resolve(limit));
            int step = direction < 0 ? -1 : 1;
            return Limits[(at + step + Limits.Length) % Limits.Length];
        }

        /// <summary>
        /// What to tell the engine for this limit on a screen of this rate (frames a second; 0 or
        /// less, or NaN, when it is not known). Phones and tablets keep to targetFrameRate and pay no
        /// heed to vSyncCount, so for them waitsForScreen is false.
        /// </summary>
        public static FramePlan Plan(int limit, double screenRate, bool waitsForScreen)
        {
            limit = Resolve(limit);
            if (waitsForScreen && screenRate > 0.0 && !double.IsInfinity(screenRate))
            {
                double count = Math.Round(screenRate / limit);
                if (count >= 1.0 && count <= MostVSyncs && Math.Abs(screenRate / count - limit) <= Tolerance * limit)
                {
                    return new FramePlan((int)count, -1);
                }
            }
            return new FramePlan(0, limit);
        }

        /// <summary>
        /// In a browser the page keeps to the limit (WebPage.LimitFrames), so the engine draws
        /// whenever the page lets it: one frame for each the page gives.
        /// </summary>
        public static FramePlan PagePlan() => new FramePlan(1, -1);
    }
}
