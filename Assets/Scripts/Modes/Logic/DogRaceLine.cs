using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The way of a dogsled race: one line down the whole lap, from the first ice river on and on from lap to lap for ever, that a sled can follow at
    /// speed. It keeps clear of everything solid, of thin ice and crevasses, of the lanes cars drive in and of the ramps, and it never crosses the
    /// line between two of the mountain's 512 m lanes. The three rivals ride it, the markers stand beside it, and a rider may go where he likes.
    ///
    /// Beside its middle, column 0, up to three more sleds have room: -1 to its -x side, 1 and 2 to the other, DogRaceWay.Beside apart. Where there
    /// is no room for that they are drawn in, down to one behind the other (Beside says how far they are).
    ///
    /// Answers come out of the last few laps worked out (DogRaceWay), and asking allocates nothing. Working a lap out takes some
    /// seconds, so a race asks for it in small steps ahead of time (Prepare); who asks for a lap that is not ready waits for it. Course metres throughout. Engine-free.
    /// </summary>
    public static class DogRaceLine
    {
        /// <summary>The course z the way begins at: the first ice river's first metre, less the row of sleds' own room (m).</summary>
        public static double FirstZ => IceRiverLayout.Start(0) - 60;

        /// <summary>
        /// How hard a sled can be turned (m/s2 to the side), and the fastest any is asked to go (km/h): SafeKmh is the speed at which the way's
        /// bends ask for no more than this.
        /// </summary>
        public const double SideGrip = 8, TopKmh = 80;

        // A lap and the next, for the rivals ahead and the rider behind, and room for a second mountain (tests, a preview)
        private const int Kept = 4;

        private struct Slot
        {
            public DogRaceWay Way;
            public LayoutKey Of;
            public int Used;
        }

        private static readonly object Gate = new object();
        private static readonly Slot[] Slots = new Slot[Kept];
        private static int _used;

        /// <summary>
        /// Course x of the way at courseZ in one of the 512 m lanes (IceRiverLayout.LaneOf), column sleds beside its middle (-1 to 2). cycle is
        /// the course's cycle courseZ is in: it can be told from courseZ (XAt), and is only here for whoever has it at hand.
        /// </summary>
        public static double X(int seed, TerrainFeatureSettings s, int cycle, int lane, double courseZ, int column = 0) => XAt(seed, s, lane, courseZ, column);

        /// <summary>Course x of the way at courseZ in a lane, column sleds beside its middle. The lane's middle where there is no way: above the first river, or with the sections off.</summary>
        public static double XAt(int seed, TerrainFeatureSettings s, int lane, double courseZ, int column = 0)
        {
            return TryAt(seed, s, lane, courseZ, column, out double x, out _) ? x : lane * CourseMap.LodgeLanePitch;
        }

        /// <summary>
        /// Which way the line runs there: degrees off straight down the hill, to the right (+x) more than 0, as Unity turns about the vertical.
        /// False, and 0, where there is no way.
        /// </summary>
        public static bool TryHeading(int seed, TerrainFeatureSettings s, int cycle, int lane, double courseZ, out double degrees, int column = 0)
        {
            bool on = TryAt(seed, s, lane, courseZ, column, out _, out double slope);
            degrees = on ? Math.Atan(slope) * 180 / Math.PI : 0;
            return on;
        }

        /// <summary>The way's course x at courseZ and its slope: metres across for a metre down the hill. False above the first river.</summary>
        public static bool TryAt(int seed, TerrainFeatureSettings s, int lane, double courseZ, int column, out double x, out double slope)
        {
            x = lane * CourseMap.LodgeLanePitch;
            slope = 0;
            if (!Runs(s, lane, courseZ)) return false;
            column = Math.Max(DogRaceWay.FirstColumn, Math.Min(DogRaceWay.LastColumn, column));
            lock (Gate)
            {
                x = Lap(seed, s, DogRaceWay.CycleAt(courseZ), lane).Finish().X(courseZ, column, out slope);
            }
            return true;
        }

        /// <summary>How far to the side of the way's middle a column rides there (m, signed): none where they ride one behind the other.</summary>
        public static double Beside(int seed, TerrainFeatureSettings s, int lane, double courseZ, int column)
        {
            return XAt(seed, s, lane, courseZ, column) - XAt(seed, s, lane, courseZ);
        }

        /// <summary>
        /// The fastest the way can be followed there (km/h, TopKmh at most): slower than that only in the couloir's bends and between the trees, where
        /// it winds, and just above them. A sled that is no faster than this needs no more of the snow than SideGrip.
        /// </summary>
        public static double SafeKmh(int seed, TerrainFeatureSettings s, int lane, double courseZ)
        {
            const double Look = 6;
            if (!TryAt(seed, s, lane, courseZ - Look, 0, out _, out double before) || !TryAt(seed, s, lane, courseZ + Look, 0, out _, out double after)) return TopKmh;
            double lean = (before + after) * 0.5, bend = Math.Abs(after - before) / (2 * Look) / Math.Pow(1 + lean * lean, 1.5);
            return Math.Min(TopKmh, 3.6 * Math.Sqrt(SideGrip / Math.Max(1e-6, bend)));
        }

        /// <summary>
        /// Works out the next small piece of the laps a race needs: the one courseZ is in and the one after it. Called every few frames it has the
        /// next lap ready long before anybody is there. True when there is nothing left to do.
        /// </summary>
        public static bool Prepare(int seed, TerrainFeatureSettings s, int lane, double courseZ)
        {
            if (!Runs(s, lane, Math.Max(courseZ, FirstZ))) return true;
            int first = DogRaceWay.CycleAt(Math.Max(courseZ, FirstZ));
            lock (Gate)
            {
                for (int cycle = first; cycle <= first + 1; cycle++)
                {
                    DogRaceWay lap = Lap(seed, s, cycle, lane);
                    if (lap.Ready) continue;
                    lap.Advance();
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// How much of what Prepare has to do there is done, 0 to 1. Only asks: nothing is worked out for it.
        /// </summary>
        public static double ReadyShare(int seed, TerrainFeatureSettings s, int lane, double courseZ)
        {
            if (!Runs(s, lane, Math.Max(courseZ, FirstZ))) return 1;
            int first = DogRaceWay.CycleAt(Math.Max(courseZ, FirstZ));
            lock (Gate)
            {
                // The stretch above the first river's middle is short
                double share = first < 0 ? 0.1 : 0.5;
                return Known(seed, s, first, lane) * share + Known(seed, s, first + 1, lane) * (1 - share);
            }
        }

        /// <summary>True where the way is worked out already, so that asking for it there costs nothing.</summary>
        public static bool IsReady(int seed, TerrainFeatureSettings s, int lane, double courseZ)
        {
            if (!Runs(s, lane, courseZ)) return false;
            lock (Gate) return Known(seed, s, DogRaceWay.CycleAt(courseZ), lane) >= 1;
        }

        // Of the laps kept, how much of one is worked out: none when it was never begun. Under the gate
        private static double Known(int seed, TerrainFeatureSettings s, int cycle, int lane)
        {
            LayoutKey of = LayoutKey.For(seed, s);
            foreach (Slot slot in Slots)
            {
                if (slot.Way != null && slot.Way.Cycle == cycle && slot.Way.Lane == lane && slot.Of.Equals(of)) return slot.Way.Share;
            }
            return 0;
        }

        /// <summary>
        /// The side of a lane's ice river the race runs down in a cycle, -1 or 1: the start, the camp beside it and the end of every lap are on this bank.
        /// </summary>
        public static int BankSide(int seed, int cycle, int lane)
        {
            if (cycle < 0) return 1;

            // Finding it out makes a good deal of garbage, and the gate and the camp ask for the same few over and over
            int at = (int)((uint)(cycle * 5 + lane) % (uint)Sides.Length);
            lock (Gate)
            {
                Bank known = Sides[at];
                if (known.Side != 0 && known.Seed == seed && known.Cycle == cycle && known.Lane == lane) return known.Side;
                int side = DogRaceWay.SideOf(seed, cycle, lane);
                Sides[at] = new Bank { Seed = seed, Cycle = cycle, Lane = lane, Side = side };
                return side;
            }
        }

        private struct Bank
        {
            public int Seed, Cycle, Lane, Side;
        }

        private static readonly Bank[] Sides = new Bank[16];

        /// <summary>
        /// True where the way's sleds run through snow that trees and rocks are strewn over by the generator's own dice, which no layout can ask and
        /// the way cannot swing round: under the glacier's ice. While a race is on they keep off here, room metres and more from any sled's middle.
        /// It works a lap out if it has to, so only a race asks it; and nothing a layout asks may ask this, for the way asks them.
        /// </summary>
        public static bool KeepsClear(int seed, TerrainFeatureSettings s, double x, double z, double room = 3)
        {
            if (!(z >= FirstZ) || CourseMap.SectionAt(z) != CourseSection.Glacier || !(Math.Abs(x) < 1e6)) return false;
            if (z < GlacierLayout.FieldEnd(seed, GlacierLayout.BandOf(CourseMap.SpanAt(z).Start + 10)) - 40) return false;
            int lane = IceRiverLayout.LaneOf(x);
            if (!Runs(s, lane, z)) return false;
            lock (Gate)
            {
                DogRaceWay lap = Lap(seed, s, DogRaceWay.CycleAt(z), lane).Finish();
                return x > lap.X(z, DogRaceWay.FirstColumn, out _) - room && x < lap.X(z, DogRaceWay.LastColumn, out _) + room;
            }
        }

        /// <summary>Whether KeepsClear can say yes to anything from courseZ on, so many metres down.</summary>
        public static bool MayKeepClear(double courseZ, double metres)
        {
            for (double z = courseZ; z <= courseZ + metres; z += 100) if (CourseMap.SectionAt(z) == CourseSection.Glacier) return true;
            return false;
        }

        /// <summary>Whether there is a race's way at all there.</summary>
        public static bool Runs(TerrainFeatureSettings s, int lane, double courseZ)
        {
            return IceRiverLayout.On(s) && courseZ >= FirstZ && courseZ < 1e7 && Math.Abs(lane) < 10000;
        }

        // The lap, out of the few kept or begun anew in place of the one not asked for the longest. Under the gate
        private static DogRaceWay Lap(int seed, TerrainFeatureSettings s, int cycle, int lane)
        {
            LayoutKey of = LayoutKey.For(seed, s);
            int oldest = 0;
            for (int i = 0; i < Kept; i++)
            {
                DogRaceWay way = Slots[i].Way;
                if (way != null && way.Cycle == cycle && way.Lane == lane && Slots[i].Of.Equals(of))
                {
                    Slots[i].Used = ++_used;
                    return way;
                }
                if (Slots[i].Used < Slots[oldest].Used) oldest = i;
            }
            var made = new DogRaceWay(seed, s, cycle, lane);
            Slots[oldest] = new Slot { Way = made, Of = of, Used = ++_used };
            return made;
        }
    }
}
