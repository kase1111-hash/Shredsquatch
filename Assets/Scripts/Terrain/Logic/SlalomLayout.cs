using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The slalom courses on groomed run segments, fixed by the seed: ten gates 30 m apart between
    /// a start and a finish arch. 55 % of the groomed segments from 3 to 19 roll for a course;
    /// down a stretch of rolled segments every other one keeps it, from the top, so two never run
    /// back to back. Every pole and arch post must stand on ground the terrain and the structures
    /// leave clear.
    /// Neither query ever calls TerrainFeatures.IsReserved or BlocksPark (they are part of them),
    /// nor LiftLayout.
    /// </summary>
    public static class SlalomLayout
    {
        /// <summary>Gates on a course.</summary>
        public const int GateCount = 10;
        /// <summary>Run segments a course may be in.</summary>
        public const int FirstSegment = 3, LastSegment = 19;
        /// <summary>The chance a groomed segment rolls a course.</summary>
        public const double Chance = 0.55;
        /// <summary>From the segment's top: the start line, the first gate, the gate spacing and the finish line.</summary>
        public const double StartOffset = 40, FirstGateOffset = 60, GateSpacing = 30, FinishOffset = 354;
        /// <summary>A gate's centre stands this far off the run's centre, alternating sides.</summary>
        public const double GateOffset = 4.5;
        /// <summary>A gate's poles stand this far either side of its centre.</summary>
        public const double GateHalfWidth = 3.0;
        /// <summary>A gate is passed within GateHalfWidth + PassTolerance of its centre (3.5 m).</summary>
        public const double PassTolerance = 0.5;
        /// <summary>The arches' posts stand this far either side of the run's centre.</summary>
        public const double BannerHalfWidth = 12;
        /// <summary>IsReserved: the corridor's half width, and the arches' (within ArchKeep of the start and finish lines).</summary>
        public const double CorridorHalfWidth = 10, ArchHalfWidth = 13, ArchKeep = 2, CorridorMargin = 4;
        /// <summary>BlocksPark: half width, and the margin above the start and below the finish.</summary>
        public const double BlockHalfWidth = 22, BlockMargin = 30;
        /// <summary>The par speed (m/s) the par time is reckoned at.</summary>
        public const double ParSpeed = 22;

        public const int SaltCourseOn = 210, SaltFirstSide = 211, SaltLook = 212;

        /// <summary>SlalomDirector's scan window from the rider: across, behind (uphill) and ahead (downhill, +z).</summary>
        public const double ScanSide = 300, ScanBehind = 100, ScanAhead = 600;
        /// <summary>The judge is armed for a course when the rider is this near above its start line and this near its centre.</summary>
        public const double ArmAbove = 80, ArmSide = 40;
        /// <summary>ScanDistance counts metres across this many times over, so the rider's own run wins over a run 288 m to the side.</summary>
        public const double ScanLateralWeight = 3;

        private const int MemoLimit = 20000;

        private static readonly object Gate = new object();
        private static readonly Dictionary<long, SlalomCourse> Memo = new Dictionary<long, SlalomCourse>();
        private static int _memoSeed;
        private static int _memoFlags = -1;
        private static TerrainFeatureSettings _memoSettings;

        /// <summary>True when the settings place courses at all.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Slalom && s.Runs;

        /// <summary>
        /// The course in this run segment, if one was rolled and fits. False when off (Enabled,
        /// Slalom, Runs), outside segments 3-19, or not a groomed segment.
        /// </summary>
        public static bool TryGetCourse(int seed, TerrainFeatureSettings s, int track, int segment, out SlalomCourse course)
        {
            course = null;
            if (!Enabled(s) || !Rolled(seed, s, track, segment)) return false;

            // No two courses back to back: down a stretch of rolled segments every other one
            // keeps its course, from the top
            int above = 0;
            while (Rolled(seed, s, track, segment - above - 1)) above++;
            if ((above & 1) == 1) return false;

            lock (Gate)
            {
                Reset(seed, s);
                long key = ((long)track << 32) | (uint)segment;
                if (!Memo.TryGetValue(key, out course))
                {
                    course = Build(seed, s, track, segment);
                    if (Memo.Count > MemoLimit) Memo.Clear();
                    Memo[key] = course;
                }
            }
            return course != null;
        }

        /// <summary>Appends every course whose corridor (BlocksPark's) meets the rectangle; returns how many were appended.</summary>
        public static int CoursesInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<SlalomCourse> into)
        {
            if (!Enabled(s) || into == null || !(maxX >= minX) || !(maxZ >= minZ)) return 0;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5) return 0;

            double reach = RunLayout.Meander + BlockHalfWidth;
            int t0 = RunLayout.TrackOf(minX - reach), t1 = RunLayout.TrackOf(maxX + reach);
            int g0 = Math.Max(FirstSegment, RunLayout.SegmentOf(minZ));
            int g1 = Math.Min(LastSegment, RunLayout.SegmentOf(maxZ));
            int added = 0;
            for (int t = t0; t <= t1; t++)
            {
                double centre = RunLayout.BaseX(t);
                if (centre + reach < minX || centre - reach > maxX) continue;
                for (int g = g0; g <= g1; g++)
                {
                    if (!TryGetCourse(seed, s, t, g, out SlalomCourse course)) continue;
                    if (course.FinishZ + BlockMargin < minZ || course.StartZ - BlockMargin > maxZ) continue;
                    into.Add(course);
                    added++;
                }
            }
            return added;
        }

        /// <summary>
        /// The course's corridor (+-10 m of the run centre from StartZ - 4 to FinishZ + 4, +-13 at
        /// the arches). Part of TerrainFeatures.IsReserved. False when slalom is off (Enabled,
        /// Slalom, Runs).
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (!Enabled(s) || !InBand(wx, CorridorHalfWidth + 3)) return false;
            if (!TryGetCourse(seed, s, RunLayout.TrackOf(wx), RunLayout.SegmentOf(wz), out SlalomCourse c)) return false;
            if (wz < c.StartZ - CorridorMargin || wz > c.FinishZ + CorridorMargin) return false;

            double dx = Math.Abs(wx - c.CentreX(wz));
            if (dx <= CorridorHalfWidth) return true;
            bool atArch = Math.Abs(wz - c.StartZ) <= ArchKeep || Math.Abs(wz - c.FinishZ) <= ArchKeep;
            return atArch && dx <= ArchHalfWidth;
        }

        /// <summary>+-22 m of the run centre from StartZ - 30 to FinishZ + 30: park lines keep off. Part of TerrainFeatures.BlocksPark.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (!Enabled(s) || !InBand(wx, BlockHalfWidth)) return false;
            if (!TryGetCourse(seed, s, RunLayout.TrackOf(wx), RunLayout.SegmentOf(wz), out SlalomCourse c)) return false;
            if (wz < c.StartZ - BlockMargin || wz > c.FinishZ + BlockMargin) return false;
            return Math.Abs(wx - c.CentreX(wz)) <= BlockHalfWidth;
        }

        /// <summary>How near a course's start is for showing it: ScanLateralWeight times the metres across plus the metres along.</summary>
        public static double ScanDistance(double riderX, double riderZ, SlalomCourse course)
        {
            return ScanLateralWeight * Math.Abs(riderX - course.CentreX(course.StartZ)) + Math.Abs(riderZ - course.StartZ);
        }

        /// <summary>
        /// One step of choosing which found courses the director's few pole sets show. shown holds
        /// each set's course (null = free); locked marks sets that may not be taken (the course being
        /// ridden). Picks the nearest found course no set shows (ScanDistance) and returns the set
        /// for it: the first free set, else the unlocked set whose course is farthest when the pick is
        /// nearer than that course; -1 (best null) when nothing should change. A course taken back is
        /// never nearer than the one put in its place, so repeated steps settle.
        /// </summary>
        public static int NextShown(double riderX, double riderZ, List<SlalomCourse> found, SlalomCourse[] shown, bool[] locked,
            out SlalomCourse best)
        {
            best = null;
            if (found == null || shown == null) return -1;

            double bestDistance = double.MaxValue;
            for (int f = 0; f < found.Count; f++)
            {
                SlalomCourse course = found[f];
                if (course == null || IndexOf(shown, course) >= 0) continue;
                double distance = ScanDistance(riderX, riderZ, course);
                if (distance < bestDistance)
                {
                    best = course;
                    bestDistance = distance;
                }
            }
            if (best == null) return -1;

            for (int i = 0; i < shown.Length; i++)
            {
                if (shown[i] == null) return i;
            }

            int farthest = -1;
            double farthestDistance = double.MinValue;
            for (int i = 0; i < shown.Length; i++)
            {
                if (locked != null && i < locked.Length && locked[i]) continue;
                double distance = ScanDistance(riderX, riderZ, shown[i]);
                if (distance > farthestDistance)
                {
                    farthest = i;
                    farthestDistance = distance;
                }
            }
            if (farthest < 0 || !(bestDistance < farthestDistance))
            {
                best = null;
                return -1;
            }
            return farthest;
        }

        // The set showing the course (the same track and segment), or -1
        private static int IndexOf(SlalomCourse[] shown, SlalomCourse course)
        {
            for (int i = 0; i < shown.Length; i++)
            {
                SlalomCourse s = shown[i];
                if (s != null && s.Track == course.Track && s.Segment == course.Segment) return i;
            }
            return -1;
        }

        // Within half (plus the run's wander) of the track's base line: no course reaches further
        private static bool InBand(double x, double half)
        {
            if (double.IsNaN(x) || Math.Abs(x) > 1e7) return false;
            return Math.Abs(x - RunLayout.BaseX(RunLayout.TrackOf(x))) <= half + RunLayout.Meander;
        }

        private static bool Groomed(int seed, TerrainFeatureSettings s, int track, int segment)
        {
            RunKind kind = RunLayout.KindOf(seed, s, track, segment);
            return kind == RunKind.Open || kind == RunKind.Fenced || kind == RunKind.Lit;
        }

        private static bool Rolled(int seed, TerrainFeatureSettings s, int track, int segment)
        {
            return segment >= FirstSegment && segment <= LastSegment && Groomed(seed, s, track, segment)
                && TerrainFeatures.U01(seed, track, segment, SaltCourseOn) < Chance;
        }

        private static SlalomCourse Build(int seed, TerrainFeatureSettings s, int track, int segment)
        {
            int firstSide = TerrainFeatures.U01(seed, track, segment, SaltFirstSide) < 0.5 ? 1 : -1;
            int look = Math.Min(3, (int)(TerrainFeatures.U01(seed, track, segment, SaltLook) * 4));
            var course = new SlalomCourse(seed, track, segment, firstSide, look);

            // Every pole and both arches' posts on clear ground
            for (int k = 0; k < GateCount; k++)
            {
                double z = course.GateZ(k), x = course.GateX(k);
                if (Bad(seed, s, x - GateHalfWidth, z) || Bad(seed, s, x + GateHalfWidth, z)) return null;
            }
            for (int end = 0; end < 2; end++)
            {
                double z = end == 0 ? course.StartZ : course.FinishZ;
                double centre = course.CentreX(z);
                if (Bad(seed, s, centre - BannerHalfWidth, z) || Bad(seed, s, centre + BannerHalfWidth, z)) return null;
            }
            return course;
        }

        private static bool Bad(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return TerrainFeatures.IsReservedByTerrain(seed, s, x, z) || StructureLayout.BlocksPark(seed, s, x, z);
        }

        // The memo holds one seed and settings at a time; a different pair starts it over
        private static void Reset(int seed, TerrainFeatureSettings s)
        {
            int flags = Flags(s);
            if (seed == _memoSeed && flags == _memoFlags && SameChances(s, _memoSettings)) return;
            Memo.Clear();
            _memoSeed = seed;
            _memoFlags = flags;
            _memoSettings = Copy(s);
        }

        private static int Flags(TerrainFeatureSettings s)
        {
            return (s.Enabled ? 1 : 0) | (s.Rollers ? 2 : 0) | (s.Chutes ? 4 : 0) | (s.Drops ? 8 : 0)
                | (s.ParkLines ? 16 : 0) | (s.Cliffs ? 32 : 0) | (s.Runs ? 64 : 0) | (s.Glacier ? 128 : 0)
                | (s.Structures ? 256 : 0) | (s.Relief ? 512 : 0) | (s.Sections ? 1024 : 0) | (s.RollerGrowth ? 2048 : 0)
                | (s.Lifts ? 4096 : 0) | (s.Slalom ? 8192 : 0) | (s.BigRides ? 16384 : 0) | (s.SnowTunnels ? 32768 : 0)
                | (s.Hills ? 65536 : 0);
        }

        private static bool SameChances(TerrainFeatureSettings a, TerrainFeatureSettings b)
        {
            return b != null && a.ChuteLaneChance == b.ChuteLaneChance && a.DropChanceForest == b.DropChanceForest
                && a.DropChanceExtreme == b.DropChanceExtreme && a.CliffChanceForest == b.CliffChanceForest
                && a.CliffChanceExtreme == b.CliffChanceExtreme && a.ParkLineChance == b.ParkLineChance
                && a.CabinChance == b.CabinChance && a.LodgeChance == b.LodgeChance;
        }

        private static TerrainFeatureSettings Copy(TerrainFeatureSettings s)
        {
            return new TerrainFeatureSettings
            {
                Enabled = s.Enabled, Rollers = s.Rollers, Chutes = s.Chutes, Drops = s.Drops, ParkLines = s.ParkLines,
                Cliffs = s.Cliffs, Runs = s.Runs, Glacier = s.Glacier, Structures = s.Structures, Relief = s.Relief,
                Sections = s.Sections, RollerGrowth = s.RollerGrowth, Lifts = s.Lifts, Slalom = s.Slalom, BigRides = s.BigRides, SnowTunnels = s.SnowTunnels, Hills = s.Hills,
                ChuteLaneChance = s.ChuteLaneChance, DropChanceForest = s.DropChanceForest,
                DropChanceExtreme = s.DropChanceExtreme, CliffChanceForest = s.CliffChanceForest,
                CliffChanceExtreme = s.CliffChanceExtreme, ParkLineChance = s.ParkLineChance,
                CabinChance = s.CabinChance, LodgeChance = s.LodgeChance
            };
        }
    }
}
