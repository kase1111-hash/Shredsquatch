using System;

namespace Shredsquatch.Terrain
{
    /// <summary>Where on the course a snow tunnel stands.</summary>
    public enum SnowTunnelPlace { Glacier, Ridge, TreeLine }

    /// <summary>A hole in a tunnel's roof: the middle of it down the course, and half its length and width (m).</summary>
    public struct SnowTunnelHole
    {
        public double Z, HalfLong, HalfWide;
    }

    /// <summary>
    /// One snow tunnel (SnowTunnelLayout says where they are): about 500 m of hollow in a hump of snow, down the fall line,
    /// or, in the couloir, straight through the rock between two gullies (SnowTunnelThrough). Above its mouth two ridges of snow rise out of
    /// the slope, Lead metres long, that turn into the sides of the arch: who comes wide of the mouth rides up on one of them, and on over the top.
    /// Course coordinates (z down the mountain).
    /// </summary>
    public readonly struct SnowTunnel
    {
        /// <summary>The mouth's ridges begin this far above it; those below the way out are this long (m).</summary>
        public const double Lead = 28, Tail = 16;

        /// <summary>In the couloir there is the other half of a gully's floor to leave open, so both are short there, and rise more evenly (m).</summary>
        public const double HoodLead = 16;

        // How the ridges rise: this power of the way along them
        private const double RisePower = 2.4, HoodPower = 1.25;

        /// <summary>A hole is this long and wide (m, half), and there is one about this often.</summary>
        public const double HoleLong = 4.5, HoleWide = 2.4, HoleEvery = 52;

        // The first and the last of them are this far inside
        private const double HoleInset = 34;

        public readonly SnowTunnelPlace Place;
        public readonly int Seed, Cycle, Line;

        /// <summary>The roof is whole from here to there.</summary>
        public readonly double StartZ, EndZ;

        public readonly SnowTunnelShape Shape;

        // Through a ridge: a place on its middle halfway, and how many metres across it goes for one down
        private readonly double _middleX, _middleZ, _slope;

        public SnowTunnel(int seed, SnowTunnelPlace place, int cycle, int line, double startZ, double endZ)
        {
            Seed = seed;
            Place = place;
            Cycle = cycle;
            Line = line;
            StartZ = startZ;
            EndZ = endZ;
            Shape = SnowTunnelShape.Of(place);
            _middleX = _middleZ = _slope = 0;
        }

        /// <summary>One through the ridge between two gullies (SnowTunnelThrough): straight, through (middleX, middleZ), slope metres to the right for one down.</summary>
        public SnowTunnel(int seed, int cycle, int line, double middleX, double middleZ, double slope, double startZ, double endZ)
            : this(seed, SnowTunnelPlace.Ridge, cycle, line, startZ, endZ)
        {
            _middleX = middleX;
            _middleZ = middleZ;
            _slope = slope;
        }

        /// <summary>Through a ridge: the ridge's number (gully Ridge is left of it, gully Ridge + 1 right), +1 for a way to the right and -1 to the left, and the gullies it leaves and joins.</summary>
        public int Ridge => Line >> 4;
        public int Dir => _slope < 0 ? -1 : 1;
        public int FromGully => _slope < 0 ? Ridge + 1 : Ridge;
        public int ToGully => _slope < 0 ? Ridge : Ridge + 1;

        /// <summary>Where it crosses the ridge, halfway between its gullies (course z).</summary>
        public double MiddleZ => Place == SnowTunnelPlace.Ridge ? _middleZ : 0.5 * (StartZ + EndZ);

        /// <summary>How long the ridges at its two ends are (m).</summary>
        public double LeadLong => Place == SnowTunnelPlace.Ridge ? HoodLead : Lead;
        public double TailLong => Place == SnowTunnelPlace.Ridge ? HoodLead : Tail;

        /// <summary>Where the ridges above the mouth begin and those below the way out end.</summary>
        public double TopZ => StartZ - LeadLong;
        public double FootZ => EndZ + TailLong;

        /// <summary>Which one it is, for what is drawn by lot.</summary>
        public int Key => unchecked(Line * 8 + (int)Place + Cycle * 4096);

        /// <summary>Course x of its middle at z.</summary>
        public double CentreX(double z)
        {
            switch (Place)
            {
                case SnowTunnelPlace.Ridge: return _middleX + _slope * (z - _middleZ);
                case SnowTunnelPlace.TreeLine: return CourseMap.LaneCentreX(Seed, Cycle, Line, z);
                default: return Line * SnowTunnelLayout.GlacierPitch;
            }
        }

        /// <summary>Metres its middle moves across for every metre down.</summary>
        public double Drift(double z) => Place == SnowTunnelPlace.TreeLine ? (CentreX(z + 1) - CentreX(z - 1)) * 0.5 : _slope;

        /// <summary>How much wider it is measured straight across the course than square to its own way.</summary>
        public static double Widen(double drift) => Math.Sqrt(1 + drift * drift);

        /// <summary>Metres from its middle, square to its way; right of it (+x) positive.</summary>
        public double Across(double x, double z) => (x - CentreX(z)) / Widen(Drift(z));

        /// <summary>
        /// How high its sides stand at z where they are open to the sky (the ridges at both ends): 0 where they begin,
        /// SnowTunnelShape.High and closed over at the mouth. They rise slowly at first, so that they can be ridden up.
        /// </summary>
        public double SideHeight(double z)
        {
            double s = z < StartZ ? (z - TopZ) / LeadLong : z > EndZ ? (FootZ - z) / TailLong : 1;
            return s <= 0 ? 0 : s >= 1 ? Shape.High : Shape.High * Math.Pow(s, Rise);
        }

        /// <summary>How far from its end a ridge is share (0-1) of the arch's height, of the ridge's length.</summary>
        public double RiseAt(double share) => Math.Pow(share, 1 / Rise);

        private double Rise => Place == SnowTunnelPlace.Ridge ? HoodPower : RisePower;

        /// <summary>The number of holes in its roof: none where the roof is a mountain's.</summary>
        public int Holes => Place == SnowTunnelPlace.Ridge ? 0 : Math.Max(0, (int)Math.Round((EndZ - StartZ - 2 * HoleInset) / HoleEvery)) + 1;

        /// <summary>The k-th hole from above.</summary>
        public SnowTunnelHole HoleAt(int k)
        {
            double step = (EndZ - StartZ - 2 * HoleInset) / (Holes - 1);
            double u = TerrainFeatures.U01(Seed, Key, k, SnowTunnelLayout.SaltSnowTunnelHole);
            double z = StartZ + HoleInset + k * step + (k == 0 || k == Holes - 1 ? 0 : (u - 0.5) * 16);
            double size = 0.85 + 0.3 * u;
            return new SnowTunnelHole { Z = Math.Round(z * 2) * 0.5, HalfLong = HoleLong * size, HalfWide = HoleWide * size };
        }

        /// <summary>The hole nearest to z, and how far it is from its middle (m): endlessly far where there is none.</summary>
        public SnowTunnelHole NearestHole(double z, out double away)
        {
            away = double.MaxValue;
            if (Holes == 0) return default;
            double step = (EndZ - StartZ - 2 * HoleInset) / (Holes - 1);
            int near = (int)Math.Round((z - StartZ - HoleInset) / step);
            SnowTunnelHole best = default;
            for (int k = Math.Max(0, near - 1); k <= Math.Min(Holes - 1, near + 1); k++)
            {
                SnowTunnelHole hole = HoleAt(k);
                if (Math.Abs(hole.Z - z) >= away) continue;
                away = Math.Abs(hole.Z - z);
                best = hole;
            }
            return best;
        }

        /// <summary>
        /// How far along the hollow's line (SnowTunnelShape.InnerAt) its sides go at z before they end at the open sky: all of it
        /// where the roof is whole, less at both ends and beside a hole.
        /// </summary>
        public double OpenAt(double z)
        {
            if (z < StartZ || z > EndZ) return Shape.InnerAt(SideHeight(z));
            SnowTunnelHole hole = NearestHole(z, out double away);
            if (away >= hole.HalfLong) return SnowTunnelShape.InnerPoints - 1;
            double s = away / hole.HalfLong;
            return Shape.VaultAt(hole.HalfWide * Math.Sqrt(1 - s * s));
        }

        /// <summary>
        /// How dark it is in there at z, 0 at an end to 1: daylight comes a long way in at the mouth and falls in under every hole.
        /// </summary>
        public double Dark(double z)
        {
            double inside = Math.Min(z - StartZ, EndZ - z);
            if (inside <= 0) return 0;
            NearestHole(z, out double away);
            double mouth = Math.Min(1, inside / 40), hole = 0.45 + 0.55 * Math.Min(1, Math.Max(0, away - 3) / 15);
            return mouth * hole;
        }

        /// <summary>The height of the bank over the snow at a place, for someone in the tunnel or between its ridges; 0 outside.</summary>
        public double BankAt(double x, double z)
        {
            if (z <= TopZ || z >= FootZ) return 0;
            double u = Math.Abs(Across(x, z));
            return u >= Shape.Half ? 0 : Math.Min(Shape.BankRise(u), SideHeight(z));
        }

        /// <summary>The height of the hump's side over the snow at a place, for something that rolls down past the mouth; 0 in line with the hollow and outside.</summary>
        public double FlankAt(double x, double z)
        {
            if (z <= TopZ || z >= FootZ) return 0;
            double u = Across(x, z);
            if (Math.Abs(u) < Shape.Half) return 0;
            return Place == SnowTunnelPlace.Ridge ? SnowTunnelHood.At(in this, z).Height(u) : Math.Min(Shape.HumpAt(u), SideHeight(z));
        }

        /// <summary>True in line with the hollow where the roof is over it: what rolls down there is out of sight from on top.</summary>
        public bool Covers(double x, double z) => z > StartZ && z < EndZ && Math.Abs(Across(x, z)) < Shape.Half;

        /// <summary>How high the top of the hump is over the mountain's own snow at a place; 0 between the ridges and outside.</summary>
        public double HeapAt(double x, double z)
        {
            if (!Covers(x, z)) return FlankAt(x, z);
            return Place == SnowTunnelPlace.Ridge ? SnowTunnelHood.At(in this, z).Height(Across(x, z)) : Shape.HumpAt(Across(x, z));
        }
    }
}
