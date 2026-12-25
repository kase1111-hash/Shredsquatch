using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// A canyon's walls of rock: the line each of them stands on, for RockFaceArt. The snow steps down on its 4 m grid, but the rock
    /// follows the canyon's own curve, StepBehind in front of the step; the couloir's smooth guide (CouloirFaces.AddGuide) is
    /// what a rider slides along. Course space in, the drawing chunk's space out. Engine-free.
    /// </summary>
    public static class CanyonFaces
    {
        /// <summary>Metres down the slope between two points of a wall's line: two rows of the snow's grid.</summary>
        public const double Step = 8;

        public const int SaltCanyonHorns = 689;
        public const int SaltCanyonPalette = 690;

        private const double Cell = CliffStep.Cell;
        private const double CapLift = 0.04;

        /// <summary>The kinds of rock a canyon can be of: red sandstone, honey sandstone, violet slate.</summary>
        public const int Palettes = 3;

        public static int PaletteOf(int id)
        {
            double roll = TerrainFeatures.U01(id, 0, 0, SaltCanyonPalette);
            return roll < 0.4 ? 0 : roll < 0.75 ? 1 : 2;
        }

        /// <summary>The colours of a canyon's rock: its main one first, then those the layers above and below wear.</summary>
        public static ArtColor RockOf(int id, int layer)
        {
            switch (PaletteOf(id) * 3 + layer)
            {
                case 0: return new ArtColor(0.78f, 0.38f, 0.26f);
                case 1: return new ArtColor(0.93f, 0.72f, 0.52f);
                case 2: return new ArtColor(0.62f, 0.27f, 0.25f);
                case 3: return new ArtColor(0.86f, 0.62f, 0.36f);
                case 4: return new ArtColor(0.95f, 0.82f, 0.62f);
                case 5: return new ArtColor(0.74f, 0.42f, 0.30f);
                case 6: return new ArtColor(0.56f, 0.42f, 0.62f);
                case 7: return new ArtColor(0.85f, 0.66f, 0.66f);
                default: return new ArtColor(0.36f, 0.42f, 0.62f);
            }
        }

        /// <summary>
        /// The line of one wall (side -1 the left one, +1 the right one) for the part of the canyon in [minZ, maxZ). snow gives the
        /// drawn snow's height at a course (x, z). Null where the canyon has no rock there.
        /// </summary>
        public static RockFaceSpec Line(in BigRide ride, int side, double minZ, double maxZ, double originX, double originZ,
            Func<double, double, double> snow, bool light)
        {
            double from = ride.Z + CanyonShape.RockFrom, to = ride.Z + CanyonShape.RockTo;
            if (to <= minZ || from >= maxZ) return null;

            var spec = new RockFaceSpec
            {
                Seed = ride.Id,
                OriginX = originX,
                OriginZ = originZ,
                Flip = side < 0,
                Light = light,
                ClosedStart = from >= minZ,
                ClosedEnd = to <= maxZ,
                Rock = RockOf(ride.Id, 0),
                Layers = new[] { RockOf(ride.Id, 1), RockOf(ride.Id, 2) },
                BlockWidth = light ? 10f : 7f,
                BandHeight = light ? 8f : 4.2f,
                Relief = 1.1f,
                SnowLedges = !light,
                Rubble = 0.35f
            };
            var wall = new CanyonWall(in ride, side, snow);
            double z0 = Math.Max(from, minZ - 2 * Step), z1 = Math.Min(to, maxZ + 2 * Step);
            Add(spec, wall, z0, minZ, maxZ);
            for (double z = (Math.Floor(z0 / Step) + 1) * Step; z < z1 - 1e-6; z += Step) Add(spec, wall, z, minZ, maxZ);
            Add(spec, wall, z1, minZ, maxZ);
            spec.Ground = (localX, localZ) => (float)wall.Foot(originX + localX, originZ + localZ);
            return spec;
        }

        private static void Add(RockFaceSpec spec, CanyonWall wall, double z, double minZ, double maxZ)
        {
            double x = wall.X(z), backX = wall.CapStart(z);
            spec.Line.Add(new RockFaceSpec.Point
            {
                X = (float)(x - spec.OriginX),
                Z = (float)(z - spec.OriginZ),
                LipY = (float)wall.Lip(x, z),
                FootY = (float)wall.Foot(x, z),
                BackX = (float)(backX - spec.OriginX),
                BackZ = (float)(z - spec.OriginZ),
                BackY = (float)(wall.Snow(backX, z) + CapLift),
                Crest = spec.Light ? 0f : wall.Horns(z),
                Clear = true,
                Draw = z >= minZ - 1e-6 && z < maxZ - 1e-6
            });
        }

        /// <summary>Adds one wall to a model as built: its rock and snow, its cap to stand on, the smooth guide in front of it and the horns along its edge.</summary>
        public static void AddTo(RockFaceArt.Built into, RockFaceSpec spec)
        {
            if (into == null || spec == null) return;
            RockFaceArt.Built wall = RockFaceArt.Build("CanyonWall", spec);
            CouloirFaces.Merge(wall, into);
            into.Solid.AddRange(wall.Horns);
            CouloirFaces.AddGuide(spec, into.Solid);
        }
    }

    /// <summary>One wall of a canyon and the snow it stands in, in course space.</summary>
    internal sealed class CanyonWall
    {
        private readonly BigRide _ride;
        private readonly CanyonShape.Canyon _canyon;
        private readonly int _side;
        private readonly Func<double, double, double> _snow;
        private readonly Dictionary<long, double> _bare = new Dictionary<long, double>();

        public CanyonWall(in BigRide ride, int side, Func<double, double, double> snow)
        {
            _ride = ride;
            _canyon = CanyonShape.Of(in ride);
            _side = side;
            _snow = snow;
        }

        public CanyonShape.Canyon Canyon => _canyon;

        private double V(double z) => z - _ride.Z;

        /// <summary>Course x so many metres out from the middle of the floor, on the wall's side.</summary>
        public double Out(double z, double metres) => _ride.X + CanyonShape.MiddleAt(in _canyon, V(z)) + _side * metres;

        /// <summary>Course x of the rock's line.</summary>
        public double X(double z) => Out(z, CanyonShape.RockAt(in _canyon, _side, V(z)));

        /// <summary>The drawn snow.</summary>
        public double Snow(double x, double z) => _snow(x, z);

        /// <summary>The height of the wall's edge at a place on its line: the snow beside the canyon carried out to here, and at the wall's two ends only as much of it as has come out of the bank.</summary>
        public double Lip(double x, double z)
        {
            double v = V(z), low = CanyonShape.Offset(in _canyon, x - _ride.X, v);
            double grown = Math.Min((v - CanyonShape.RockFrom) / 18, (CanyonShape.RockTo - v) / 18);
            grown = Math.Max(0, Math.Min(1, grown));
            return Bare(x, z) + low * (1 - grown);
        }

        /// <summary>The height of the snow at the wall's foot, carried on under it.</summary>
        public double Foot(double x, double z)
        {
            double v = V(z), u = x - _ride.X, across = Math.Abs(u - CanyonShape.MiddleAt(in _canyon, v));
            double low = CanyonShape.Bank(v) > 0 ? CanyonShape.Offset(in _canyon, u, v) : CanyonShape.FloorAt(in _canyon, across, v);
            return Bare(x, z) + low;
        }

        /// <summary>Course x where the cap starts: a metre behind the first grid column that stands up on the rim in every row from the line's last point to its next.</summary>
        public double CapStart(double z)
        {
            double row = Math.Floor(z / CliffStep.Cell + 1e-6), far = X(z);
            for (int k = -2; k <= 2; k++)
            {
                double at = (row + k) * CliffStep.Cell, v = V(at);
                if (v <= 0 || v >= _canyon.Length) continue;
                double edge = Out(at, CanyonShape.StepAt(in _canyon, v) + CanyonShape.Bank(v)) / CliffStep.Cell;
                double up = CliffStep.Cell * (_side > 0 ? Math.Ceiling(edge) : Math.Floor(edge)) + _side;
                if (_side > 0 ? up > far : up < far) far = up;
            }
            return far;
        }

        /// <summary>How high rock may stand through the snow at the edge: here and there, so that the canyon is seen from beside it.</summary>
        public float Horns(double z)
        {
            double many = TerrainFeatures.ValueNoise(_ride.Id, V(z) / 19, _side * 7, CanyonFaces.SaltCanyonHorns);
            return many > 0.5 ? 2.4f : 0f;
        }

        /// <summary>The height of the snow at a course (x, z) as it would be without the canyon: the planes between the grid's vertices.</summary>
        public double Bare(double x, double z)
        {
            int i = (int)Math.Floor(x / CliffStep.Cell), j = (int)Math.Floor(z / CliffStep.Cell);
            double u = x / CliffStep.Cell - i, v = z / CliffStep.Cell - j, a = Vertex(i, j), d = Vertex(i + 1, j + 1);
            if (u >= v)
            {
                double b = Vertex(i + 1, j);
                return a + (b - a) * u + (d - b) * v;
            }
            double c = Vertex(i, j + 1);
            return a + (c - a) * v + (d - c) * u;
        }

        private double Vertex(int i, int j)
        {
            long key = ((long)i << 32) ^ (uint)j;
            if (_bare.TryGetValue(key, out double y)) return y;
            double x = i * CliffStep.Cell, z = j * CliffStep.Cell;
            y = _snow(x, z) - CanyonShape.Offset(in _canyon, x - _ride.X, V(z));
            _bare[key] = y;
            return y;
        }
    }
}
