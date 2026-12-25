using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One gully of the couloir at one z: its floor, the two rock faces over it and the ridges behind
    /// them, in world x. Heights are above the floor, as the walls stand at that z (over the entry and
    /// the exit the ridges are wedges, and the floors are wider).
    /// </summary>
    public struct CouloirGully
    {
        /// <summary>The high-country cycle whose couloir the gully is in.</summary>
        public int Cycle;

        /// <summary>The gully's number across the slope (any integer; neighbours differ by 1).</summary>
        public int Index;

        /// <summary>World x of the middle of the floor.</summary>
        public double CentreX;

        /// <summary>World x where the floor meets the left wall, and the right one (the floor is flat between).</summary>
        public double FloorLeftX;
        public double FloorRightX;

        /// <summary>World x of the ridge line left of the floor, and right of it.</summary>
        public double LeftRidgeX;
        public double RightRidgeX;

        /// <summary>World x of the foot of the left and right rock face, a snow bank away from the floor's edge.</summary>
        public double RockLeftX;
        public double RockRightX;

        /// <summary>How high the left and right rock faces' edges stand above the floor (m); 0 where there is no rock.</summary>
        public double LeftFaceHeight;
        public double RightFaceHeight;

        /// <summary>How high the crests of the left and right ridges stand above the floor (m), their fins of rock included.</summary>
        public double LeftRidgeHeight;
        public double RightRidgeHeight;

        /// <summary>The wall's height above the floor at the point asked about (0 on the floor).</summary>
        public double WallHeight;

        /// <summary>True when the point asked about is on the floor (no wall under it).</summary>
        public bool OnFloor;

        /// <summary>Half the floor's width (m), 15-20 between the entry and the exit.</summary>
        public double FloorHalfWidth => 0.5 * (FloorRightX - FloorLeftX);
    }

    public static partial class CourseMap
    {
        // ---- Couloir -------------------------------------------------------------------

        /// <summary>Gullies are this far apart across the slope on average (m); each is moved up to GullyJitter either way, so neighbours are 120-160 m apart.</summary>
        public const double GullyPitch = 140;
        public const double GullyJitter = 10;

        /// <summary>Half the width of a gully's flat floor (m): floors are 30-40 m wide.</summary>
        public const double FloorHalfMin = 15;
        public const double FloorHalfMax = 20;

        /// <summary>
        /// The gullies (floors, walls and ridges together) swing this far either way across the slope (m),
        /// once every CouloirSwayWavelength: up to 28 degrees off the fall line, first one way and then the
        /// other. The whole swing is wider than a floor, so nobody runs straight down one. It grows from
        /// nothing over the end of the entry funnel, and is gone again where the walls draw back.
        /// </summary>
        public const double CouloirSway = 25;
        public const double CouloirSwayWavelength = 300;
        private const double SwayFrom = 100, SwayFull = 280;       // metres into the couloir
        private const double SwayUntil = 240, SwayGone = 80;       // metres before its end

        public const int SaltCouloirSway = 141;
        public const int SaltCouloirOffset = 142;
        public const int SaltGullyJitter = 143;
        public const int SaltGullyWidth = 144;

        /// <summary>
        /// The couloir walls' height above the floor at world (x, z) in metres: 0 on the floors and
        /// outside the couloir. The same value SectionHeight adds there. The snow only: the fins of rock
        /// along the ridges (CouloirProfile.W3) stand on top of it.
        /// </summary>
        public static double CouloirWall(int seed, double x, double z)
        {
            if (!TryCouloirFrame(seed, x, z, out CouloirFrame f)) return 0;
            return f.WallHeight(seed);
        }

        /// <summary>
        /// 1 where (x, z) is under one of the couloir's rock faces (between the line the rock stands on and
        /// the snow of the ledge or the ridge behind it), 0 on open snow and outside the couloir. The rock
        /// itself is CouloirFaces'.
        /// </summary>
        public static double CouloirRock(int seed, double x, double z)
        {
            if (!TryCouloirFrame(seed, x, z, out CouloirFrame f) || f.Out >= f.Half) return 0;
            return f.Side(seed).UnderRock(f.Out) ? 1 : 0;
        }

        /// <summary>
        /// The gully at (x, z): the one whose floor (x, z) is on, or whose wall it is on (each ridge line
        /// splits two gullies' walls). False outside the couloir.
        /// </summary>
        public static bool TryGetGully(int seed, double x, double z, out CouloirGully gully)
        {
            gully = default;
            if (!TryCouloirFrame(seed, x, z, out CouloirFrame f)) return false;

            double height = f.WallHeight(seed);
            FillGully(seed, f.Cycle, f.Lattice < f.Ridge ? f.Left : f.Left + 1, f.Shift, f.V, ref gully);
            gully.WallHeight = height;
            gully.OnFloor = height <= 0;
            return true;
        }

        /// <summary>
        /// Adds the couloir's long grind lines (a steel cable down a gully) to output (not cleared first):
        /// those whose top end stands in the course rectangle [minX, maxX) x [minZ, maxZ), so neighbouring
        /// chunks never both have one. Adds nothing when the settings switch the sections off. As the
        /// section layouts' RailLines, it asks nothing of TerrainFeatures.IsReserved, LiftLayout or
        /// the long rails' layout.
        /// </summary>
        public static void CouloirRailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
            CouloirRails.Lines(seed, s, minX, minZ, maxX, maxZ, output);
        }

        /// <summary>
        /// The nearest x at z on a gully floor at least margin inside its edges (the floor's middle if it is
        /// narrower than that): where a rider is put back on their feet. x itself when (x, z) is on a floor
        /// with that much room, or outside the couloir.
        /// </summary>
        public static double NearestFloorX(int seed, double x, double z, double margin)
        {
            if (!TryGetGully(seed, x, z, out CouloirGully g)) return x;
            double from = g.FloorLeftX + margin;
            double to = g.FloorRightX - margin;
            if (from > to) return g.CentreX;
            return x < from ? from : (x > to ? to : x);
        }

        /// <summary>
        /// World x of the middle of gully number index's floor at z in a cycle (for boulders rolling
        /// down it). Valid at any z; it only means something inside that cycle's couloir.
        /// </summary>
        public static double GullyCentreX(int seed, int cycle, int index, double z)
        {
            double v = z - SectionStart(CourseSection.Couloir, cycle);
            return GullyCentre(seed, cycle, index) + CouloirShift(seed, cycle, v);
        }

        /// <summary>Half the width of gully number index's floor in a cycle where its walls are up (m).</summary>
        public static double GullyFloorHalf(int seed, int cycle, int index) => FloorHalf(seed, cycle, index);

        /// <summary>
        /// Course x at toZ of someone who follows the gullies from (x, z): as far from the middle of their gully
        /// there as here. x itself outside the couloir z is in.
        /// </summary>
        public static double AlongGully(int seed, double x, double z, double toZ)
        {
            if (z < HighCountryZ) return x;
            int cycle = CycleOf(z);
            double v = z - SectionStart(CourseSection.Couloir, cycle);
            if (v < 0 || v >= CouloirLength) return x;
            double to = Math.Min(CouloirLength, Math.Max(0, v + (toZ - z)));
            return x + CouloirShift(seed, cycle, to) - CouloirShift(seed, cycle, v);
        }

        // ---- Couloir internals ---------------------------------------------------------

        private struct CouloirFrame
        {
            public int Cycle;
            public double V;           // metres into the couloir
            public double Shift;       // world x minus lattice x at this z: the swing plus the cycle's offset
            public double Lattice;     // x in the gullies' own frame
            public int Left;           // the gully left of (or under) Lattice; Left + 1 is right of it
            public double Ridge;       // the ridge line between them (lattice x)
            public double Out;         // metres from the ridge line
            public double Half;        // metres from the ridge line to the floor's edge, here

            /// <summary>The side of the ridge the point is on.</summary>
            public CouloirProfile Side(int seed) => CouloirSide(seed, Cycle, Left, Lattice < Ridge ? -1 : 1, V);

            public double WallHeight(int seed) => Out >= Half ? 0 : Side(seed).Height(Out);
        }

        private static bool TryCouloirFrame(int seed, double x, double z, out CouloirFrame f)
        {
            f = default;
            if (z < HighCountryZ) return false;
            int cycle = CycleOf(z);
            double v = z - CycleStart(cycle) - CouloirOffset;
            if (v < 0 || v >= CouloirLength) return false;
            BuildFrame(seed, cycle, x, v, ref f);
            return true;
        }

        private static void BuildFrame(int seed, int cycle, double x, double v, ref CouloirFrame f)
        {
            f.Cycle = cycle;
            f.V = v;
            f.Shift = CouloirShift(seed, cycle, v);
            f.Lattice = x - f.Shift;

            // The jitter is under half the pitch, so x lies between the centres either side of the nearest nominal one
            int nearest = (int)Math.Floor(f.Lattice / GullyPitch + 0.5);
            double centre = GullyCentre(seed, cycle, nearest);
            f.Left = f.Lattice >= centre ? nearest : nearest - 1;

            Ridge(seed, cycle, f.Left, out f.Ridge, out double run);
            f.Out = Math.Abs(f.Lattice - f.Ridge);
            f.Half = run * RidgeOpen(v);
        }

        // The ridge between gullies left and left + 1: its lattice x, and the run from it to either floor
        private static void Ridge(int seed, int cycle, int left, out double ridge, out double run)
        {
            double leftEdge = GullyCentre(seed, cycle, left) + FloorHalf(seed, cycle, left);
            double rightEdge = GullyCentre(seed, cycle, left + 1) - FloorHalf(seed, cycle, left + 1);
            ridge = 0.5 * (leftEdge + rightEdge);
            run = 0.5 * (rightEdge - leftEdge);
        }

        private static void FillGully(int seed, int cycle, int index, double shift, double v, ref CouloirGully g)
        {
            Ridge(seed, cycle, index - 1, out double leftRidge, out _);
            Ridge(seed, cycle, index, out double rightRidge, out _);
            CouloirProfile left = CouloirSide(seed, cycle, index - 1, 1, v), right = CouloirSide(seed, cycle, index, -1, v);

            g.Cycle = cycle;
            g.Index = index;
            g.CentreX = GullyCentre(seed, cycle, index) + shift;
            g.LeftRidgeX = leftRidge + shift;
            g.RightRidgeX = rightRidge + shift;
            g.FloorLeftX = g.LeftRidgeX + left.Half;
            g.FloorRightX = g.RightRidgeX - right.Half;
            g.RockLeftX = g.LeftRidgeX + left.W1;
            g.RockRightX = g.RightRidgeX - right.W1;
            g.LeftFaceHeight = left.W1 > 0 ? left.Y1 : 0;
            g.RightFaceHeight = right.W1 > 0 ? right.Y1 : 0;
            g.LeftRidgeHeight = left.Crest;
            g.RightRidgeHeight = right.Crest;
        }

        private static double GullyCentre(int seed, int cycle, int index)
        {
            return index * GullyPitch + (2 * TerrainFeatures.U01(seed, index, cycle, SaltGullyJitter) - 1) * GullyJitter;
        }

        private static double FloorHalf(int seed, int cycle, int index)
        {
            return FloorHalfMin + (FloorHalfMax - FloorHalfMin) * TerrainFeatures.U01(seed, index, cycle, SaltGullyWidth);
        }

        /// <summary>Where in its swing a cycle's couloir begins (radians): the gullies stand CouloirSway * sin(2 pi v / CouloirSwayWavelength + this) to the right, v metres in.</summary>
        internal static double CouloirPhase(int seed, int cycle) => 2 * Math.PI * TerrainFeatures.U01(seed, cycle, 0, SaltCouloirSway);

        /// <summary>World x minus lattice x (index * GullyPitch and up to GullyJitter is a gully's middle there), v metres into the cycle's couloir.</summary>
        internal static double CouloirShiftAt(int seed, int cycle, double v) => CouloirShift(seed, cycle, v);

        // World x minus lattice x, v metres into the cycle's couloir
        private static double CouloirShift(int seed, int cycle, double v)
        {
            double phase = CouloirPhase(seed, cycle);
            double offset = GullyPitch * TerrainFeatures.U01(seed, cycle, 0, SaltCouloirOffset);
            double swing = TerrainFeatures.Smooth(SwayFrom, SwayFull, v)
                * (1 - TerrainFeatures.Smooth(CouloirLength - SwayUntil, CouloirLength - SwayGone, v));
            return offset + CouloirSway * swing * Math.Sin(2 * Math.PI * v / CouloirSwayWavelength + phase);
        }

        private static double CouloirWallAt(int seed, int cycle, double x, double v)
        {
            var f = default(CouloirFrame);
            BuildFrame(seed, cycle, x, v, ref f);
            return f.WallHeight(seed);
        }
    }
}
