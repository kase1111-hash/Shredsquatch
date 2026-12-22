namespace Shredsquatch.Modes
{
    /// <summary>
    /// A jump's lip as the ghost meets it. It is thrown up when it goes over the lip, however fast it
    /// was, and a little before one it edges over to where the jump is, if that is not far. Engine-free.
    /// </summary>
    public static class GhostRamps
    {
        /// <summary>The most it edges over for a jump (m).</summary>
        public const double MostLure = 2.2;

        /// <summary>It looks for one this far ahead (m).</summary>
        public const double LureAhead = 26.0;

        private const double Edge = 0.25;       // metres past the deck's edge that still count, as for the rider

        /// <summary>
        /// Whether going from one place to another (along the jump's own way, m) crosses its lip, this far
        /// off its middle. halfWidth 0: as wide as you like.
        /// </summary>
        public static bool Crosses(double from, double to, double lip, double offMiddle, double halfWidth)
        {
            return from < lip && to >= lip && (halfWidth <= 0.0 || System.Math.Abs(offMiddle) <= halfWidth + Edge);
        }

        /// <summary>How far to edge over (m) for a jump whose middle is this far across from where it would ride; 0 when too far.</summary>
        public static double Lure(double across) => System.Math.Abs(across) <= MostLure ? across : 0.0;
    }
}
