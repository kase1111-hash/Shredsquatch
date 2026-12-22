using System;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// How far down the slope from the rider the ghost is drawn, for how far it really is. Exact while it
    /// is near; past that squeezed, more the further it gets, so a ghost half a kilometre off is still a
    /// figure ahead that one can see. The HUD has the true number. Engine-free.
    /// </summary>
    public static class GhostGap
    {
        /// <summary>Drawn exactly where it is up to here (m).</summary>
        public const double Near = 10.0;

        /// <summary>Never drawn as far ahead as this (m): a rider there is still some forty pixels tall.</summary>
        public const double Far = 24.0;

        /// <summary>
        /// The least it is ever drawn ahead (m). No view shows what is behind the rider, or level with the
        /// eyes, so a ghost that has fallen back is held here, at the edge of sight, and dimmed.
        /// </summary>
        public const double Least = 1.5;

        /// <summary>How solid the ghost is while it is behind the rider, of 1.</summary>
        public const double BehindShare = 0.5;

        private const double DimOver = 4.0;     // metres behind at which it is all the way dimmed

        /// <summary>
        /// Metres ahead for a true gap (m, + the ghost is ahead): itself up to Near, then ever closer to
        /// Far without a kink.
        /// </summary>
        public static double Squeeze(double gap)
        {
            if (gap <= Near) return gap;
            return Near + (Far - Near) * (1.0 - Math.Exp(-(gap - Near) / (Far - Near)));
        }

        /// <summary>Metres ahead it is drawn: squeezed, and never behind or level.</summary>
        public static double Drawn(double gap) => Math.Max(Least, Squeeze(gap));

        /// <summary>How solid it is: 1 while it is ahead, down to BehindShare as it falls behind.</summary>
        public static double Solid(double gap)
        {
            double u = Math.Min(1.0, Math.Max(0.0, -gap / DimOver));
            return 1.0 + (BehindShare - 1.0) * u * u * (3.0 - 2.0 * u);
        }
    }
}
