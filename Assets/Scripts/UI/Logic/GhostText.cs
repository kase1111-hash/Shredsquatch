using System;
using System.Globalization;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The words of the race against the ghost: the mode's line on the title, the gap on the HUD (which
    /// has the room of "AVALANCHE MODE" and no more) and the banners. None of them is shown before the
    /// mode is open. Engine-free.
    /// </summary>
    public static class GhostText
    {
        /// <summary>Seconds from one writing of the gap to the next.</summary>
        public const float RefreshSeconds = 0.2f;

        /// <summary>Seconds a banner stays up.</summary>
        public const float BannerSeconds = 2.2f;

        public const string RiderPassed = "YOU PASSED YOUR GHOST";
        public const string GhostPassed = "YOUR GHOST PASSED YOU";
        public const string Won = "YOU BEAT YOUR GHOST";
        public const string WonSubtitle = "It never came this far";

        private const string Level = "GHOST LEVEL";
        private const string RaceHint = "Your best run, as a ghost: ahead if it was faster, behind if you are.";
        private const string NoRunHint = "No run to race yet. This one will be the first.";

        /// <summary>What the title says of the mode, by whether there is a run to race.</summary>
        public static string Hint(bool hasRun) => hasRun ? RaceHint : NoRunHint;

        /// <summary>Whether a gap is written as level: under a metre either way.</summary>
        public static bool IsLevel(double metres) => Math.Abs(metres) < 1.0;

        /// <summary>
        /// The gap: "GHOST +28 m 3.4 s" while the ghost is that far ahead, "-" while it is behind. The
        /// seconds go once the metres need their room.
        /// </summary>
        public static string Gap(double metres, double seconds)
        {
            if (IsLevel(metres)) return Level;

            string sign = metres > 0.0 ? "GHOST +" : "GHOST -";
            double far = Math.Abs(metres);
            string text = sign + Distance(far);
            if (far >= 999.5) return text;

            double time = Math.Abs(seconds);
            bool near = far < 99.5;
            if (time >= (near ? 99.5 : 9.5)) return text;
            return text + " " + time.ToString(near && time < 9.95 ? "0.0" : "0", CultureInfo.InvariantCulture) + " s";
        }

        /// <summary>
        /// Once the ghost's run is over and passed: "BEATEN +120 m". Not "new best": the best distance may
        /// be older than the tapes are, or have been ridden in another mode.
        /// </summary>
        public static string Beaten(double metres) => "BEATEN +" + Distance(Math.Max(0.0, metres));

        private static string Distance(double metres)
        {
            if (metres < 999.5) return metres.ToString("0", CultureInfo.InvariantCulture) + " m";
            return (metres / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " km";
        }
    }
}
