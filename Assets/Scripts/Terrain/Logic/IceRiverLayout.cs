using System;

namespace Shredsquatch.Terrain
{
    /// <summary>Which way down the ice river a place is on.</summary>
    public enum RiverLevel
    {
        /// <summary>Neither over the ice nor under it: on the banks, on the ramp in, below the river's foot, or off the section.</summary>
        None = 0,
        /// <summary>In the tunnel under the ice, or under one of its holes.</summary>
        Under = 1,
        /// <summary>On top of the ice, or in the air over it or over a hole.</summary>
        Top = 2
    }

    /// <summary>A place in the ice river's own measure: across from the middle of the lane's river, and down from the section's first metre.</summary>
    public struct RiverPlace
    {
        /// <summary>The high-country cycle, and the lane across the slope (its river's mouth is at x = Lane * IceRiverLayout.LanePitch).</summary>
        public int Cycle, Lane;

        /// <summary>Metres across from the river's middle at V, and metres into the section.</summary>
        public float U, V;

        /// <summary>The course x of the river's middle at V: x = CentreX + U.</summary>
        public float CentreX;
    }

    /// <summary>
    /// The ice river (CourseSection.IceRiver): the river that the boulder field's creeks run into and that feeds the
    /// frozen lake. Its water has sunk away from under the ice, so there are two ways down it. The ice is ridden
    /// on top, as wide as a street and level with the banks; under it lies the empty bed, a tunnel for a kilometre
    /// and three quarters with room to dodge in. One river to every lane of the slope, on the lanes of the lake and the lodge below.
    ///
    /// The bed and the valley are the height field itself (BedOffset, through CourseMap.SectionHeight): whoever is
    /// in the tunnel is on the mountain's own snow, and every system that asks for the ground gets the tunnel's
    /// floor. The ice is a deck built over it (OnSheet, TryTop, TryCeiling), which a system that means whoever
    /// rides on top has to ask for.
    ///
    /// Everything is written in lane coordinates: u across from the river's middle and v into the section. The
    /// middle sways, but only by whole cells of the snow's 4 m grid from one row of vertices to the next, so that the bed's
    /// walls stay one cell thick. Heights are over the section's plain slope, which is also the top of the ice: 0 on the ice and on the banks beside it, -Depth on the bed.
    ///
    /// Pure in the seed, the settings and the place; asks nobody but CourseMap's table, so any layout may ask
    /// it. The other file (IceRiverLayout.Plan.cs) has the holes, the logs and what the rest of the mountain asks.
    /// Salts 660-667 are this layout's, 668-679 for what is built on it. Engine-free.
    /// </summary>
    public static partial class IceRiverLayout
    {
        /// <summary>The snow's grid (m).</summary>
        public const int Cell = 4;

        /// <summary>One river to every lane this wide (m): the frozen lake's and the lodge's lanes.</summary>
        public const double LanePitch = CourseMap.LodgeLanePitch;

        // ---- The valley ----

        /// <summary>
        /// The ground falls toward the river from this far out (m) by this much (m), most steeply beside the river: a rider who lets the
        /// board run comes to it. Beyond that the land between two rivers is level across.
        /// </summary>
        public const double ValleyHalf = 200, ValleyRise = 10;

        /// <summary>The valley deepens over the section's first metres, and has run out by this far into it (m).</summary>
        public const double ValleyFull = 240, ValleyLast = 2056, ValleyGone = 2300;

        // ---- The bed ----

        /// <summary>From the top of the ice down to the bed (m).</summary>
        public const double Depth = 12;

        /// <summary>The bed is level across this far either side of the middle, and level with the banks from here on: a wall of one cell between them.</summary>
        public const int BedHalf = 28, BankHalf = 32;

        /// <summary>The same at the head, down to MouthTo metres into the section: a little narrower, so that the ice's front corners rest on two cells of snow and riders beside the ramp come level on to it.</summary>
        public const int MouthBedHalf = 24, MouthBankHalf = 28;
        public const double MouthTo = 240;

        /// <summary>The ramp into the tunnel begins and has reached the bed (m into the section).</summary>
        public const double RampFrom = 60, RampTo = 220;

        /// <summary>The bed begins to climb back out from under the ice, and is level with the banks again (m into the section).</summary>
        public const double RiseFrom = 1990, RiseTo = 2170;

        /// <summary>
        /// Where the bed is less than GentleDepth below the banks its sides are slopes this steep, to ride down and out of, not a
        /// step that is neither slope nor wall; from SheerDepth on they are sheer.
        /// </summary>
        public const double SideSlope = 0.55, GentleDepth = 7, SheerDepth = 9.6;

        // ---- The ice ----

        /// <summary>
        /// The ice reaches this far either side of the middle and is this thick (m): a cell on to the banks, whose snow lies over its
        /// edges even where the river moves over by a cell from one row to the next.
        /// </summary>
        public const float SheetHalf = 36f, SheetThick = 1f;

        /// <summary>The ice begins here, straight across, and ends about here, broken off cell by cell (SheetEnd) (m into the section).</summary>
        public const float SheetFrom = 192f, SheetTo = 2000f;

        /// <summary>The snow gauntlet's stretch on top of the ice (m into the section): the river runs straight there, and has no holes.</summary>
        public const float GauntletFrom = 1180f, GauntletTo = 1500f;

        // ---- The middle line ----

        /// <summary>The river's middle swings this far either side of the lane's (m) over waves this long (m).</summary>
        public const double Sway = 20, SwayWave = 800;

        // It stands on the lane's middle at the head and the foot, and swings fully between these; and it stands still from StillFrom to StillTo
        private const double SwayFrom = 300, SwayFull = 600, SwayLast = 1640, SwayGone = 1960;
        private const double StillFrom = 1150, StillTo = 1530, StillEase = 50;

        public const int SaltIceRiverSway = 660;

        #region Where

        /// <summary>Is the ice river there at all with these settings?</summary>
        public static bool On(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        /// <summary>True when an ice river, of any cycle, lies between minZ and maxZ: the first thing to ask for a chunk.</summary>
        public static bool Reaches(double minZ, double maxZ) => CourseMap.Reaches(CourseSection.IceRiver, minZ, maxZ);

        /// <summary>The course z where a cycle's ice river section begins (v = 0).</summary>
        public static double Start(int cycle) => CourseMap.SectionStart(CourseSection.IceRiver, cycle);

        /// <summary>Which cycle's ice river z is in, and v metres into it. False outside the section.</summary>
        public static bool TryGetPlace(double z, out int cycle, out double v)
        {
            cycle = 0;
            v = 0;
            if (!(z >= CourseMap.HighCountryZ + CourseMap.IceRiverOffset) || !(z < 1e8)) return false;
            cycle = CourseMap.CycleOf(z);
            v = z - Start(cycle);
            return v >= 0 && v < CourseMap.IceRiverLength;
        }

        /// <summary>The lane a course x is in. The line between two belongs to the one on its right, as CourseMap.LodgeLane has it.</summary>
        public static int LaneOf(double x) => (int)Math.Floor(x / LanePitch + 0.5);

        /// <summary>Where a course place is in the river's own measure. False outside the section, or with the course's sections off.</summary>
        public static bool TryAt(int seed, TerrainFeatureSettings s, float x, double z, out RiverPlace p)
        {
            p = default;
            if (!On(s) || !(Math.Abs(x) < 1e7f) || !TryGetPlace(z, out int cycle, out double v)) return false;
            p.Cycle = cycle;
            p.Lane = LaneOf(x);
            p.V = (float)v;
            p.CentreX = CentreX(seed, cycle, p.Lane, p.V);
            p.U = x - p.CentreX;
            return true;
        }

        /// <summary>
        /// The course x of a river's middle, v metres into the section: on the snow's grid at every row of its vertices, and
        /// straight from each row to the next.
        /// </summary>
        public static float CentreX(int seed, int cycle, int lane, float v)
        {
            double row = Math.Floor(v / (double)Cell) * Cell, part = (v - row) / Cell;
            double here = CentreAt(seed, cycle, lane, row, out _);
            return (float)(part > 0 ? here + (CentreAt(seed, cycle, lane, row + Cell, out _) - here) * part : here);
        }

        // The middle at one row of vertices: the lane's own, moved by whole cells. off: how far it would lie from that if it swung freely (at most half a cell)
        private static double CentreAt(int seed, int cycle, int lane, double v, out double off)
        {
            off = 0;
            double middle = lane * LanePitch;
            double share = TerrainFeatures.Smooth(SwayFrom, SwayFull, v) * (1 - TerrainFeatures.Smooth(SwayLast, SwayGone, v));
            if (share <= 0) return middle;
            double sway = Sway * share * Math.Sin(2 * Math.PI * (AlongSway(v) / SwayWave + TerrainFeatures.U01(seed, lane, cycle, SaltIceRiverSway)));
            double whole = Math.Floor(sway / Cell + 0.5) * Cell;
            off = sway - whole;
            return middle + whole;
        }

        // How far along its wave the middle line is: v itself, but that it slows to a halt for the gauntlet and starts again after it
        private static double AlongSway(double v)
        {
            if (v <= StillFrom - StillEase) return v;
            double still = StillFrom - StillEase * 0.5;
            if (v < StillFrom)
            {
                double left = StillFrom - v;
                return still - left * left / (2 * StillEase);
            }
            if (v <= StillTo) return still;
            double past = v - StillTo;
            return past < StillEase ? still + past * past / (2 * StillEase) : still + past - StillEase * 0.5;
        }

        #endregion

        #region The ground

        /// <summary>
        /// What the section adds to the plain slope at course x, v metres into it (m): the valley's sides over 0, the bed
        /// under it. Worked out on the rows of the snow's vertices and straight between two of them, as the snow is drawn.
        /// 0 at both ends of the section.
        /// </summary>
        public static double BedOffset(int seed, int cycle, double x, double v)
        {
            if (v <= 0 || v >= ValleyGone) return 0;
            int lane = LaneOf(x);
            double row = Math.Floor(v / Cell) * Cell, part = (v - row) / Cell;
            double here = Shape(x - CentreAt(seed, cycle, lane, row, out double off), row, off);
            if (part <= 0) return here;
            return here + (Shape(x - CentreAt(seed, cycle, lane, row + Cell, out off), row + Cell, off) - here) * part;
        }

        /// <summary>
        /// BedOffset in lane coordinates, for a row of vertices (v a whole number of cells): the cross-section of the valley and the bed
        /// there. The valley's sides follow the river's swing itself, off metres from its stepped middle, or every step would lie across them as a fold.
        /// </summary>
        public static double Shape(double u, double v, double off = 0)
        {
            double across = Math.Abs(u), aside = Math.Abs(u - off), valley = ValleyShare(v);
            double height = valley > 0 && aside > BankHalf ? valley * ValleySide(aside) : 0;
            double depth = DepthAt(v);
            if (depth <= 0) return height;
            Sides(v, depth, out double foot, out double bank);
            if (across >= bank) return height;
            return height - (across <= foot ? depth : depth * (bank - across) / (bank - foot));
        }

        /// <summary>How far the bed lies under the banks and the top of the ice at v (m): 0 above the ramp and below the river's foot, Depth in the tunnel.</summary>
        public static double DepthAt(double v)
        {
            return Depth * TerrainFeatures.Smooth(RampFrom, RampTo, v) * (1 - TerrainFeatures.Smooth(RiseFrom, RiseTo, v));
        }

        /// <summary>
        /// How far from the middle the bed's level floor ends (foot) and its bank is reached (bank) at v (m). One cell apart
        /// where the sides are sheer. Both 0 where there is no bed.
        /// </summary>
        public static void Sides(double v, out double foot, out double bank)
        {
            double depth = DepthAt(v);
            foot = bank = 0;
            if (depth > 0) Sides(v, depth, out foot, out bank);
        }

        private static void Sides(double v, double depth, out double foot, out double bank)
        {
            bank = v < MouthTo ? MouthBankHalf : BankHalf;
            double wide = Math.Min(depth, GentleDepth) / SideSlope;
            if (depth > GentleDepth) wide += (Cell - wide) * Math.Min(1, (depth - GentleDepth) / (SheerDepth - GentleDepth));
            foot = bank - wide;
        }

        // How much of the valley there is at v
        private static double ValleyShare(double v)
        {
            return TerrainFeatures.Smooth(0, ValleyFull, v) * (1 - TerrainFeatures.Smooth(ValleyLast, ValleyGone, v));
        }

        // The valley's side so far from the middle: three times as steep beside the river as where it ends
        private static double ValleySide(double across)
        {
            double t = Math.Min(1, (across - BankHalf) / (ValleyHalf - BankHalf));
            return ValleyRise * t * (1.5 - 0.5 * t);
        }

        #endregion

        #region The ice

        /// <summary>
        /// True where a river has solid ice overhead or underfoot: inside its edges, above its broken end and not in a hole. In
        /// lane coordinates. Over the banks' edges the ice lies in the snow: there TryTop is false.
        /// </summary>
        public static bool OnSheet(int seed, int cycle, int lane, float u, float v)
        {
            return Spans(seed, cycle, lane, u, v) && HoleAt(seed, cycle, lane, u, v) < 0;
        }

        // Within the ice's outer edge, holes and all
        private static bool Spans(int seed, int cycle, int lane, float u, float v)
        {
            return Math.Abs(u) <= SheetHalf && v >= SheetFrom && v < SheetEnd(seed, cycle, lane, u);
        }

        /// <summary>
        /// How far down the ice goes at u (m into the section): SheetTo give or take, whole cells of the snow's grid, broken off
        /// differently in every block BreakWide metres across.
        /// </summary>
        public static float SheetEnd(int seed, int cycle, int lane, float u)
        {
            int block = (int)Math.Floor(u / BreakWide);
            int cells = (int)(TerrainFeatures.U01(seed, lane * 16 + block + 8, cycle, SaltIceRiverBreak) * (BreakCells + 1));
            return SheetTo - cells * Cell;
        }

        /// <summary>The blocks the ice's lower end is broken into: this wide (m), and up to so many cells shorter than SheetTo.</summary>
        public const int BreakWide = 8, BreakCells = 4;

        public const int SaltIceRiverBreak = 661;

        /// <summary>
        /// How far the top of the ice is over the height field at a course place (m): Depth over the bed. False off
        /// the ice, over a hole, and where the bank's snow lies over the ice's edge: there the snow is what is ridden on.
        /// </summary>
        public static bool TryTop(int seed, TerrainFeatureSettings s, float x, double z, out float rise)
        {
            rise = 0f;
            if (!TryAt(seed, s, x, z, out RiverPlace p) || !OnSheet(seed, p.Cycle, p.Lane, p.U, p.V)) return false;
            rise = (float)-BedOffset(seed, p.Cycle, x, p.V);
            if (rise > LeastRise) return true;
            rise = 0f;
            return false;
        }

        // Ice no further out of the snow than this counts as snow (m)
        private const float LeastRise = 0.02f;

        /// <summary>How far the underside of the ice is over the height field at a course place (m): the room there is to ride in. False where TryTop is, and where the ice lies on the snow.</summary>
        public static bool TryCeiling(int seed, TerrainFeatureSettings s, float x, double z, out float rise)
        {
            if (!TryTop(seed, s, x, z, out rise)) return false;
            rise -= SheetThick;
            if (rise > 0f) return true;
            rise = 0f;
            return false;
        }

        /// <summary>
        /// Which way down somebody is on whose feet are at height y over course (x, z), where the height field is at groundY (the same measure as y).
        /// Judged by the height of the ice there, holes counted as ice: whoever comes down through a hole is
        /// Under once they are below its underside, and on a log Top once they are above that.
        /// </summary>
        public static RiverLevel LevelAt(int seed, TerrainFeatureSettings s, float x, float y, double z, float groundY)
        {
            if (!TryAt(seed, s, x, z, out RiverPlace p) || !Spans(seed, p.Cycle, p.Lane, p.U, p.V)) return RiverLevel.None;
            float rise = (float)-BedOffset(seed, p.Cycle, x, p.V);
            if (rise <= LeastRise) return RiverLevel.None;
            return y - groundY > rise - SheetThick ? RiverLevel.Top : RiverLevel.Under;
        }

        #endregion
    }
}
