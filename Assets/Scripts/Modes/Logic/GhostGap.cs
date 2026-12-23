using System;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// How the ghost is shown for how far ahead it really is. It is always drawn at its true gap, so that
    /// one look says who is quicker: a figure near by, one that is drawn a little larger than life further
    /// off, and from a few dozen metres on a light over its head (GhostBeacon), which is all there is to
    /// see of it half a kilometre away. Behind the rider it is where it is as well, for whoever looks
    /// back; the HUD has a mark for those who do not (GhostCue). Engine-free.
    /// </summary>
    public static class GhostGap
    {
        /// <summary>
        /// Drawn exactly where it is up to here (m): short of where the view ends (1000 m). Past it, its
        /// light stays on the horizon.
        /// </summary>
        public const double MostDrawn = 850.0;

        /// <summary>The figure is drawn between these (m): further behind nobody sees it, further ahead it is a few pixels.</summary>
        public const double LeavesAt = -60.0, FigureEnds = 300.0;

        /// <summary>The snow, the decks and the jumps under it are felt for up to here (m); further off it follows the slope alone.</summary>
        public const double FeltFor = 160.0;

        private const double FadesBehind = 20.0, FadesAhead = 40.0;     // metres over which the figure goes at either end
        private const double LifeSize = 60.0, MostScale = 2.2;
        private const double BeaconFrom = 25.0, BeaconFull = 50.0;

        /// <summary>Metres ahead it is drawn, for a true gap (m, + the ghost is ahead): the gap itself.</summary>
        public static double Drawn(double gap) => Math.Min(gap, MostDrawn);

        /// <summary>Whether the figure is drawn at all.</summary>
        public static bool ShowsFigure(double gap) => gap > LeavesAt && gap < FigureEnds;

        /// <summary>How solid the figure is, of 1: all of it, but at the two ends of where it is drawn.</summary>
        public static double Solid(double gap)
        {
            return Ease((gap - LeavesAt) / FadesBehind) * Ease((FigureEnds - gap) / FadesAhead);
        }

        /// <summary>
        /// How many times life size the figure is: 1 up to 60 m, then growing as it gets further off, so it
        /// stays as tall on the screen until it is a little over twice its size, and gets smaller from there.
        /// </summary>
        public static double Scale(double gap) => Math.Max(1.0, Math.Min(MostScale, gap / LifeSize));

        /// <summary>How much of the light over it there is, of 1.</summary>
        public static double Beacon(double gap) => Ease((gap - BeaconFrom) / (BeaconFull - BeaconFrom));

        /// <summary>How far over its feet the light starts (m): just over the figure's head, however large it is drawn.</summary>
        public static double BeaconLift(double gap) => 2.0 * Scale(gap) + 0.6;

        /// <summary>
        /// How tall the light is (m): tall enough to be seen over the brows between, and always a smaller
        /// thing on the screen the further off it is.
        /// </summary>
        public static double BeaconHeight(double gap) => 10.0 + 0.05 * Drawn(gap);

        /// <summary>How wide the light is at its widest (m): never a hair on the screen.</summary>
        public static double BeaconWidth(double gap) => Math.Max(1.0, 0.013 * Drawn(gap));

        private static double Ease(double u)
        {
            u = Math.Max(0.0, Math.Min(1.0, u));
            return u * u * (3.0 - 2.0 * u);
        }
    }
}
