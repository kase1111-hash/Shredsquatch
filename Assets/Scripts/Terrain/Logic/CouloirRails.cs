using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The couloir's long grind lines: a steel cable down every gully in each RowLength of it, 80 to 120 m
    /// long (a little shorter between two snow tunnels' hoods), that swings left and right with the gully. It hangs well to one side, so the middle of the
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

        /// <summary>Between two hoods of snow tunnels a cable may be as short as this (m of its way down): 80 m of wire, the least there is.</summary>
        public const double ShortRun = 70;

        // How far (m) a cable keeps from a snow tunnel's hood on its own side of the gully, and from one on the other side, where there is the room. Everybody rides past a hood on
        // its open side: a cable there must leave them the way over to it and back. Whoever comes out of a tunnel has a little way before a cable begins
        private const double HoodNear = 8, OutNear = 20, HoodFar = 40;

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

            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
            double top = from + (to - from) * TerrainFeatures.U01(seed, gully, b, SaltCouloirRailSpot);
            double side = (TerrainFeatures.Hash(seed, gully, b, SaltCouloirRail) & 0x10000) == 0 ? -Offset : Offset;
            if (SnowTunnelLayout.On(s)) PastHoods(seed, cycle, gully, start, from, to + run, ref top, ref run, ref side);

            double z0 = start + top;
            RailLineSpec line = RailLineSpec.Along(RailLineLook.SteelCable, z0, z0 + run, z => CourseMap.GullyCentreX(seed, cycle, gully, z) + side);
            line.Variant = (int)(TerrainFeatures.Hash(seed, gully, b, SaltCouloirRailSpot) & 0x7FFF);
            return line;
        }

        // Between two hoods of snow tunnels that lean into the gully, at the place in the row nearest to its own: beside a hood there is half a floor, and everybody goes there.
        // There is always a stretch of the row long enough for a short cable
        private static void PastHoods(int seed, int cycle, int gully, double start, double from, double until, ref double top, ref double run, ref double side)
        {
            const double LongWay = CourseMap.CouloirLength;
            double own = top, longest = run, ownSide = side, least = double.MaxValue;
            int above = 0;
            for (double a = -LongWay; a < until;)
            {
                // On down to the next hood, and past it. The wall it leans out of: +1 the right one
                double b = LongWay, next = LongWay;
                int below = 0;
                for (int ridge = gully - 1; ridge <= gully; ridge++)
                {
                    foreach (SnowTunnel t in SnowTunnelThrough.Of(seed, cycle, ridge))
                    {
                        (double hood, double past) = Hood(in t, gully);
                        hood -= start;
                        past -= start;
                        if (past <= a || hood >= b) continue;
                        b = hood;
                        next = past;
                        below = ridge == gully ? 1 : -1;
                    }
                }

                for (int turn = 1; turn >= -1; turn -= 2)
                {
                    int at = Math.Sign(turn * ownSide);
                    double off = at == above ? OutNear : HoodFar, before = at == below ? HoodNear : HoodFar;
                    double high = Math.Max(from, a), low = Math.Min(until, b);
                    off = Math.Max(0, off - (high - a));
                    before = Math.Max(0, before - (b - low));
                    double one = Math.Min(longest, Math.Max(ShortRun, low - high - off - before)), spare = low - high - one;
                    if (spare <= 0) continue;
                    double share = off + before > spare ? spare / (off + before) : 1, first = high + off * share, last = low - before * share - one;
                    double here = Math.Max(first, Math.Min(last, own)), cost = Math.Abs(here - own) + (turn < 0 ? 5 : 0) + 1000 * (1 - share);
                    if (cost >= least) continue;
                    least = cost;
                    top = here;
                    run = one;
                    side = turn * ownSide;
                }
                a = Math.Max(next, a + 1);
                above = below;
            }
        }

        // From where to where a tunnel's hood stands in one of its two gullies (course z)
        private static (double From, double To) Hood(in SnowTunnel t, int gully)
        {
            bool leaves = t.FromGully == gully;
            double z = leaves ? t.StartZ : t.EndZ;
            while (!SnowTunnelHood.At(in t, z).Buried) z += leaves ? 2 : -2;
            return leaves ? (t.TopZ, z) : (z, t.FootZ);
        }
    }
}
