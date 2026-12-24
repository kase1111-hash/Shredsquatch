using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One crag (CragLayout): tall rock that stands out of the snow along the fall line. Its
    /// outline is a boat's: it comes to a point uphill, so a rider heading down meets a wall that turns them
    /// aside and never one that stops them, and it closes again at its foot. An arch and a split boulder are two such
    /// boats side by side (Legs), with the way through between them. A rock that is ridden (CragDeck) begins and ends
    /// blunt instead (Mouth, Stern): it starts level with the snow there, so there is no side to run into, and it keeps the
    /// snow below its end clear to come down on (Landing).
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

        /// <summary>From the point down the fall line to the lower end, the half width at its widest (of one leg, where there are two), and how far its highest peak stands over the snow (m).</summary>
        public double Length, HalfWidth, Height;

        /// <summary>Its own number: the art's dice.</summary>
        public int Id;

        public CragPlace Place;
        public CragStyle Style;

        /// <summary>From X to the middle line of either leg (m); 0 for a crag of one body.</summary>
        public double LegOffset;

        /// <summary>Half its width at the very point and at the very foot (m): 0 but for a rock that is ridden.</summary>
        public double Mouth, Stern;

        /// <summary>The clear snow under the end of a ridden rock: how long it is (0 for none), how far down from the point it begins, and its middle and half its width there (m, from X).</summary>
        public double Landing, LandingFrom, LandingX, LandingHalf;

        /// <summary>The landing widens by this much (m to each side) a metre.</summary>
        public const double LandingFan = 0.12;

        /// <summary>The snow this far above the point of a ridden rock is kept clear too, a little wider than its mouth: the way on (m).</summary>
        public const double Approach = 16;

        /// <summary>From the point to the end of all the ground it takes, its landing with it (m).</summary>
        public double Down => Landing > 0 ? Math.Max(Length, LandingFrom + Landing) : Length;

        /// <summary>From X to the outermost ground it takes (m).</summary>
        public double Side => Landing > 0 ? Math.Max(Reach, Math.Abs(LandingX) + LandingHalf + LandingFan * Landing) : Reach;

        /// <summary>How many bodies it stands on: 1, or 2 with the way through between them.</summary>
        public int Legs => LegOffset > 0 ? 2 : 1;

        /// <summary>From X to its outermost rock (m).</summary>
        public double Reach => LegOffset + HalfWidth;

        /// <summary>Half the width of the way through at its narrowest (m), 0 where there is none.</summary>
        public double GapHalf => LegOffset > 0 ? LegOffset - HalfWidth : 0;

        /// <summary>Leg k as a crag of its own: 0 the one at the smaller x (or the only one), 1 the other.</summary>
        public Crag Leg(int k)
        {
            Crag leg = this;
            leg.X += k == 0 ? -LegOffset : LegOffset;
            leg.LegOffset = 0;
            return leg;
        }

        /// <summary>Half a leg's outline's width, u metres down from its point: 0 past both ends, and Mouth and Stern at them.</summary>
        public double HalfWidthAt(double u)
        {
            if (!(u >= 0) || !(u <= Length)) return 0;
            return Math.Min(HalfWidth, Math.Min(Mouth + NoseSpread * u, Stern + TailSpread * (Length - u)));
        }

        /// <summary>Metres down from the point to where it is at its widest, and to where it begins to close.</summary>
        public double Shoulder => (HalfWidth - Mouth) / NoseSpread;
        public double Hip => Length - (HalfWidth - Stern) / TailSpread;

        /// <summary>True on the snow that a ridden rock keeps clear, or within margin of it: the way on above its point, and the landing below its end.</summary>
        public bool OnRide(double x, double z, double margin)
        {
            if (!(Landing > 0)) return false;
            double u = z - Z;
            if (u > -Approach - margin && u <= 0 && Math.Abs(x - X) < Mouth + 2 + margin) return true;
            u -= LandingFrom;
            return u > -margin && u < Landing + margin && Math.Abs(x - X - LandingX) < LandingHalf + LandingFan * Math.Max(0, u) + margin;
        }

        /// <summary>True on the rock's outline or within about margin of it (never less than margin away when false). The way through a pair is not rock (InGap).</summary>
        public bool Covers(double x, double z, double margin)
        {
            double u = z - Z, across = Math.Abs(Math.Abs(x - X) - LegOffset);
            if (u < -margin || u > Length + margin || across > HalfWidth + margin) return false;
            return across <= HalfWidthAt(Math.Max(0, Math.Min(Length, u))) + margin * 1.3;
        }

        /// <summary>True between the two legs of a pair, from margin above their points to margin past their feet: open snow, but nothing may be built there.</summary>
        public bool InGap(double x, double z, double margin)
        {
            return LegOffset > 0 && Math.Abs(x - X) < LegOffset && z > Z - margin && z < Z + Length + margin;
        }

        /// <summary>True when the convex polygon (x0, z0, x1, z1, ...) comes within margin of the rock or of the way through it.</summary>
        public bool Meets(double[] polygon, double margin)
        {
            if (polygon == null || polygon.Length < 6) return false;
            if (LegOffset > 0)
            {
                var gap = new[] { X - LegOffset, Z, X + LegOffset, Z, X + LegOffset, Z + Length, X - LegOffset, Z + Length };
                return Leg(0).Meets(polygon, margin) || Leg(1).Meets(polygon, margin)
                    || !Parted(gap, polygon, margin) && !Parted(polygon, gap, margin);
            }

            // The outline is convex: its corners in order, down the right side and back up the left
            double shoulder = Z + Shoulder, hip = Z + Hip, foot = Z + Length;
            var outline = new[]
            {
                X + Mouth, Z, X + HalfWidth, shoulder, X + HalfWidth, hip, X + Stern, foot, X - Stern, foot, X - HalfWidth, hip, X - HalfWidth, shoulder, X - Mouth, Z
            };
            return !Parted(outline, polygon, margin) && !Parted(polygon, outline, margin);
        }

        // Does a side of the convex polygon a keep all of b further than margin away?
        internal static bool Parted(double[] a, double[] b, double margin)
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
