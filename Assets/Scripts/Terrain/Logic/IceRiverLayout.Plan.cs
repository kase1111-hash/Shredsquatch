using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>One hole in the ice river's ice: a rectangle of whole cells in lane coordinates.</summary>
    public struct RiverHole
    {
        /// <summary>Its middle, across and down (m), and half its size.</summary>
        public float U, V, HalfWide, HalfLong;

        /// <summary>The index of the log that comes up through it, or -1; and of the one that leads down through it (RiverSlide), or -1.</summary>
        public int Log, Slide;

        public bool Contains(float u, float v) => Math.Abs(u - U) < HalfWide && v >= V - HalfLong && v < V + HalfLong;
    }

    /// <summary>
    /// One tree trunk that has slid through a hole: from its foot on the bed up to its tip, just over the ice past the hole's lower lip. It is
    /// ridden from the foot to the tip, back up on to the ice. Heights are those of its top, over the ice's (0 is
    /// the top of the ice, -IceRiverLayout.Depth the bed), so it rises by them and still hardly climbs, the slope falling as it goes.
    /// </summary>
    public struct RiverLog
    {
        /// <summary>The course x it lies on from end to end: straight down the slope, while the river sways round it.</summary>
        public float X;

        /// <summary>Its ends in lane coordinates, and the height of its top there.</summary>
        public float FootU, FootV, FootHeight, TipU, TipV, TipHeight;

        /// <summary>The hole it comes up through.</summary>
        public int Hole;

        /// <summary>The height of its top at v (the same measure), v between its ends.</summary>
        public float HeightAt(float v) => FootHeight + (TipHeight - FootHeight) * (v - FootV) / (TipV - FootV);
    }

    /// <summary>
    /// One tree trunk that has slid the other way, head first: from the ice just above a hole down through it to the bed, to ride from the top into
    /// the tunnel. Heights as RiverLog's.
    /// </summary>
    public struct RiverSlide
    {
        /// <summary>The course x it lies on from end to end.</summary>
        public float X;

        /// <summary>Its ends in lane coordinates, and the height of its top there.</summary>
        public float TopU, TopV, TopHeight, FootU, FootV, FootHeight;

        /// <summary>The hole it goes down through.</summary>
        public int Hole;

        /// <summary>The height of its top at v (the same measure), v between its ends.</summary>
        public float HeightAt(float v) => TopHeight + (FootHeight - TopHeight) * (v - TopV) / (FootV - TopV);
    }

    public static partial class IceRiverLayout
    {
        /// <summary>Every river has so many holes: the first of them above the gauntlet, the rest below it.</summary>
        public const int HoleCount = 9, HolesAbove = 6;

        /// <summary>No hole reaches into this stretch (m into the section): the gauntlet's, with a run in and a run out.</summary>
        public const float NoHolesFrom = 1110f, NoHolesTo = 1520f;

        /// <summary>A log's radius (m), and how far its tip lies past the hole's lower lip.</summary>
        public const float LogRadius = 0.45f, LogPast = 1f;

        // The first hole's middle above the gauntlet and the first below it, the way from each to the next, and how far off that one may be
        private const int FirstAbove = 340, FirstBelow = 1560, HolePitch = 144, HoleShift = 16;

        // A log's top at its foot over the bed, and at its tip over the ice; and how long it is
        private const float FootOver = 0.45f, TipOver = 0.3f;
        private const int LogShort = 58, LogLong = 66;

        public const int SaltIceRiverSide = 662, SaltIceRiverHole = 663, SaltIceRiverLog = 664;

        // Rivers worked out lately, whoever asked: an entry never changes once it is made, so no lock is needed
        private static readonly River[] Lately = new River[4 * 16];

        // One lane's river: its holes and its logs
        private sealed class River
        {
            public int Seed, Cycle, Lane;
            public RiverHole[] Holes;
            public RiverLog[] Logs;
            public RiverSlide[] Slides;
        }

        #region Holes and logs

        /// <summary>How many holes a river has.</summary>
        public static int Holes(int seed, int cycle, int lane) => RiverOf(seed, cycle, lane).Holes.Length;

        /// <summary>A river's i-th hole, from the head down.</summary>
        public static RiverHole Hole(int seed, int cycle, int lane, int i) => RiverOf(seed, cycle, lane).Holes[i];

        /// <summary>How many logs a river has.</summary>
        public static int Logs(int seed, int cycle, int lane) => RiverOf(seed, cycle, lane).Logs.Length;

        /// <summary>A river's i-th log, from the head down.</summary>
        public static RiverLog Log(int seed, int cycle, int lane, int i) => RiverOf(seed, cycle, lane).Logs[i];

        /// <summary>How many logs lead down from the ice into the tunnel, through holes that no log comes up through.</summary>
        public static int Slides(int seed, int cycle, int lane) => RiverOf(seed, cycle, lane).Slides.Length;

        /// <summary>A river's i-th log down, from the head down.</summary>
        public static RiverSlide Slide(int seed, int cycle, int lane, int i) => RiverOf(seed, cycle, lane).Slides[i];

        /// <summary>The hole at (u, v), or -1.</summary>
        public static int HoleAt(int seed, int cycle, int lane, float u, float v)
        {
            RiverHole[] holes = RiverOf(seed, cycle, lane).Holes;
            for (int i = 0; i < holes.Length; i++)
            {
                if (holes[i].Contains(u, v)) return i;
            }
            return -1;
        }

        private static River RiverOf(int seed, int cycle, int lane)
        {
            int slot = (cycle & 3) * 16 + (lane & 15);
            River kept = Lately[slot];
            if (kept == null || kept.Seed != seed || kept.Cycle != cycle || kept.Lane != lane) Lately[slot] = kept = Plan(seed, cycle, lane);
            return kept;
        }

        private static River Plan(int seed, int cycle, int lane)
        {
            // Left and right in turn, and a log through every second one: the narrow holes have none
            int key = unchecked(cycle * 65536 + lane);
            int side = TerrainFeatures.U01(seed, key, 0, SaltIceRiverSide) < 0.5 ? -1 : 1;
            int logged = TerrainFeatures.U01(seed, key, 1, SaltIceRiverSide) < 0.5 ? 0 : 1;

            var holes = new RiverHole[HoleCount];
            var logs = new List<RiverLog>();
            var slides = new List<RiverSlide>();
            for (int i = 0; i < HoleCount; i++, side = -side)
            {
                bool log = (i & 1) == logged;
                double at = TerrainFeatures.U01(seed, key, i, SaltIceRiverHole), size = TerrainFeatures.U01(seed, key, i + 16, SaltIceRiverHole);
                double off = TerrainFeatures.U01(seed, key, i + 32, SaltIceRiverHole);
                int middle = i < HolesAbove ? FirstAbove + i * HolePitch : FirstBelow + (i - HolesAbove) * HolePitch;
                ref RiverHole h = ref holes[i];
                h.HalfWide = log ? 8 : 6;
                h.HalfLong = log ? 12 + 2 * (int)(size * 2) : 10 + 2 * (int)(size * 3);
                h.U = side * (log ? 8 + Cell * (int)(off * 2) : 10 + Cell * (int)(off * 3));

                // Its lips on rows of the snow's vertices
                double top = middle + (2 * at - 1) * HoleShift - h.HalfLong;
                h.V = (float)(Math.Floor(top / Cell + 0.5) * Cell) + h.HalfLong;
                h.Log = h.Slide = -1;
                if (!log)
                {
                    // Every second one of them, and the next one where it would come down on the curve of the wall
                    RiverSlide slide = SlideThrough(seed, cycle, lane, i, in h);
                    if (slides.Count > 0 && slides[slides.Count - 1].Hole == i - 2 || Math.Abs(OffLine(seed, cycle, lane, slide.X, slide.FootV)) > MostFootU) continue;
                    h.Slide = slides.Count;
                    slides.Add(slide);
                    continue;
                }

                // The river sways round the log: where its foot would come to stand on the curve of the wall, it and its hole lie a cell further in
                RiverLog trunk = LogThrough(seed, cycle, lane, key, i, in h);
                while (Math.Abs(h.U) > Cell && Math.Abs(OffLine(seed, cycle, lane, trunk.X, trunk.FootV)) > MostFootU)
                {
                    h.U -= side * Cell;
                    trunk = LogThrough(seed, cycle, lane, key, i, in h);
                }
                h.Log = logs.Count;
                logs.Add(trunk);
            }
            return new River { Seed = seed, Cycle = cycle, Lane = lane, Holes = holes, Logs = logs.ToArray(), Slides = slides.ToArray() };
        }

        // Through the middle of the hole's lower half, where its rider needs the room
        private static RiverLog LogThrough(int seed, int cycle, int lane, int key, int i, in RiverHole h)
        {
            var log = new RiverLog { Hole = i, TipV = h.V + h.HalfLong + LogPast, TipHeight = TipOver, FootHeight = (float)-Depth + FootOver };
            log.FootV = log.TipV - (LogShort + (int)(TerrainFeatures.U01(seed, key, i, SaltIceRiverLog) * (LogLong - LogShort + 1)));
            log.X = CentreX(seed, cycle, lane, h.V + h.HalfLong * 0.5f) + h.U;
            log.FootU = log.X - CentreX(seed, cycle, lane, log.FootV);
            log.TipU = log.X - CentreX(seed, cycle, lane, log.TipV);
            return log;
        }

        /// <summary>A log down lies on the ice from so far above its hole's upper lip (m), and is so long.</summary>
        public const float SlideBefore = 3f, SlideLong = 48f;

        // No log's foot stands further from the river's own line than this (m): there the floor begins to turn up into the wall
        private const float MostFootU = 18f;

        // Straight down the slope through the middle of the hole at its upper lip
        private static RiverSlide SlideThrough(int seed, int cycle, int lane, int i, in RiverHole h)
        {
            var slide = new RiverSlide { Hole = i, TopV = h.V - h.HalfLong - SlideBefore, TopHeight = SlideOver, FootHeight = (float)-Depth + SlideOver };
            slide.FootV = slide.TopV + SlideLong;
            slide.X = CentreX(seed, cycle, lane, h.V - h.HalfLong * 0.5f) + h.U;
            slide.TopU = slide.X - CentreX(seed, cycle, lane, slide.TopV);
            slide.FootU = slide.X - CentreX(seed, cycle, lane, slide.FootV);
            return slide;
        }

        // The top of a log down over the ice at its head, and over the bed at its foot (m)
        private const float SlideOver = 0.2f;

        #endregion

        #region Coins

        private const double CoinSpacing = 10;
        private const int RampCoins = 8, HoleCoins = 8;

        // The first coin on the ramp, and how far below a hole's lower lip its trail begins: where a rider who came down through it lands; and how far past the foot of a log down (m)
        private const double RampCoinsFrom = 100, HoleCoinsAfter = 24, SlideCoinsAfter = 6;

        /// <summary>
        /// Adds the coins on the bed that lie in the course rectangle to output: one line down the ramp into the tunnel, which shows
        /// the way under the ice, and one below every hole that no log comes up through, on the side the next log does not lie on. Those over the ice are CoinsAbove's. Part of
        /// TerrainFeatures.CoinTrailsInRect.
        /// </summary>
        public static void CoinsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TerrainFeatures.TrailCoin> output)
        {
            if (output == null || !(maxX > minX) || !(maxX - minX < 1e5) || !Reaches(minZ, maxZ)) return;
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                for (int lane = LaneOf(minX - 64); lane <= LaneOf(maxX + 64); lane++)
                {
                    double start = Start(cycle);
                    Trail(seed, cycle, lane, 0, RampCoinsFrom, RampCoins, start, minX, minZ, maxX, maxZ, output);
                    RiverHole[] holes = RiverOf(seed, cycle, lane).Holes;
                    for (int i = 0; i < holes.Length; i++)
                    {
                        if (TryTrail(seed, cycle, lane, i, out float u, out float from, out _)) Trail(seed, cycle, lane, u, from, HoleCoins, start, minX, minZ, maxX, maxZ, output);
                    }
                }
            }
        }

        /// <summary>The coins that lie on the bed below a river's i-th hole: so far from the middle, from and to so far down. False where a log comes up through it: there are none.</summary>
        public static bool TryTrail(int seed, int cycle, int lane, int i, out float u, out float from, out float to)
        {
            River river = RiverOf(seed, cycle, lane);
            RiverHole hole = river.Holes[i];
            u = hole.U;
            from = (float)(hole.V + hole.HalfLong + HoleCoinsAfter);
            if (hole.Slide >= 0)
            {
                u = river.Slides[hole.Slide].FootU;
                from = (float)(river.Slides[hole.Slide].FootV + SlideCoinsAfter);
            }
            to = (float)(from + (HoleCoins - 1) * CoinSpacing);
            return hole.Log < 0;
        }

        private static void Trail(int seed, int cycle, int lane, double u, double v, int count, double start, double minX, double minZ, double maxX, double maxZ,
            List<TerrainFeatures.TrailCoin> output)
        {
            for (int n = 0; n < count; n++, v += CoinSpacing)
            {
                double z = start + v;
                if (z < minZ || z >= maxZ) continue;
                double x = CentreX(seed, cycle, lane, (float)v) + u;
                if (x >= minX && x < maxX) output.Add(new TerrainFeatures.TrailCoin { X = x, Z = z });
            }
        }

        #endregion

        #region What the rest of the mountain asks

        /// <summary>Metres beside the ice that are kept free, and above the ramp and below the foot.</summary>
        public const double KeepBeside = 8, KeepAlong = 40;

        /// <summary>
        /// True where scattered things must not stand: the river from bank to bank, from above its ramp to below its foot. Not
        /// the valley's sides. Part of TerrainFeatures.IsReserved.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return InChannel(seed, s, x, z, SheetHalf + KeepBeside, KeepAlong);
        }

        /// <summary>The whole section: the mountain's own park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryGetPlace(z, out _, out _);
        }

        /// <summary>True where no pickup may go: over or in the river, whose coins are its own.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return InChannel(seed, s, x, z, SheetHalf + 2, 0);
        }

        private static bool InChannel(int seed, TerrainFeatureSettings s, double x, double z, double half, double along)
        {
            return On(s) && TryGetPlace(z, out int cycle, out double v) && v >= RampFrom - along && v < RiseTo + along
                && Math.Abs(x - CentreX(seed, cycle, LaneOf(x), (float)v)) < half;
        }

        /// <summary>Room left round a rider who is stood up (m).</summary>
        public const double RiderRoom = 1.6;

        // A log this far over the bed is no longer in the way of who stands under it (m)
        private const double Headroom = 2.6;

        /// <summary>
        /// True where a rider may not be stood up on the snow: at the bed's sheer walls, against a log where it lies low, and in and against the clear ice (ClearIceLayout). The rest of the bed
        /// and the banks are open. Says nothing of the ice: that is not the snow.
        /// </summary>
        public static bool BlocksRider(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!On(s) || !TryGetPlace(z, out int cycle, out double v)) return false;
            return Blocked(seed, cycle, LaneOf(x), x, v);
        }

        private static bool Blocked(int seed, int cycle, int lane, double x, double v)
        {
            return AtWall(seed, cycle, lane, x, v) || AtLog(seed, cycle, lane, x, v, out _)
                || ClearIceLayout.TryAt(seed, cycle, lane, x, v, (float)RiderRoom, out _);
        }

        // On or against a side too steep to stand on
        private static bool AtWall(int seed, int cycle, int lane, double x, double v)
        {
            if (DepthAt(v) <= GentleDepth) return false;
            SidesAt(seed, cycle, lane, x, v, out double foot, out double bank);
            double across = Math.Abs(x - CentreX(seed, cycle, lane, (float)v));
            return across > foot - RiderRoom && across < bank + RiderRoom;
        }

        // Sides on x's side of the middle at v, by the snow's rows above and below: where the river widens or moves over by a cell, its wall
        // lies slantwise between the two
        private static void SidesAt(int seed, int cycle, int lane, double x, double v, out double foot, out double bank)
        {
            Sides(v, out foot, out bank);
            double middle = CentreX(seed, cycle, lane, (float)v), side = x < middle ? -1 : 1, row = Math.Floor(v / Cell) * Cell;
            for (int i = 0; i < 2; i++, row += Cell)
            {
                Sides(row, out double f, out double b);
                if (b <= 0) continue;
                double over = side * (CentreX(seed, cycle, lane, (float)row) - middle);
                foot = Math.Min(foot, f + over);
                bank = Math.Max(bank, b + over);
            }
        }

        private static bool AtLog(int seed, int cycle, int lane, double x, double v, out float logX)
        {
            RiverLog[] logs = RiverOf(seed, cycle, lane).Logs;
            for (int i = 0; i < logs.Length; i++)
            {
                logX = logs[i].X;
                if (v < logs[i].FootV - RiderRoom || v > logs[i].TipV || Math.Abs(x - logX) >= LogRadius + RiderRoom) continue;
                if (logs[i].HeightAt((float)v) - 2 * LogRadius + DepthAt(v) < Headroom) return true;
            }

            // The logs down lie the other way round: low toward their lower ends
            RiverSlide[] slides = RiverOf(seed, cycle, lane).Slides;
            for (int i = 0; i < slides.Length; i++)
            {
                logX = slides[i].X;
                if (v < slides[i].TopV || v > slides[i].FootV + RiderRoom || Math.Abs(x - logX) >= LogRadius + RiderRoom) continue;
                if (slides[i].HeightAt((float)v) - 2 * LogRadius + DepthAt(v) < Headroom) return true;
            }
            logX = 0f;
            return false;
        }

        /// <summary>
        /// The x nearest to x at z where a rider may be stood up on the snow (BlocksRider), for OpenSnow and SnowAhead to look
        /// round first: x itself on open snow and outside the section. Out of a wall, on the side of it that is nearer.
        /// </summary>
        public static double NearestOpenX(int seed, double x, double z)
        {
            if (!TryGetPlace(z, out int cycle, out double v)) return x;
            int lane = LaneOf(x);
            double middle = CentreX(seed, cycle, lane, (float)v), side = x < middle ? -1 : 1, across = Math.Abs(x - middle);
            double open = x;
            if (AtWall(seed, cycle, lane, x, v))
            {
                SidesAt(seed, cycle, lane, x, v, out double foot, out double bank);
                double inside = foot - RiderRoom - 0.5, outside = bank + RiderRoom + 0.5;
                open = middle + side * (across - inside < outside - across ? inside : outside);
            }
            else if (AtLog(seed, cycle, lane, x, v, out float logX))
            {
                open = logX + (x < logX ? -1 : 1) * (LogRadius + RiderRoom + 0.5);
            }

            // Clear ice there, or beside it: step by step to both sides until there is room
            if (!Blocked(seed, cycle, lane, open, v)) return open;
            for (double away = 0.5; away < 2 * BedHalf; away += 0.5)
            {
                if (!Blocked(seed, cycle, lane, open + away, v)) return open + away;
                if (!Blocked(seed, cycle, lane, open - away, v)) return open - away;
            }
            return open;
        }

        /// <summary>The long grind lines whose top end stands in the rectangle (part of SectionLayouts.RailLines). None: the river's are its logs, and are built with its ice.</summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<RailLineSpec> output)
        {
        }

        #endregion
    }
}
