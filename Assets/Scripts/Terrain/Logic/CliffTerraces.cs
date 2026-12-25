using System;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The shape of the cliff section (CourseSection.Cliffs): four lips across the whole mountain, one below
    /// the other, with a landing and a new approach under each. All of it is worked out by column of the
    /// snow's 4 m grid, so every edge falls from one row of vertices to the next: at least MinWall
    /// in a single cell, which is a wall (a rock face is hung on it), or MaxStep at the most, which is
    /// snow. Nothing in between, so nothing looks like a rounded hill.
    ///
    /// A lip stands 15 to 25 m over its foot, and every foot lies FootBelow under the plane of
    /// CourseMap.Drop, however the lip jogs. The landing falls gently, then the approach steepens to
    /// whatever grade reaches the next lip. The ways down (CliffWay) are cut into it: jump lanes,
    /// where the lip is straight, set back and clear of rock, and channels, where the snow sinks to a small
    /// step and runs out between rock walls. Under the last lip the snow is cut down here and there to the landing
    /// hill of a ski jump (SkiJumpLayout).
    ///
    /// Heights here are metres over the plane of Drop at the section's start; v is metres into the section.
    /// Pure functions of the seed, the cycle and the place. Engine-free.
    /// </summary>
    public static class CliffTerraces
    {
        public const double Cell = 4;

        public const int Rows = 4;
        public const double FirstRow = 200;
        public const double RowSpacing = 240;

        /// <summary>A lip strays from its row by this many cells at most, and by MaxJog from one column to the next.</summary>
        public const int MaxShift = 3;
        public const int MaxJog = 3;

        /// <summary>The height of a lip over the snow at its foot (m).</summary>
        public const double LowestLip = 15;
        public const double HighestLip = 25;

        /// <summary>The snow at the foot of every lip lies this far under the plane of Drop (m).</summary>
        public const double FootBelow = 10;

        /// <summary>The landing falls at this grade for this far, whatever the course's own grade.</summary>
        public const double LandingGrade = 0.25;
        public const double LandingLength = 110;

        /// <summary>The most the snow may step from one vertex to the next (m) where it is not a wall, and the least where it is.</summary>
        public const double MaxStep = 2.5;
        public const double MinWall = 7;

        // ---- The ways down --------------------------------------------------------------------

        /// <summary>A way down stands about every WayPitch metres along a lip, a jump lane and a channel by turns.</summary>
        public const double WayPitch = 60;

        /// <summary>Two neighbouring ways are never further apart than this (m).</summary>
        public const double WayMost = 80;

        /// <summary>The next lip's ways stand this far to one side of this one's: a jump lane under neither.</summary>
        public const double RowTurn = 30;

        /// <summary>A lane is this wide at the lip, 60 m out and from 110 m out (m).</summary>
        public const double LaneAtLip = 24;
        public const double LaneAt60 = 32;
        public const double LaneAt110 = 40;

        /// <summary>A jump lane's columns either side of its middle one; the rock beside it stands LaneFlank columns wide.</summary>
        public const int LaneColumns = 3;
        public const int LaneFlank = 2;

        /// <summary>The step into a channel (m), how far its snow has sunk before it, and how many columns of bank slope down to it.</summary>
        public const double ChannelDropMin = 7;
        public const double ChannelDropMax = 9;
        public const double ChannelSink = 4.5;
        public const int ChannelBank = 4;

        // Landing: a jogged lip's foot runs into the terrace over this far; approach: it steepens over this far
        private const double FootEase = 28;
        private const double ApproachEase = 16;
        // The channel's floor falls this much faster than the ground beside it, over ChannelMin to ChannelMax
        private const double ChannelExtra = 0.075;
        private const double ChannelMin = 32;
        private const double ChannelMax = 64;

        /// <summary>The furthest above the cliff's edge a channel's head may be (m).</summary>
        public const double MostChannel = ChannelMax;

        // The rock's blocks and layers (m): a chunk's budget is one lip from side to side
        private const float Block = 6, BlockBand = 9f, LightBand = 17f;

        public const int SaltShift = 320;
        public const int SaltJog = 321;
        public const int SaltHeight = 322;
        public const int SaltWayPlace = 323;
        public const int SaltRowTurn = 324;
        public const int SaltChannel = 325;
        public const int SaltCrest = 326;

        /// <summary>v of a row's nominal lip.</summary>
        public static double RowV(int row) => FirstRow + row * RowSpacing;

        /// <summary>How wide a landing lane is, out metres below the lip (or above it: LaneAtLip).</summary>
        public static double LaneWidth(double outBy)
        {
            if (outBy <= 0) return LaneAtLip;
            if (outBy < 60) return LaneAtLip + (LaneAt60 - LaneAtLip) * outBy / 60;
            if (outBy < LandingLength) return LaneAt60 + (LaneAt110 - LaneAt60) * (outBy - 60) / (LandingLength - 60);
            return LaneAt110;
        }

        // ---- One column of one lip --------------------------------------------------------------

        /// <summary>What one grid column (x = 4 * column) does at one lip.</summary>
        public struct LipColumn
        {
            /// <summary>v of the last row at full height; in a channel, where its own step is.</summary>
            public double Lip;

            /// <summary>v of the last row above the foot of the cliff (Lip, except in a channel, whose floor runs on to here).</summary>
            public double Edge;

            /// <summary>The terrace's height over the foot at the lip (m), a channel's sinking and step not taken off.</summary>
            public double Height;

            /// <summary>How far the snow has sunk by the lip (m): toward and in a channel.</summary>
            public double Sink;

            /// <summary>v by which it has sunk all the way: the head of the channel.</summary>
            public double SunkAt;

            /// <summary>The step down at Lip (m): in a channel, on top of what the slope itself falls there.</summary>
            public double Step;

            /// <summary>Which way down this column is part of: +1 its clear width, -1 the rock or the bank beside it, 0 none.</summary>
            public int Part;

            /// <summary>The way it is part of (Part not 0).</summary>
            public CliffWay Way;

            /// <summary>In a channel's floor.</summary>
            public bool Channel => Part > 0 && Way.Kind == CliffWayKind.Channel;
        }

        // Metres of cross-slope offset of a row's ways: a random walk of RowTurn a row, on the grid
        private static double RowOffset(int seed, int cycle, int row)
        {
            double at = Math.Floor(TerrainFeatures.U01(seed, cycle, -1, SaltRowTurn) * 30) * Cell;
            for (int r = 1; r <= row; r++)
            {
                // 28 or 32 m, either way
                double turn = RowTurn + (TerrainFeatures.U01(seed, cycle, 16 + r, SaltRowTurn) < 0.5 ? -2 : 2);
                at += TerrainFeatures.U01(seed, cycle, r, SaltRowTurn) < 0.5 ? -turn : turn;
            }
            return at;
        }

        private static int RowKey(int cycle, int row) => unchecked(cycle * 16 + row);

        /// <summary>The way down number index of a lip (0 to Rows - 1): even ones are channels, odd ones jump lanes.</summary>
        public static CliffWay Way(int seed, int cycle, int row, int index)
        {
            int key = RowKey(cycle, row);
            var way = new CliffWay
            {
                Kind = (index & 1) == 0 ? CliffWayKind.Channel : CliffWayKind.Jump,
                Cycle = cycle,
                Row = row,
                Index = index
            };

            double place = index * WayPitch + RowOffset(seed, cycle, row);
            int middle = (int)Math.Round(place / Cell) + (int)Math.Floor(TerrainFeatures.U01(seed, index, key, SaltWayPlace) * 3) - 1;
            double wander = Wander(seed, key, middle);
            if (way.Kind == CliffWayKind.Jump)
            {
                way.First = middle - LaneColumns;
                way.Last = middle + LaneColumns;
                int shift = Clamp((int)Math.Round(wander) - 1, -MaxShift, MaxShift - 2);
                way.Lip = way.Edge = RowV(row) + shift * Cell;
                way.Height = way.Step = LipHeight(seed, cycle, row, middle);
                return way;
            }

            way.First = middle - 3;
            way.Last = middle + (TerrainFeatures.U01(seed, index, unchecked(key + (1 << 20)), SaltWayPlace) < 0.5 ? 2 : 3);
            way.Edge = RowV(row) + Clamp((int)Math.Round(wander), -MaxShift, MaxShift) * Cell;
            way.Height = Math.Min(Math.Max(OwnHeight(seed, key, middle), 16), 18);
            way.Step = ChannelDropMin + (ChannelDropMax - ChannelDropMin) * TerrainFeatures.U01(seed, index, key, SaltChannel);
            double left = way.Height - ChannelSink - way.Step;
            double run = Math.Min(Math.Max(left / ChannelExtra, ChannelMin), ChannelMax);
            way.Lip = way.Edge - Math.Round(run / Cell) * Cell;
            return way;
        }

        /// <summary>The number of the last way down of a lip whose middle is at or before a course x.</summary>
        public static int WayBefore(int seed, int cycle, int row, double x)
        {
            int index = (int)Math.Floor((x - RowOffset(seed, cycle, row)) / WayPitch) + 1;
            while (Way(seed, cycle, row, index).X > x) index--;
            return index;
        }

        /// <summary>The way down a column belongs to, or stands nearest: a channel keeps its banks, a lane the rock beside it.</summary>
        public static CliffWay NearestWay(int seed, int cycle, int row, int column)
        {
            int index = (int)Math.Round((column * Cell - RowOffset(seed, cycle, row)) / WayPitch);
            CliffWay best = default;
            int nearest = int.MaxValue;
            for (int i = index - 1; i <= index + 1; i++)
            {
                CliffWay way = Way(seed, cycle, row, i);
                int away = way.Beside(column) - (way.Kind == CliffWayKind.Channel ? ChannelBank + 1 : LaneFlank);
                if (away >= nearest) continue;
                nearest = away;
                best = way;
            }
            return best;
        }

        // The lip's slow wander, in cells either way
        private static double Wander(int seed, int key, int column)
        {
            return (TerrainFeatures.ValueNoise(seed, column * Cell / 110 + 0.5, key * 7.0, SaltShift) - 0.5) * 3.4;
        }

        // Mostly 15 to 20 m, here and there up to 25, before the channels
        private static double OwnHeight(int seed, int key, int column)
        {
            double n = TerrainFeatures.ValueNoise(seed, column * Cell / 160 + 0.25, key * 7.0, SaltHeight);
            return LowestLip + (HighestLip - LowestLip) * Math.Pow(n, 1.6);
        }

        // The gullies are cut where the cliff is low: level across a channel, and rising away from it
        private static double LipHeight(int seed, int cycle, int row, int column)
        {
            double height = OwnHeight(seed, RowKey(cycle, row), column);
            int index = 2 * (int)Math.Round((column * Cell - RowOffset(seed, cycle, row)) / (2 * WayPitch));
            for (int i = index - 2; i <= index + 2; i += 2)
            {
                CliffWay channel = Way(seed, cycle, row, i);
                int beside = channel.Beside(column);
                height = Math.Max(Math.Min(height, channel.Height + 0.7 * beside), channel.Height - 0.3 * beside);
            }
            return height;
        }

        // The lip's shift in cells before neighbours are held to MaxJog
        private static int RawShift(int seed, int key, int column, in CliffWay way)
        {
            int beside = way.Beside(column);
            if (way.Kind == CliffWayKind.Channel)
            {
                if (beside <= 1) return Cells(way.Edge, way.Row);
            }
            else
            {
                if (beside == 0) return Cells(way.Lip, way.Row);
                if (beside <= LaneFlank) return Cells(way.Lip, way.Row) + 2;     // the rock stands out past the lane, so it is a notch
            }

            // Great blocks four columns wide, some a cell or two out of line, and here and there a cleft or a rib in one
            double roll = TerrainFeatures.U01(seed, (int)Math.Floor(column / 4.0), key, SaltJog);
            int jog = roll < 0.22 ? -2 : roll < 0.4 ? -1 : roll < 0.6 ? 0 : roll < 0.78 ? 1 : 2;
            double split = TerrainFeatures.U01(seed, (int)Math.Floor(column / 2.0), unchecked(key + (1 << 20)), SaltJog);
            if (split < 0.12) jog += jog > 0 ? -2 : 2;
            int shift = Clamp((int)Math.Round(Wander(seed, key, column)) + jog, -MaxShift, MaxShift);

            // The banks of a channel lean toward it already: no more than a cell out of line with it
            int mouth = Cells(way.Edge, way.Row);
            return way.Kind == CliffWayKind.Channel && beside <= ChannelBank ? Clamp(shift, mouth - 1, mouth + 1) : shift;
        }

        private static int Cells(double v, int row) => (int)Math.Round((v - RowV(row)) / Cell);

        /// <summary>One column of one lip, worked out afresh.</summary>
        public static LipColumn ColumnAt(int seed, int cycle, int row, int column)
        {
            int key = RowKey(cycle, row);
            CliffWay way = NearestWay(seed, cycle, row, column);
            int beside = way.Beside(column);
            var at = new LipColumn { Way = way };

            int shift = RawShift(seed, key, column, in way);
            bool set = way.Kind == CliffWayKind.Channel ? beside <= 1 : beside == 0;
            if (!set)
            {
                // No jog of more than MaxJog cells from any neighbour
                for (int k = -2; k <= 2; k++)
                {
                    if (k == 0) continue;
                    CliffWay other = NearestWay(seed, cycle, row, column + k);
                    int near = RawShift(seed, key, column + k, in other);
                    shift = Clamp(shift, near - MaxJog * Math.Abs(k), near + MaxJog * Math.Abs(k));
                }
            }
            at.Edge = at.Lip = RowV(row) + shift * Cell;

            at.Height = LipHeight(seed, cycle, row, column);
            at.Part = beside == 0 ? 1 : beside <= (way.Kind == CliffWayKind.Channel ? ChannelBank - 1 : LaneFlank) ? -1 : 0;
            if (way.Kind == CliffWayKind.Channel && beside < ChannelBank)
            {
                at.Sink = ChannelSink * (ChannelBank - beside) / ChannelBank;
                at.SunkAt = way.Lip;
                if (beside == 0) at.Lip = way.Lip;
            }
            at.Step = at.Channel ? way.Step : at.Height - at.Sink;
            return at;
        }

        /// <summary>
        /// How high rock stands over the snow along a lip at a column (0: none). None across a way down, always beside
        /// a jump lane, like a gate, and in broken groups along the rest, so the edge is ragged against the
        /// sky. Between any two horns there is room to ride through (RockFaceArt.HornPitch), and none stand on
        /// the side of a jog (StepOutline), so nobody is held behind them.
        /// </summary>
        public static double Crest(int seed, in LipColumn at, int cycle, int row, int column)
        {
            if (at.Part > 0) return 0;
            int key = RowKey(cycle, row);
            double tall = TerrainFeatures.U01(seed, column, key, SaltCrest);
            if (at.Part < 0) return at.Way.Kind == CliffWayKind.Jump ? 4 + 2 * tall : 1.6 + 1.6 * tall;
            double group = TerrainFeatures.ValueNoise(seed, column / 3.3, key * 7.0, SaltCrest);
            return group < 0.4 ? 0 : 2.2 + 4.2 * (group - 0.4) / 0.6 + 1.6 * tall;
        }

        // ---- The rock ------------------------------------------------------------------------

        /// <summary>
        /// The lip whose rock a row of chunks (chunkSize deep, number chunkZ, centred on chunkZ * chunkSize) builds, or false. The first
        /// lip belongs to the row of chunks it stands in and each of the others to the next one down: the lips stand a
        /// little closer than the chunks are deep, and no chunk should ever build two. So a lip may stand up to 48 m above the chunk
        /// that builds it, which is there long before a rider is.
        /// </summary>
        public static bool TryGetFaceRow(int chunkZ, double chunkSize, out int cycle, out int row)
        {
            cycle = 0;
            row = 0;
            double top = (chunkZ - 0.5) * chunkSize, bottom = (chunkZ + 0.5) * chunkSize;
            if (bottom <= CourseMap.HighCountryZ) return false;
            int last = CourseMap.CycleOf(bottom);
            for (cycle = Math.Max(0, CourseMap.CycleOf(Math.Max(top, CourseMap.HighCountryZ))); cycle <= last; cycle++)
            {
                double lip = CourseMap.SectionStart(CourseSection.Cliffs, cycle) + FirstRow;
                row = chunkZ - (int)Math.Floor(lip / chunkSize + 0.5);
                if (row >= 0 && row < Rows) return true;
            }
            return false;
        }

        /// <summary>
        /// The rock face of one lip between two columns of the grid, last not included, in a space whose origin stands at a
        /// course (originX, originZ): the lip, and the heads and side walls of the channels cut through it. snow is the drawn
        /// snow's height at a course (x, z).
        /// Chunks that share a lip agree on it where they meet, whatever they pass.
        /// </summary>
        public static RockFaceSpec Face(int seed, int cycle, int row, int first, int last, double originX, double originZ,
            Func<double, double, double> snow, bool light)
        {
            double start = CourseMap.SectionStart(CourseSection.Cliffs, cycle);
            var spec = new RockFaceSpec
            {
                Seed = seed, OriginX = originX, OriginZ = originZ,
                BlockWidth = Block, BandHeight = light ? LightBand : BlockBand, Relief = 1.8f, Light = light, SnowLedges = !light, Rubble = light ? 0.05f : 0.5f
            };
            StepOutline.Build(spec, StepOutline.Facing.DownSlope, first - StepOutline.Context, last + StepOutline.Context, first, last, 1,
                k =>
                {
                    LipColumn at = Column(seed, cycle, row, k);
                    return new StepOutline.Column { Lip = start + at.Lip, Crest = (float)Crest(seed, in at, cycle, row, k), Clear = at.Part > 0 };
                }, snow);
            return spec;
        }

        // ---- Heights --------------------------------------------------------------------------

        /// <summary>One column's whole profile through the section.</summary>
        private sealed class Profile
        {
            public int Seed, Cycle, Column;
            public readonly LipColumn[] Lips = new LipColumn[Rows];
            public readonly double[] LipY = new double[Rows];       // the terrace at the lip, nothing sunk
            public readonly double[] FootY = new double[Rows];      // the snow at the foot
            public bool Bowl;                                       // in the bowl of a ski jump...
            public double Across;                                   // ...this far from its middle
        }

        // The profiles asked for last, one to a slot: a chunk asks for each of its columns 65 times over
        private const int Slots = 1024;
        private static readonly Profile[] Known = new Profile[Slots];

        private static Profile ProfileAt(int seed, int cycle, int column)
        {
            int slot = (column + cycle * 331) & (Slots - 1);
            Profile p = Known[slot];
            if (p != null && p.Column == column && p.Cycle == cycle && p.Seed == seed) return p;

            p = new Profile { Seed = seed, Cycle = cycle, Column = column };
            for (int r = 0; r < Rows; r++)
            {
                p.Lips[r] = ColumnAt(seed, cycle, r, column);
                p.FootY[r] = -Fall(p.Lips[r].Edge + Cell) - FootBelow;
                p.LipY[r] = p.FootY[r] + p.Lips[r].Height;
            }
            p.Bowl = SkiJumpLayout.TryBowl(seed, cycle, column * Cell, out p.Across);
            Known[slot] = p;
            return p;
        }

        /// <summary>What a column does at a lip (remembered).</summary>
        public static LipColumn Column(int seed, int cycle, int row, int column) => ProfileAt(seed, cycle, column).Lips[row];

        /// <summary>How far the plane of Drop falls from the section's start to v. The same in every cycle.</summary>
        public static double Fall(double v)
        {
            double start = CourseMap.SectionStart(CourseSection.Cliffs, 0);
            return CourseMap.Drop(start + v) - CourseMap.Drop(start);
        }

        /// <summary>The section's height over the plane of Drop at x, v metres in. Between two columns it runs straight.</summary>
        public static double Height(int seed, int cycle, double x, double v)
        {
            if (!(v > 0) || v >= CourseMap.CliffsLength) return 0;
            double at = x / Cell;
            int column = (int)Math.Floor(at);
            double t = at - column;
            double y = Surface(ProfileAt(seed, cycle, column), v);
            if (t > 1e-9) y += (Surface(ProfileAt(seed, cycle, column + 1), v) - y) * t;
            return y + Fall(v);
        }

        // v of the end of the landing under a row, the same for every column, and the height there
        private static double LandingEnd(int row) => RowV(row) + Cell + LandingLength;

        // The terrace under a row: one gentle slope the whole way across
        private static double Terrace(int row, double v)
        {
            double foot = RowV(row) + Cell;
            return -Fall(foot) - FootBelow - LandingGrade * (v - foot);
        }

        private static double Surface(Profile p, double v)
        {
            for (int r = 0; r < Rows; r++)
            {
                double from = r == 0 ? 0 : LandingEnd(r - 1);
                double edge = p.Lips[r].Edge;
                if (v >= edge + Cell) continue;
                if (v < from) return Landing(p, r - 1, v);
                return Approach(p, r, from, v);
            }
            double under = v < LandingEnd(Rows - 1) ? Landing(p, Rows - 1, v) : RunOut(v);
            return p.Bowl && v > SkiJumpLayout.CutFrom ? SkiJumpLayout.Snow(v, p.Across, under) : under;
        }

        // Below a lip: the terrace, reached over FootEase from wherever this column's own foot is
        private static double Landing(Profile p, int row, double v)
        {
            double foot = p.Lips[row].Edge + Cell;
            double off = p.FootY[row] - Terrace(row, foot);
            return Terrace(row, v) + off * (1 - TerrainFeatures.Smooth(0, FootEase, v - foot));
        }

        // From the end of the landing (or the section's start) to a lip, down its step and, in a channel, on down the floor
        private static double Approach(Profile p, int row, double from, double v)
        {
            ref LipColumn lip = ref p.Lips[row];
            if (v <= lip.Lip)
            {
                double y = Table(p, row, from, v);
                return lip.Sink > 0 ? y - lip.Sink * Sunk((v - from) / (lip.SunkAt - from)) : y;
            }

            double top = Table(p, row, from, lip.Lip) - lip.Sink;
            if (!lip.Channel) return top + (p.FootY[row] - top) * (v - lip.Lip) / Cell;

            double under = Table(p, row, from, lip.Lip + Cell) - lip.Sink - lip.Step;
            if (v <= lip.Lip + Cell) return top + (under - top) * (v - lip.Lip) / Cell;
            return under + (p.FootY[row] - under) * (v - lip.Lip - Cell) / (lip.Edge - lip.Lip);
        }

        // The approach with nothing sunk: from the terrace above it steepens, then runs straight to the lip
        private static double Table(Profile p, int row, double from, double v)
        {
            double edge = p.Lips[row].Edge;
            if (row == 0)
            {
                // From the section's start, where it leaves the slope with no kink
                double t = v / edge;
                return -Fall(v) + (p.LipY[0] + Fall(edge)) * t * t;
            }

            double top = Terrace(row - 1, from), run = edge - from, done = v - from;
            double grade = (top - p.LipY[row] - LandingGrade * ApproachEase * 0.5) / (run - ApproachEase * 0.5);
            double eased = Math.Min(done, ApproachEase);
            double y = top - LandingGrade * eased - (grade - LandingGrade) * eased * eased / (2 * ApproachEase);
            return done > ApproachEase ? y - grade * (done - ApproachEase) : y;
        }

        // How much of a sinking is reached at a share of the way down to it: gently at first, then evenly
        private static double Sunk(double t)
        {
            const double Ease = 0.3;
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            return (t < Ease ? t * t / (2 * Ease) : t - Ease / 2) / (1 - Ease / 2);
        }

        // From the last landing back onto the plane of Drop by the section's end, with no kink at either
        private static double RunOut(double v)
        {
            double from = LandingEnd(Rows - 1), run = CourseMap.CliffsLength - from;
            double over = Terrace(Rows - 1, from) + Fall(from);
            double lean = CourseMap.Grade(CourseMap.SectionStart(CourseSection.Cliffs, 0) + from) - LandingGrade;
            double t = (v - from) / run;
            double height = over * (2 * t * t * t - 3 * t * t + 1) + lean * run * (t * t * t - 2 * t * t + t);
            return height - Fall(v);
        }

        private static int Clamp(int v, int low, int high) => v < low ? low : v > high ? high : v;
    }
}
