using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The couloir's long grind lines: a steel cable down every gully in each RowLength of it, 80 to 120 m
    /// long, that swings left and right with the gully. It hangs well to one side, so the middle of the
    /// floor stays clear for the coins and for anyone who does not want it. Pure functions of the seed and the
    /// place on the course; they ask nothing of the reservations or of the other long rails.
    /// </summary>
    public static class CouloirRails
    {
        /// <summary>Metres down the couloir to each gully's next cable.</summary>
        public const double RowLength = 700;

        /// <summary>How far (m) a cable hangs from the middle of its gully's floor.</summary>
        public const double Offset = 7.5;

        /// <summary>A cable's way down the mountain is between these (m); the bends make it up to a tenth longer.</summary>
        public const double MinRun = RailLineLayout.MinRun, MaxRun = 98;

        /// <summary>Every cable lies between these (metres into the couloir, metres before its end): between the funnel and the last bend.</summary>
        public const double From = 220, Until = 200;

        // Between the end of a row's cables and the next row
        private const double RowGap = 40;

        // Between a cable and the ridges at a snow tunnel's ends
        private const double TunnelGap = 24;

        public const int SaltCouloirRail = 315;
        public const int SaltCouloirRailSpot = 316;

        /// <summary>Adds the cables whose top end lies in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first). None with the sections switched off.</summary>
        public static void Lines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<RailLineSpec> output)
        {
            if (s == null || !s.Enabled || !s.Sections || output == null || !(maxX > minX) || !(maxZ > minZ)) return;
            if (maxZ <= CourseMap.HighCountryZ) return;

            int c1 = CourseMap.CycleOf(maxZ);
            for (int cycle = CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)); cycle <= c1; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
                if (start >= maxZ || CourseMap.SectionEnd(CourseSection.Couloir, cycle) <= minZ) continue;

                double spread = CourseMap.CouloirSway + CourseMap.GullyJitter + Offset;
                int g0 = (int)Math.Floor((minX - CourseMap.GullyPitch - spread) / CourseMap.GullyPitch);
                int g1 = (int)Math.Ceiling((maxX + spread) / CourseMap.GullyPitch);
                int rows = (int)Math.Round(CourseMap.CouloirLength / RowLength);
                for (int row = 0; row < rows; row++)
                {
                    for (int gully = g0; gully <= g1; gully++)
                    {
                        RailLineSpec line = Line(seed, s, cycle, gully, row);
                        double x = line.X[0], z = line.Z[0];
                        if (x >= minX && x < maxX && z >= minZ && z < maxZ) output.Add(line);
                    }
                }
            }
        }

        private static RailLineSpec Line(int seed, TerrainFeatureSettings s, int cycle, int gully, int row)
        {
            int b = cycle * 16 + row;
            double run = MinRun + (MaxRun - MinRun) * TerrainFeatures.U01(seed, gully, b, SaltCouloirRail);
            double from = Math.Max(From, row * RowLength + RowGap);
            double to = Math.Min(CourseMap.CouloirLength - Until, (row + 1) * RowLength) - run;

            // A gully with a snow tunnel has its cables above and below it
            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
            if (SnowTunnelLayout.On(s) && SnowTunnelLayout.TryGet(seed, SnowTunnelPlace.Couloir, cycle, gully, out SnowTunnel tunnel))
            {
                double above = tunnel.TopZ - start - TunnelGap - run, below = tunnel.FootZ - start + TunnelGap;
                if (row == 0) to = Math.Min(to, above);
                else from = Math.Max(from, below);
            }
            double top = from + (to - from) * TerrainFeatures.U01(seed, gully, b, SaltCouloirRailSpot);
            double side = (TerrainFeatures.Hash(seed, gully, b, SaltCouloirRail) & 0x10000) == 0 ? -Offset : Offset;

            double z0 = start + top;
            RailLineSpec line = RailLineSpec.Along(RailLineLook.SteelCable, z0, z0 + run, z => CourseMap.GullyCentreX(seed, cycle, gully, z) + side);
            line.Variant = (int)(TerrainFeatures.Hash(seed, gully, b, SaltCouloirRailSpot) & 0x7FFF);
            return line;
        }
    }
}
