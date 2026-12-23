using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One long rail (80 to 120 m, or about 250: LongRailSupers): what it looks like and where it runs, before anything is known of
    /// the snow under it. A layout fills in Look, X and Z and whatever it wants different; the
    /// terrain generator adds the snow (Ground, OriginX, OriginZ) and RailLineBuilder.Build makes it.
    /// X and Z are course space (CourseOrigin). The line belongs to the chunk its first point is in,
    /// so a layout's RailLines returns those whose first point lies in [minX, maxX) x [minZ, maxZ).
    /// Engine-free.
    /// </summary>
    public struct RailLineSpec
    {
        /// <summary>What it is made of.</summary>
        public RailLineLook Look;

        /// <summary>
        /// The path in plan, in riding order (downhill), at least 2 points, 80 to 120 m along or about 250. It may
        /// bend: RailLinePlan puts a knot on it every 8 m and eases any bend over 12 degrees.
        /// </summary>
        public double[] X, Z;

        /// <summary>
        /// Riding heights at the path's points, in the parent's frame, for a line that does not follow
        /// the snow (a handrail, a roof ridge); null = Height over the snow, clear of every hump.
        /// </summary>
        public double[] Tops;

        /// <summary>The riding height over the snow (m); 0 = the look's own (RailLineLooks.Height).</summary>
        public double Height;

        /// <summary>High above what lies below (GrindSurface.High): a fall off it keeps the line closed longer, for a rider a long time in the air.</summary>
        public bool High;

        /// <summary>No snow ramp at its uphill end: it starts at its full height (a line entered from a jump or a roof).</summary>
        public bool NoLeadIn;

        /// <summary>Two poles and a sign over its ride-on ramp (RailGateArt): one of the 250 m lines.</summary>
        public bool Gate;

        /// <summary>Picks among the look's small variations.</summary>
        public int Variant;

        /// <summary>GrindSurface.LineGroup of all its pieces; 0 = RailLineLooks.GroupOf its first point.</summary>
        public int LineGroup;

        /// <summary>Most points one ride of the whole line pays before multipliers; 0 = by its length (RailLineLooks.CapFor).</summary>
        public int PointsCap;

        /// <summary>What the HUD calls it; null = the look's own (RailLineLooks.Name).</summary>
        public string Name;

        /// <summary>The snow's height in the parent's frame at a course x and z (filled in by the terrain generator).</summary>
        public Func<double, double, double> Ground;

        /// <summary>The course x and z of the parent's origin (filled in by the terrain generator).</summary>
        public double OriginX, OriginZ;

        /// <summary>The lighter model (phones, the Low quality level).</summary>
        public bool Light;

        /// <summary>A straight line from (x0, z0) to (x1, z1).</summary>
        public static RailLineSpec Straight(RailLineLook look, double x0, double z0, double x1, double z1)
        {
            return new RailLineSpec { Look = look, X = new[] { x0, x1 }, Z = new[] { z0, z1 } };
        }

        /// <summary>A line that follows centreX(z) from z0 down to z1 (a gully's middle, a creek, a corridor), read every 4 m.</summary>
        public static RailLineSpec Along(RailLineLook look, double z0, double z1, Func<double, double> centreX)
        {
            int n = Math.Max(1, (int)Math.Ceiling((z1 - z0) / 4.0));
            var x = new double[n + 1];
            var z = new double[n + 1];
            for (int i = 0; i <= n; i++)
            {
                z[i] = z0 + (z1 - z0) * i / n;
                x[i] = centreX(z[i]);
            }
            return new RailLineSpec { Look = look, X = x, Z = z };
        }

        /// <summary>The path's length in plan (m).</summary>
        public double PlanLength
        {
            get
            {
                double length = 0;
                if (X == null || Z == null) return length;
                for (int i = 1; i < X.Length && i < Z.Length; i++)
                {
                    double dx = X[i] - X[i - 1], dz = Z[i] - Z[i - 1];
                    length += Math.Sqrt(dx * dx + dz * dz);
                }
                return length;
            }
        }
    }
}
