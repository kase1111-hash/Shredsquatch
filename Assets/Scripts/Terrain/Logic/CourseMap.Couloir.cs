using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One gully of the couloir at one z: its floor and the two ridges either side, in world x.
    /// Heights are above the floor, as the walls stand at that z (the entry and exit ramps included).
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

        /// <summary>How high the left and right ridges stand above the floor (m).</summary>
        public double LeftRidgeHeight;
        public double RightRidgeHeight;

        /// <summary>The wall's height above the floor at the point asked about (0 on the floor).</summary>
        public double WallHeight;

        /// <summary>True when the point asked about is on the floor (no wall under it).</summary>
        public bool OnFloor;

        /// <summary>Half the floor's width (m), 15-20.</summary>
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

        /// <summary>A ridge stands RidgeRatio times its wall's run above the floors, kept within RidgeMin-RidgeMax (m).</summary>
        public const double RidgeRatio = 0.6;
        public const double RidgeMin = 25;
        public const double RidgeMax = 40;

        /// <summary>
        /// The walls' profile: height = ridge height * (1 - d / run) ^ WallPower, d the distance from the
        /// ridge line. Flat where it meets the floor, steepening to the ridge: the lower half of the
        /// height is under 45 degrees (carvable snow), the top steeper (rock).
        /// </summary>
        public const double WallPower = 2.5;

        /// <summary>The ridge line is rounded over about this many metres either side, so the 4 m grid draws a steady crest.</summary>
        public const double CrestRound = 3;

        /// <summary>The gullies (floors, walls and ridges together) swing this far either way across the slope (m), once per CouloirSwayWavelength.</summary>
        public const double CouloirSway = 8;
        public const double CouloirSwayWavelength = 800;

        /// <summary>
        /// Snow gives way to rock from RockShareFrom to RockShareTo of the way up a wall (as a share of its
        /// ridge's height): the lower walls are snow, the upper walls and the ridge tops rock.
        /// </summary>
        public const double RockShareFrom = 0.40;
        public const double RockShareTo = 0.50;

        /// <summary>No rock lower than this above the floor (m), fully allowed from RockHeightTo.</summary>
        public const double RockHeightFrom = 3;
        public const double RockHeightTo = 6;

        public const int SaltCouloirSway = 141;
        public const int SaltCouloirOffset = 142;
        public const int SaltGullyJitter = 143;
        public const int SaltGullyWidth = 144;

        /// <summary>
        /// The couloir walls' height above the floor at world (x, z) in metres: 0 on the floors and
        /// outside the couloir. The same value SectionHeight adds there.
        /// </summary>
        public static double CouloirWall(int seed, double x, double z)
        {
            if (!TryCouloirFrame(seed, x, z, out CouloirFrame f)) return 0;
            return f.WallHeight();
        }

        /// <summary>
        /// How much the couloir shows rock at (x, z): 0 (snow) to 1 (bare rock). Rock on the upper part of
        /// each wall (from RockShareFrom-RockShareTo of its ridge's height) and on the ridge tops, once
        /// the wall stands RockHeightFrom-RockHeightTo above the floor. Where it is 0.5 or more the rock
        /// is solid (Rock-tagged: riding into it is a crash). 0 on the floors and outside the couloir.
        /// </summary>
        public static double CouloirRock(int seed, double x, double z)
        {
            if (!TryCouloirFrame(seed, x, z, out CouloirFrame f)) return 0;
            double height = f.WallHeight();
            if (height <= 0) return 0;
            double share = height / (f.RidgeHeight * f.Presence);
            return TerrainFeatures.Smooth(RockShareFrom, RockShareTo, share)
                * TerrainFeatures.Smooth(RockHeightFrom, RockHeightTo, height);
        }

        /// <summary>
        /// The gully at (x, z): the one whose floor (x, z) is on, or whose wall it is on (each ridge line
        /// splits two gullies' walls). False outside the couloir.
        /// </summary>
        public static bool TryGetGully(int seed, double x, double z, out CouloirGully gully)
        {
            gully = default;
            if (!TryCouloirFrame(seed, x, z, out CouloirFrame f)) return false;

            double height = f.WallHeight();
            int index = f.Lattice < f.Ridge ? f.Left : f.Left + 1;
            FillGully(seed, f.Cycle, index, f.Shift, f.Presence, ref gully);
            gully.WallHeight = height;
            gully.OnFloor = height <= 0;
            return true;
        }

        /// <summary>
        /// Adds the couloir's long grind lines (a steel cable down a gully) to output (not cleared first):
        /// those whose top end stands in the course rectangle [minX, maxX) x [minZ, maxZ), so neighbouring
        /// chunks never both have one. Adds nothing when the settings switch the sections off. As the
        /// section layouts' RailLines, it asks nothing of TerrainFeatures.IsReserved, LiftLayout or
        /// the long rails' layout. None are laid out yet.
        /// </summary>
        public static void CouloirRailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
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

        // ---- Couloir internals ---------------------------------------------------------

        private struct CouloirFrame
        {
            public int Cycle;
            public double Presence;
            public double Shift;       // world x minus lattice x at this z: the sway plus the cycle's offset
            public double Lattice;     // x in the gullies' own frame
            public int Left;           // the gully left of (or under) Lattice; Left + 1 is right of it
            public double Ridge;       // the ridge line between them (lattice x)
            public double Run;         // floor edge to ridge line (m)
            public double RidgeHeight; // full height, before Presence (m)

            public double WallHeight()
            {
                double d = Math.Abs(Lattice - Ridge);
                if (d >= Run || Presence <= 0) return 0;
                return RidgeHeight * Presence * Math.Pow(1 - Rounded(d) / Rounded(Run), WallPower);
            }
        }

        private static double Rounded(double d)
        {
            return Math.Sqrt(d * d + CrestRound * CrestRound) - CrestRound;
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
            f.Presence = PresenceOf(v, CouloirLength, CouloirEntry, CouloirExit);
            f.Shift = CouloirShift(seed, cycle, v);
            f.Lattice = x - f.Shift;

            // The jitter is under half the pitch, so x lies between the centres either side of the nearest nominal one
            int nearest = (int)Math.Floor(f.Lattice / GullyPitch + 0.5);
            double centre = GullyCentre(seed, cycle, nearest);
            f.Left = f.Lattice >= centre ? nearest : nearest - 1;

            Ridge(seed, cycle, f.Left, out f.Ridge, out f.Run, out f.RidgeHeight);
        }

        // The ridge between gullies left and left + 1: its lattice x, its walls' run and its full height
        private static void Ridge(int seed, int cycle, int left, out double ridge, out double run, out double height)
        {
            double leftEdge = GullyCentre(seed, cycle, left) + FloorHalf(seed, cycle, left);
            double rightEdge = GullyCentre(seed, cycle, left + 1) - FloorHalf(seed, cycle, left + 1);
            ridge = 0.5 * (leftEdge + rightEdge);
            run = 0.5 * (rightEdge - leftEdge);
            height = Math.Min(RidgeMax, Math.Max(RidgeMin, RidgeRatio * run));
        }

        private static void FillGully(int seed, int cycle, int index, double shift, double presence, ref CouloirGully g)
        {
            double centre = GullyCentre(seed, cycle, index);
            double half = FloorHalf(seed, cycle, index);
            Ridge(seed, cycle, index - 1, out double leftRidge, out _, out double leftHeight);
            Ridge(seed, cycle, index, out double rightRidge, out _, out double rightHeight);

            g.Cycle = cycle;
            g.Index = index;
            g.CentreX = centre + shift;
            g.FloorLeftX = centre - half + shift;
            g.FloorRightX = centre + half + shift;
            g.LeftRidgeX = leftRidge + shift;
            g.RightRidgeX = rightRidge + shift;
            g.LeftRidgeHeight = leftHeight * presence;
            g.RightRidgeHeight = rightHeight * presence;
        }

        private static double GullyCentre(int seed, int cycle, int index)
        {
            return index * GullyPitch + (2 * TerrainFeatures.U01(seed, index, cycle, SaltGullyJitter) - 1) * GullyJitter;
        }

        private static double FloorHalf(int seed, int cycle, int index)
        {
            return FloorHalfMin + (FloorHalfMax - FloorHalfMin) * TerrainFeatures.U01(seed, index, cycle, SaltGullyWidth);
        }

        // World x minus lattice x, v metres into the cycle's couloir
        private static double CouloirShift(int seed, int cycle, double v)
        {
            double phase = 2 * Math.PI * TerrainFeatures.U01(seed, cycle, 0, SaltCouloirSway);
            double offset = GullyPitch * TerrainFeatures.U01(seed, cycle, 0, SaltCouloirOffset);
            return offset + CouloirSway * Math.Sin(2 * Math.PI * v / CouloirSwayWavelength + phase);
        }

        private static double CouloirWallAt(int seed, int cycle, double x, double v)
        {
            var f = default(CouloirFrame);
            BuildFrame(seed, cycle, x, v, ref f);
            return f.WallHeight();
        }
    }
}
