using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The water of the boulder field, frozen: which creeks run through it, where they part, end and begin
    /// again, and how deep and wide they are. In section terms: x across the slope (world x) and v, the
    /// metres into the section.
    ///
    /// The through creeks lie Pitch apart and run the whole section, all swaying together: a bend each
    /// way every Bend metres, never more than 15 degrees off the fall line. So there is always a way
    /// through without a jump. Where a creek has swung furthest toward its neighbour's side and begins
    /// to turn back, a straight line on from it meets the next creek exactly one sway later, along that
    /// creek's own way. Those lines are the crossings (BoulderCrossing). On some, a second creek goes
    /// straight on where the first turns away: it dead-ends, its bed rising to the bank as the run-up to an ice
    /// ramp, and in line with the ramp, past a belt of rocks, the head of the next creek takes the rider
    /// on into the neighbour. On others a line of logs lies across the boulders instead. Every gap between two
    /// creeks has CrossingsPerGap places for them, one after the other and leading by turns either way.
    ///
    /// Pure functions of the seed, the cycle and the position, in doubles; called for every vertex.
    /// Engine-free.
    /// </summary>
    public static class BoulderCreeks
    {
        /// <summary>From one through creek to the next across the slope (m).</summary>
        public const double Pitch = 88;

        /// <summary>The length of a whole sway, there and back (m): two bends of half this each.</summary>
        public const double Bend = 368;

        /// <summary>The slope of a crossing's line across the fall line (m of x to a metre of v): 13.4 degrees.</summary>
        public const double Slant = Pitch / Bend;

        /// <summary>How far the creeks sway either way (m): what makes their steepest slant a crossing's.</summary>
        public const double Sway = Slant * Bend / (2 * Math.PI);

        /// <summary>Each creek wanders this much more on its own (m), over this length.</summary>
        public const double Wander = 2.6, WanderLength = 640;

        /// <summary>Where the first crossing leaves its creek (v, m).</summary>
        public const double FirstCrossing = 36;

        /// <summary>Crossings in every gap between two creeks, each starting half a sway after the last.</summary>
        public const int CrossingsPerGap = 4;

        /// <summary>
        /// A through creek is this wide at its narrowest and its widest (m): narrow, but never less than a cell of
        /// ice and its half (4 m and 1), so the cell under its middle always is ice. A crossing's creek is wider
        /// between its two ends (WidthOf): that is where riders line up for a ramp, and land.
        /// </summary>
        public const double MinWidth = 5, MaxWidth = 8, CrossingWidth = 9;

        /// <summary>How deep the beds lie under the ground around them (m), and the bank either side (m).</summary>
        public const double MinDepth = 1.5, MaxDepth = 1.65, Bank = 4;

        /// <summary>The creeks sink into the ground from OpenFrom to OpenTo and rise out of it from CloseFrom to CloseTo (v, m),
        /// above the row of signs of the next section.</summary>
        public const double OpenFrom = 16, OpenTo = 66, CloseFrom = 862, CloseTo = 926;

        /// <summary>There is ice in the creeks from here to here (v, m).</summary>
        public const double IceFrom = 44, IceTo = 904;

        // Along a crossing, in metres of v from its start. The ramp's own creek
        /// <summary>The dead end: the bed starts to rise here, and is level with the bank at the ramp's foot.</summary>
        public const double RiseFrom = 123, RampFoot = 150;

        /// <summary>The ramp's lip.</summary>
        public const double RampLip = 159.5;

        /// <summary>The belt of rocks the ramp throws the rider over.</summary>
        public const double RocksFrom = RampLip + 2, RocksTo = RampLip + 11.5;

        /// <summary>The rocks of a belt: rows of so many, across the line.</summary>
        public const int BeltRows = 2, BeltAcross = 4;

        /// <summary>The next creek's head: its bed sinks to its full depth by HeadTo.</summary>
        public const double HeadFrom = RampLip + 13, HeadTo = HeadFrom + 24;

        /// <summary>Nothing stands on the landing down to here, for LandingHalf either side.</summary>
        public const double LandingTo = RampLip + 62, LandingHalf = CrossingWidth * 0.5 + 4;

        /// <summary>A line of logs across the boulders: its two ends, and the clear snow it is reached and left by.</summary>
        public const double LogsFrom = 131.5, LogsTo = 236.5, LogsRunUp = 70, LogsRunOut = 298;

        public const int SaltCreek = 295;
        public const int SaltCrossing = 296;

        /// <summary>1 when the first crossings of a cycle lead to the right (+x), -1 when they lead to the left.</summary>
        public static int FirstWay(int seed, int cycle) => TerrainFeatures.U01(seed, cycle, 0, SaltCreek) < 0.5 ? 1 : -1;

        // Where the creeks stand across the slope in a cycle, before they sway
        private static double Origin(int seed, int cycle) => TerrainFeatures.U01(seed, cycle, 1, SaltCreek) * Pitch;

        // Everything the whole row of creeks shares at a v
        private static double Middle(int seed, int cycle, double v)
        {
            return Origin(seed, cycle) + FirstWay(seed, cycle) * Sway * Math.Sin(2 * Math.PI * (v - FirstCrossing) / Bend);
        }

        private static double Own(int seed, int cycle, int creek, double v)
        {
            double phase = TerrainFeatures.U01(seed, creek, cycle * 4 + 2, SaltCreek);
            return Wander * Math.Sin(2 * Math.PI * (v / WanderLength + phase));
        }

        /// <summary>World x of the middle of a through creek at v.</summary>
        public static double CreekX(int seed, int cycle, int creek, double v)
        {
            return Middle(seed, cycle, v) + creek * Pitch + Own(seed, cycle, creek, v);
        }

        /// <summary>The through creek nearest to x at v.</summary>
        public static int NearestCreek(int seed, int cycle, double x, double v)
        {
            return (int)Math.Round((x - Middle(seed, cycle, v)) / Pitch);
        }

        /// <summary>How wide a through creek's ice is at v (m), MinWidth to MaxWidth.</summary>
        public static double CreekWidth(int seed, int cycle, int creek, double v)
        {
            double phase = TerrainFeatures.U01(seed, creek, cycle * 4 + 3, SaltCreek);
            return (MinWidth + MaxWidth) * 0.5 + (MaxWidth - MinWidth) * 0.5 * Math.Sin(2 * Math.PI * (v / 410 + phase));
        }

        /// <summary>How deep a through creek's bed lies (m), before the ends of the section. Its crossings lie as deep.</summary>
        public static double CreekDepth(int seed, int cycle, int creek)
        {
            return MinDepth + (MaxDepth - MinDepth) * TerrainFeatures.U01(seed, creek, ~cycle, SaltCreek);
        }

        /// <summary>
        /// The side of a through creek that is the outside of its bend at v: 1 for the right (+x), -1 for
        /// the left. There a rider who does not turn is carried up the bank.
        /// </summary>
        public static int OutsideOf(int seed, int cycle, double v)
        {
            return Math.Sin(2 * Math.PI * (v - FirstCrossing) / Bend) * FirstWay(seed, cycle) >= 0 ? 1 : -1;
        }

        /// <summary>
        /// The crossing in one of the places of the gap between creek gap and creek gap + 1. Every
        /// gap has two ramps, one line of logs and one place left to the boulders, in an order of its own.
        /// </summary>
        public static BoulderCrossing Crossing(int seed, int cycle, int gap, int place)
        {
            uint dice = TerrainFeatures.Hash(seed, gap, cycle, SaltCrossing);
            int logs = (int)(dice % CrossingsPerGap), none = (int)(logs + 1 + (dice / CrossingsPerGap) % (CrossingsPerGap - 1)) % CrossingsPerGap;
            int way = (place & 1) == 0 ? FirstWay(seed, cycle) : -FirstWay(seed, cycle);
            return new BoulderCrossing
            {
                Kind = place == logs ? BoulderCrossingKind.Logs : (place == none ? BoulderCrossingKind.None : BoulderCrossingKind.Ramp),
                Gap = gap, Place = place, Way = way,
                From = way > 0 ? gap : gap + 1, To = way > 0 ? gap + 1 : gap,
                Start = FirstCrossing + place * Bend * 0.5
            };
        }

        /// <summary>World x of a crossing's line at v: straight, from one creek's middle to the other's.</summary>
        public static double CrossingX(int seed, int cycle, in BoulderCrossing c, double v)
        {
            double t = (v - c.Start) / Bend;
            double from = Own(seed, cycle, c.From, v), to = Own(seed, cycle, c.To, v);
            return Origin(seed, cycle) + c.From * Pitch + c.Way * Pitch * t + from + (to - from) * t;
        }

        /// <summary>
        /// How wide a ramp crossing's creek is at v (m): as wide as the creek it leaves where it leaves it and as the
        /// creek it joins where it joins it, CrossingWidth between, so no bank steps where they part and meet.
        /// </summary>
        public static double WidthOf(int seed, int cycle, in BoulderCrossing c, double v)
        {
            double u = v - c.Start;
            const double ease = 36;
            if (u < ease) return CreekWidth(seed, cycle, c.From, v) + (CrossingWidth - CreekWidth(seed, cycle, c.From, v)) * TerrainFeatures.Smooth(0, ease, u);
            if (u <= Bend - ease) return CrossingWidth;
            return CrossingWidth + (CreekWidth(seed, cycle, c.To, v) - CrossingWidth) * TerrainFeatures.Smooth(Bend - ease, Bend, u);
        }

        /// <summary>How much of its depth a ramp crossing's creek has u metres along it: none at the ramp or before the next creek's head.</summary>
        public static double CrossingBed(double u)
        {
            if (u < 0 || u > Bend) return 0;
            return u < RampLip ? 1 - TerrainFeatures.Smooth(RiseFrom, RampFoot, u) : TerrainFeatures.Smooth(HeadFrom, HeadTo, u);
        }

        /// <summary>How deep the creeks' beds and banks lie under the plain slope at (x, v), metres: 0 away from them.</summary>
        public static double Depth(int seed, int cycle, double x, double v)
        {
            if (v <= OpenFrom || v >= CloseTo) return 0;
            double open = TerrainFeatures.Smooth(OpenFrom, OpenTo, v) * (1 - TerrainFeatures.Smooth(CloseFrom, CloseTo, v));

            int near = NearestCreek(seed, cycle, x, v);
            double depth = 0, reach = Math.Max(MaxWidth, CrossingWidth) * 0.5 + Bank;
            double d = Math.Abs(x - CreekX(seed, cycle, near, v));
            if (d < reach)
            {
                depth = CreekDepth(seed, cycle, near) * Profile(d, CreekWidth(seed, cycle, near, v));
            }

            for (int gap = near - 1; gap <= near; gap++)
            {
                FirstAndLastPlace(v, out int first, out int last);
                for (int place = first; place <= last; place++)
                {
                    BoulderCrossing c = Crossing(seed, cycle, gap, place);
                    if (c.Kind != BoulderCrossingKind.Ramp) continue;
                    d = Math.Abs(x - CrossingX(seed, cycle, in c, v));
                    if (d >= reach) continue;
                    double bed = CrossingBed(v - c.Start);
                    if (bed <= 0) continue;

                    // As deep as the creek it leaves, and by its end as deep as the one it joins
                    double from = CreekDepth(seed, cycle, c.From), to = CreekDepth(seed, cycle, c.To);
                    depth = Math.Max(depth, (from + (to - from) * (v - c.Start) / Bend) * bed * Profile(d, WidthOf(seed, cycle, in c, v)));
                }
            }
            return depth * open;
        }

        // The bed, level across the ice, and the bank up from it: 1 in the bed, 0 past the bank
        private static double Profile(double d, double width)
        {
            return 1 - TerrainFeatures.Smooth(width * 0.5, width * 0.5 + Bank, d);
        }

        /// <summary>The places in a gap whose crossings reach v: at most two, or none (last before first).</summary>
        public static void FirstAndLastPlace(double v, out int first, out int last)
        {
            const double half = Bend * 0.5;
            int k = (int)Math.Floor((v - FirstCrossing) / half);
            first = Math.Max(0, k - 1);
            last = Math.Min(CrossingsPerGap - 1, k);
        }

        /// <summary>True when (x, v) lies in a creek's bed: ice when it is the middle of a cell.</summary>
        public static bool InBed(int seed, int cycle, double x, double v)
        {
            if (v < IceFrom || v >= IceTo) return false;

            int near = NearestCreek(seed, cycle, x, v);
            if (Within(x - CreekX(seed, cycle, near, v), CreekWidth(seed, cycle, near, v))) return true;

            FirstAndLastPlace(v, out int first, out int last);
            for (int gap = near - 1; gap <= near; gap++)
            {
                for (int place = first; place <= last; place++)
                {
                    BoulderCrossing c = Crossing(seed, cycle, gap, place);
                    if (c.Kind != BoulderCrossingKind.Ramp) continue;
                    double u = v - c.Start;
                    if (u > RampFoot + 2 && u < HeadFrom) continue;
                    if (Within(x - CrossingX(seed, cycle, in c, v), WidthOf(seed, cycle, in c, v))) return true;
                }
            }
            return false;
        }

        /// <summary>How far (x, v) is outside the edge of the nearest through creek's bed (m): negative in it.</summary>
        public static double BesideCreek(int seed, int cycle, double x, double v)
        {
            int near = NearestCreek(seed, cycle, x, v);
            return Math.Abs(x - CreekX(seed, cycle, near, v)) - 0.5 * CreekWidth(seed, cycle, near, v);
        }

        /// <summary>
        /// How far (x, v) is outside the nearest bed's edge (m, about): negative inside a bed. The ice comes in whole
        /// cells (BoulderFieldLayout.IceAt), but it is drawn up to this line.
        /// </summary>
        public static double EdgeAt(int seed, int cycle, double x, double v)
        {
            double ends = Math.Max(IceFrom - v, v - IceTo);
            int near = NearestCreek(seed, cycle, x, v);
            double edge = BesideCreek(seed, cycle, x, v);

            FirstAndLastPlace(v, out int first, out int last);
            for (int gap = near - 1; gap <= near; gap++)
            {
                for (int place = first; place <= last; place++)
                {
                    BoulderCrossing c = Crossing(seed, cycle, gap, place);
                    if (c.Kind != BoulderCrossingKind.Ramp) continue;
                    double u = v - c.Start;
                    double beside = Math.Abs(x - CrossingX(seed, cycle, in c, v)) - 0.5 * WidthOf(seed, cycle, in c, v);
                    edge = Math.Min(edge, Math.Max(beside, Math.Min(u - (RampFoot + 2), HeadFrom - u)));
                }
            }
            return Math.Max(edge, ends);
        }

        private static bool Within(double d, double width) => d >= -0.5 * width && d < 0.5 * width;
    }
}
