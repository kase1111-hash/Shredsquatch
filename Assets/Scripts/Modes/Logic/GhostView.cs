using System;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// What the player can see of the slope round the rider, in the plane: x across the course, ahead down
    /// it, both from the rider. It says where across a ghost so far ahead must be to be in sight, and how
    /// far ahead a ghost must be to be seen under a rider high in the air. Engine-free.
    /// </summary>
    public struct GhostView
    {
        /// <summary>How much of the view counts as in sight, from its middle to either side.</summary>
        public const double Share = 0.8;

        // A rider going further across the hill than this is looking away: the ghost stays with the slope
        private const double MostHeading = 60.0 * Math.PI / 180.0;
        private const double MostAngle = 80.0 * Math.PI / 180.0;

        /// <summary>How far behind the rider the view is from (m): 0 at the rider's own eyes.</summary>
        public double Back;

        /// <summary>The tangent of half the angle the view shows across.</summary>
        public double TanHalfAcross;

        /// <summary>The way the view faces, radians from straight down the course, + toward +x.</summary>
        public double Heading;

        /// <summary>How far the view's place is over the middle of a rider standing on the ghost's snow (m).</summary>
        public double Over;

        /// <summary>The tangent of the steepest angle down the view shows.</summary>
        public double TanDown;

        /// <summary>The strip of the slope in sight this far ahead (m, across from the rider).</summary>
        public void Across(double ahead, out double left, out double right)
        {
            double heading = Math.Max(-MostHeading, Math.Min(MostHeading, Heading));
            double half = Math.Atan(Share * Math.Max(0.05, TanHalfAcross));
            double fromX = -Back * Math.Sin(heading);
            double depth = ahead + Back * Math.Cos(heading);
            left = fromX + depth * Math.Tan(Math.Max(-MostAngle, heading - half));
            right = fromX + depth * Math.Tan(Math.Min(MostAngle, heading + half));
        }

        /// <summary>The least a ghost must be ahead (m) not to be out of the bottom of the view: 0 or less while riding.</summary>
        public double LeastAhead()
        {
            const double Shallowest = 0.45;
            return Over / Math.Max(Shallowest, TanDown) - Back;
        }
    }
}
