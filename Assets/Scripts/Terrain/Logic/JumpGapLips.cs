using System;
using System.Collections.Generic;
using Shredsquatch.Sleighs;

namespace Shredsquatch.Terrain
{
    /// <summary>One small ramp of snow built for a jump gap, in course metres. Its frame is along (0 at the lip, less before it) and across.</summary>
    public struct JumpGapLip
    {
        public JumpGapLook Look;

        /// <summary>The middle of the lip, and the way it is ridden (a unit).</summary>
        public double X, Z, DirX, DirZ;

        /// <summary>Half the deck's width, how long it is from its foot to the lip, how high the lip stands over the snow, and the metres to clear from it (m).</summary>
        public double HalfWidth, Run, Rise, Gap;

        /// <summary>The gap's lap, lane and number (JumpGap).</summary>
        public int Cycle, Lane, Index;

        /// <summary>A number of its own, for its little differences.</summary>
        public int Id;

        public CourseSection Section;

        /// <summary>What there is to come down on past it, on the same axis.</summary>
        public JumpGapLanding Landing;

        /// <summary>How far over the snow the deck is at a share of the way up it: 0 at the foot, 1 at the lip.</summary>
        public double HeightAt(double t) => Rise * t * t;

        public double Along(double x, double z) => (x - X) * DirX + (z - Z) * DirZ;
        public double Across(double x, double z) => (x - X) * DirZ - (z - Z) * DirX;

        public void At(double along, double across, out double x, out double z)
        {
            x = X + DirX * along + DirZ * across;
            z = Z + DirZ * along - DirX * across;
        }

        /// <summary>
        /// True on the ramp, on the way to it and where riders come down from it: beside it by so many metres, and so far above its foot and past its
        /// lip. Who asks for the whole of its ground (JumpGapLips.KeepBelow and more) is told of its landing to the end and of the way out of it too.
        /// </summary>
        public bool Near(double x, double z, double beside, double above, double below)
        {
            double a = Along(x, z);
            if (below >= JumpGapLips.KeepBelow && Landing.Exists) below = Math.Max(below, Landing.Far + JumpGapLips.RunOut);
            return a >= -Run - above && a <= below && Math.Abs(Across(x, z)) <= HalfWidth + Flare + beside + 0.12 * Math.Max(0, a);
        }

        /// <summary>The snow at its sides runs out this far (m).</summary>
        public const double Flare = 1.5;
    }

    /// <summary>
    /// The small ramps that are built for jump gaps, where a section has nothing of its own to jump from: five to a lane of the light show,
    /// the frozen lake, the couloir and the tree line, and one above the first of the cliffs. Each has something on its far side to land on
    /// (JumpGapLanding), found with it.
    ///
    /// Placed after everything else, each other layout asked one by one, so that nothing has to move for them: a ramp looks for a
    /// free place near where it is meant to be. Only the scattered things (TerrainFeatures.IsReserved, BlocksPark) keep off a ramp, and nothing
    /// here may ask those two. A pure function of the seed, the settings and the place, worked out once to a lane and kept.
    /// </summary>
    public static partial class JumpGapLips
    {
        /// <summary>Scattered things keep this far off beside a ramp and above it, and off the snow this far below its lip (m); park lines keep further.</summary>
        public const double KeepBeside = 2.5, KeepAbove = 22, KeepBelow = 46, ParkBeside = 10, ParkAbove = 40, ParkBelow = 70;

        /// <summary>The tree line's and the cliffs' lanes for this are this wide (m): two of the tree line's modules, one jump lane of the cliffs.</summary>
        public const int TreeModules = 2;

        /// <summary>A place looked at has to be free this far before a ramp's foot and past its lip (m).</summary>
        public const double RunIn = 18, Landing = 40;

        // ...where there is no room for that
        private const double ShortLanding = 28;

        public const int SaltPlace = 770, SaltLook = 771;

        private const int MemoLimit = 4000;

        private struct Place : IEquatable<Place>
        {
            public LayoutKey Of;
            public CourseSection Section;
            public int Cycle, Lane;
            public bool Belts;

            public bool Equals(Place o) => Section == o.Section && Cycle == o.Cycle && Lane == o.Lane && Belts == o.Belts && Of.Equals(o.Of);
            public override bool Equals(object obj) => obj is Place o && Equals(o);
            public override int GetHashCode() => unchecked(((Of.GetHashCode() * 397 ^ (int)Section) * 397 ^ Cycle) * 397 ^ Lane);
        }

        private static readonly object Gate = new object();
        private static readonly Dictionary<Place, JumpGapLip[]> Known = new Dictionary<Place, JumpGapLip[]>();
        private static readonly JumpGapLip[] None = new JumpGapLip[0];

        /// <summary>Whether the settings have jump gaps with ramps of their own.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections && s.JumpGaps;

        /// <summary>True for the sections that ramps are built in.</summary>
        public static bool BuildsIn(CourseSection section)
        {
            return section == CourseSection.LightShow || section == CourseSection.Lake || section == CourseSection.Couloir
                || section == CourseSection.TreeLine || section == CourseSection.Cliffs;
        }

        /// <summary>The lanes of a section whose ramps can stand between two course x.</summary>
        public static void LanesIn(int seed, CourseSection section, int cycle, double minX, double maxX, out int first, out int last)
        {
            switch (section)
            {
                case CourseSection.LightShow:
                    first = LightShowLayout.LaneOf(minX - 20);
                    last = LightShowLayout.LaneOf(maxX + 20);
                    return;
                case CourseSection.Lake:
                    first = LakeLayout.LaneOf(minX);
                    last = LakeLayout.LaneOf(maxX);
                    return;
                case CourseSection.Couloir:
                    const double spread = CourseMap.CouloirSway + CourseMap.GullyJitter + 12;
                    first = (int)Math.Floor((minX - CourseMap.GullyPitch - spread) / CourseMap.GullyPitch);
                    last = (int)Math.Ceiling((maxX + spread) / CourseMap.GullyPitch);
                    return;
                case CourseSection.TreeLine:
                    double top = CourseMap.SectionStart(CourseSection.TreeLine, cycle), sway = 2 * CourseMap.TreeSway + 8;
                    first = FloorDiv(CourseMap.LaneAt(seed, cycle, minX - sway, top), TreeModules) - 1;
                    last = FloorDiv(CourseMap.LaneAt(seed, cycle, maxX + sway, top), TreeModules) + 1;
                    return;
                default:
                    // The cliffs: one to each jump lane of the first lip
                    first = FloorDiv(CliffTerraces.WayBefore(seed, cycle, 0, minX - 30), 2);
                    last = FloorDiv(CliffTerraces.WayBefore(seed, cycle, 0, maxX + 30) + 1, 2);
                    return;
            }
        }

        /// <summary>Adds the ramps whose lip stands in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first), none of them twice.</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<JumpGapLip> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ) || !(maxX - minX < 1e5) || !(maxZ - minZ < 1e5) || maxZ <= CourseMap.HighCountryZ) return;

            int before = output.Count, c1 = CourseMap.CycleOf(maxZ);
            for (int cycle = CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)); cycle <= c1; cycle++)
            {
                for (int k = 0; k < Built.Length; k++)
                {
                    CourseSection section = Built[k];
                    if (CourseMap.SectionStart(section, cycle) >= maxZ || CourseMap.SectionEnd(section, cycle) <= minZ) continue;
                    LanesIn(seed, section, cycle, minX, maxX, out int first, out int last);
                    for (int lane = first; lane <= last; lane++)
                    {
                        foreach (JumpGapLip lip in Of(seed, s, section, cycle, lane))
                        {
                            if (lip.X < minX || lip.X >= maxX || lip.Z < minZ || lip.Z >= maxZ || Has(output, before, in lip)) continue;
                            output.Add(lip);
                        }
                    }
                }
            }
        }

        private static readonly CourseSection[] Built = { CourseSection.LightShow, CourseSection.Lake, CourseSection.Couloir, CourseSection.TreeLine, CourseSection.Cliffs };

        // Two lanes with one free place between them share the ramp there
        private static bool Has(List<JumpGapLip> lips, int from, in JumpGapLip lip)
        {
            for (int i = from; i < lips.Count; i++) if (lips[i].X == lip.X && lips[i].Z == lip.Z) return true;
            return false;
        }

        /// <summary>True where scattered things must not stand: at a ramp, on the way to it and where riders come down. Part of TerrainFeatures.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => TryNear(seed, s, x, z, KeepBeside, KeepAbove, KeepBelow, out _);

        /// <summary>IsReserved with more room, for park lines. Part of TerrainFeatures.BlocksPark.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z) => TryNear(seed, s, x, z, ParkBeside, ParkAbove, ParkBelow, out _);

        /// <summary>True on a ramp or on its landing, or within room metres of either.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double room)
        {
            return TryNear(seed, s, x, z, room, room, room, out _) || BlocksLanding(seed, s, x, z, room);
        }

        /// <summary>The ramp at (x, z), or that lies within so many metres of it (at most 100): to a side, down the hill of it, up the hill of it.</summary>
        public static bool TryNear(int seed, TerrainFeatureSettings s, double x, double z, double beside, double above, double below, out JumpGapLip lip)
        {
            lip = default;
            if (!Enabled(s) || !(z >= CourseMap.HighCountryZ) || !(z < 1e7) || !(Math.Abs(x) < 1e7)) return false;

            // No ramp stands within 40 m of either end of its section, and a landing may run on into the next: only the one z is in counts
            CourseSection section = CourseMap.SectionAt(z);
            if (!BuildsIn(section)) return false;
            int cycle = CourseMap.CycleOf(z);
            double reach = 14 + beside;
            LanesIn(seed, section, cycle, x - reach, x + reach, out int first, out int last);
            for (int lane = first; lane <= last; lane++)
            {
                foreach (JumpGapLip other in Of(seed, s, section, cycle, lane))
                {
                    if (!other.Near(x, z, beside, above, below)) continue;
                    lip = other;
                    return true;
                }
            }
            return false;
        }

        /// <summary>The ramps of a section's lane, down the hill. Shared by whoever asks: never written to.</summary>
        public static JumpGapLip[] Of(int seed, TerrainFeatureSettings s, CourseSection section, int cycle, int lane)
        {
            if (!Enabled(s) || !BuildsIn(section) || cycle < 0) return None;

            var place = new Place { Of = LayoutKey.For(seed, s), Section = section, Cycle = cycle, Lane = lane, Belts = s.SnowBelts };
            lock (Gate)
            {
                if (Known.TryGetValue(place, out JumpGapLip[] lips)) return lips;
            }
            // Worked out outside the lock, for the layouts it asks have locks of their own; two threads come to the same answer
            var found = new List<JumpGapLip>(5);
            Find(seed, s, section, cycle, lane, found);
            JumpGapLip[] made = found.Count == 0 ? None : found.ToArray();
            lock (Gate)
            {
                if (Known.Count >= MemoLimit) Known.Clear();
                Known[place] = made;
            }
            return made;
        }

        private static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((b - 1 - a) / b);

        #region Finding a place

        private static void Find(int seed, TerrainFeatureSettings s, CourseSection section, int cycle, int lane, List<JumpGapLip> output)
        {
            switch (section)
            {
                case CourseSection.LightShow: LightShow(seed, s, cycle, lane, output); break;
                case CourseSection.Lake: Lake(seed, s, cycle, lane, output); break;
                case CourseSection.Couloir: Couloir(seed, s, cycle, lane, output); break;
                case CourseSection.TreeLine: TreeLine(seed, s, cycle, lane, output); break;
                case CourseSection.Cliffs: AboveTheCliffs(seed, s, cycle, lane, output); break;
            }
        }

        private static JumpGapLip Lip(int seed, CourseSection section, int cycle, int lane, int index, JumpGapLook look, double half, double run, double rise, double gap)
        {
            return new JumpGapLip
            {
                Section = section, Cycle = cycle, Lane = lane, Index = index, Look = look, DirZ = 1,
                HalfWidth = half, Run = run, Rise = rise, Gap = gap,
                Id = (int)(TerrainFeatures.Hash(seed, lane * 8 + index, cycle * 16 + (int)section, SaltLook) >> 1)
            };
        }

        // Where in the light show: between two of its trails of coins, clear of the hoops and arches over the drive
        private static readonly double[] ShowV = { 140, 252, 364, 654, 760 };

        private static void LightShow(int seed, TerrainFeatureSettings s, int cycle, int lane, List<JumpGapLip> output)
        {
            double start = CourseMap.SectionStart(CourseSection.LightShow, cycle);
            // Across the drive from Santa's side of it
            double side = SleighLayout.Santa(seed, cycle, lane).Way.Offset > 0 ? -1 : 1;
            Func<double, double, bool> taken = (x, z) => LightShowLayout.BlocksRider(seed, s, x, z) || RailLineLayout.IsReserved(seed, s, x, z);
            for (int i = 0; i < ShowV.Length; i++)
            {
                JumpGapLip lip = Lip(seed, CourseSection.LightShow, cycle, lane, i, JumpGapLook.Candy, 1.9, 5.5, 1.15, 13);
                for (int t = 0; t < 18; t++)
                {
                    // 0, -4, 4, -8 ... down the drive from where it is meant to be: first with room for a long flight, then for a short one
                    double v = ShowV[i] + 4 * ((t % 9 + 1) / 2) * ((t % 9 & 1) == 0 ? 1 : -1);
                    lip.X = LightShowLayout.LaneX(lane) + LightShowLayout.DriveU(seed, cycle, lane, v) + 3.4 * side;
                    lip.Z = start + v;
                    Turn(ref lip, LightShowLayout.DriveU(seed, cycle, lane, v + 6) - LightShowLayout.DriveU(seed, cycle, lane, v - 6), 12);
                    if (!Clear(in lip, 0.6, RunIn, t < 9 ? 56 : 26, taken)) continue;
                    lip.Landing = FindLanding(seed, in lip, lane, taken);
                    output.Add(lip);
                    break;
                }
            }
        }

        // Above each of the four rows of thin ice, and one on the bank
        private static readonly double[] LakeRow = { 332, 416, 692, 776 };

        // So far above it, on ice that holds (m)
        private const double LakeBefore = 2;

        // A landing keeps this far off the safe way's middle (m)
        private const double SafeWay = 8;

        private static void Lake(int seed, TerrainFeatureSettings s, int cycle, int lane, List<JumpGapLip> output)
        {
            double start = CourseMap.SectionStart(CourseSection.Lake, cycle), middle = LakeLayout.LaneX(lane);

            // On ice that holds from end to end, off all that stands there, and out of the way everybody is led by
            Func<double, double, bool> taken = (x, z) => LakeLayout.ThinAt(seed, x, z) || LakeLayout.Blocks(seed, s, x, z) || RailLineLayout.IsReserved(seed, s, x, z)
                || SnowBeltLayout.TryNear(seed, s, x, z, 1, 0, 0, out _) || Math.Abs(LakeLayout.SafeX(seed, x, z) - x) < SafeWay;

            JumpGapLip shore = Lip(seed, CourseSection.Lake, cycle, lane, 0, JumpGapLook.SnowBank, 2.6, 6, 1.3, 14);
            if (Beside(seed, s, ref shore, middle, start, new[] { 92.0, 96, 88, 84 }, 70, false))
            {
                shore.Landing = FindLanding(seed, in shore, lane, taken);
                output.Add(shore);
            }

            for (int row = 0; row < LakeRow.Length; row++)
            {
                JumpGapLip lip = Lip(seed, CourseSection.Lake, cycle, lane, row + 1, JumpGapLook.SnowBank, 2.8, 7, 1.7, LakeLayout.LongestPatch + LakeBefore);
                if (!Beside(seed, s, ref lip, middle, start, new[] { LakeRow[row] - LakeBefore }, 132, true)) continue;
                lip.Landing = FindLanding(seed, in lip, lane, taken);
                output.Add(lip);
            }
        }

        // The free place nearest one that the dice name, to one side of the safe line or the other by turns
        private static bool Beside(int seed, TerrainFeatureSettings s, ref JumpGapLip lip, double middle, double start, double[] at, double most, bool thin)
        {
            double dice = TerrainFeatures.U01(seed, lip.Lane * 8 + lip.Index, lip.Cycle, SaltPlace);
            double wanted = middle + ((lip.Index + lip.Lane & 1) == 0 ? 1 : -1) * (28 + 44 * dice);
            double best = double.MaxValue;
            JumpGapLip found = lip;
            foreach (double v in at)
            {
                lip.Z = start + v;
                for (double u = -most; u <= most; u += 4)
                {
                    lip.X = middle + u;
                    double cost = Math.Abs(lip.X - wanted);
                    if (cost >= best || !OnLake(seed, s, in lip, thin)) continue;
                    best = cost;
                    found = lip;
                }
            }
            lip = found;
            return best < double.MaxValue;
        }

        private static bool OnLake(int seed, TerrainFeatureSettings s, in JumpGapLip lip, bool thin)
        {
            double half = lip.HalfWidth + JumpGapLip.Flare, to = thin ? 40 : lip.Gap + 26;
            for (double a = -lip.Run - RunIn; a <= to; a += 4)
            {
                double z = lip.Z + a;
                // The way everybody is led by stays open, and a gate through the thin ice is no place to be in the air over
                if (a <= 4 && Math.Abs(LakeLayout.SafeX(seed, lip.X, z) - lip.X) < half + 7) return false;
                for (double b = -half - 1; b <= half + 1; b += half + 1)
                {
                    if (thin && a >= LakeBefore && a < 40)
                    {
                        if (b == 0 && !LakeLayout.ThinAt(seed, lip.X, z) && a > 10 && a < 34) return false;
                        continue;
                    }
                    if (LakeLayout.ThinAt(seed, lip.X + b, z)) return false;
                }
            }
            // Off everything that is kept or stands there
            var areas = new List<LakeArea>();
            LakeLayout.AreasInRect(seed, lip.X - 60, lip.Z - 60, lip.X + 60, lip.Z + 90, areas);
            foreach (LakeArea area in areas)
            {
                if (area.StartZ > lip.Z + (thin ? 64 : lip.Gap + 26) || area.EndZ < lip.Z - lip.Run - RunIn) continue;
                if (Math.Abs(area.CentreX - lip.X) < area.HalfWidth + half + 2) return false;
            }
            for (double a = -lip.Run - RunIn; a <= 72; a += 4)
            {
                if (RailLineLayout.IsReserved(seed, s, lip.X, lip.Z + a) || SnowBeltLayout.TryNear(seed, s, lip.X, lip.Z + a, half, 0, 0, out _)) return false;
                if (LakeLayout.Blocks(seed, s, lip.X, lip.Z + a) && !LakeLayout.ThinAt(seed, lip.X, lip.Z + a)) return false;
            }
            return true;
        }

        // How far above the middle of a straight stretch the lip stands (m), and the first and the last place one may (v)
        private const double AboveStraight = 24, AboveBend = 14, CouloirFrom = 190, CouloirUntil = 1230;

        // Places tried up and down the hill from there, 6 m apart
        private const int Shifts = 11;

        private static void Couloir(int seed, TerrainFeatureSettings s, int cycle, int gully, List<JumpGapLip> output)
        {
            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
            // The gully is straight where its swing goes through the middle, twice in every one
            double phase = CourseMap.CouloirPhase(seed, cycle), length = CourseMap.CouloirSwayWavelength;
            Func<double, double, bool> taken = (x, z) => TerrainFeatures.IsReservedByTerrain(seed, s, x, z) || RailLineLayout.IsReserved(seed, s, x, z)
                || SnowTunnelLayout.IsReserved(seed, s, x, z) || SnowTunnelThrough.PastHoods(seed, x, z) != x || SnowBeltLayout.TryNear(seed, s, x, z, 2, 4, 4, out _);
            for (int turn = 0; turn < 4 && output.Count < 5; turn++)
            {
                // Where there is no room at enough of those, at the bends between them too, where it runs straight down the hill for a little
                // way, and then at both again with a shorter landing kept free
                double between = 0.5 * (turn & 1), above = (turn & 1) == 0 ? AboveStraight : AboveBend, landing = turn < 2 ? Landing : ShortLanding;
                int k0 = (int)Math.Ceiling((CouloirFrom + above) / (0.5 * length) + phase / Math.PI - between);
                for (int k = k0; output.Count < 5; k++)
                {
                    double straight = 0.5 * length * (k + between - phase / Math.PI);
                    if (straight - above > CouloirUntil) break;

                    JumpGapLip lip = Lip(seed, CourseSection.Couloir, cycle, gully, output.Count, JumpGapLook.WindLip, 2.8, 6.5, 1.35, 24);
                    if (!InGully(seed, ref lip, cycle, gully, start, straight - above, landing, taken)) continue;
                    if (turn < 2 || !NearOne(output, lip.Z)) output.Add(lip);
                }
            }
            // Numbered down the hill, and only then their landings, which take turns by the number
            output.Sort((p, q) => p.Z.CompareTo(q.Z));
            for (int i = 0; i < output.Count; i++)
            {
                JumpGapLip lip = output[i];
                lip.Index = i;
                lip.Landing = FindLanding(seed, in lip, gully, taken);
                output[i] = lip;
            }
        }

        // One of them stands there already: the next would be in its landing
        private static bool NearOne(List<JumpGapLip> lips, double z)
        {
            foreach (JumpGapLip lip in lips) if (Math.Abs(lip.Z - z) < 70) return true;
            return false;
        }

        private static bool InGully(int seed, ref JumpGapLip lip, int cycle, int gully, double start, double wanted, double landing, Func<double, double, bool> taken)
        {
            for (int t = 0; t < 3 * Shifts; t++)
            {
                // Up and down the straight first, then over to one side of the floor and the other
                double v = wanted + 6 * ((t % Shifts + 1) / 2) * ((t % Shifts & 1) == 0 ? 1 : -1);
                double off = t < Shifts ? 0 : t < 2 * Shifts ? 4 : -4;
                double z = start + v;
                lip.Z = z;
                lip.X = CourseMap.GullyCentreX(seed, cycle, gully, z) + off;
                Turn(ref lip, CourseMap.GullyCentreX(seed, cycle, gully, z + lip.Gap) - CourseMap.GullyCentreX(seed, cycle, gully, z - 8), lip.Gap + 8);
                if (Clear(in lip, 0.6, RunIn, landing, taken)) return true;
            }
            return false;
        }

        // The clearings between the tree line's segments: the lip at the upper edge of one
        private static void TreeLine(int seed, TerrainFeatureSettings s, int cycle, int lane, List<JumpGapLip> output)
        {
            double start = CourseMap.SectionStart(CourseSection.TreeLine, cycle);
            Func<double, double, bool> taken = (x, z) => RailLineLayout.IsReserved(seed, s, x, z) || SnowTunnelLayout.IsReserved(seed, s, x, z);
            var trunks = new List<TreeLineTree>();
            for (int k = 0; k < 5; k++)
            {
                JumpGapLip lip = Lip(seed, CourseSection.TreeLine, cycle, lane, k, JumpGapLook.Logs, 1.9, 5.5, 1.2, 16);
                double v = (k + 1) * CourseMap.TreeSegmentLength - 0.5 * CourseMap.TreeClearing + 1;
                lip.Z = start + v;
                int best = int.MaxValue, owner = lane;
                JumpGapLip found = lip;
                for (int t = 0; t < 2 * (TreeModules + 4); t++)
                {
                    // The whole landing free, or, where there is none such, the shorter one
                    if (t == TreeModules + 4 && best < int.MaxValue) break;
                    double landing = t < TreeModules + 4 ? Landing : ShortLanding;
                    // Its own modules, then the ones to either side
                    int one = t % (TreeModules + 4), over = one - TreeModules, which = over < 0 ? lane * TreeModules + one : (over & 1) == 0 ? lane * TreeModules - 1 - over / 2 : (lane + 1) * TreeModules + over / 2;
                    lip.X = CourseMap.LaneCentreX(seed, cycle, which, lip.Z);
                    lip.DirX = 0;
                    lip.DirZ = 1;
                    Turn(ref lip, CourseMap.LaneCentreX(seed, cycle, which, lip.Z + 40) - lip.X, 40);
                    // Down a corridor and on into the next one is better than among the columns of a glade, at either end of the clearing
                    int cost = (over < 0 ? 0 : 4) + (Corridor(seed, lip.X, lip.Z - 14) ? 0 : 1) + (Corridor(seed, lip.X, lip.Z + 40) ? 0 : 2);
                    if (cost >= best || !Clear(in lip, 0.4, RunIn, landing, taken)) continue;
                    best = cost;
                    found = lip;
                    owner = FloorDiv(which, TreeModules);
                }
                if (best == int.MaxValue) continue;

                // Between the trunks too. The dice are those of the lane whose module it is: two that share a place share what stands there
                trunks.Clear();
                CourseMap.TreesInRect(seed, found.X - 16, found.Z - 24, found.X + 16, found.Z + 56, trunks);
                found.Landing = FindLanding(seed, in found, owner, (x, z) => AtATrunk(trunks, x, z) || taken(x, z));
                output.Add(found);
            }
        }

        // A place looked at is off every trunk by this (m); the places lie closer than that to one another (StepAmongTrees)
        private const double OffTrunks = 0.6;

        private static bool AtATrunk(List<TreeLineTree> trunks, double x, double z)
        {
            foreach (TreeLineTree tree in trunks) if ((tree.X - x) * (tree.X - x) + (tree.Z - z) * (tree.Z - z) < OffTrunks * OffTrunks) return true;
            return false;
        }

        private static bool Corridor(int seed, double x, double z) => CourseMap.TryGetLane(seed, x, z, out TreeLineLane lane) && lane.Kind == TreeLineLaneKind.Tunnel;

        private static void AboveTheCliffs(int seed, TerrainFeatureSettings s, int cycle, int lane, List<JumpGapLip> output)
        {
            double start = CourseMap.SectionStart(CourseSection.Cliffs, cycle);
            CliffWay way = CliffTerraces.Way(seed, cycle, 0, 2 * lane + 1);
            JumpGapLip lip = Lip(seed, CourseSection.Cliffs, cycle, lane, 0, JumpGapLook.Logs, 2.6, 6, 1.2, 24);
            Func<double, double, bool> taken = (x, z) => TerrainFeatures.IsReservedByTerrain(seed, s, x, z) || RailLineLayout.IsReserved(seed, s, x, z)
                || SnowBeltLayout.TryNear(seed, s, x, z, 1, 0, 2, out _) || CragLayout.IsReserved(seed, s, x, z);
            for (int t = 0; t < 40; t++)
            {
                lip.Z = start + 84 + 4 * (t / 8);
                lip.X = way.X + 6 * ((t % 8 + 1) / 2) * ((t & 1) == 0 ? 1 : -1);
                if (!Clear(in lip, 1, RunIn, Landing, taken)) continue;
                lip.Landing = FindLanding(seed, in lip, lane, taken);
                output.Add(lip);
                return;
            }
        }

        private static void Turn(ref JumpGapLip lip, double across, double along)
        {
            double length = Math.Sqrt(across * across + along * along);
            lip.DirX = across / length;
            lip.DirZ = along / length;
        }

        // Nothing in the way of the ramp, of who comes to it and of who comes down from it
        private static bool Clear(in JumpGapLip lip, double beside, double above, double below, Func<double, double, bool> taken)
        {
            double half = lip.HalfWidth + beside;
            for (double a = -lip.Run - above; a <= below; a += 3)
            {
                for (int k = -1; k <= 1; k++)
                {
                    lip.At(a, k * half, out double x, out double z);
                    if (taken(x, z)) return false;
                }
            }
            return true;
        }

        #endregion
    }
}
