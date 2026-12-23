using System;

namespace Shredsquatch.Terrain
{
    public static partial class CourseMap
    {
        // ---- Trick park ----------------------------------------------------------------------

        /// <summary>
        /// The base noise settles over the park's first metres (m), as it does over NoiseFade metres
        /// below the lodge: from here down to the lodge's end the ground is the section's grade, the
        /// valley and the park's own shapes alone, so every takeoff meets the landing built for it.
        /// </summary>
        public const double ParkNoiseFade = 240;

        /// <summary>
        /// The settling begins this far above the park (m), on the steep run-out of the cliffs: all of it inside the
        /// park, on top of the valley's growing sides, left spots by the fences where a slow board stopped.
        /// </summary>
        public const double ParkNoiseAbove = 100;

        /// <summary>The bank of snow the park's fences stand on: its height, how far it reaches in from the fence, and out behind it (m).</summary>
        public const double ParkBermHeight = 2.2;
        public const double ParkBermInside = 16;
        public const double ParkBermOutside = 24;

        /// <summary>
        /// The bank grows over ParkBermIn metres from ParkBermFrom, below where the noise settles and the
        /// valley deepens fastest (the slope must go on falling there), and is gone over the last (m).
        /// </summary>
        public const double ParkBermFrom = 120;
        public const double ParkBermIn = 180;
        public const double ParkBermOut = 90;

        /// <summary>
        /// The trick park's own local shapes (m, added to the base slope and the valley, LodgeValley) in a
        /// cycle, v metres into the section (0 to TrickParkLength): the banks under its fences, the half
        /// pipe and the tables and landings below its kickers (TrickParkLayout says where). A pure
        /// function of its arguments, called for every vertex, and exactly 0 at both ends of the section:
        /// the lodge's forecourt goes on from its last metre. LodgeLane(x) gives the lane's centre. Every
        /// lane of every cycle has the same.
        /// </summary>
        public static double ParkBowlHeight(int seed, int cycle, double x, double v)
        {
            if (!(v > 0) || v >= TrickParkLength) return 0;
            double dx = x - LodgeLane(x);
            return ParkBerm(dx, v) + ParkPipe(dx, v) + ParkLandings(dx, v);
        }

        // The bank under the fences: up to its top just inside them, level behind them, and down again
        private static double ParkBerm(double dx, double v)
        {
            double inside = TrickParkLayout.FenceHalf(v) - Math.Abs(dx);      // m in from the fence
            const double shelf = 2;
            if (inside >= ParkBermInside || inside <= -ParkBermOutside) return 0;

            double across = inside > shelf
                ? 1 - Smooth01((inside - shelf) / (ParkBermInside - shelf))
                : 1 - Smooth01((-inside - 2 * shelf) / (ParkBermOutside - 2 * shelf));
            return ParkBermHeight * across
                * Smooth01((v - ParkBermFrom) / ParkBermIn) * (1 - Smooth01((v - (TrickParkLength - ParkBermOut)) / ParkBermOut));
        }

        // The half pipe: a flat floor cut into the snow, walls curving up to both lips, a level deck
        // beside each and the bank down from it
        private static double ParkPipe(double dx, double v)
        {
            double u = Math.Abs(dx - TrickParkLayout.PipeX);
            if (u >= TrickParkLayout.PipeReach || v <= TrickParkLayout.PipeTop || v >= TrickParkLayout.PipeBottom) return 0;

            double along = Smooth01((v - TrickParkLayout.PipeTop) / TrickParkLayout.PipeRamp)
                * (1 - Smooth01((v - (TrickParkLayout.PipeBottom - TrickParkLayout.PipeRamp)) / TrickParkLayout.PipeRamp));
            return along * TrickParkLayout.PipeProfile(u);
        }

        // Below each kicker of the jump line: a table that falls away more gently than the slope, over a
        // round knuckle to a landing steeper than it
        private static double ParkLandings(double dx, double v)
        {
            double u = Math.Abs(dx - TrickParkLayout.JumpX);
            if (u >= TrickParkLayout.LandingReach) return 0;

            double along = TrickParkLayout.LandingAt(v);
            if (along <= 0) return 0;
            return along * (1 - Smooth01((u - TrickParkLayout.LandingCore) / (TrickParkLayout.LandingReach - TrickParkLayout.LandingCore)));
        }
    }
}
