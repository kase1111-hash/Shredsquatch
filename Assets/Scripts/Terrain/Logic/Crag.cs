using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One crag (CragLayout): a broken ridge of rock that stands out of the snow along the fall line. Its
    /// outline is a boat's: it comes to a point uphill, so a rider heading down meets a wall that turns him
    /// aside and never one that stops him, and it closes again at its foot.
    /// </summary>
    public struct Crag
    {
        /// <summary>The outline widens by this much (m each side) to a metre from its point: 12.4 degrees off the fall line, so that a
        /// rider heading straight down puts no more than a graze's speed into the rock even at the top speed Nitro gives.</summary>
        public const double NoseSpread = 0.22;

        /// <summary>The same at the lower end, which nobody rides into.</summary>
        public const double TailSpread = 0.8;

        /// <summary>The uphill point of its outline, in course space.</summary>
        public double X, Z;

        /// <summary>From the point down the fall line to the lower end, the half width at its widest, and how far its highest peak stands over the snow (m).</summary>
        public double Length, HalfWidth, Height;

        /// <summary>Its own number: the art's dice.</summary>
        public int Id;

        public CragPlace Place;

        /// <summary>Half the outline's width, u metres down from its point: 0 at both ends and past them.</summary>
        public double HalfWidthAt(double u)
        {
            if (!(u > 0) || !(u < Length)) return 0;
            return Math.Min(HalfWidth, Math.Min(NoseSpread * u, TailSpread * (Length - u)));
        }

        /// <summary>True on the outline or within about margin of it (never less than margin away when false).</summary>
        public bool Covers(double x, double z, double margin)
        {
            double u = z - Z, across = Math.Abs(x - X);
            if (u < -margin || u > Length + margin || across > HalfWidth + margin) return false;
            return across <= HalfWidthAt(Math.Max(0, Math.Min(Length, u))) + margin * 1.3;
        }

        /// <summary>True when the convex polygon (x0, z0, x1, z1, ...) comes within margin of the outline.</summary>
        public bool Meets(double[] polygon, double margin)
        {
            if (polygon == null || polygon.Length < 6) return false;

            // The outline is convex: its corners in order, down the right side and back up the left
            double shoulder = HalfWidth / NoseSpread, hip = Length - HalfWidth / TailSpread;
            var outline = new[] { X, Z, X + HalfWidth, Z + shoulder, X + HalfWidth, Z + hip, X, Z + Length, X - HalfWidth, Z + hip, X - HalfWidth, Z + shoulder };
            return !Parted(outline, polygon, margin) && !Parted(polygon, outline, margin);
        }

        // Does a side of a keep all of b further than margin away?
        private static bool Parted(double[] a, double[] b, double margin)
        {
            int n = a.Length / 2;
            double area = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                area += a[2 * i] * a[2 * j + 1] - a[2 * j] * a[2 * i + 1];
            }
            double turn = area < 0 ? -1 : 1;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                double nx = (a[2 * j + 1] - a[2 * i + 1]) * turn, nz = -(a[2 * j] - a[2 * i]) * turn;
                double length = Math.Sqrt(nx * nx + nz * nz);
                if (length < 1e-9) continue;

                double nearest = double.MaxValue;
                for (int k = 0; k + 1 < b.Length; k += 2)
                {
                    nearest = Math.Min(nearest, ((b[k] - a[2 * i]) * nx + (b[k + 1] - a[2 * i + 1]) * nz) / length);
                }
                if (nearest > margin) return true;
            }
            return false;
        }
    }
}
