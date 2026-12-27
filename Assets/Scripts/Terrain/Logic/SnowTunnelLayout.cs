using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>A coin of a snow tunnel: its place on the course and its height over the snow there (m).</summary>
    public struct SnowTunnelCoin
    {
        public double X, Z, Up;
    }

    /// <summary>
    /// Where the snow tunnels are, as a pure function of the seed and the place on the course: on the glacier down the lines
    /// between the columns of crevasses (every column leaves 12 m of whole ice at both its sides), in the couloir through the ridges, from
    /// one gully to the next (SnowTunnelThrough), and in the tree line down some of its lanes, whose trees make way for it. On the glacier and
    /// in the tree line one stands there or it does not, each decided by itself.
    /// It asks nobody but the course's own map: everything else that is built or strewn there asks it, most of it through
    /// SectionLayouts, and keeps off. So it must never ask TerrainFeatures.IsReserved or BlocksPark.
    /// </summary>
    public static class SnowTunnelLayout
    {
        public const int SaltSnowTunnelGlacier = 730;
        public const int SaltSnowTunnelTrees = 732;
        public const int SaltSnowTunnelHole = 733;
        public const int SaltSnowTunnelCoins = 734;
        public const int SaltSnowTunnelLook = 735;
        public const int SaltSnowTunnelSpot = 736;
        public const int SaltSnowTunnelDot = 739;

        /// <summary>Metres from one line between the crevasses to the next.</summary>
        public const double GlacierPitch = GlacierLayout.ColumnQuads * GlacierLayout.Quad;

        /// <summary>One of every so many lines of the glacier side by side has one, and one of every so many lanes of the tree line: there is always one not far off.</summary>
        public const int GlacierOneIn = 3, TreeOneIn = 6;

        /// <summary>A tunnel of the glacier or the tree line is between these long, mouth to mouth (m).</summary>
        public const double MinLong = 480, MaxLong = 528;

        /// <summary>Scattered things keep this far off its foot (m), and this far above and below it. Park lines ParkOff.</summary>
        public const double KeepOff = 2, KeepAbove = 24, KeepBelow = 30, ParkOff = 8;

        /// <summary>In the tree line no trunk stands nearer to its foot than this: a way past, and room for the crowns (m).</summary>
        public const double TreesOff = 5;

        /// <summary>On the glacier the floor is snow, not ice, this far to both sides, and so is the way in and out (m).</summary>
        public const double SnowHalf = 8, SnowAbove = 36, SnowBelow = 12;

        public static bool On(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections && s.SnowTunnels;

        #region One line

        /// <summary>The tunnel of a line (the glacier's between two columns, a lane of the tree line, or a ridge and a bend of the couloir), if it has one.</summary>
        public static bool TryGet(int seed, SnowTunnelPlace place, int cycle, int line, out SnowTunnel tunnel)
        {
            tunnel = default;
            if (cycle < 0) return false;
            double first, last;
            CourseSection section;
            switch (place)
            {
                case SnowTunnelPlace.Ridge:
                    foreach (SnowTunnel through in SnowTunnelThrough.Of(seed, cycle, line >> 4))
                    {
                        if (through.Line != line) continue;
                        tunnel = through;
                        return true;
                    }
                    return false;
                case SnowTunnelPlace.TreeLine:
                    if (!Chosen(seed, cycle, line, TreeOneIn, SaltSnowTunnelTrees)) return false;
                    section = CourseSection.TreeLine;
                    first = 200;
                    last = 640;
                    break;
                default:
                    if (!Chosen(seed, cycle, line, GlacierOneIn, SaltSnowTunnelGlacier)) return false;
                    section = CourseSection.Glacier;
                    first = 130;
                    last = 540;
                    break;
            }

            // On the snow's own grid, so that the shell meets it at its corners
            double z = first + (last - first) * TerrainFeatures.U01(seed, line, cycle, SaltSnowTunnelSpot);
            double start = Grid(CourseMap.SectionStart(section, cycle) + z);
            double end = start + Grid(MinLong + (MaxLong - MinLong) * TerrainFeatures.U01(seed, line, ~cycle, SaltSnowTunnelSpot));
            tunnel = new SnowTunnel(seed, place, cycle, line, start, end);
            return true;
        }

        // Is it this line's turn among the so many side by side it belongs to?
        private static bool Chosen(int seed, int cycle, int line, int among, int salt)
        {
            int group = (int)Math.Floor(line / (double)among);
            return group * among + (int)(TerrainFeatures.U01(seed, group, cycle, salt) * among) == line;
        }

        private static double Grid(double z) => Math.Round(z / GlacierLayout.Quad) * GlacierLayout.Quad;

        // In the couloir a tunnel is told of from this far above its ridges to as far below them (m)
        private const double RidgeReach = 60;

        /// <summary>The tunnel whose line passes nearest to (x, z), if it has one, however far above or below z it stands (in the couloir within RidgeReach). False where the course has none.</summary>
        public static bool TryLine(int seed, double x, double z, out SnowTunnel tunnel)
        {
            tunnel = default;
            if (z < CourseMap.HighCountryZ - 100) return false;
            CourseSection section = CourseMap.SectionAt(z);

            // A tunnel's room does not reach out of its section
            switch (section)
            {
                case CourseSection.Glacier:
                    return TryGet(seed, SnowTunnelPlace.Glacier, CourseMap.CycleOf(z), (int)Math.Round(x / GlacierPitch), out tunnel);
                case CourseSection.Couloir:
                    return SnowTunnelThrough.TryNearest(seed, x, z, RidgeReach, out tunnel);
                case CourseSection.TreeLine:
                    int cycle = CourseMap.CycleOf(z);
                    return TryGet(seed, SnowTunnelPlace.TreeLine, cycle, CourseMap.LaneAt(seed, cycle, x, z), out tunnel);
                default:
                    return false;
            }
        }

        // The tunnel (x, z) is at: within so much of its foot, above its ridges and below them
        private static bool TryNear(int seed, TerrainFeatureSettings s, double x, double z, double off, double above, double below, out SnowTunnel t)
        {
            t = default;
            if (!On(s) || !TryLine(seed, x, z, out t)) return false;
            if (z < t.TopZ - above || z > t.FootZ + below) return false;
            double u = t.Across(x, z);
            if (Math.Abs(u) <= t.Shape.Outer + off) return true;
            if (t.Place != SnowTunnelPlace.Ridge || Math.Abs(u) > 40) return false;

            // Between a hood and the rock beside it there is nothing but its bank
            SnowTunnelHood hood = SnowTunnelHood.At(in t, z);
            return u * hood.Wall > 0 && u * hood.Wall <= hood.WallTo;
        }

        #endregion

        #region What the others ask

        /// <summary>True where scattered things must not stand. Part of SectionLayouts.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => TryNear(seed, s, x, z, KeepOff, KeepAbove, KeepBelow, out _);

        /// <summary>The same with more room: park lines keep off. Part of SectionLayouts.BlocksPark.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z) => TryNear(seed, s, x, z, ParkOff, KeepAbove + 20, KeepBelow + 20, out _);

        /// <summary>True where a pickup would be under its roof or in its side. Part of SectionLayouts.Blocks.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z) => TryNear(seed, s, x, z, 1, 4, 4, out _);

        /// <summary>True where its sides stand, so that nobody can be put on the snow there. Its floor is as good as any other. Part of SectionLayouts.BlocksRider.</summary>
        public static bool BlocksRider(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return TryNear(seed, s, x, z, 0.8, 0, 0, out SnowTunnel t) && Math.Abs(t.Across(x, z)) > t.Shape.Flat;
        }

        /// <summary>True on the glacier where the way through a tunnel is snow, not ice: judged by the squares of the ice (GlacierLayout.Quad).</summary>
        public static bool OnSnow(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!On(s) || CourseMap.SectionAt(z) != CourseSection.Glacier) return false;
            double line = Math.Round(x / GlacierPitch) * GlacierPitch;
            if (x < line - SnowHalf || x >= line + SnowHalf || !TryLine(seed, x, z, out SnowTunnel t)) return false;
            return z >= t.TopZ - SnowAbove && z < t.FootZ + SnowBelow;
        }

        /// <summary>The height of a tunnel's bank over the snow at (x, z): what a rider of the slope's own is on there.</summary>
        public static double BankAt(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryLine(seed, x, z, out SnowTunnel t) ? t.BankAt(x, z) : 0;
        }

        /// <summary>The height of a tunnel's outside over the snow at (x, z), for a rock that rolls past it: over its flank, not through it.</summary>
        public static double FlankAt(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryLine(seed, x, z, out SnowTunnel t) ? t.FlankAt(x, z) : 0;
        }

        /// <summary>True when a tree of the tree line would stand in a tunnel or lean over its side. Known without the settings, as the trees are.</summary>
        public static bool ClearsTree(int seed, int cycle, int lane, double x, double z)
        {
            return TryGet(seed, SnowTunnelPlace.TreeLine, cycle, lane, out SnowTunnel t)
                && z >= t.TopZ - KeepAbove && z <= t.FootZ + KeepBelow && Math.Abs(t.Across(x, z)) < t.Shape.Outer + TreesOff;
        }

        /// <summary>True where the course's own rows of coins stop, for a tunnel has its own. Known without the settings, as they are.</summary>
        public static bool ClearsCoin(int seed, double x, double z)
        {
            return TryLine(seed, x, z, out SnowTunnel t) && z >= t.TopZ - KeepAbove && z <= t.FootZ + KeepBelow && Math.Abs(t.Across(x, z)) <= t.Shape.Outer + KeepOff;
        }

        /// <summary>True beside a tunnel, where its wall and its hump stand between the place and its floor.</summary>
        public static bool IsBeside(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryLine(seed, x, z, out SnowTunnel t) && z >= t.StartZ && z <= t.EndZ && Math.Abs(t.Across(x, z)) >= t.Shape.Half;
        }

        /// <summary>
        /// The nearest x at z where a rider can be put back on the snow: x itself but at a tunnel. There it is the middle of
        /// the floor for one who is in it (inside), and past the foot of the hump for one who is not.
        /// </summary>
        public static double NearestOpenX(int seed, TerrainFeatureSettings s, double x, double z, bool inside)
        {
            if (!TryNear(seed, s, x, z, 1, 0, 0, out SnowTunnel t)) return x;
            double u = t.Across(x, z), wide = SnowTunnel.Widen(t.Drift(z)), centre = t.CentreX(z);
            if (inside) return Math.Abs(u) < t.Shape.Flat - 1 ? x : centre;

            double out_ = (t.Shape.Outer + 2) * wide;
            if (t.Place == SnowTunnelPlace.Ridge)
            {
                // Only on the gully's side of a hood; deep in the mountain there is no place at all
                SnowTunnelHood hood = SnowTunnelHood.At(in t, z);
                if (hood.Buried || hood.Wall * u > hood.Rock) return x;
                double open = centre - hood.Wall * out_;
                return CourseMap.NearestFloorX(seed, open, z, 3.1);
            }
            return centre + (u < 0 ? -out_ : out_);
        }

        /// <summary>
        /// The way round a tunnel's side, in at its mouth, or up its ridge and along its hump, for the one that chases from (fromX, fromZ) to (toX, toZ): where to
        /// run to first. fromUnder, toUnder: who is under its roof, and not on top of it. False where nothing of a tunnel stands between.
        /// </summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, bool fromUnder, double toX, double toZ, bool toUnder, out double x, out double z)
        {
            x = toX;
            z = toZ;
            const double Beside = 3, Further = 12, Climb = 20, OnTheRidge = 1.4, OnTheHump = 0.5, Level = 1.5, Slant = 2.1;
            if (!On(s) || !TryLine(seed, toX, toZ, out SnowTunnel t) && !TryLine(seed, fromX, fromZ, out t)) return false;
            if (t.Place == SnowTunnelPlace.Ridge) return SnowTunnelThrough.TryWayRound(seed, fromX, fromZ, fromUnder, toX, toZ, toUnder, out x, out z);
            if (toZ <= t.TopZ || Math.Min(fromZ, toZ) >= t.FootZ) return false;

            double half = t.Shape.Half, wall = t.Shape.Outer + Beside, brow = t.Shape.OuterU[3] - 1, u;
            double to = t.Across(toX, toZ), from = t.Across(fromX, fromZ);
            bool toOver = !toUnder && toZ >= t.StartZ && toZ <= t.EndZ && t.Shape.HumpAt(to) > UpOnIt;
            bool fromOver = !fromUnder && fromZ >= t.StartZ && fromZ <= t.EndZ && t.Shape.HumpAt(from) > UpOnIt;
            bool toIn = !toOver && toZ < t.FootZ && Math.Abs(to) < half;
            if (fromZ < t.TopZ)
            {
                // From above: in at the mouth after a rider who is in there, else past it on the rider's side
                double cross = from + (to - from) * (t.TopZ - fromZ) / (toZ - fromZ);
                if (!toIn && Math.Abs(to) >= wall && Math.Abs(cross) >= wall && to * cross > 0) return false;
                if (toZ >= t.FootZ && Math.Abs(cross) < half) toIn = true;       // straight through
                u = toIn ? 0 : (Math.Abs(to) > half ? to : cross) < 0 ? -wall : wall;
                z = t.TopZ + 2;
            }
            else if (fromZ >= t.FootZ)
            {
                // From below: in at that end, else up beside it on the rider's side
                u = toIn ? 0 : (Math.Abs(to) > half ? to : from) < 0 ? -wall : wall;
                if (toIn && Math.Abs(from + (to - from) * (fromZ - t.FootZ) / (fromZ - toZ)) < half) return false;
                z = !toIn && from * u > 0 && Math.Abs(from) > wall - 1 ? fromZ - Further : t.FootZ + 2;
            }
            else if (!fromOver ? Math.Abs(from) >= half : toOver && Math.Abs(from) >= brow && Math.Abs(from) - (from < 0 ? -to : to) > Level)
            {
                // Beside it, or low on its flank with the rider further up. Up it by the ridge, or at a slant: straight across the flank is as steep as a wall
                double side = from < 0 ? -1 : 1, down = toZ - fromZ;
                if (toOver && fromZ < t.StartZ)
                {
                    u = side * (half + OnTheRidge);
                    z = t.StartZ + 1;
                }
                else if (toOver && Math.Abs(down) >= Slant * (Math.Abs(from) - brow))
                {
                    u = side * (brow - OnTheHump);
                    z = fromZ + Math.Max(-Climb, Math.Min(Climb, down));
                }
                else if (toOver)
                {
                    // Too close below them for that: further off first, on the side of them that it is on, unless the tunnel ends there
                    bool on = toZ < t.StartZ + Climb || down < 0 && toZ < t.EndZ - Climb;
                    u = from;
                    z = fromZ + (on ? Further : -Further);
                }
                else if (!toIn && toZ < t.FootZ && from * to > 0)
                {
                    // Off its foot first, which the straight way would cut, or a bend of it. But not once it is near a rider who is on the foot
                    if (Math.Abs(from) >= t.Shape.Outer + 0.5 || Math.Abs(to) < t.Shape.Outer && Math.Abs(down) <= Climb) return false;
                    u = side * wall;
                    z = fromZ + Math.Max(-Further, Math.Min(Further, down));
                }
                else
                {
                    // On down until its end
                    u = side * wall;
                    z = Math.Min(fromZ + Further, t.FootZ + 2);
                }
            }
            else if (fromOver && !toIn)
            {
                // On top of it after somebody who is up there too, or down beside it: round the holes in its roof
                bool near = Math.Abs(toZ - fromZ) <= Climb;
                u = Math.Max(-wall, Math.Min(wall, to));
                z = near ? toZ : fromZ + (toZ < fromZ ? -Climb : Climb);
                SnowTunnelHole hole = t.NearestHole(0.5 * (fromZ + z), out _);
                Span<StandingBox> holes = stackalloc StandingBox[1];
                holes[0] = new StandingBox(-hole.HalfWide - HoleRoom, hole.HalfWide + HoleRoom, hole.Z - hole.HalfLong - HoleRoom, hole.Z + hole.HalfLong + HoleRoom);
                StandingBox.NextStop(holes, double.PositiveInfinity, from, fromZ, ref u, ref z);
            }
            else
            {
                if (toIn && (fromUnder || fromZ < t.StartZ || fromZ > t.EndZ))
                {
                    // Both in it. Back up to a rider who is a good way behind by its own line: the straight way may cut a bend
                    if (fromZ - toZ <= 2 * Further) return false;
                    z = fromZ - Further;
                    x = t.CentreX(z);
                    return true;
                }

                // In it, or on top of it with the rider below: down its line to its end, or through the next hole. But between the ridges above its mouth
                // there is still a way out to the side. And on top, past the last hole and the rider, down over the flank: off the end of the hump it would only turn
                // round and be up on it again
                bool out_ = !toIn && fromZ < t.StartZ && toZ < t.FootZ, off = fromOver && toZ < fromZ && fromZ > t.HoleAt(t.Holes - 1).Z + SnowTunnel.HoleLong;
                u = off ? (from < 0 ? -wall : wall) : !out_ ? 0 : (Math.Abs(to) > half ? to : from) < 0 ? -wall : wall;
                z = out_ ? Math.Min(fromZ + 0.5 * Further, t.StartZ - 1) : Math.Min(fromZ + Further, t.FootZ + 2);
            }
            x = t.CentreX(z) + u * SnowTunnel.Widen(t.Drift(z));
            return true;
        }

        // Who runs on top of a tunnel keeps so far from the edge of a hole in its roof; and lower on its flank than this nobody is up on it (m)
        private const double HoleRoom = 1.3, UpOnIt = 2;

        /// <summary>Adds every tunnel that has something in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first).</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<SnowTunnel> output)
        {
            if (!On(s) || output == null || !(maxX > minX) || maxZ <= CourseMap.HighCountryZ) return;
            const double Wide = 16;     // the widest one's half, round a bend
            int last = CourseMap.CycleOf(maxZ);
            for (int cycle = Math.Max(0, CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)) - 1); cycle <= last; cycle++)
            {
                if (Reaches(CourseSection.Glacier, cycle, minZ, maxZ))
                {
                    for (int k = (int)Math.Ceiling((minX - Wide) / GlacierPitch); k * GlacierPitch <= maxX + Wide; k++) Add(seed, SnowTunnelPlace.Glacier, cycle, k, minX, minZ, maxX, maxZ, Wide, output);
                }
                if (Reaches(CourseSection.Couloir, cycle, minZ, maxZ))
                {
                    // A tunnel goes from a gully's middle to the next one's
                    double spread = CourseMap.CouloirSway + CourseMap.GullyJitter + CourseMap.GullyPitch + 2 * Wide;
                    int to = (int)Math.Ceiling((maxX + spread) / CourseMap.GullyPitch);
                    for (int ridge = (int)Math.Floor((minX - spread) / CourseMap.GullyPitch) - 1; ridge <= to; ridge++)
                    {
                        foreach (SnowTunnel t in SnowTunnelThrough.Of(seed, cycle, ridge)) AddIfThere(in t, minX, minZ, maxX, maxZ, Wide, output);
                    }
                }
                if (Reaches(CourseSection.TreeLine, cycle, minZ, maxZ))
                {
                    double at = CourseMap.SectionStart(CourseSection.TreeLine, cycle);
                    int to = CourseMap.LaneAt(seed, cycle, maxX + 2 * CourseMap.TreeSway, at) + 1;
                    for (int k = CourseMap.LaneAt(seed, cycle, minX - 2 * CourseMap.TreeSway, at) - 1; k <= to; k++) Add(seed, SnowTunnelPlace.TreeLine, cycle, k, minX, minZ, maxX, maxZ, Wide, output);
                }
            }
        }

        /// <summary>
        /// The stretches of a tunnel (course z, from and to) that belong to the course rectangle [minX, maxX) x [minZ, maxZ), whose
        /// sides are on the snow's grid: every 4 m of it belong to the rectangle its middle is in. None is longer than longest (m, a
        /// multiple of 4).
        /// </summary>
        public static void Pieces(in SnowTunnel t, double minX, double minZ, double maxX, double maxZ, double longest, List<(double From, double To)> output)
        {
            const double Grid = GlacierLayout.Quad;
            double from = double.NaN, end = Math.Min(t.FootZ, maxZ);
            for (double z = Math.Max(t.TopZ, minZ); z < end; z += Grid)
            {
                double x = t.CentreX(z + 0.5 * Grid);
                if (x >= minX && x < maxX)
                {
                    if (double.IsNaN(from)) from = z;
                    if (z + Grid - from < longest && z + Grid < end) continue;
                    output.Add((from, z + Grid));
                }
                else if (!double.IsNaN(from))
                {
                    output.Add((from, z));
                }
                from = double.NaN;
            }
        }

        private static bool Reaches(CourseSection section, int cycle, double minZ, double maxZ)
        {
            return CourseMap.SectionStart(section, cycle) < maxZ && CourseMap.SectionEnd(section, cycle) > minZ;
        }

        private static void Add(int seed, SnowTunnelPlace place, int cycle, int line, double minX, double minZ, double maxX, double maxZ, double wide, List<SnowTunnel> output)
        {
            if (TryGet(seed, place, cycle, line, out SnowTunnel t)) AddIfThere(in t, minX, minZ, maxX, maxZ, wide, output);
        }

        private static void AddIfThere(in SnowTunnel t, double minX, double minZ, double maxX, double maxZ, double wide, List<SnowTunnel> output)
        {
            if (t.TopZ >= maxZ || t.FootZ <= minZ) return;

            // Its middle over the rectangle's stretch of it, looked at every few metres: the bends are 300 m long
            double from = Math.Max(t.TopZ, minZ), to = Math.Min(t.FootZ, maxZ);
            for (double z = from; ; z = Math.Min(to, z + 16))
            {
                double x = t.CentreX(z);
                if (x >= minX - wide - 8 && x < maxX + wide + 8)
                {
                    output.Add(t);
                    return;
                }
                if (z >= to) return;
            }
        }

        #endregion

        #region Coins and the board

        // The line in, and the waves up the walls: so many metres from one coin to the next, and from wave to wave
        private const double CoinStep = 5, LeadIn = 45, WaveLong = 70, WaveEvery = 118;
        private const double Lift = 0.5;

        /// <summary>
        /// The coins of a tunnel that lie in the course rectangle [minX, maxX) x [minZ, maxZ): a line that leads in at the mouth, then
        /// waves that swing from one bank up over to the other, each as high as the bank is ridden.
        /// </summary>
        public static void Coins(in SnowTunnel t, double minX, double minZ, double maxX, double maxZ, List<SnowTunnelCoin> output)
        {
            if (t.StartZ - LeadIn >= maxZ || t.EndZ <= minZ) return;
            for (double z = t.StartZ - LeadIn; z < t.StartZ + 10; z += CoinStep) AddCoin(in t, z, 0, minX, minZ, maxX, maxZ, output);

            // Through a ridge there is time for one wave, halfway
            bool one = t.Place == SnowTunnelPlace.Ridge;
            int waves = one ? 1 : (int)((t.EndZ - t.StartZ - 30) / WaveEvery);
            for (int k = 0; k < waves; k++)
            {
                double first = one ? 0.5 * (t.StartZ + t.EndZ - WaveLong) : t.StartZ + 26 + k * WaveEvery + 24 * TerrainFeatures.U01(t.Seed, t.Key, k, SaltSnowTunnelCoins);
                double side = (TerrainFeatures.Hash(t.Seed, t.Key, k, SaltSnowTunnelCoins) & 0x1000) == 0 ? -1 : 1;
                double reach = t.Shape.BankU - 0.45;
                for (int n = 0; n * CoinStep <= WaveLong; n++)
                {
                    double u = side * reach * Math.Sin(2 * Math.PI * n * CoinStep / WaveLong);
                    AddCoin(in t, first + n * CoinStep, u, minX, minZ, maxX, maxZ, output);
                }
            }
        }

        private static void AddCoin(in SnowTunnel t, double z, double u, double minX, double minZ, double maxX, double maxZ, List<SnowTunnelCoin> output)
        {
            if (z < minZ || z >= maxZ) return;

            // Off the bank along its own upright, so that it is where the board is
            double slope = t.Shape.BankSlope(u), length = Math.Sqrt(1 + slope * slope);
            double at = u - Math.Sign(u) * Lift * slope / length;
            double x = t.CentreX(z) + at * SnowTunnel.Widen(t.Drift(z));
            if (x < minX || x >= maxX) return;
            output.Add(new SnowTunnelCoin { X = x, Z = z, Up = t.Shape.BankRise(u) + Lift / length });
        }

        /// <summary>Where its board stands: beside the way in. In a gully that is on the side of the rock, past everybody who rides on down it.</summary>
        public static void Board(in SnowTunnel t, out double x, out double z, out bool right)
        {
            if (t.Place == SnowTunnelPlace.Ridge)
            {
                right = t.Dir > 0;
                z = t.TopZ - 12;
                x = t.CentreX(z) + t.Dir * 7.5 * SnowTunnel.Widen(t.Drift(z));
                return;
            }
            right = (TerrainFeatures.Hash(t.Seed, t.Key, 0, SaltSnowTunnelLook) & 0x100) != 0;
            z = t.TopZ - 6;
            x = t.CentreX(z) + (right ? 6.5 : -6.5) * SnowTunnel.Widen(t.Drift(z));
        }

        #endregion
    }
}
