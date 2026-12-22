using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The snow's slope at a grid vertex as it is shaded and coloured. Over smooth ground it is the
    /// central difference. At the edge of a vertical step, where the slope on one side breaks from the
    /// slope on the other by more than Break, it is the gentler side's own slope: the snow by an edge is
    /// flat right up to it, and an average with the cliff's face would shade the last cell as a round hill.
    /// </summary>
    public static class SnowEdge
    {
        /// <summary>
        /// Change of slope (rise per metre) across one vertex that makes it an edge. Smooth features reach
        /// 0.7 (the moguls); a 5 m drop makes 1.25.
        /// </summary>
        public const double Break = 0.9;

        /// <summary>True where the slope before the vertex and the slope after it do not belong to one surface.</summary>
        public static bool IsBreak(double before, double here, double after, double spacing)
        {
            return Math.Abs(before - 2 * here + after) > Break * spacing;
        }

        /// <summary>The rise per metre at the vertex: half the rise from before to after, or the gentler side's own at a break.</summary>
        public static double Slope(double before, double here, double after, double spacing)
        {
            if (!IsBreak(before, here, after, spacing)) return (after - before) / (2 * spacing);
            double up = here - before, down = after - here;
            return (Math.Abs(up) < Math.Abs(down) ? up : down) / spacing;
        }
    }
}
