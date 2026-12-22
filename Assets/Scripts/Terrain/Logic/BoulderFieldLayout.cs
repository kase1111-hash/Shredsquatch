using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The boulder field below the glacier (CourseSection.Boulders): the boulders, the narrow icy creeks
    /// between them (BoulderCreeks) and the ice ramps from one creek to the next. Boulders of every
    /// size stand all over the ground the creeks leave; nothing stands on a creek or its banks, on the
    /// outside of a bend for 4 m more, on a ramp's landing, or along a line of logs. Pure functions of the seed,
    /// the settings and the course position (metres, doubles), so every chunk agrees and a rebuilt
    /// chunk gets the same ones. Every question is asked for the whole mountain, so each turns away what is
    /// outside the section by z first, and answers for nothing when the settings are missing or switch the
    /// course's sections off.
    ///
    /// SectionLayouts asks all four of these layouts at once and is part of TerrainFeatures.IsReserved
    /// and BlocksPark and of LiftLayout's own clear test: nothing here may ask any of those, nor
    /// the long rails' layout. The terrain's own rules (TerrainFeatures.IsReservedByTerrain), StructureLayout
    /// and TownLayout may be asked.
    /// </summary>
    public static class BoulderFieldLayout
    {
        /// <summary>The rocks stand one to a cell of this size at most (m).</summary>
        public const double Cell = 8;

        /// <summary>The first and the last metre of the section where a boulder may stand (v).</summary>
        public const double RocksFrom = 60, RocksTo = 892;

        /// <summary>The boulders thicken from RocksFrom to here (v).</summary>
        public const double RocksFull = 170;

        /// <summary>How many of the cells clear of the creeks have a rock.</summary>
        public const double RockChance = 0.94;

        /// <summary>A solid boulder keeps this far from the bank on the outside of a bend, and on its inside (m).</summary>
        public const double OutsideClear = 4, InsideClear = 1.5;

        /// <summary>The biggest boulder's radius (m).</summary>
        public const double BiggestRadius = 3.1;

        /// <summary>The rocks a ramp throws the rider over are no higher than this (m).</summary>
        public const double BeltHeight = 1.3;

        /// <summary>Coins in one trail, and the metres between them.</summary>
        public const int CoinsPerTrail = 5;
        public const double CoinStep = 7;

        /// <summary>How wide each shape's family is: BoulderRock.Variant is below this.</summary>
        public const int Variants = 12;

        public const int SaltRock = 297;
        public const int SaltSize = 298;
        public const int SaltShape = 299;
        public const int SaltCoins = 300;
        public const int SaltBelt = 301;

        private static bool On(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        // The cycle whose boulder field holds z and how far into it z is; false outside every one
        private static bool TryGetPlace(double z, out int cycle, out double v)
        {
            cycle = 0;
            v = 0;
            if (z < CourseMap.HighCountryZ + CourseMap.BouldersOffset) return false;
            cycle = CourseMap.CycleOf(z);
            v = z - CourseMap.SectionStart(CourseSection.Boulders, cycle);
            return v >= 0 && v < CourseMap.BouldersLength;
        }

        // The cycles whose boulder fields a stretch of z reaches: none when last is before first
        private static void CyclesIn(double minZ, double maxZ, out int first, out int last)
        {
            first = Math.Max(0, CourseMap.CycleOf(minZ));
            last = maxZ < CourseMap.HighCountryZ ? -1 : CourseMap.CycleOf(maxZ);
        }

        /// <summary>True when a boulder field, of any cycle, lies between minZ and maxZ: the first thing to ask for a chunk.</summary>
        public static bool Reaches(double minZ, double maxZ)
        {
            CyclesIn(minZ, maxZ, out int first, out int last);
            for (int cycle = first; cycle <= last; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Boulders, cycle);
                if (start < maxZ && start + CourseMap.BouldersLength > minZ) return true;
            }
            return false;
        }

        /// <summary>
        /// True where scattered things must not stand: the creeks and their banks, the ramps with their
        /// landings, the lines of logs, and on or against a boulder. The odd clear spot between the boulders is
        /// left, and so is the open snow below the creeks, where the next section's signs stand. Part of
        /// TerrainFeatures.IsReserved.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!TryGetPlace(z, out int cycle, out double v) || !On(s) || v < BoulderCreeks.OpenFrom || v >= BoulderCreeks.CloseTo) return false;
            return !Clear(seed, cycle, x, v, BoulderRock.SolidFrom) || OnRock(seed, x, z, 1);
        }

        /// <summary>The whole section as far as the creeks run: the mountain's own park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return TryGetPlace(z, out _, out double v) && On(s) && v < BoulderCreeks.CloseTo;
        }

        /// <summary>
        /// True where no pickup may go and no rider be put down: inside a boulder or under a ramp.
        /// </summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!TryGetPlace(z, out int cycle, out double v) || !On(s) || v < RocksFrom - 4 || v > RocksTo + 4) return false;

            const double room = 1;
            if (OnRock(seed, x, z, room)) return true;

            BoulderCreeks.FirstAndLastPlace(v, out int first, out int last);
            int near = BoulderCreeks.NearestCreek(seed, cycle, x, v);
            for (int gap = near - 1; gap <= near; gap++)
            {
                for (int place = first; place <= last; place++)
                {
                    BoulderCrossing c = BoulderCreeks.Crossing(seed, cycle, gap, place);
                    double u = v - c.Start;
                    if (c.Kind != BoulderCrossingKind.Ramp || u < BoulderCreeks.RampFoot - 2 || u > BoulderCreeks.RocksTo + room) continue;
                    double half = u > BoulderCreeks.RampLip ? BoulderCreeks.LandingHalf + 2.5 : BoulderCreeks.CrossingWidth * 0.5 + 2;
                    if (Math.Abs(x - BoulderCreeks.CrossingX(seed, cycle, in c, v)) < half) return true;
                }
            }
            return false;
        }

        // True on a boulder of the cells round (x, z), or within room of one
        private static bool OnRock(int seed, double x, double z, double room)
        {
            int a = (int)Math.Floor(x / Cell), b = (int)Math.Floor(z / Cell);
            for (int i = a - 1; i <= a + 1; i++)
            {
                for (int j = b - 1; j <= b + 1; j++)
                {
                    if (!TryGetRock(seed, i, j, out BoulderRock rock)) continue;
                    double dx = x - rock.X, dz = z - rock.Z, reach = rock.Radius + room;
                    if (dx * dx + dz * dz < reach * reach) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Adds the section's long grind lines (a line of logs laid across the boulders) to output
        /// (not cleared first): those whose top end stands in the course rectangle [minX, maxX) x
        /// [minZ, maxZ), so neighbouring chunks never both have one.
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
            if (output == null || !On(s) || !(maxX > minX) || !(maxZ > minZ)) return;

            CyclesIn(minZ, maxZ, out int first, out int last);
            for (int cycle = first; cycle <= last; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Boulders, cycle);
                if (start >= maxZ || start + CourseMap.BouldersLength <= minZ) continue;

                for (int place = 0; place < BoulderCreeks.CrossingsPerGap; place++)
                {
                    double v0 = BoulderCreeks.FirstCrossing + place * BoulderCreeks.Bend * 0.5 + BoulderCreeks.LogsFrom;
                    double z0 = start + v0;
                    if (z0 < minZ || z0 >= maxZ) continue;

                    int from = BoulderCreeks.NearestCreek(seed, cycle, minX, v0) - 2, to = BoulderCreeks.NearestCreek(seed, cycle, maxX, v0) + 2;
                    for (int gap = from; gap <= to; gap++)
                    {
                        BoulderCrossing c = BoulderCreeks.Crossing(seed, cycle, gap, place);
                        if (c.Kind != BoulderCrossingKind.Logs) continue;
                        double x0 = BoulderCreeks.CrossingX(seed, cycle, in c, v0);
                        if (x0 < minX || x0 >= maxX) continue;

                        double v1 = c.Start + BoulderCreeks.LogsTo;
                        RailLineSpec spec = RailLineSpec.Straight(RailLineLook.BoulderLogs, x0, z0, BoulderCreeks.CrossingX(seed, cycle, in c, v1), start + v1);
                        spec.Variant = (int)(TerrainFeatures.Hash(seed, gap, cycle * 4 + place, SaltShape) % 4);
                        output.Add(spec);
                    }
                }
            }
        }

        /// <summary>
        /// How icy the boulder field is at (x, z): 1 when the middle of the 4 m quad of the course that
        /// holds it (GlacierLayout.Quad) is in a creek, else 0. No fade, so the grip underfoot and the
        /// ice as drawn agree cell by cell. GlacierLayout.IceAmount asks this outside the glacier and
        /// checks the settings; 0 outside the section.
        /// </summary>
        public static double IceAt(int seed, double x, double z)
        {
            const double quad = GlacierLayout.Quad;
            double cx = (Math.Floor(x / quad) + 0.5) * quad, cz = (Math.Floor(z / quad) + 0.5) * quad;
            return TryGetPlace(cz, out int cycle, out double v) && BoulderCreeks.InBed(seed, cycle, cx, v) ? 1 : 0;
        }

        /// <summary>World x of the middle of the through creek nearest to x at z: a way down that is always open. x itself outside the section.</summary>
        public static double NearestCreekX(int seed, double x, double z)
        {
            if (!TryGetPlace(z, out int cycle, out double v)) return x;
            return BoulderCreeks.CreekX(seed, cycle, BoulderCreeks.NearestCreek(seed, cycle, x, v), v);
        }

        #region Ramps

        /// <summary>Adds the ice ramps whose lip stands in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first).</summary>
        public static void RampsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<BoulderRamp> output)
        {
            if (output == null || !On(s) || !(maxX > minX) || !(maxZ > minZ)) return;

            CyclesIn(minZ, maxZ, out int first, out int last);
            for (int cycle = first; cycle <= last; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Boulders, cycle);
                if (start >= maxZ || start + CourseMap.BouldersLength <= minZ) continue;

                for (int place = 0; place < BoulderCreeks.CrossingsPerGap; place++)
                {
                    double lip = BoulderCreeks.FirstCrossing + place * BoulderCreeks.Bend * 0.5 + BoulderCreeks.RampLip;
                    if (start + lip < minZ || start + lip >= maxZ) continue;

                    int from = BoulderCreeks.NearestCreek(seed, cycle, minX, lip) - 2, to = BoulderCreeks.NearestCreek(seed, cycle, maxX, lip) + 2;
                    for (int gap = from; gap <= to; gap++)
                    {
                        BoulderCrossing c = BoulderCreeks.Crossing(seed, cycle, gap, place);
                        if (c.Kind != BoulderCrossingKind.Ramp) continue;
                        double x = BoulderCreeks.CrossingX(seed, cycle, in c, lip);
                        if (x < minX || x >= maxX) continue;

                        double foot = c.Start + BoulderCreeks.RampFoot;
                        output.Add(new BoulderRamp
                        {
                            LipX = x, LipZ = start + lip,
                            FootX = BoulderCreeks.CrossingX(seed, cycle, in c, foot), FootZ = start + foot,
                            Width = BoulderCreeks.CrossingWidth, Way = c.Way,
                            Variant = (int)(TerrainFeatures.Hash(seed, gap, cycle * 4 + place, SaltShape) % 1000)
                        });
                    }
                }
            }
        }

        #endregion

        #region Boulders

        /// <summary>Adds the boulders whose middle stands in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first).</summary>
        public static void RocksInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<BoulderRock> output)
        {
            if (output == null || !On(s) || !(maxX > minX) || !(maxZ > minZ)) return;
            if (!Reaches(minZ, maxZ)) return;

            int a0 = (int)Math.Floor(minX / Cell), a1 = (int)Math.Ceiling(maxX / Cell);
            int b0 = (int)Math.Floor(minZ / Cell), b1 = (int)Math.Ceiling(maxZ / Cell);
            for (int b = b0; b < b1; b++)
            {
                for (int a = a0; a < a1; a++)
                {
                    if (!TryGetRock(seed, a, b, out BoulderRock rock)) continue;
                    if (rock.X >= minX && rock.X < maxX && rock.Z >= minZ && rock.Z < maxZ) output.Add(rock);
                }
            }

            CyclesIn(minZ, maxZ, out int first, out int last);
            for (int cycle = first; cycle <= last; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Boulders, cycle);
                if (start < maxZ && start + CourseMap.BouldersLength > minZ) BeltInRect(seed, cycle, start, minX, minZ, maxX, maxZ, output);
            }
        }

        /// <summary>The boulder of one cell of the course (cell a, b holds x from a to a + 1 times Cell and z likewise); false where it has none.</summary>
        public static bool TryGetRock(int seed, int a, int b, out BoulderRock rock)
        {
            rock = default;
            if (!TryGetPlace((b + 0.5) * Cell, out int cycle, out _)) return false;
            if (TerrainFeatures.U01(seed, a, b, SaltRock) >= RockChance) return false;

            // Few big ones, many small: one in six a boulder to hide a hut behind, one in three waist high
            // to head high, the rest knee high or less
            double size = TerrainFeatures.U01(seed, a, b, SaltSize), within = TerrainFeatures.U01(seed, a, ~b, SaltSize);
            double radius = size < 0.17 ? 1.8 + (BiggestRadius - 1.8) * within
                : size < 0.52 ? BoulderRock.SolidFrom + 0.95 * within
                : 0.34 + (BoulderRock.SolidFrom - 0.06 - 0.34) * within;

            // Anywhere in its cell that leaves it whole, so no two run into each other
            double free = Math.Max(0, Cell - 2 * radius);
            uint place = TerrainFeatures.Hash(seed, a, b, SaltShape);
            double x = a * Cell + radius + free * ((place & 0xFFF) / 4096.0);
            double z = b * Cell + radius + free * ((place >> 12 & 0xFFF) / 4096.0);
            double v = z - CourseMap.SectionStart(CourseSection.Boulders, cycle);
            if (v < RocksFrom || v > RocksTo - radius) return false;

            // Thickening from the first ones on
            double thick = TerrainFeatures.Smooth(RocksFrom - 25, RocksFull, v);
            if (TerrainFeatures.U01(seed, ~a, b, SaltRock) >= thick) return false;

            double height = radius * (0.8 + 0.55 * TerrainFeatures.U01(seed, ~a, b, SaltSize));
            if (!Clear(seed, cycle, x, v, radius)) return false;

            uint shape = TerrainFeatures.Hash(seed, ~a, ~b, SaltShape);
            rock = new BoulderRock
            {
                X = x, Z = z, Radius = radius, Height = height,
                Yaw = (float)((shape & 0xFFF) * 360.0 / 4096.0), Variant = (int)((shape >> 12) % Variants)
            };
            return true;
        }

        // The rocks a ramp throws the rider over: rows right across the line, none high enough to catch a jump
        private static void BeltInRect(int seed, int cycle, double start, double minX, double minZ, double maxX, double maxZ,
            List<BoulderRock> output)
        {
            for (int place = 0; place < BoulderCreeks.CrossingsPerGap; place++)
            {
                double first = BoulderCreeks.FirstCrossing + place * BoulderCreeks.Bend * 0.5;
                if (start + first + BoulderCreeks.RocksFrom >= maxZ || start + first + BoulderCreeks.RocksTo <= minZ) continue;

                double middle = first + BoulderCreeks.RampLip;
                int from = BoulderCreeks.NearestCreek(seed, cycle, minX, middle) - 2, to = BoulderCreeks.NearestCreek(seed, cycle, maxX, middle) + 2;
                for (int gap = from; gap <= to; gap++)
                {
                    BoulderCrossing c = BoulderCreeks.Crossing(seed, cycle, gap, place);
                    if (c.Kind != BoulderCrossingKind.Ramp) continue;
                    for (int i = 0; i < BoulderCreeks.BeltRows * BoulderCreeks.BeltAcross; i++)
                    {
                        BoulderRock rock = BeltRock(seed, cycle, start, in c, i);
                        if (rock.X >= minX && rock.X < maxX && rock.Z >= minZ && rock.Z < maxZ) output.Add(rock);
                    }
                }
            }
        }

        private static BoulderRock BeltRock(int seed, int cycle, double start, in BoulderCrossing c, int i)
        {
            int key = c.Gap * 32 + i, turn = cycle * 4 + c.Place;
            uint dice = TerrainFeatures.Hash(seed, key, turn, SaltBelt);
            double a = (dice & 0xFF) / 255.0, b = (dice >> 8 & 0xFF) / 255.0, e = (dice >> 16 & 0xFF) / 255.0;

            const double each = (BoulderCreeks.RocksTo - BoulderCreeks.RocksFrom) / BoulderCreeks.BeltRows;
            double across = (i % BoulderCreeks.BeltAcross + 0.5) / BoulderCreeks.BeltAcross * 2 - 1;
            double radius = 0.95 + 0.6 * a;
            double free = each - 2 * radius;
            double v = c.Start + BoulderCreeks.RocksFrom + i / BoulderCreeks.BeltAcross * each + radius + free * b;
            return new BoulderRock
            {
                X = BoulderCreeks.CrossingX(seed, cycle, in c, v) + across * (BoulderCreeks.LandingHalf + 0.5) + (e - 0.5) * 0.6,
                Z = start + v, Radius = radius, Height = Math.Min(BeltHeight, radius * (0.75 + 0.3 * e)),
                Yaw = (float)(b * 360), Variant = (int)((dice >> 24) % Variants)
            };
        }

        /// <summary>
        /// True when a boulder of this radius at (x, v) of a cycle's section leaves everything ridden free:
        /// the creeks with their banks, the ramps and their landings, and the lines of logs with the snow
        /// they are reached and left by.
        /// </summary>
        public static bool Clear(int seed, int cycle, double x, double v, double radius)
        {
            // Small stones are only seen: they may stand on the bank's edge
            bool solid = radius >= BoulderRock.SolidFrom;
            int near = BoulderCreeks.NearestCreek(seed, cycle, x, v), outside = BoulderCreeks.OutsideOf(seed, cycle, v);
            double d = x - BoulderCreeks.CreekX(seed, cycle, near, v);
            double room = solid ? (d * outside > 0 ? OutsideClear : InsideClear) : 0.3;
            if (Math.Abs(d) < BoulderCreeks.CreekWidth(seed, cycle, near, v) * 0.5 + BoulderCreeks.Bank + room + radius) return false;

            BoulderCreeks.FirstAndLastPlace(v, out int first, out int last);
            for (int gap = near - 1; gap <= near; gap++)
            {
                for (int place = first; place <= last; place++)
                {
                    BoulderCrossing c = BoulderCreeks.Crossing(seed, cycle, gap, place);
                    double half = ClearHalf(c.Kind, v - c.Start, solid);
                    if (half <= 0) continue;
                    if (Math.Abs(x - BoulderCreeks.CrossingX(seed, cycle, in c, v)) < half + radius) return false;
                }
            }
            return true;
        }

        // How far either side of a crossing's line stays free of boulders, u metres along it; 0 for nothing
        private static double ClearHalf(BoulderCrossingKind kind, double u, bool solid)
        {
            const double creek = BoulderCreeks.CrossingWidth * 0.5;
            switch (kind)
            {
                case BoulderCrossingKind.Ramp:
                    if (u < 0) return 0;
                    if (u < BoulderCreeks.RampLip + BiggestRadius) return creek + BoulderCreeks.Bank + (solid ? InsideClear : 0.3);
                    return Math.Max(BoulderCreeks.LandingHalf, creek + BoulderCreeks.Bank + (solid ? InsideClear : 0.3));

                case BoulderCrossingKind.Logs:
                    if (u < BoulderCreeks.LogsFrom - BoulderCreeks.LogsRunUp || u > BoulderCreeks.LogsRunOut) return 0;
                    if (u < BoulderCreeks.LogsFrom - 4) return 5;
                    return u < BoulderCreeks.LogsTo ? 3.2 : 6;

                default:
                    return 0;
            }
        }

        #endregion

        #region Coins

        /// <summary>
        /// Adds the coins whose place is in the course rectangle [minX, maxX) x [minZ, maxZ) to output (x then z,
        /// not cleared first): trails down the middle of the through creeks, and one down every head a
        /// ramp throws the rider to, so the coins show where the next creek goes.
        /// </summary>
        public static void CoinsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<double> output)
        {
            if (output == null || !On(s) || !(maxX > minX) || !(maxZ > minZ)) return;

            CyclesIn(minZ, maxZ, out int first, out int last);
            for (int cycle = first; cycle <= last; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Boulders, cycle);
                if (start >= maxZ || start + CourseMap.BouldersLength <= minZ) continue;

                int from = BoulderCreeks.NearestCreek(seed, cycle, minX, 500) - 2, to = BoulderCreeks.NearestCreek(seed, cycle, maxX, 500) + 2;
                for (int creek = from; creek <= to; creek++)
                {
                    // One trail in about every other bend
                    for (int k = 0; k < 6; k++)
                    {
                        uint dice = TerrainFeatures.Hash(seed, creek, cycle * 8 + k, SaltCoins);
                        if ((dice & 3) == 0) continue;
                        double v0 = 70 + k * 138 + (dice >> 2) % 80;
                        for (int i = 0; i < CoinsPerTrail; i++)
                        {
                            double v = v0 + i * CoinStep;
                            Coin(BoulderCreeks.CreekX(seed, cycle, creek, v), start + v, minX, minZ, maxX, maxZ, output);
                        }
                    }

                    for (int place = 0; place < BoulderCreeks.CrossingsPerGap; place++)
                    {
                        BoulderCrossing c = BoulderCreeks.Crossing(seed, cycle, creek, place);
                        if (c.Kind != BoulderCrossingKind.Ramp) continue;
                        for (int i = 0; i < CoinsPerTrail; i++)
                        {
                            double v = c.Start + BoulderCreeks.LandingTo - 12 + i * CoinStep;
                            Coin(BoulderCreeks.CrossingX(seed, cycle, in c, v), start + v, minX, minZ, maxX, maxZ, output);
                        }
                    }
                }
            }
        }

        private static void Coin(double x, double z, double minX, double minZ, double maxX, double maxZ, List<double> output)
        {
            if (x < minX || x >= maxX || z < minZ || z >= maxZ) return;
            output.Add(x);
            output.Add(z);
        }

        #endregion
    }
}
