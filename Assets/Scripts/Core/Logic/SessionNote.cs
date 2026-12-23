using System.Globalization;
using System.Text;

namespace Shredsquatch.Core
{
    /// <summary>
    /// The line that says what the game is doing, for the crash log of the page around a web build.
    /// Plain numbers in English whatever the player's language, so it reads the same in every log.
    /// </summary>
    public static class SessionNote
    {
        /// <summary>Real seconds between two lines.</summary>
        public const float Every = 2f;

        public static string Line(string state, string mode, double metres, double kmh, double secondsPlayed,
            int width, int height, bool smoothEdges, string quality, long managedBytes)
        {
            var line = new StringBuilder(128);
            line.Append(state).Append(' ').Append(mode)
                .Append(", ").Append(Number(metres / 1000.0, "0.00")).Append(" km")
                .Append(", ").Append(Number(kmh, "0")).Append(" km/h")
                .Append(", on for ").Append(Number(secondsPlayed, "0")).Append(" s")
                .Append(", ").Append(width).Append('x').Append(height)
                .Append(smoothEdges ? ", smooth" : ", not smoothed")
                .Append(", ").Append(quality)
                .Append(", ").Append(Number(managedBytes / 1048576.0, "0")).Append(" MB managed");
            return line.ToString();
        }

        // A number that is not one is worth seeing in a crash log, so it is written out as it is
        private static string Number(double value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
    }
}
