using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>A coin on the ice, on a log or in the air of a hole: its course place, and how far it is over the top of the ice there (m, less than 0 below it).</summary>
    public struct RiverCoin
    {
        public double X, Z;
        public float Over;
    }

    /// <summary>
    /// What is built in and on the ice river beside its ice: the frozen walls of the tunnel, how light it is in it, and the coins that
    /// lie on the ice, on the logs and in the holes.
    ///
    /// The snow's own walls step sideways with the river's middle, a cell at a time. The frozen ones stand before
    /// them and follow the line the river would run by itself (LineX), in one long curve from the head to the foot: from the
    /// level floor up through a bend that can be ridden (to WallRidden) into an upright wall of frozen falls under the ice.
    /// </summary>
    public static partial class IceRiverLayout
    {
        /// <summary>
        /// The course x of the line the river swings along, v metres into the section: its middle (CentreX) before that was put on the
        /// snow's grid, never more than half a cell from it. What is built follows this one.
        /// </summary>
        public static double LineX(int seed, int cycle, int lane, double v)
        {
            double row = Math.Floor(v / Cell) * Cell, part = (v - row) / Cell;
            double here = CentreAt(seed, cycle, lane, row, out double off) + off;
            return part > 0 ? here + (CentreAt(seed, cycle, lane, row + Cell, out off) + off - here) * part : here;
        }

        private static float OffLine(int seed, int cycle, int lane, double x, double v) => (float)(x - LineX(seed, cycle, lane, v));

        #region The frozen walls

        // A wall's cross-section from the floor up: metres from the river's line, and metres over the bed where that is at its full depth
        private static readonly double[] WallOut = { 21.5, 23, 24.3, 25.3, 26.05, 26.7, 27.3, 27.9, 28.5, 29.1 };
        private static readonly double[] WallUp = { -0.12, 0.12, 0.65, 1.45, 2.7, 4.2, 6.0, 8.0, 9.8, 11.1 };

        /// <summary>The points of a wall's cross-section, and the last of them that belongs to the bend a rider can ride up: from there on it is a wall.</summary>
        public const int WallPoints = 10, WallRidden = 3;

        /// <summary>The level floor between the two walls reaches this far either side of the river's line (m), at the narrow head a little less.</summary>
        public const double FloorHalf = 21.5;

        /// <summary>The walls come out of the snow at the head and go back into it at the foot between these (m into the section).</summary>
        public const float WallFrom = 188f, WallTo = 2000f;
        private const double WallEase = 8;

        // At the head the snow's walls stand a cell nearer: the frozen ones go back by as much below it
        private const double WallWiden = 28;

        // The most the frozen falls stand out from the wall (m)
        private const double FallsOut = 1.7, FluteOut = 0.6;

        public const int SaltIceRiverWall = 668;

        /// <summary>
        /// A point of a frozen wall (point 0 on the floor to WallPoints - 1 under the ice), v metres into the section, on a side (-1 or 1):
        /// metres from the river's line (LineX), and its height as BedOffset's.
        /// </summary>
        public static void WallAt(int seed, int cycle, int lane, int side, int point, double v, out double u, out double height)
        {
            double depth = DepthAt(v);
            // Behind the snow's walls at both ends, so that they need no end of their own
            double away = 6 * (1 - TerrainFeatures.Smooth(WallFrom, WallFrom + WallEase, v) * (1 - TerrainFeatures.Smooth(WallTo - WallEase, WallTo, v)));
            double near = (BankHalf - MouthBankHalf) * (1 - TerrainFeatures.Smooth(MouthTo, MouthTo + WallWiden, v));
            double share = TerrainFeatures.Smooth(WallUp[WallRidden], 7, WallUp[point]);
            u = side * (WallOut[point] + away - near - share * Falls(seed, cycle, lane, side, v));
            height = -depth + (WallUp[point] > 0 ? WallUp[point] * (depth - SheetThick + 0.1) / (Depth - SheetThick + 0.1) : WallUp[point]);
        }

        /// <summary>The way from one point of a wall's cross-section to the next (m), its falls left out.</summary>
        public static float WallLength(int from, int to)
        {
            double du = WallOut[to] - WallOut[from], dh = WallUp[to] - WallUp[from];
            return (float)Math.Sqrt(du * du + dh * dh);
        }

        // How far the frozen falls stand out at v: broad ones a street's width apart, and flutes on them
        private static double Falls(int seed, int cycle, int lane, int side, double v)
        {
            int key = unchecked((cycle * 65536 + lane) * 2 + (side > 0 ? 1 : 0));
            double a = 2 * Math.PI * TerrainFeatures.U01(seed, key, 0, SaltIceRiverWall), b = 2 * Math.PI * TerrainFeatures.U01(seed, key, 1, SaltIceRiverWall);
            double broad = 0.5 + 0.5 * Math.Sin(v / 8.7 + a + 1.4 * Math.Sin(v / 33 + b));
            double flute = 0.5 + 0.5 * Math.Sin(v / 3.1 + b + 1.1 * Math.Sin(v / 14 + a));
            return FallsOut * broad * broad + FluteOut * flute;
        }

        #endregion

        #region The light

        /// <summary>
        /// How much of the tunnel's shade there is under the ice at v (IndoorZone.Shade), 0 to 1: it comes on over the first metres in, goes
        /// again before the foot, and lifts under every hole.
        /// </summary>
        public static float ShadeAt(int seed, int cycle, int lane, double v)
        {
            double shade = 0.25 + 0.75 * TerrainFeatures.Smooth(SheetFrom, SheetFrom + 60, v) * (1 - TerrainFeatures.Smooth(SheetTo - 90, SheetTo - 12, v));
            RiverHole[] holes = RiverOf(seed, cycle, lane).Holes;
            for (int i = 0; i < holes.Length; i++)
            {
                double past = Math.Abs(v - holes[i].V) - holes[i].HalfLong;
                if (past < HoleLight) shade = Math.Min(shade, UnderHole + (1 - UnderHole) * TerrainFeatures.Smooth(0, HoleLight, past));
            }
            return (float)shade;
        }

        /// <summary>
        /// How much the bed's snow at a course place lies in the ice's shade, 0 to 1 (GroundTint draws it as dark as a forest's floor): shadows are only
        /// drawn near the camera, and from outside the tunnel would seem as bright as the slope.
        /// </summary>
        public static double BedShade(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!TryAt(seed, s, (float)x, z, out RiverPlace p) || Math.Abs(p.U) > BedHalf + 1) return 0;
            return TerrainFeatures.Smooth(SheetFrom - Cell, SheetFrom + 24, p.V) * (1 - TerrainFeatures.Smooth(SheetTo - 40, SheetTo, p.V));
        }

        // The shade right under a hole, and how far beside it the light reaches (m)
        private const double UnderHole = 0.45, HoleLight = 24;

        #endregion

        #region Coins over the ice

        private const int TopCoins = 6;
        private const double TopCoinsAfter = 22, TopCoinGap = 8, LogCoinGap = 6;

        // A rider goes over a hole's upper lip about this fast, and falls like this (m/s, m/s2)
        private const double FallSpeed = 20, FallGravity = 20;

        /// <summary>
        /// Adds the coins over the bed whose place lies in the course rectangle to output: on the ice a line from below every hole to the open side of
        /// the next, along every log, and through the holes that have none, the way a rider falls.
        /// </summary>
        public static void CoinsAbove(int seed, double minX, double minZ, double maxX, double maxZ, List<RiverCoin> output)
        {
            if (output == null || !(maxX > minX) || !(maxX - minX < 1e5) || !Reaches(minZ, maxZ)) return;
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                double start = Start(cycle);
                for (int lane = LaneOf(minX - 64); lane <= LaneOf(maxX + 64); lane++)
                {
                    River river = RiverOf(seed, cycle, lane);
                    for (int i = 0; i < river.Holes.Length; i++)
                    {
                        RiverHole h = river.Holes[i];
                        float lip = h.V - h.HalfLong, below = h.V + h.HalfLong;

                        // The next hole lies on the other side: past it on this one
                        double side = h.U < 0 ? -1 : 1;
                        for (int n = 0; n < TopCoins && i + 1 < river.Holes.Length; n++)
                        {
                            double v = below + TopCoinsAfter + n * TopCoinGap;
                            Lay(CentreX(seed, cycle, lane, (float)v) + side * (4 + 2.4 * n), start + v, 0f);
                        }

                        if (h.Log >= 0)
                        {
                            RiverLog log = river.Logs[h.Log];
                            for (double v = log.FootV + LogCoinGap; v < log.TipV; v += LogCoinGap) Lay(log.X, start + v, log.HeightAt((float)v));
                        }
                        else if (h.Slide >= 0)
                        {
                            RiverSlide slide = river.Slides[h.Slide];
                            for (double v = slide.TopV + LogCoinGap; v < slide.FootV; v += LogCoinGap) Lay(slide.X, start + v, slide.HeightAt((float)v));
                        }
                        else
                        {
                            for (int n = 0; n < 4; n++)
                            {
                                double past = 3 + 5 * n, time = past / FallSpeed;
                                Lay(CentreX(seed, cycle, lane, (float)(lip + past)) + h.U, start + lip + past, (float)(-0.5 * FallGravity * time * time));
                            }
                        }
                    }
                }
            }

            void Lay(double x, double z, float over)
            {
                if (x >= minX && x < maxX && z >= minZ && z < maxZ) output.Add(new RiverCoin { X = x, Z = z, Over = over });
            }
        }

        #endregion
    }

    /// <summary>
    /// A rider's way through the ice river, for the one who rides the whole of the tunnel (RideFeat.UnderTheIce): in under the
    /// ice at its head and out at its foot, without once coming up on top. Fed with where they are, as often as anybody looks.
    /// </summary>
    public struct IceRiverRide
    {
        // Who is first seen under the ice further in than this came through a hole; and nobody rides this far between two looks (m)
        private const double HeadTo = 60, MostStep = 90;

        private bool _under;
        private double _last;

        /// <summary>
        /// The rider is v metres into the section (any number outside it) on this level: true once, as they come out at the foot from the
        /// whole length of the tunnel.
        /// </summary>
        public bool Step(double v, RiverLevel level)
        {
            double moved = v - _last;
            _last = v;
            if (!_under)
            {
                _under = level == RiverLevel.Under && v < IceRiverLayout.SheetFrom + HeadTo;
                return false;
            }
            if (level == RiverLevel.Top || moved < -MostStep || moved > MostStep)
            {
                _under = false;
                return false;
            }
            if (v < IceRiverLayout.SheetTo - IceRiverLayout.BreakCells * IceRiverLayout.Cell) return false;
            _under = false;
            return true;
        }
    }
}
