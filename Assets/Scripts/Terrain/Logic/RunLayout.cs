using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>What a stretch of a run track is.</summary>
    public enum RunKind
    {
        None,       // no run here: ordinary mountain
        Open,       // a groomed run: trees cleared, a trail sign at the top
        Fenced,     // a groomed run with orange slope fencing along stretches of its edges
        Lit,        // a groomed run with strings of coloured lights along its edges
        TreeRun     // a narrow corridor through the trees, lined with trees (Forest and Extreme only)
    }

    /// <summary>Trail difficulty, as the trail signs show it.</summary>
    public enum RunDifficulty
    {
        Green,          // green circle
        Blue,           // blue square
        Black,          // black diamond
        DoubleBlack     // two black diamonds
    }

    /// <summary>One stretch of one run track.</summary>
    public struct RunSegment
    {
        public int Track;
        public int Index;
        public RunKind Kind;

        /// <summary>Where this stretch of run begins and ends (a tree run's corridor stops short of both ends).</summary>
        public double StartZ;
        public double EndZ;

        /// <summary>The top of a run: the stretch above is not part of it. Trail signs go here.</summary>
        public bool StartsRun;

        public RunDifficulty Difficulty;

        public bool IsGroomed => Kind == RunKind.Open || Kind == RunKind.Fenced || Kind == RunKind.Lit;
    }

    /// <summary>One of the trees that line a tree run's corridor (TreeRunEdgeTrees).</summary>
    public struct TreeRunTree
    {
        /// <summary>World position of the trunk.</summary>
        public double X;
        public double Z;

        /// <summary>-1 on the corridor's left (smaller x), +1 on its right.</summary>
        public int Side;

        public float Scale;

        /// <summary>Turn about the trunk, degrees.</summary>
        public float Yaw;

        /// <summary>0-1: which kind of tree (the caller maps it onto its prefabs).</summary>
        public float Pick;
    }

    /// <summary>
    /// The ski runs, as pure functions of world position (plus the seed and settings), like
    /// TerrainFeatures. A run track follows every chute-lane boundary (x = 144 + 288 k), where no
    /// chute floor can reach, wandering a few metres either way. Each track is cut into 384 m
    /// segments, and each segment is ordinary mountain or a run: a 32 m groomed run (open, fenced
    /// or lit) or a 10 m tree run. Runs keep off the glacier.
    ///
    /// Groomed runs and tree-run corridors are cleared of the scattered trees (ClearsTrees), and so
    /// are the funnels that lead into and out of a tree run. The fences, lights, tree-run edge
    /// trees and trail signs are built from these segments.
    /// </summary>
    public static class RunLayout
    {
        public const double TrackPitch = TerrainFeatures.LanePitch;    // 288
        public const double SegmentLength = 384;

        /// <summary>A groomed run's half width: 32 m of open snow.</summary>
        public const double HalfWidth = 16;
        public const double Meander = 6;
        public const double MeanderWavelength = 520;

        /// <summary>A tree run's half width: a 10 m corridor that winds more.</summary>
        public const double TreeRunHalfWidth = 5;
        public const double TreeRunMeander = 8;
        public const double TreeRunWavelength = 160;

        /// <summary>A tree run's corridor stops this far short of each end of its segment.</summary>
        public const double TreeRunInset = 32;

        /// <summary>Scattered trees keep this far outside a groomed run's edge.</summary>
        public const double TreeClearance = 2;

        /// <summary>... and this far outside a tree run's edge (its own edge rows stand just beyond).</summary>
        public const double TreeRunClearance = 1.5;

        /// <summary>
        /// Above a tree run's entry and below its exit the cleared ground widens by this much (each
        /// side) over the inset, so a rider can find the way in and nothing stands in the way out.
        /// </summary>
        public const double TreeRunApronFlare = 8;

        /// <summary>A tree run's edge trees stand this far from its centre line, plus up to EdgeTreeJitter.</summary>
        public const double EdgeTreeOffset = TreeRunHalfWidth + TreeRunClearance + 0.3;
        public const double EdgeTreeJitter = 1.5;

        /// <summary>Spacing of the edge trees along each side of a tree run.</summary>
        public const double EdgeTreeSpacingMin = 6;
        public const double EdgeTreeSpacingMax = 9;

        public const float EdgeTreeScaleMin = 1.0f;
        public const float EdgeTreeScaleMax = 1.4f;

        /// <summary>No runs in the spawn area.</summary>
        public const double FirstZ = TerrainFeatures.FullZ;

        public const int SaltKind = 51;
        public const int SaltPhase = 52;
        public const int SaltTreePhase = 53;
        public const int SaltEdgeOffset = 54;
        public const int SaltEdgeLook = 55;
        public const int SaltEdgeEntry = 56;

        /// <summary>Salt for the edge trees' spacing (0x5A1A is set aside for tree-run edges).</summary>
        public const int SaltEdgeSpacing = 0x5A1A;

        // The most stations a side of one tree run can have (320 m at the closest spacing, with room to spare)
        private const int MaxEdgeStations = 64;

        private const double ForestStartZ = 2000;
        private const double ExtremeStartZ = 5000;
        private const double DoubleBlackZ = 7500;

        public static bool Enabled(TerrainFeatureSettings s)
        {
            return s != null && s.Enabled && s.Runs;
        }

        /// <summary>The track nearest to x (track k follows x = 144 + 288 k).</summary>
        public static int TrackOf(double x)
        {
            return (int)Math.Floor(x / TrackPitch);
        }

        /// <summary>The line track k wanders about.</summary>
        public static double BaseX(int track)
        {
            return (track + 0.5) * TrackPitch;
        }

        public static int SegmentOf(double z)
        {
            return (int)Math.Floor(z / SegmentLength);
        }

        /// <summary>The centre line of a groomed run on track k at z.</summary>
        public static double CentreX(int seed, int track, double z)
        {
            double phase = 2 * Math.PI * TerrainFeatures.U01(seed, track, 0, SaltPhase);
            return BaseX(track) + Meander * Math.Sin(2 * Math.PI * z / MeanderWavelength + phase);
        }

        /// <summary>The centre line of a tree run on track k at z (it winds more than a groomed run).</summary>
        public static double TreeRunCentreX(int seed, int track, double z)
        {
            double phase = 2 * Math.PI * TerrainFeatures.U01(seed, track, 0, SaltTreePhase);
            return BaseX(track) + TreeRunMeander * Math.Sin(2 * Math.PI * z / TreeRunWavelength + phase);
        }

        /// <summary>The difficulty signed at z: green near the top, then blue, black and double black.</summary>
        public static RunDifficulty DifficultyAt(double z)
        {
            if (z < ForestStartZ) return RunDifficulty.Green;
            if (z < ExtremeStartZ) return RunDifficulty.Blue;
            return z < DoubleBlackZ ? RunDifficulty.Black : RunDifficulty.DoubleBlack;
        }

        /// <summary>What segment (track, index) of the run tracks is.</summary>
        public static RunKind KindOf(int seed, TerrainFeatureSettings s, int track, int segment)
        {
            if (!Enabled(s)) return RunKind.None;

            double top = segment * SegmentLength;
            double bottom = top + SegmentLength;
            if (top < FirstZ || GlacierLayout.BlocksFeatures(s, bottom)) return RunKind.None;

            double centre = top + SegmentLength * 0.5;
            double u = TerrainFeatures.U01(seed, track, segment, SaltKind);

            // Weights: none, open, fenced, lit, tree run. Fences near the top, lights lower down
            if (centre < ForestStartZ) return Pick(u, 0.30, 0.30, 0.40, 0.00);
            if (centre < ExtremeStartZ) return Pick(u, 0.30, 0.15, 0.25, 0.10);
            return Pick(u, 0.30, 0.10, 0.15, 0.25);
        }

        /// <summary>The whole of segment (track, index): its kind, extent, difficulty and whether a run starts there.</summary>
        public static RunSegment Segment(int seed, TerrainFeatureSettings s, int track, int index)
        {
            var segment = new RunSegment
            {
                Track = track,
                Index = index,
                Kind = KindOf(seed, s, track, index)
            };

            double inset = segment.Kind == RunKind.TreeRun ? TreeRunInset : 0;
            segment.StartZ = index * SegmentLength + inset;
            segment.EndZ = (index + 1) * SegmentLength - inset;

            if (segment.Kind == RunKind.TreeRun)
            {
                segment.StartsRun = true;   // every tree run is a corridor of its own
                RunDifficulty difficulty = DifficultyAt(segment.StartZ);
                segment.Difficulty = difficulty < RunDifficulty.Black ? RunDifficulty.Black : difficulty;
            }
            else if (segment.IsGroomed)
            {
                RunKind above = KindOf(seed, s, track, index - 1);
                segment.StartsRun = !(above == RunKind.Open || above == RunKind.Fenced || above == RunKind.Lit);
                segment.Difficulty = DifficultyAt(segment.StartZ);
            }

            return segment;
        }

        /// <summary>
        /// What is under world (x, z): the kind of run (None off any run or beyond its edges is
        /// not checked here), with the track and the run's centre line at z.
        /// </summary>
        public static RunKind KindAt(int seed, TerrainFeatureSettings s, double x, double z, out int track, out double centreX)
        {
            track = TrackOf(x);
            centreX = BaseX(track);

            RunKind kind = KindOf(seed, s, track, SegmentOf(z));
            if (kind == RunKind.None) return kind;

            if (kind == RunKind.TreeRun)
            {
                double top = SegmentOf(z) * SegmentLength;
                if (z < top + TreeRunInset || z >= top + SegmentLength - TreeRunInset) return RunKind.None;
                centreX = TreeRunCentreX(seed, track, z);
                return kind;
            }

            centreX = CentreX(seed, track, z);
            return kind;
        }

        /// <summary>True on the snow of a run: within a groomed run's or a tree run's edges.</summary>
        public static bool IsOnRun(int seed, TerrainFeatureSettings s, double x, double z)
        {
            RunKind kind = KindAt(seed, s, x, z, out _, out double centre);
            if (kind == RunKind.None) return false;
            return Math.Abs(x - centre) <= (kind == RunKind.TreeRun ? TreeRunHalfWidth : HalfWidth);
        }

        /// <summary>True on the snow of a groomed run (open, fenced or lit): no ground scatter there.</summary>
        public static bool IsOnGroomedRun(int seed, TerrainFeatureSettings s, double x, double z)
        {
            RunKind kind = KindAt(seed, s, x, z, out _, out double centre);
            return (kind == RunKind.Open || kind == RunKind.Fenced || kind == RunKind.Lit)
                && Math.Abs(x - centre) <= HalfWidth;
        }

        /// <summary>
        /// True where the scattered trees (and rocks) must not stand: on a run and just beside it,
        /// and in the funnels that lead into a tree run's corridor and out of it.
        /// </summary>
        public static bool ClearsTrees(int seed, TerrainFeatureSettings s, double x, double z)
        {
            int track = TrackOf(x);
            int index = SegmentOf(z);
            RunKind kind = KindOf(seed, s, track, index);
            if (kind == RunKind.None) return false;

            if (kind != RunKind.TreeRun)
            {
                return Math.Abs(x - CentreX(seed, track, z)) < HalfWidth + TreeClearance;
            }

            double start = index * SegmentLength + TreeRunInset;
            double end = (index + 1) * SegmentLength - TreeRunInset;
            double clear = TreeRunHalfWidth + TreeRunClearance;
            if (z < start) clear += TreeRunApronFlare * (start - z) / TreeRunInset;
            else if (z >= end) clear += TreeRunApronFlare * (z - end) / TreeRunInset;
            return Math.Abs(x - TreeRunCentreX(seed, track, z)) < clear;
        }

        /// <summary>
        /// Adds the trees that line the tree runs and stand inside the world rectangle
        /// [minX, maxX) x [minZ, maxZ) to output (not cleared first) and returns how many it added.
        ///
        /// Each side of a corridor has a row of trees every EdgeTreeSpacingMin to EdgeTreeSpacingMax
        /// metres, from its entry to its exit, EdgeTreeOffset to EdgeTreeOffset + EdgeTreeJitter from
        /// the centre line, so the corridor reads as a lane cut through thick forest. Every tree is
        /// a pure function of the seed and its run, so neighbouring chunks agree on the rows and each
        /// tree is in exactly one chunk's rectangle. The caller skips reserved ground.
        /// </summary>
        public static int TreeRunEdgeTrees(int seed, TerrainFeatureSettings s, double minX, double minZ,
            double maxX, double maxZ, List<TreeRunTree> output)
        {
            if (!Enabled(s) || output == null) return 0;

            double reach = TreeRunMeander + EdgeTreeOffset + EdgeTreeJitter + 1;
            int t0 = TrackOf(minX - reach);
            int t1 = TrackOf(maxX + reach);
            int s0 = SegmentOf(minZ);
            int s1 = SegmentOf(maxZ);

            int added = 0;
            for (int track = t0; track <= t1; track++)
            {
                double baseX = BaseX(track);
                if (baseX + reach < minX || baseX - reach >= maxX) continue;

                for (int index = s0; index <= s1; index++)
                {
                    if (KindOf(seed, s, track, index) != RunKind.TreeRun) continue;

                    double start = index * SegmentLength + TreeRunInset;
                    double end = (index + 1) * SegmentLength - TreeRunInset;
                    if (end <= minZ || start >= maxZ) continue;

                    for (int side = -1; side <= 1; side += 2)
                    {
                        added += AddEdgeRow(seed, track, index, side, start, end, minX, minZ, maxX, maxZ, output);
                    }
                }
            }
            return added;
        }

        private static int AddEdgeRow(int seed, int track, int index, int side, double start, double end,
            double minX, double minZ, double maxX, double maxZ, List<TreeRunTree> output)
        {
            int row = (index * 2 + (side > 0 ? 1 : 0)) * MaxEdgeStations;
            int added = 0;

            // The first pair of trees stands at the entry, like a gate
            double z = start + 3 * TerrainFeatures.U01(seed, track, row, SaltEdgeEntry);
            for (int k = 0; k < MaxEdgeStations && z <= end; k++)
            {
                int station = row + k;
                double offset = EdgeTreeOffset + EdgeTreeJitter * TerrainFeatures.U01(seed, track, station, SaltEdgeOffset);
                double x = TreeRunCentreX(seed, track, z) + side * offset;

                if (x >= minX && x < maxX && z >= minZ && z < maxZ)
                {
                    uint look = TerrainFeatures.Hash(seed, track, station, SaltEdgeLook);
                    output.Add(new TreeRunTree
                    {
                        X = x,
                        Z = z,
                        Side = side,
                        Scale = EdgeTreeScaleMin + (EdgeTreeScaleMax - EdgeTreeScaleMin) * ((look & 0xFF) / 255f),
                        Yaw = 360f * (((look >> 8) & 0xFF) / 256f),
                        Pick = ((look >> 16) & 0xFFFF) / 65536f
                    });
                    added++;
                }

                z += EdgeTreeSpacingMin + (EdgeTreeSpacingMax - EdgeTreeSpacingMin)
                    * TerrainFeatures.U01(seed, track, station, SaltEdgeSpacing);
            }
            return added;
        }

        /// <summary>
        /// Adds every run segment (Kind not None) that may overlap the world rectangle to output (not
        /// cleared first) and returns how many it added.
        /// </summary>
        public static int SegmentsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ,
            double maxX, double maxZ, List<RunSegment> output)
        {
            if (!Enabled(s)) return 0;

            // Widest reach of a track from its base line: a groomed run plus its clearance and wander
            double reach = HalfWidth + TreeClearance + Meander + 2;
            int t0 = TrackOf(minX - reach);
            int t1 = TrackOf(maxX + reach);
            int s0 = SegmentOf(minZ);
            int s1 = SegmentOf(maxZ);

            int added = 0;
            for (int track = t0; track <= t1; track++)
            {
                double baseX = BaseX(track);
                if (baseX + reach < minX || baseX - reach > maxX) continue;

                for (int index = s0; index <= s1; index++)
                {
                    RunSegment segment = Segment(seed, s, track, index);
                    if (segment.Kind == RunKind.None || segment.EndZ <= minZ || segment.StartZ >= maxZ) continue;
                    output.Add(segment);
                    added++;
                }
            }
            return added;
        }

        private static RunKind Pick(double u, double none, double open, double fenced, double lit)
        {
            if (u < none) return RunKind.None;
            u -= none;
            if (u < open) return RunKind.Open;
            u -= open;
            if (u < fenced) return RunKind.Fenced;
            u -= fenced;
            if (u < lit) return RunKind.Lit;
            return RunKind.TreeRun;
        }
    }
}
