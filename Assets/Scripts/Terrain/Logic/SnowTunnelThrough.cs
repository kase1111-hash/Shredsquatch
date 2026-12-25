using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The snow tunnels of the couloir: each leaves its gully where the gully bends away from it, goes straight on through the rock under the
    /// ridge and comes out in the gully next door, where that one bends to meet it. All gullies swing together, so there is a place for one on every ridge
    /// each half swing (150 m), to the right and to the left by turns; about half of them are taken, no two in a row on one ridge, and every gully has
    /// a way out early on in every couloir.
    /// The mountain's snow has one height at a place, so the snow itself is cut down to the tunnel's floor (InSlot), and
    /// the ridge's snow lies over it as a lid (TerrainGenerator.SnowTunnelLids). Pure functions of the seed and the place on the course; they ask
    /// the course's map and nobody else, for the snow's height is asked of them.
    /// </summary>
    public static class SnowTunnelThrough
    {
        public const int SaltSnowTunnelFirst = 737;
        public const int SaltSnowTunnelNext = 738;

        /// <summary>The middle of a tunnel lies between these (m into the couloir): the gullies are in full swing at both its ends.</summary>
        public const double From = 330, Until = 1090;

        /// <summary>Every gully has a way out with its middle no further in than this; its mouth is some 70 m above that.</summary>
        public const double FirstUntil = 760;

        /// <summary>The chance that the next tunnel of a ridge is two half swings on; else three.</summary>
        public const double CloseShare = 0.75;

        /// <summary>
        /// The snow is cut this far to both sides of a tunnel's middle, square to its way, and this far past its roof's ends (m). On the snow's 4 m grid no
        /// less will do: with a metre less a slope of the ridge's snow stands in the hollow here and there.
        /// </summary>
        public const double SlotHalf = 13, SlotPast = 24;

        // The gullies' common swing (radians a metre), the steepest it goes across, and how steeply a tunnel goes at least
        private const double Turn = 2 * Math.PI / CourseMap.CouloirSwayWavelength, Steepest = CourseMap.CouloirSway * Turn, LeastSlope = 0.44;

        /// <summary>A hood is in the way of the gully's riders no further past its roof's end than this (m); on from there it is in the wall.</summary>
        public const double HoodSeen = 30;

        // The arch stands this far out of the smooth wall in front of the rock, or up to a square of the snow's grid more (m)
        private const double HoodLong = 4;

        private const double Grid = GlacierLayout.Quad;

        // Numbers of half swings are this far up at the most; a tunnel's line is its ridge times this and the number
        private const int Numbers = 16;

        #region Which there are

        /// <summary>The middle of half swing number n in a cycle's couloir (m into it), and the way a tunnel goes there: +1 to the right. False where there is no room for one.</summary>
        public static bool TryCrossing(int seed, int cycle, int n, out double v, out int dir)
        {
            v = (n * Math.PI - CourseMap.CouloirPhase(seed, cycle)) / Turn;
            dir = (n & 1) == 1 ? 1 : -1;
            return n >= 0 && n < Numbers && v >= From && v <= Until;
        }

        /// <summary>The tunnels through ridge number ridge (between gullies ridge and ridge + 1) of a cycle's couloir, from above. The array is shared: leave it as it is.</summary>
        public static SnowTunnel[] Of(int seed, int cycle, int ridge)
        {
            // Asked at every corner of the snow on the ridges, and a tunnel's ends take a hundred looks at the rock
            Memo[] memo = s_memo ?? (s_memo = new Memo[Memos]);
            ref Memo m = ref memo[(int)((uint)unchecked(ridge * 5 + cycle * 31) % Memos)];
            if (m.Tunnels == null || m.Seed != seed || m.Cycle != cycle || m.Ridge != ridge)
            {
                m.Tunnels = Lay(seed, cycle, ridge);
                m.Seed = seed;
                m.Cycle = cycle;
                m.Ridge = ridge;
            }
            return m.Tunnels;
        }

        private struct Memo
        {
            public int Seed, Cycle, Ridge;
            public SnowTunnel[] Tunnels;
        }

        private const int Memos = 127;
        [ThreadStatic] private static Memo[] s_memo;

        private static readonly SnowTunnel[] None = Array.Empty<SnowTunnel>();

        private static SnowTunnel[] Lay(int seed, int cycle, int ridge)
        {
            if (cycle < 0) return None;

            // In one couloir every gully's first way out is through its right wall, in another through its left one
            int way = TerrainFeatures.U01(seed, cycle, 0, SaltSnowTunnelFirst) < 0.5 ? 1 : -1, early = 0;
            Span<int> could = stackalloc int[Numbers];
            for (int n = 0; n < Numbers; n++) if (TryCrossing(seed, cycle, n, out double v, out int dir) && dir == way && v <= FirstUntil) could[early++] = n;
            if (early == 0) return None;
            int first = could[Math.Min(early - 1, (int)(TerrainFeatures.U01(seed, ridge, cycle, SaltSnowTunnelFirst) * early))];

            // From there on up and down the ridge
            Span<bool> taken = stackalloc bool[Numbers];
            taken[first] = true;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int n = first; ;)
                {
                    n += side * (TerrainFeatures.U01(seed, ridge * Numbers + n, cycle, SaltSnowTunnelNext) < CloseShare ? 2 : 3);
                    if (!TryCrossing(seed, cycle, n, out _, out _)) break;
                    taken[n] = true;
                }
            }

            int count = 0;
            foreach (bool one in taken) if (one) count++;
            var tunnels = new SnowTunnel[count];
            for (int n = 0, k = 0; n < Numbers; n++) if (taken[n]) tunnels[k++] = Drive(seed, cycle, ridge, n);
            return tunnels;
        }

        // The tunnel at half swing number n: a straight line that touches both gullies' middles, above and below
        private static SnowTunnel Drive(int seed, int cycle, int ridge, int n)
        {
            TryCrossing(seed, cycle, n, out double v, out int dir);
            double middleZ = CourseMap.SectionStart(CourseSection.Couloir, cycle) + v;
            double left = CourseMap.GullyCentreX(seed, cycle, ridge, middleZ), right = CourseMap.GullyCentreX(seed, cycle, ridge + 1, middleZ);
            double slope = dir * SlopeOver(right - left);
            var whole = new SnowTunnel(seed, cycle, ridge * Numbers + n, 0.5 * (left + right), middleZ, slope, middleZ, middleZ);

            // The roof begins where the hollow first meets the wall, and a little before
            double half = whole.Shape.Half, start = middleZ, end = middleZ;
            while (start > middleZ - 200 && RockAcross(in whole, start, false) < half + CouloirFaces.Guide) start -= start > middleZ - 32 ? 4 : 0.5;
            while (end < middleZ + 200 && RockAcross(in whole, end, true) < half + CouloirFaces.Guide) end += end < middleZ + 32 ? 4 : 0.5;
            return new SnowTunnel(seed, cycle, ridge * Numbers + n, 0.5 * (left + right), middleZ, slope,
                Math.Floor((start - HoodLong) / Grid) * Grid, Math.Ceiling((end + HoodLong) / Grid) * Grid);
        }

        // How steeply (m across a metre down) a line goes from one gully's middle over to the next one's, across metres off: as steep as the gullies
        // themselves where it touches them, or a little steeper than that where they stand close
        private static double SlopeOver(double across)
        {
            double slope = Steepest;
            for (double t = 0; t < 1.4; t += 0.004)
            {
                double at = Steepest * Math.Cos(t);
                if (at < LeastSlope) break;
                if (at * (2 * Math.PI - 2 * t) / Turn >= across - 2 * CourseMap.CouloirSway * Math.Sin(t)) slope = at;
            }
            return slope;
        }

        /// <summary>
        /// Metres from a tunnel's middle, square to its way, to the line the rock stands on: of the wall it goes in by, or of the one it comes out of (below).
        /// Counted toward the rock: past the end of the hollow it is more than half its width, and well inside less than nothing.
        /// </summary>
        public static double RockAcross(in SnowTunnel t, double z, bool below)
        {
            int side = below ? t.Dir : -t.Dir;      // of the ridge
            double v = z - CourseMap.SectionStart(CourseSection.Couloir, t.Cycle);
            double rock = CourseMap.CouloirRidgeX(t.Seed, t.Cycle, t.Ridge, v) + side * CourseMap.CouloirSide(t.Seed, t.Cycle, t.Ridge, side, v).W1;
            return -side * t.Across(rock, z);
        }

        #endregion

        #region Whose place it is

        /// <summary>The tunnel nearest to a place in the couloir, if there is one on whose stretch (reach metres past its ridges) it is.</summary>
        public static bool TryNearest(int seed, double x, double z, double reach, out SnowTunnel tunnel)
        {
            tunnel = default;
            if (!TryRidges(seed, x, z, out int cycle, out int first, out int last)) return false;

            double best = double.MaxValue;
            for (int ridge = first; ridge <= last; ridge++)
            {
                foreach (SnowTunnel t in Of(seed, cycle, ridge))
                {
                    if (z < t.TopZ - reach || z > t.FootZ + reach) continue;
                    double away = Math.Abs(t.Across(x, z)) + Math.Max(0, Math.Max(t.TopZ - z, z - t.FootZ));
                    if (away >= best) continue;
                    best = away;
                    tunnel = t;
                }
            }
            return best < double.MaxValue;
        }

        /// <summary>True where the ridge's snow is cut away for a tunnel's floor. Asked at the corners of the snow's grid.</summary>
        public static bool InSlot(int seed, double x, double z)
        {
            if (!TryRidges(seed, x, z, out int cycle, out int first, out int last)) return false;
            for (int ridge = first; ridge <= last; ridge++)
            {
                SnowTunnel[] tunnels = Of(seed, cycle, ridge);
                for (int k = 0; k < tunnels.Length; k++)
                {
                    ref readonly SnowTunnel t = ref tunnels[k];
                    if (z >= t.StartZ - SlotPast && z <= t.EndZ + SlotPast && Math.Abs(t.Across(x, z)) <= SlotHalf) return true;
                }
            }
            return false;
        }

        /// <summary>How much of the couloir's wall is cut away at a place (m): added to the snow's height it is the ridge as it was.</summary>
        public static double CutAt(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!SnowTunnelLayout.On(s) || z < CourseMap.HighCountryZ) return 0;
            double wall = CourseMap.CouloirWall(seed, x, z);
            return wall > 0 && InSlot(seed, x, z) ? wall : 0;
        }

        // The ridges whose tunnels can reach a place: a tunnel goes from one gully's middle to the next one's, and its hump a little further
        private static bool TryRidges(int seed, double x, double z, out int cycle, out int first, out int last)
        {
            cycle = first = last = 0;
            if (z < CourseMap.HighCountryZ) return false;
            cycle = CourseMap.CycleOf(z);
            double v = z - CourseMap.SectionStart(CourseSection.Couloir, cycle);
            if (v < From - 130 || v > Until + 130) return false;

            const double Over = 45;     // past a gully's middle, its jitter included
            double lattice = x - CourseMap.CouloirShiftAt(seed, cycle, v);
            first = (int)Math.Floor((lattice - Over) / CourseMap.GullyPitch);
            last = (int)Math.Floor((lattice + Over) / CourseMap.GullyPitch);
            return true;
        }

        /// <summary>The first tunnel from one gully to the other, next to it, whose ridges begin between two course z. False where there is none.</summary>
        public static bool TryWayOut(int seed, int cycle, int gully, int to, double from, double until, out SnowTunnel way)
        {
            way = default;
            if (Math.Abs(gully - to) != 1) return false;
            foreach (SnowTunnel t in Of(seed, cycle, Math.Min(gully, to)))
            {
                if (t.FromGully != gully || t.TopZ < from || t.TopZ > until) continue;
                way = t;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Whether one looks from a place of a gully through a tunnel, or out of one, into another gully: it joins the two, and one is in it or within sight of one of its ends.
        /// </summary>
        public static bool Joins(int seed, int cycle, int gully, int other, double z)
        {
            const double Sight = 150;
            if (Math.Abs(gully - other) != 1) return false;
            foreach (SnowTunnel t in Of(seed, cycle, Math.Min(gully, other)))
            {
                if (z > t.StartZ - Sight && z < t.EndZ + Sight) return true;
            }
            return false;
        }

        #endregion

        #region Who is put back, and what rolls by

        /// <summary>
        /// For somebody in a tunnel at (x, fromZ) under its roof: where the way on is at z, down the tunnel's middle, and past its end on down the gully it comes out in. False for everybody else.
        /// </summary>
        public static bool TryAlong(int seed, double x, double fromZ, double z, out double line)
        {
            line = x;
            if (!TryIn(seed, x, fromZ, true, out SnowTunnel t)) return false;
            line = z <= t.FootZ ? t.CentreX(Math.Max(z, t.TopZ)) : CourseMap.AlongGully(seed, t.CentreX(t.FootZ), t.FootZ, z);
            return true;
        }

        /// <summary>True on a tunnel's flat floor, in the mountain or between the ridges at its ends.</summary>
        public static bool OnFloor(int seed, double x, double z) => TryIn(seed, x, z, true, out SnowTunnel t) && Math.Abs(t.Across(x, z)) <= t.Shape.Flat;

        /// <summary>True where what rolls down a gully comes up against a hood, or into the mouth between its ridges.</summary>
        public static bool StopsRock(int seed, double x, double z)
        {
            if (!TryNearest(seed, x, z, 0, out SnowTunnel t) || t.SideHeight(z) < Low) return false;
            double u = t.Across(x, z);
            return Math.Abs(u) < 40 && (Math.Abs(u) < t.Shape.Half || SnowTunnelHood.At(in t, z).Height(u) >= Low);
        }

        #endregion

        #region Who chases there

        /// <summary>True in the hollow or between the ridges at its ends, under: for somebody who is under a roof where there is one.</summary>
        public static bool IsIn(in SnowTunnel t, double x, double z, bool under)
        {
            return z > t.TopZ && z < t.FootZ && Math.Abs(t.Across(x, z)) < t.Shape.Half && (under || z <= t.StartZ || z >= t.EndZ);
        }

        /// <summary>The tunnel a place is in (IsIn), if it is in one.</summary>
        public static bool TryIn(int seed, double x, double z, bool under, out SnowTunnel tunnel)
        {
            return TryNearest(seed, x, z, 0, out tunnel) && IsIn(in tunnel, x, z, under);
        }

        // Round a hood: past its foot by so much (m); one step of it is no longer than this; the open snow is looked over for it this closely
        private const double Beside = 2.5, Further = 12, Looked = 2.5;

        /// <summary>
        /// Course x at z on the open side of a hood, past the foot of its hump and of its ridges; x itself where there is no hood in the way.
        /// </summary>
        public static double PastHoods(int seed, double x, double z)
        {
            const double Ahead = 26;
            if (!TryNearest(seed, x, z, Ahead, out SnowTunnel t)) return x;

            // Above the ridges already so far over that the way on goes by them
            SnowTunnelHood hood = SnowTunnelHood.At(in t, z);
            double near = z > t.StartZ - 4 && z < t.EndZ ? t.Shape.Outer + Beside : t.Shape.Half + Beside, u = t.Across(x, z);
            if (z > t.TopZ && z < t.FootZ) near = Math.Max(near, hood.OpenTo + 0.5);
            if (Math.Abs(u) > 45 || -hood.Wall * u >= near || hood.Buried) return x;
            return t.CentreX(z) - hood.Wall * near * SnowTunnel.Widen(t.Drift(z));
        }

        /// <summary>
        /// SnowTunnelLayout.TryWayRound at a tunnel through a ridge: in at its end, along it, out of it, or past the hood on its open side, or up the bank between
        /// it and the rock after somebody who is up on it.
        /// </summary>
        internal static bool TryWayRound(int seed, double fromX, double fromZ, bool fromUnder, double toX, double toZ, bool toUnder, out double x, out double z)
        {
            x = toX;
            z = toZ;
            bool toIn = TryIn(seed, toX, toZ, toUnder, out SnowTunnel t);
            if (TryIn(seed, fromX, fromZ, fromUnder, out SnowTunnel own))
            {
                // Straight as it is, two who are in it see each other. Else out by the end that is on the other's side
                if (toIn && own.Key == t.Key) return false;
                z = toZ > own.MiddleZ ? Math.Min(fromZ + Further, own.FootZ + 2) : Math.Max(fromZ - Further, own.TopZ - 2);
                x = own.CentreX(z);
                return true;
            }

            if (toIn)
            {
                // In at the end that is in its own gully: straight on where it stands before it, else round to there
                bool below = CourseMap.TryGetGully(seed, fromX, fromZ, out CouloirGully gully) ? gully.Index == t.ToGully : fromZ > t.MiddleZ;
                double end = below ? t.FootZ : t.TopZ, out_ = below ? 1 : -1;
                int wall = below ? -t.Dir : t.Dir;
                if (out_ * (fromZ - end) > -1)
                {
                    z = end - 2 * out_;
                    x = t.CentreX(z);
                    return true;
                }
                double arch = below ? t.EndZ : t.StartZ, u = out_ * (fromZ - arch) < -1 ? t.Shape.Outer + Beside : t.Shape.Half + Beside;
                z = out_ * (fromZ - arch) < -1 ? arch : end + out_;
                x = t.CentreX(z) - wall * u * SnowTunnel.Widen(t.Drift(z));
                return true;
            }

            // Both outside. A hood on the straight way?
            double length = Math.Sqrt((toX - fromX) * (toX - fromX) + (toZ - fromZ) * (toZ - fromZ));
            for (double at = 0; at < length + Looked; at += Looked)
            {
                double share = Math.Min(1, at / Math.Max(0.01, length)), px = fromX + (toX - fromX) * share, pz = fromZ + (toZ - fromZ) * share;
                if (!TryNearest(seed, px, pz, 0, out t)) continue;
                SnowTunnelHood hood = SnowTunnelHood.At(in t, pz);
                double u = t.Across(px, pz);
                if (hood.Buried || Math.Abs(u) > 40 || (Math.Abs(u) >= hood.Cut ? hood.Height(u) : hood.Cut < t.Shape.Flat + 0.1 ? 0 : 9) < Low) continue;
                return Pass(in t, in hood, share <= 0, fromX, fromZ, toX, toZ, out x, out z);
            }
            return false;
        }

        // Lower snow than this nobody has to go round (m)
        private const double Low = 1.2;

        // Past a hood that stands between them. on: the one who chases is on it already
        private static bool Pass(in SnowTunnel t, in SnowTunnelHood hood, bool on, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            x = toX;
            z = toZ;
            if (on) return false;

            bool below = hood.Wall == -t.Dir;
            double toU = t.Across(toX, toZ), arch = below ? t.EndZ : t.StartZ, end = below ? t.FootZ : t.TopZ, u;
            bool over = toZ > t.TopZ && toZ < t.FootZ && Math.Abs(toU) >= hood.Cut && SnowTunnelHood.At(in t, toZ).Height(toU) >= Low;
            double foot = t.Shape.Outer + Beside, brow = t.Shape.Half + Beside;
            if (over && !below && fromZ < t.TopZ + 1)
            {
                // Up the bank beside the arch
                u = -(t.Shape.Half + 2);
                z = t.TopZ + 2;
            }
            else if (over && below)
            {
                return false;
            }
            else
            {
                // By the corners of the hood, whichever comes first
                double first = Math.Min(arch, end), second = Math.Max(arch, end);
                bool down = over ? false : toZ >= fromZ;
                z = down ? fromZ < first - 1 ? first : fromZ < second - 1 ? second : toZ : fromZ > second + 1 ? second : fromZ > first + 1 ? first : toZ;
                u = z == arch ? foot : z == end ? brow : Math.Max(foot, -hood.Wall * toU);
            }
            x = t.CentreX(z) - hood.Wall * u * SnowTunnel.Widen(t.Drift(z));
            return true;
        }

        #endregion
    }
}
