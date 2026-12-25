using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The outside of a tunnel that goes through the couloir's rock (SnowTunnelThrough), cut across at one z: where it leans out of the wall. Toward the
    /// gully it is a hump of snow like any other tunnel's. Toward the rock there is no way past, so there the snow is banked against
    /// the wall, level with the arch: a ramp above the mouth that leads up and over it. All along the rock it is blown up a little to
    /// meet the foot of the face, which is cut away over the arch (RockLift). Inside the mountain there is none. Engine-free.
    /// </summary>
    public readonly struct SnowTunnelHood
    {
        /// <summary>The rock's foot is this far (m) over a hump that is this much wider than the tunnel's: neither the rock's blocks nor the smooth wall reach into the hollow.</summary>
        public const double RockOver = 1.0, RockWider = 2.6;

        /// <summary>The snow goes this far on under the rock (m).</summary>
        public const double Under = 2;

        // The drift at the rock: it begins this far out (m), and reaches this far over the wider hump
        private const double DriftOut = 4.5, DriftOver = 0.45;

        // The bank against the wall: so much of the arch's height
        private const double Bank = 0.93;

        private readonly SnowTunnelShape _shape;
        private readonly double _crest, _cut, _shift;

        /// <summary>+1 where the rock is right of it (+x), -1 left.</summary>
        public readonly int Wall;

        /// <summary>Metres from the tunnel's middle to the line of the rock, counted toward it: less than 0 where the middle is inside the mountain.</summary>
        public readonly double Rock;

        /// <summary>The outside begins this far from the middle on the open side and on the rock's (where the ridges are cut open to the sky), and ends there (m).</summary>
        public double Cut => _cut;
        public double OpenFrom => Math.Max(_cut, -Rock - Under);
        public double OpenTo => Math.Max(_shape.Outer - _shift, Math.Min(-Rock + DriftOut, _shape.Outer + RockWider));
        public double WallTo => Rock + Under;

        /// <summary>True where none of it can be seen any more.</summary>
        public bool Buried => OpenFrom >= OpenTo;

        private SnowTunnelHood(in SnowTunnel t, double z)
        {
            _shape = t.Shape;
            bool below = z > t.MiddleZ;
            Wall = below ? -t.Dir : t.Dir;
            Rock = SnowTunnelThrough.RockAcross(in t, z, below);

            // Between the ridges the crest is as high as they are, and it stands beside the hollow, so that a low ridge is a narrow one
            double side = t.SideHeight(z);
            _crest = side * _shape.Top / _shape.High;
            SnowTunnelShape.Point(_shape.InnerU, _shape.InnerY, _shape.InnerAt(side), out _cut, out _);
            SnowTunnelShape.Point(_shape.OuterU, _shape.OuterY, _shape.OuterAt(_crest), out double brow, out _);
            _shift = Math.Max(0, brow - _cut - 1);
        }

        public static SnowTunnelHood At(in SnowTunnel t, double z) => new SnowTunnelHood(in t, z);

        /// <summary>How high it stands over the snow at u, metres from the tunnel's middle square to its way, right of it positive. 0 past its foot and inside the mountain.</summary>
        public double Height(double u)
        {
            double a = Math.Abs(u), toward = u * Wall;
            if (toward > WallTo || (toward <= 0 && a > OpenTo)) return 0;
            double y = Math.Min(_shape.HumpAt(a + _shift), _crest);
            if (toward > 0) y = Math.Max(y, Bank * _crest);

            // The drift
            double near = 1 - Math.Max(0, Rock - toward) / DriftOut;
            if (near <= 0) return y;
            double over = Math.Min(_shape.HumpAt(Math.Max(0, a - RockWider)) + DriftOver, _crest + DriftOver * _crest / _shape.Top);
            return over > y ? y + (over - y) * near * near * (3 - 2 * near) : y;
        }

        /// <summary>The same at a place on the course (x, z), where a tunnel goes through; 0 elsewhere, and between its ridges.</summary>
        public static double HeightAt(int seed, double x, double z)
        {
            if (!SnowTunnelThrough.TryNearest(seed, x, z, 0, out SnowTunnel t)) return 0;
            SnowTunnelHood hood = At(in t, z);
            double u = t.Across(x, z);
            return Math.Abs(u) < hood._cut ? 0 : hood.Height(u);
        }

        /// <summary>
        /// How high over the snow the rock's foot is over a tunnel, at a place (course x, z) where it would stand in it or close to it; 0 elsewhere.
        /// </summary>
        public static double RockLift(int seed, double x, double z)
        {
            if (!SnowTunnelThrough.TryNearest(seed, x, z, 0, out SnowTunnel t)) return 0;
            double u = Math.Max(0, Math.Abs(t.Across(x, z)) - RockWider);
            if (u >= t.Shape.Outer) return 0;
            double crest = t.SideHeight(z + (z < t.MiddleZ ? 4 : -4)) * t.Shape.Top / t.Shape.High;
            return crest <= 0 ? 0 : Math.Min(t.Shape.HumpAt(u), crest) + RockOver * Math.Min(1, crest);
        }
    }
}
