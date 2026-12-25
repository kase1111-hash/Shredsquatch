using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Props;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where the ground items stand, and the two models a chunk draws them with: rock outcrops
    /// with earth skirts out on the open mountain (more on crests and in the Extreme zone),
    /// stumps and half-sunk logs on the margins of the groomed runs (between the run's tree
    /// clearing and the forest bands' first row), and split-rail fences along the open runs.
    /// Brown wood and warm grey rock, so the slopes are not all white. In the course's couloir the
    /// outcrops give way to fallen boulders on the gully floors, clear of each gully's centre line;
    /// the other sections marked NoScatter (CourseMap) hold none of either.
    ///
    /// Placement is a pure function of the seed and world position (TerrainFeatures.Hash with
    /// salts 131-139, and 160-163 for the couloir's boulders, never the generator's seeded
    /// stream). An outcrop or a couloir boulder belongs to the chunk its
    /// anchor is in (its whole footprint stays inside its 64 m cell), a stump group or a log to
    /// the chunk its station's anchor is in, and a fence span to the chunk its first post is in,
    /// so neighbouring chunks never both build one. Every item keeps off reserved ground
    /// (TerrainFeatures.IsReserved, which holds the cabins and lodges), off the runs, off the
    /// glacier's ice, off the start lane (PropLayout's rule over its whole extent) and off
    /// whatever the caller's blocked test says (the chunk's park features, props and rails, its
    /// coins, the neighbours' props). No UnityEngine: the generator hands in the grove cover,
    /// the blocked test and the snow's height as callbacks, all at world positions.
    /// </summary>
    public static class GroundItemsLayout
    {
        #region Contract

        /// <summary>Outcrops: one may stand in each 64 m cell (lined up with the chunk edges).</summary>
        public const double OutcropCell = 64;

        /// <summary>The chance a cell holds an outcrop, by zone, and the extra chance on a crest.</summary>
        public const double OutcropChanceTutorial = 0.12;
        public const double OutcropChanceForest = 0.25;
        public const double OutcropChanceExtreme = 0.45;
        public const double CrestBonus = 0.35;

        /// <summary>
        /// A crest: the terrain features' height (TerrainFeatures.HeightOffset) stands more than
        /// CrestConvexity above the mean of the four points CrestReach away.
        /// </summary>
        public const double CrestConvexity = 0.25;
        public const double CrestReach = 10;

        /// <summary>
        /// No outcrop in a cell whose centre is this deep in a grove, nor in a cell that holds one
        /// of the forest's thickets (ForestLayout.HasThicket, on these same 64 m cells and with
        /// the same grove cover), so the two never share a cell. A thicket asks for ThicketCover
        /// at its own centre, up to 19.2 m off the cell's in x and in z, so one can stand where
        /// the cell's centre is in the open.
        /// </summary>
        public const double GroveSkip = 0.6;

        /// <summary>
        /// The share of cells whose centre is not that deep in a grove: 53% (seed 42, chunks x -6
        /// to 6, 0.5 to 9 km, with the vegetation brief's stand-in for the grove noise). The
        /// chances above hold over all cells, as the brief measured them (2.0 / 2.9 / 5.0
        /// outcrops per chunk): the groves hold none, so a cell in the open rolls against them
        /// with its roll scaled by this, and holds an outcrop that much more often. The cells in
        /// the open that hold a thicket hold none either (6% of them, which leaves 50% of all
        /// cells), and this does not make up for them: that takes about 6% off the outcrops,
        /// which come to 1.8 / 2.7 / 4.2 per chunk measured the same way (with Relief off).
        /// </summary>
        public const double GladeShare = 0.53;

        /// <summary>
        /// An outcrop's whole footprint (skirt and grass included) keeps this far from any groomed
        /// run's centre line (outside the forest bands) and this far from a tree run's edge.
        /// </summary>
        public const double OutcropRunClear = 41;
        public const double OutcropTreeRunClear = 12;

        /// <summary>At most this many outcrops on one chunk.</summary>
        public const int MaxOutcropsPerChunk = 8;

        /// <summary>A cell that holds an outcrop tries this many spots in it for one that is clear.</summary>
        public const int OutcropSpots = 3;

        /// <summary>
        /// Stumps and logs: every one's whole footprint lies WoodNear to WoodFar from its groomed
        /// run's centre line, between the run's tree clearing (18 m) and the forest bands (22 m).
        /// </summary>
        public const double WoodNear = 18.5;
        public const double WoodFar = 21.0;

        /// <summary>A station every StationMin to StationMax metres down each side of a groomed run.</summary>
        public const double StationMin = 22;
        public const double StationMax = 40;

        /// <summary>What a station holds: a group of one to three stumps, a log, or (the rest) nothing.</summary>
        public const double StumpGroupShare = 0.60;
        public const double LogShare = 0.25;

        /// <summary>The stumps of a group stand this far apart down the run.</summary>
        public const double StumpSpacing = 1.6;

        /// <summary>A log lies within this many degrees of the run's direction.</summary>
        public const double LogTurn = 20;

        /// <summary>Fences: down both edges of an open run, this far from its centre line, a post every FenceSpan.</summary>
        public const double FenceOffset = 17.6;
        public const double FenceSpan = RailFenceArt.SpanLength;

        /// <summary>Fences come in stretches with gaps between them.</summary>
        public const double FenceStretchMin = 30;
        public const double FenceStretchMax = 90;
        public const double FenceGapMin = 30;
        public const double FenceGapMax = 100;

        /// <summary>What one chunk's ground items may cost to draw: parts (meshes) and triangles, both models together.</summary>
        public const int MaxParts = 8;
        public const int MaxTriangles = 5000;

        /// <summary>How far away the outcrops' rock and the rest are drawn (GroundDetail show distances).</summary>
        public const float RockShowDistance = 400f;
        public const float GroundShowDistance = 240f;

        /// <summary>
        /// Couloir boulders: a station every CouloirStation metres down the couloir (lined up
        /// across it), where each gully rolls once for each side of its centre line.
        /// </summary>
        public const double CouloirStation = 48;

        /// <summary>The chance a station holds a boulder on one side of a gully's centre line.</summary>
        public const double CouloirBoulderChance = 0.55;

        /// <summary>A couloir boulder's whole footprint keeps this far from its gully's centre line (m): the line down the middle is always clear.</summary>
        public const double CouloirCentreClear = 4;

        /// <summary>At most this many couloir boulders on one chunk: 12 x 414 = 4968 triangles, inside MaxTriangles.</summary>
        public const int MaxCouloirItemsPerChunk = 12;

        // Salts (TerrainFeatures.Hash/U01): 131-139 are the ground items'
        public const int SaltOutcropOn = 131;
        public const int SaltOutcropSpot = 132;
        public const int SaltOutcropLook = 133;
        public const int SaltWoodStation = 134;
        public const int SaltWoodKind = 135;
        public const int SaltWoodLook = 136;
        public const int SaltFenceStretch = 137;
        public const int SaltFenceGap = 138;

        // 160-163 are the couloir boulders' (the course's block)
        public const int SaltCouloirOn = 160;
        public const int SaltCouloirAlong = 161;
        public const int SaltCouloirAcross = 162;
        public const int SaltCouloirLook = 163;

        /// <summary>Every salt above but the couloir boulders', for the registry test.</summary>
        public static int[] Salts()
        {
            return new[]
            {
                SaltOutcropOn, SaltOutcropSpot, SaltOutcropLook, SaltWoodStation, SaltWoodKind, SaltWoodLook,
                SaltFenceStretch, SaltFenceGap
            };
        }

        /// <summary>The couloir boulders' salts, for the registry test.</summary>
        public static int[] CouloirSalts()
        {
            return new[] { SaltCouloirOn, SaltCouloirAlong, SaltCouloirAcross, SaltCouloirLook };
        }

        #endregion

        private const double ForestStartZ = 2000;
        private const double ExtremeStartZ = 5000;

        // Keys per edge of a segment (a side has fewer than 18 stations and 7 stretches)
        private const int MaxStations = 32;
        private const int MaxStretches = 32;

        // The first station comes WoodFirst to WoodFirst + StationMin below a segment's top
        private const double WoodFirst = 6;

        // Fences start FenceFirst to FenceFirst + FenceFirstJitter below the top (the trail sign
        // stands there) and stop FenceEndGap short of the bottom, as the run lining does
        private const double FenceFirst = 16;
        private const double FenceFirstJitter = 24;
        private const double FenceEndGap = 8;

        // Wood keeps this far inside its band, so rounding never puts a corner outside it
        private const double BandMargin = 0.02;

        // A couloir station's boulders stand up to half this either side of it down the slope (m),
        // only where the couloir is this fully there, and the gullies at a station are found by
        // looking this far apart across the slope (less than a gully is wide) and this far past the
        // chunk's edges (more than a gully's floor reaches from its middle)
        private const double CouloirAlong = 24;
        private const double CouloirPresence = 0.9;
        private const double CouloirProbeStep = 70;
        private const double CouloirProbeReach = 80;

        // Every this far down the chunk (and its last metre) is looked at for the couloir
        private const double CouloirLook = 32;

        // How fast a run's centre line can wander across (m per m down the slope)
        private const double MeanderSlope = 2 * Math.PI * RunLayout.Meander / RunLayout.MeanderWavelength;
        private const double TreeRunSlope = 2 * Math.PI * RunLayout.TreeRunMeander / RunLayout.TreeRunWavelength;

        #region Plan

        /// <summary>What an item is.</summary>
        public enum ItemKind
        {
            Outcrop,
            Stump,
            Log,
            Post
        }

        /// <summary>
        /// One item, at world (X, Z). Its footprint is the rectangle HalfLength along (DirX, DirZ)
        /// and HalfWidth across it either side of (X, Z) (a square for an outcrop and a stump, a
        /// post's own square for a post). Yaw turns an outcrop or a stump about the vertical
        /// (degrees, clockwise from above as Unity turns). A post with Spans carries the rails
        /// to the next post at (NextX, NextZ). Track and Side say which run's edge wood and
        /// fences line; Priority orders a chunk's outcrops (lowest kept first).
        /// </summary>
        public struct Item
        {
            public ItemKind Kind;
            public double X;
            public double Z;
            public int Variant;
            public double Yaw;
            public double DirX;
            public double DirZ;
            public double HalfLength;
            public double HalfWidth;
            public bool Spans;
            public double NextX;
            public double NextZ;
            public int Track;
            public int Side;
            public double Priority;
            /// <summary>An outcrop of bare boulders: no earth skirt and no grass round them (the couloir's floor boulders, on snow far above the forest).</summary>
            public bool Bare;
        }

        /// <summary>One of the four corners of an item's footprint (k = 0 to 3), world.</summary>
        public static void Corner(in Item item, int k, out double x, out double z)
        {
            double along = (k & 1) != 0 ? item.HalfLength : -item.HalfLength;
            double across = (k & 2) != 0 ? item.HalfWidth : -item.HalfWidth;
            x = item.X + item.DirX * along + item.DirZ * across;
            z = item.Z + item.DirZ * along - item.DirX * across;
        }

        /// <summary>
        /// Adds the ground items that belong to chunk (chunkX, chunkZ) to output (world positions,
        /// not cleared first) and returns how many: its outcrops (at most MaxOutcropsPerChunk,
        /// the likeliest first), its couloir boulders (at most MaxCouloirItemsPerChunk), then its
        /// stumps and logs, then its fence posts. cover gives the
        /// grove cover (0-1) at a world point, the one the forest is planned with (so no outcrop
        /// shares a cell with a thicket); blocked (optional) says where nothing may stand.
        /// </summary>
        public static int Plan(int seed, TerrainFeatureSettings s, int chunkX, int chunkZ, float chunkSize,
            Func<double, double, double> cover, Func<double, double, bool> blocked, List<Item> output)
        {
            if (output == null || s == null || !s.Enabled || !(chunkSize > 0f)) return 0;

            int before = output.Count;
            var area = new Area(chunkX, chunkZ, chunkSize);
            PlanOutcrops(seed, s, area, cover, blocked, output);
            PlanCouloir(seed, s, area, blocked, output);

            if (RunLayout.Enabled(s))
            {
                var segments = new List<RunSegment>();
                RunLayout.SegmentsInRect(seed, s, area.MinX, area.MinZ, area.MaxX, area.MaxZ, segments);
                PlanWood(seed, s, area, segments, blocked, output);
                PlanFences(seed, s, area, segments, blocked, output);
            }
            return output.Count - before;
        }

        /// <summary>The chunk's world rectangle, half-open: [MinX, MaxX) x [MinZ, MaxZ).</summary>
        private readonly struct Area
        {
            public readonly double OriginX, OriginZ;
            public readonly double MinX, MaxX, MinZ, MaxZ;

            public Area(int chunkX, int chunkZ, float chunkSize)
            {
                double half = chunkSize * 0.5;
                OriginX = chunkX * (double)chunkSize;
                OriginZ = chunkZ * (double)chunkSize;
                MinX = OriginX - half;
                MaxX = OriginX + half;
                MinZ = OriginZ - half;
                MaxZ = OriginZ + half;
            }

            public bool Owns(double x, double z) => x >= MinX && x < MaxX && z >= MinZ && z < MaxZ;
        }

        /// <summary>The chance a cell centred at z holds an outcrop (before any crest).</summary>
        public static double OutcropChance(double z)
        {
            if (z < ForestStartZ) return OutcropChanceTutorial;
            return z < ExtremeStartZ ? OutcropChanceForest : OutcropChanceExtreme;
        }

        /// <summary>How far the features' height at (x, z) stands above the mean of the four points CrestReach away.</summary>
        public static double Convexity(int seed, TerrainFeatureSettings s, double x, double z)
        {
            double around = TerrainFeatures.HeightOffset(seed, s, x + CrestReach, z)
                + TerrainFeatures.HeightOffset(seed, s, x - CrestReach, z)
                + TerrainFeatures.HeightOffset(seed, s, x, z + CrestReach)
                + TerrainFeatures.HeightOffset(seed, s, x, z - CrestReach);
            return TerrainFeatures.HeightOffset(seed, s, x, z) - 0.25 * around;
        }

        /// <summary>
        /// The outcrops of the 64 m cells the chunk holds. A cell rolls once (scaled by
        /// GladeShare): under its zone's chance it holds an outcrop anywhere; under that plus
        /// CrestBonus only on a crest. It tries OutcropSpots spots and takes the first that is
        /// clear over the outcrop's whole footprint. A cell whose centre is deep in a grove
        /// holds none, and nor does a cell that holds one of the forest's thickets.
        /// </summary>
        private static void PlanOutcrops(int seed, TerrainFeatureSettings s, in Area area,
            Func<double, double, double> cover, Func<double, double, bool> blocked, List<Item> output)
        {
            // The cells the chunk's rectangle reaches (its far edges are not its own)
            int i0 = (int)Math.Floor(area.MinX / OutcropCell);
            int i1 = (int)Math.Floor((area.MaxX - 1e-6) / OutcropCell);
            int j0 = (int)Math.Floor(area.MinZ / OutcropCell);
            int j1 = (int)Math.Floor((area.MaxZ - 1e-6) / OutcropCell);

            var found = new List<Item>();
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    double roll = GladeShare * TerrainFeatures.U01(seed, i, j, SaltOutcropOn);
                    double cellX = (i + 0.5) * OutcropCell, cellZ = (j + 0.5) * OutcropCell;
                    double chance = OutcropChance(cellZ);
                    if (roll >= chance + CrestBonus) continue;
                    if (cover != null && cover(cellX, cellZ) >= GroveSkip) continue;

                    // The forest judges a thicket by the groves at its own centre, up to 19.2 m off
                    // the cell's in x and in z, so a cell whose centre is in the open can hold one
                    ForestLayout.ThicketCentre(seed, i, j, out double thicketX, out double thicketZ);
                    if (ForestLayout.HasThicket(seed, i, j, thicketX, thicketZ, cover)) continue;

                    uint look = TerrainFeatures.Hash(seed, i, j, SaltOutcropLook);
                    int variant = (int)(look % OutcropArt.Variants);
                    double reach = OutcropArt.Get(variant).Reach;

                    for (int t = 0; t < OutcropSpots; t++)
                    {
                        uint spot = TerrainFeatures.Hash(seed, i, j * OutcropSpots + t, SaltOutcropSpot);
                        double x = (i + 0.15 + 0.7 * ((spot & 0xFFFF) / 65536.0)) * OutcropCell;
                        double z = (j + 0.15 + 0.7 * ((spot >> 16) / 65536.0)) * OutcropCell;
                        if (!area.Owns(x, z)) continue;
                        if (roll >= chance && Convexity(seed, s, x, z) <= CrestConvexity) continue;
                        if (!OutcropClear(seed, s, x, z, reach, blocked)) continue;

                        found.Add(new Item
                        {
                            Kind = ItemKind.Outcrop,
                            X = x,
                            Z = z,
                            Variant = variant,
                            Yaw = 360.0 * ((look >> 8) & 0xFFFF) / 65536.0,
                            DirZ = 1,
                            HalfLength = reach,
                            HalfWidth = reach,
                            Priority = roll
                        });
                        break;
                    }
                }
            }

            // The likeliest first, so a chunk with too many keeps the cells that were surest of one
            found.Sort((a, b) => a.Priority.CompareTo(b.Priority));
            for (int k = 0; k < found.Count && k < MaxOutcropsPerChunk; k++) output.Add(found[k]);
        }

        /// <summary>
        /// True where an outcrop of this reach may stand at (x, z): past the spawn and off the
        /// start lane, off the ice, out of the course's sections (which dress themselves), clear
        /// of the runs, and off reserved and blocked ground over its whole footprint.
        /// </summary>
        private static bool OutcropClear(int seed, TerrainFeatureSettings s, double x, double z, double reach,
            Func<double, double, bool> blocked)
        {
            if (!ClearOfStart(x, z, reach) || OnIce(seed, s, x, z, reach)) return false;
            if (ForestLayout.InCourseSection(z - reach) || ForestLayout.InCourseSection(z + reach)) return false;
            return FootprintClear(seed, s, x, z, reach, blocked);
        }

        /// <summary>
        /// True when a rock of this reach at (x, z) is clear of the runs and off reserved and
        /// blocked ground over its whole footprint.
        /// </summary>
        private static bool FootprintClear(int seed, TerrainFeatureSettings s, double x, double z, double reach,
            Func<double, double, bool> blocked)
        {
            if (!ClearOfRuns(seed, s, x - reach, x + reach, z - reach, z + reach)) return false;

            // Reserved ground and the caller's (props, coins, rails) come in pieces a few metres
            // across, so look over a grid half the reach apart
            for (int k = 0; k < 25; k++)
            {
                double px = x + reach * (k % 5 - 2) * 0.5;
                double pz = z + reach * (k / 5 - 2) * 0.5;
                if (TerrainFeatures.IsReserved(seed, s, px, pz) || RunLayout.ClearsTrees(seed, s, px, pz)) return false;
                if (blocked != null && blocked(px, pz)) return false;
            }
            return true;
        }

        /// <summary>
        /// The couloir's fallen rock: boulders (OutcropArt's, as solid as an outcrop) on the gully
        /// floors, between the clear lane down each gully's middle and the foot of its walls. A
        /// station every CouloirStation metres down the couloir, where it is fully there, rolls
        /// once for each side of each gully's centre line; a boulder stands up to CouloirAlong / 2
        /// either side of its station, its whole footprint at least CouloirCentreClear off the
        /// centre line and on the floor. It belongs to the chunk it stands in, so neighbouring
        /// chunks never both build it.
        /// </summary>
        private static void PlanCouloir(int seed, TerrainFeatureSettings s, in Area area,
            Func<double, double, bool> blocked, List<Item> output)
        {
            if (!s.Sections) return;
            if (!ReachesCouloir(area)) return;

            // Every station whose boulders can reach into the chunk
            int k0 = (int)Math.Ceiling((area.MinZ - 0.5 * CouloirAlong - 0.5 * CouloirStation) / CouloirStation);
            int k1 = (int)Math.Floor((area.MaxZ + 0.5 * CouloirAlong - 0.5 * CouloirStation) / CouloirStation);
            var gullies = new List<int>();
            int planned = 0;
            for (int k = k0; k <= k1 && planned < MaxCouloirItemsPerChunk; k++)
            {
                double station = k * CouloirStation + 0.5 * CouloirStation;
                if (CourseMap.Presence(CourseSection.Couloir, station) < CouloirPresence) continue;

                // The gullies crossing the chunk at the station, each once
                gullies.Clear();
                for (double probe = area.MinX - CouloirProbeReach; probe <= area.MaxX + CouloirProbeReach; probe += CouloirProbeStep)
                {
                    if (!CourseMap.TryGetGully(seed, probe, station, out CouloirGully g) || gullies.Contains(g.Index)) continue;
                    gullies.Add(g.Index);

                    for (int side = -1; side <= 1 && planned < MaxCouloirItemsPerChunk; side += 2)
                    {
                        if (CouloirBoulder(seed, s, area, g, k, side, blocked, out Item item))
                        {
                            output.Add(item);
                            planned++;
                        }
                    }
                }
            }
        }

        // One side of one gully at one station: the boulder it holds, if it holds one the chunk owns
        private static bool CouloirBoulder(int seed, TerrainFeatureSettings s, in Area area, in CouloirGully g, int k, int side,
            Func<double, double, bool> blocked, out Item item)
        {
            item = default;
            int a = g.Index * 2 + (side > 0 ? 1 : 0);
            int b = k + g.Cycle * 128;
            if (TerrainFeatures.U01(seed, a, b, SaltCouloirOn) >= CouloirBoulderChance) return false;

            uint look = TerrainFeatures.Hash(seed, a, b, SaltCouloirLook);
            int variant = (int)(look >> 30);        // OutcropArt's first four: the floor's boulders
            double reach = OutcropArt.Get(variant).Reach;

            // Where the gully's floor is at the boulder's own z
            double z = k * CouloirStation + 0.5 * CouloirStation + (TerrainFeatures.U01(seed, a, b, SaltCouloirAlong) - 0.5) * CouloirAlong;
            double centre = CourseMap.GullyCentreX(seed, g.Cycle, g.Index, z);
            if (!CourseMap.TryGetGully(seed, centre, z, out CouloirGully here) || here.Index != g.Index || here.Cycle != g.Cycle) return false;

            double inner = here.CentreX + side * (CouloirCentreClear + reach);
            // Where the walls are still rising the two sides of a floor differ in width: the narrower one's, on both,
            // so no boulder leans on the foot of a wall
            double floor = Math.Min(here.FloorHalfWidth, Math.Min(here.FloorRightX - here.CentreX, here.CentreX - here.FloorLeftX));
            double outer = here.CentreX + side * (floor - reach);
            if (side * (outer - inner) <= 0) return false;

            double x = inner + (outer - inner) * TerrainFeatures.U01(seed, a, b, SaltCouloirAcross);
            if (!area.Owns(x, z) || !FootprintClear(seed, s, x, z, reach, blocked)) return false;

            item = new Item
            {
                Kind = ItemKind.Outcrop,
                X = x,
                Z = z,
                Variant = variant,
                Yaw = 360.0 * ((look >> 8) & 0xFFFF) / 65536.0,
                DirZ = 1,
                HalfLength = reach,
                HalfWidth = reach,
                Priority = 0,
                Bare = true
            };
            return true;
        }

        // True when any of the chunk is the couloir
        private static bool ReachesCouloir(in Area area)
        {
            for (double z = area.MinZ; z < area.MaxZ; z += CouloirLook)
            {
                if (CourseMap.SectionAt(z) == CourseSection.Couloir) return true;
            }
            return CourseMap.SectionAt(area.MaxZ - 1e-6) == CourseSection.Couloir;
        }

        /// <summary>
        /// True when the rectangle [x0, x1] x [z0, z1] keeps OutcropRunClear from every groomed
        /// run's centre line and OutcropTreeRunClear from every tree run's edge (a tree run's
        /// whole segment counts, funnels and all).
        /// </summary>
        private static bool ClearOfRuns(int seed, TerrainFeatureSettings s, double x0, double x1, double z0, double z1)
        {
            if (!RunLayout.Enabled(s)) return true;

            double reach = OutcropRunClear + RunLayout.Meander + RunLayout.TreeRunMeander;
            int t0 = RunLayout.TrackOf(x0 - reach), t1 = RunLayout.TrackOf(x1 + reach);
            int k0 = RunLayout.SegmentOf(z0 - OutcropRunClear), k1 = RunLayout.SegmentOf(z1 + OutcropRunClear);
            for (int track = t0; track <= t1; track++)
            {
                for (int k = k0; k <= k1; k++)
                {
                    RunKind kind = RunLayout.KindOf(seed, s, track, k);
                    if (kind == RunKind.None) continue;

                    double top = k * RunLayout.SegmentLength, bottom = top + RunLayout.SegmentLength;
                    bool treeRun = kind == RunKind.TreeRun;
                    double clear = treeRun ? RunLayout.TreeRunHalfWidth + OutcropTreeRunClear : OutcropRunClear;
                    if (Gap(seed, track, treeRun, top, bottom, x0, x1, z0, z1) < clear) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// How far the rectangle keeps from a run's centre line between top and bottom: across
        /// the slope where they overlap down it (never more than the least gap, allowing for the
        /// line's wander over that stretch), else straight to the nearer end of the line.
        /// </summary>
        private static double Gap(int seed, int track, bool treeRun, double top, double bottom,
            double x0, double x1, double z0, double z1)
        {
            double a = Math.Max(z0, top), b = Math.Min(z1, bottom);
            double line, wobble = 0, dz = 0;
            if (a <= b)
            {
                line = CentreLine(seed, track, treeRun, 0.5 * (a + b));
                wobble = (treeRun ? TreeRunSlope : MeanderSlope) * 0.5 * (b - a);
            }
            else if (z1 < top)
            {
                line = CentreLine(seed, track, treeRun, top);
                dz = top - z1;
            }
            else
            {
                line = CentreLine(seed, track, treeRun, bottom);
                dz = z0 - bottom;
            }

            double dx = Math.Max(0, Math.Max(x0 - (line + wobble), (line - wobble) - x1));
            return Math.Sqrt(dx * dx + dz * dz);
        }

        private static double CentreLine(int seed, int track, bool treeRun, double z)
        {
            return treeRun ? RunLayout.TreeRunCentreX(seed, track, z) : RunLayout.CentreX(seed, track, z);
        }

        // PropLayout's start rule over a reach r: nothing near the spawn or in the lane down from it
        private static bool ClearOfStart(double x, double z, double r)
        {
            if (z - r < PropLayout.SpawnZ) return false;
            return !(z - r < PropLayout.StartLaneZ && Math.Abs(x) < PropLayout.StartLaneHalfWidth + r);
        }

        private static bool OnIce(int seed, TerrainFeatureSettings s, double x, double z, double r)
        {
            return GlacierLayout.IceAmount(seed, s, x, z - r) > 0 || GlacierLayout.IceAmount(seed, s, x, z + r) > 0;
        }

        /// <summary>
        /// Stations down both sides of every groomed segment: a group of stumps, a log, or
        /// nothing. A station belongs to the chunk its anchor (on the band's middle line) is in;
        /// its stumps and log may reach a metre or two over the chunk's edge.
        /// </summary>
        private static void PlanWood(int seed, TerrainFeatureSettings s, in Area area, List<RunSegment> segments,
            Func<double, double, bool> blocked, List<Item> output)
        {
            for (int n = 0; n < segments.Count; n++)
            {
                RunSegment segment = segments[n];
                if (!segment.IsGroomed) continue;

                int track = segment.Track;
                for (int side = -1; side <= 1; side += 2)
                {
                    int key = (segment.Index * 2 + (side > 0 ? 1 : 0)) * MaxStations;
                    double z = segment.StartZ + WoodFirst + StationMin * TerrainFeatures.U01(seed, track, key, SaltWoodStation);
                    for (int k = 0; k < MaxStations - 1 && z < segment.EndZ; k++)
                    {
                        int station = key + k;
                        double at = z;
                        z += StationMin + (StationMax - StationMin) * TerrainFeatures.U01(seed, track, station + 1, SaltWoodStation);

                        double anchorX = RunLayout.CentreX(seed, track, at) + side * 0.5 * (WoodNear + WoodFar);
                        if (!area.Owns(anchorX, at)) continue;

                        double what = TerrainFeatures.U01(seed, track, station, SaltWoodKind);
                        if (what >= StumpGroupShare + LogShare) continue;

                        var random = new ArtRandom(unchecked((int)TerrainFeatures.Hash(seed, track, station, SaltWoodLook)));
                        if (what < StumpGroupShare) PlanStumps(seed, s, segment, side, at, ref random, blocked, output);
                        else PlanLog(seed, s, segment, side, at, ref random, blocked, output);
                    }
                }
            }
        }

        // One to three stumps down the run from the station, each at its own distance out
        private static void PlanStumps(int seed, TerrainFeatureSettings s, RunSegment segment, int side, double at,
            ref ArtRandom random, Func<double, double, bool> blocked, List<Item> output)
        {
            int count = 1 + Math.Min(2, (int)(3 * random.Next()));
            for (int m = 0; m < count; m++)
            {
                // Every draw comes first, so a stump left out never changes the next one
                int variant = random.Range(0, MarginWoodArt.StumpVariants);
                double yaw = 360.0 * random.Next();
                double z = at + m * StumpSpacing + random.Range(-0.2f, 0.2f);
                double fit = random.Next();

                double r = MarginWoodArt.GetStump(variant).Radius;
                if (!FitInBand(seed, segment.Track, side, z, r, r, 0, 1, fit, out double x)) continue;

                var item = new Item
                {
                    Kind = ItemKind.Stump,
                    X = x,
                    Z = z,
                    Variant = variant,
                    Yaw = yaw,
                    DirZ = 1,
                    HalfLength = r,
                    HalfWidth = r,
                    Track = segment.Track,
                    Side = side
                };
                if (InSegment(item, segment) && WoodClear(seed, s, item, blocked)) output.Add(item);
            }
        }

        // A log lying down the run from the station, turned up to LogTurn off the run's line
        private static void PlanLog(int seed, TerrainFeatureSettings s, RunSegment segment, int side, double at,
            ref ArtRandom random, Func<double, double, bool> blocked, List<Item> output)
        {
            int variant = random.Range(0, MarginWoodArt.LogVariants);
            double turn = LogTurn * (2.0 * random.Next() - 1.0);
            double fit = random.Next();

            MarginWoodArt.Log log = MarginWoodArt.GetLog(variant);
            double z = at + log.HalfLength;
            double run = RunLayout.CentreX(seed, segment.Track, z + 0.5) - RunLayout.CentreX(seed, segment.Track, z - 0.5);
            double heading = Math.Atan(run) + turn * (Math.PI / 180.0);
            double dirX = Math.Sin(heading), dirZ = Math.Cos(heading);
            if (!FitInBand(seed, segment.Track, side, z, log.HalfLength, log.HalfWidth, dirX, dirZ, fit, out double x)) return;

            var item = new Item
            {
                Kind = ItemKind.Log,
                X = x,
                Z = z,
                Variant = variant,
                Yaw = heading * (180.0 / Math.PI),
                DirX = dirX,
                DirZ = dirZ,
                HalfLength = log.HalfLength,
                HalfWidth = log.HalfWidth,
                Track = segment.Track,
                Side = side
            };
            if (InSegment(item, segment) && WoodClear(seed, s, item, blocked)) output.Add(item);
        }

        /// <summary>
        /// Where across the run a footprint centred at z (half sizes along and across its
        /// direction) stands so that every corner lies WoodNear to WoodFar from the centre line,
        /// at fraction t of the room it has. False when it is too wide for the band.
        /// </summary>
        private static bool FitInBand(int seed, int track, int side, double z, double halfLength, double halfWidth,
            double dirX, double dirZ, double t, out double x)
        {
            double centre = RunLayout.CentreX(seed, track, z);

            // Each corner's distance out from the line, were the footprint's centre on the line
            double low = double.MaxValue, high = double.MinValue;
            for (int k = 0; k < 4; k++)
            {
                double along = (k & 1) != 0 ? halfLength : -halfLength;
                double across = (k & 2) != 0 ? halfWidth : -halfWidth;
                double cx = dirX * along + dirZ * across;
                double cz = dirZ * along - dirX * across;
                double d = side * (centre + cx - RunLayout.CentreX(seed, track, z + cz));
                low = Math.Min(low, d);
                high = Math.Max(high, d);
            }

            double near = WoodNear + BandMargin - low;
            double far = WoodFar - BandMargin - high;
            if (far < near)
            {
                x = centre;
                return false;
            }

            x = centre + side * (near + (far - near) * t);
            return true;
        }

        // Every corner on the segment's own stretch of the run
        private static bool InSegment(in Item item, RunSegment segment)
        {
            for (int k = 0; k < 4; k++)
            {
                Corner(item, k, out _, out double z);
                if (z < segment.StartZ || z >= segment.EndZ) return false;
            }
            return true;
        }

        /// <summary>
        /// True where a stump or log may lie: past the spawn and off the start lane, off the ice,
        /// and off reserved, run-cleared and blocked ground at its corners, the middle of each
        /// side and its centre.
        /// </summary>
        private static bool WoodClear(int seed, TerrainFeatureSettings s, in Item item, Func<double, double, bool> blocked)
        {
            double r = Math.Max(item.HalfLength, item.HalfWidth);
            if (!ClearOfStart(item.X, item.Z, r) || OnIce(seed, s, item.X, item.Z, r)) return false;

            for (int k = 0; k < 9; k++)
            {
                double along = item.HalfLength * (k % 3 - 1);
                double across = item.HalfWidth * (k / 3 - 1);
                double px = item.X + item.DirX * along + item.DirZ * across;
                double pz = item.Z + item.DirZ * along - item.DirX * across;
                if (TerrainFeatures.IsReserved(seed, s, px, pz) || RunLayout.ClearsTrees(seed, s, px, pz)) return false;
                if (blocked != null && blocked(px, pz)) return false;
            }
            return true;
        }

        /// <summary>
        /// Split-rail fences down both edges of every open segment, in stretches with gaps, a post
        /// every FenceSpan on a grid down the slope. A post on reserved or blocked ground is left
        /// out, and so is any span that would end on or pass over such ground.
        /// </summary>
        private static void PlanFences(int seed, TerrainFeatureSettings s, in Area area, List<RunSegment> segments,
            Func<double, double, bool> blocked, List<Item> output)
        {
            for (int n = 0; n < segments.Count; n++)
            {
                RunSegment segment = segments[n];
                if (segment.Kind != RunKind.Open) continue;

                int track = segment.Track;
                double end = segment.EndZ - FenceEndGap;
                for (int side = -1; side <= 1; side += 2)
                {
                    int key = (segment.Index * 2 + (side > 0 ? 1 : 0)) * MaxStretches;
                    double z = segment.StartZ + FenceFirst + FenceFirstJitter * TerrainFeatures.U01(seed, track, key, SaltFenceGap);
                    for (int k = 0; k < MaxStretches - 1 && z + FenceStretchMin <= end; k++)
                    {
                        int stretch = key + k;
                        double length = FenceStretchMin + (FenceStretchMax - FenceStretchMin)
                            * TerrainFeatures.U01(seed, track, stretch, SaltFenceStretch);
                        double z0 = Math.Ceiling(z / FenceSpan) * FenceSpan;
                        double z1 = Math.Floor(Math.Min(z + length, end) / FenceSpan) * FenceSpan;

                        for (double pz = z0; pz <= z1 + 1e-6; pz += FenceSpan)
                        {
                            double px = FenceX(seed, track, pz, side);
                            if (!area.Owns(px, pz) || PostBlocked(seed, s, px, pz, blocked)) continue;

                            // Facing down the run
                            double run = RunLayout.CentreX(seed, track, pz + 0.5) - RunLayout.CentreX(seed, track, pz - 0.5);
                            double norm = Math.Sqrt(run * run + 1);
                            var post = new Item
                            {
                                Kind = ItemKind.Post,
                                X = px,
                                Z = pz,
                                DirX = run / norm,
                                DirZ = 1 / norm,
                                HalfLength = PostHalf,
                                HalfWidth = PostHalf,
                                Track = track,
                                Side = side
                            };

                            double nz = pz + FenceSpan;
                            if (nz <= z1 + 1e-6)
                            {
                                double nx = FenceX(seed, track, nz, side);
                                if (!PostBlocked(seed, s, nx, nz, blocked)
                                    && !PostBlocked(seed, s, (px + nx) * 0.5, (pz + nz) * 0.5, blocked))
                                {
                                    post.Spans = true;
                                    post.NextX = nx;
                                    post.NextZ = nz;
                                }
                            }
                            output.Add(post);
                        }

                        z = z1 + FenceGapMin + (FenceGapMax - FenceGapMin) * TerrainFeatures.U01(seed, track, stretch + 1, SaltFenceGap);
                    }
                }
            }
        }

        // Half a post's width: its footprint
        private const double PostHalf = 0.075;

        private static double FenceX(int seed, int track, double z, int side)
        {
            return RunLayout.CentreX(seed, track, z) + side * FenceOffset;
        }

        private static bool PostBlocked(int seed, TerrainFeatureSettings s, double x, double z, Func<double, double, bool> blocked)
        {
            if (TerrainFeatures.IsReserved(seed, s, x, z) || GlacierLayout.IceAmount(seed, s, x, z) > 0) return true;
            return blocked != null && blocked(x, z);
        }

        #endregion

        #region Build

        /// <summary>
        /// A chunk's ground items as two models in the chunk's own space. Rocks holds the
        /// outcrops' boulders and their snow (drawn with shadows, seen from RockShowDistance);
        /// Ground holds the stumps, logs, fences and the outcrops' skirts and grass (too low for a
        /// shadow that reads, seen from GroundShowDistance). RockSolids and WoodSolids are the
        /// boxes that make the boulders and the wood solid, in the same space. The counts say
        /// what was built.
        /// </summary>
        public sealed class ChunkModels
        {
            public ArtModel Rocks;
            public ArtModel Ground;
            public readonly List<CliffArt.RockCollider> RockSolids = new List<CliffArt.RockCollider>();
            public readonly List<CliffArt.RockCollider> WoodSolids = new List<CliffArt.RockCollider>();
            /// <summary>The boxes that make the fences solid (FenceSolids), one or more for every unbroken stretch of them.</summary>
            public readonly List<FenceBox> FenceSolids = new List<FenceBox>();
            public int Outcrops;
            public int Stumps;
            public int Logs;
            public int Posts;
            public int Spans;
        }

        /// <summary>
        /// Plans chunk (chunkX, chunkZ) and copies its items into two models (ChunkModels).
        /// height gives the snow's height in the chunk's own space at a world point (asked a
        /// few metres past the chunk's edges, where wood and spans reach over them); cover and
        /// blocked are as for Plan. Fences go in first, then the wood, then the outcrops, each
        /// item only while the chunk stays within MaxTriangles. Every part keeps one colour, so
        /// the two models have at most MaxParts parts between them. The caller releases both once they are
        /// meshes.
        /// </summary>
        public static ChunkModels Build(int seed, TerrainFeatureSettings s, int chunkX, int chunkZ, float chunkSize,
            Func<double, double, double> height, Func<double, double, double> cover, Func<double, double, bool> blocked)
        {
            var result = new ChunkModels
            {
                Rocks = new ArtModel { Name = "GroundItemRocks_" + chunkX + "_" + chunkZ },
                Ground = new ArtModel { Name = "GroundItems_" + chunkX + "_" + chunkZ }
            };
            if (height == null) return result;

            var items = new List<Item>();
            Plan(seed, s, chunkX, chunkZ, chunkSize, cover, blocked, items);
            if (items.Count == 0) return result;

            // Fences first (a line with holes in it looks broken), then the wood, then the outcrops
            var kept = new List<Item>(items.Count);
            int triangles = 0;
            for (int pass = 0; pass < 3; pass++)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    Item item = items[i];
                    int order = item.Kind == ItemKind.Post ? 0 : (item.Kind == ItemKind.Outcrop ? 2 : 1);
                    if (order != pass) continue;

                    int cost = Triangles(item);
                    if (triangles + cost > MaxTriangles) continue;
                    triangles += cost;
                    kept.Add(item);
                }
            }

            // Down the slope in order, so each part draws front to back for a rider looking down it
            kept.Sort(DownTheSlope);

            var area = new Area(chunkX, chunkZ, chunkSize);
            var rocks = new PartSet(result.Rocks);
            var ground = new PartSet(result.Ground);

            // Every part's room is made once, so no list grows and copies itself on the way
            for (int i = 0; i < kept.Count; i++) Reserve(kept[i], rocks, ground);
            rocks.Allocate();
            ground.Allocate();

            var fences = new FenceRuns();
            for (int i = 0; i < kept.Count; i++)
            {
                Item item = kept[i];
                switch (item.Kind)
                {
                    case ItemKind.Outcrop:
                        if (AddOutcrop(item, area, height, rocks, ground, result.RockSolids)) result.Outcrops++;
                        break;
                    case ItemKind.Stump:
                        if (AddStump(item, area, height, ground, result.WoodSolids)) result.Stumps++;
                        break;
                    case ItemKind.Log:
                        if (AddLog(item, area, height, ground, result.WoodSolids)) result.Logs++;
                        break;
                    default:
                        if (AddPost(item, area, height, ground, fences))
                        {
                            result.Posts++;
                            if (item.Spans) result.Spans++;
                        }
                        break;
                }
            }

            fences.Boxes(FenceBoxes.ThinHalf, result.FenceSolids);
            rocks.Finish();
            ground.Finish();
            return result;
        }

        /// <summary>How many triangles an item adds to its chunk.</summary>
        public static int Triangles(in Item item)
        {
            switch (item.Kind)
            {
                case ItemKind.Outcrop:
                    OutcropArt.Outcrop outcrop = OutcropArt.Get(item.Variant);
                    if (!item.Bare) return outcrop.TriangleCount;
                    int bare = 0;
                    for (int i = 0; i < outcrop.Boulders.Count; i++) bare += outcrop.Boulders[i].Model.TriangleCount;
                    return bare;
                case ItemKind.Stump: return MarginWoodArt.GetStump(item.Variant).Model.TriangleCount;
                case ItemKind.Log: return MarginWoodArt.GetLog(item.Variant).Model.TriangleCount;
                default: return (item.Spans ? RailFenceArt.Span() : RailFenceArt.LonePost()).TriangleCount;
            }
        }

        // Tells the parts how many vertices an item may copy into them
        private static void Reserve(in Item item, PartSet rocks, PartSet ground)
        {
            switch (item.Kind)
            {
                case ItemKind.Outcrop:
                    OutcropArt.Outcrop outcrop = OutcropArt.Get(item.Variant);
                    for (int i = 0; i < outcrop.Boulders.Count; i++) rocks.Reserve(outcrop.Boulders[i].Model);
                    if (item.Bare) break;
                    for (int i = 0; i < outcrop.Clumps.Count; i++) ground.Reserve(outcrop.Clumps[i].Model);
                    ground.Reserve(outcrop.Skirt);
                    break;
                case ItemKind.Stump:
                    ground.Reserve(MarginWoodArt.GetStump(item.Variant).Model);
                    break;
                case ItemKind.Log:
                    ground.Reserve(MarginWoodArt.GetLog(item.Variant).Model);
                    break;
                default:
                    ground.Reserve(item.Spans ? RailFenceArt.Span() : RailFenceArt.LonePost());
                    break;
            }
        }

        private static int DownTheSlope(Item a, Item b)
        {
            int byZ = a.Z.CompareTo(b.Z);
            if (byZ != 0) return byZ;
            int byX = a.X.CompareTo(b.X);
            return byX != 0 ? byX : a.Kind.CompareTo(b.Kind);
        }

        // The boulders settle into the snow one by one, the grass clumps stand at their own feet
        // and the skirt is draped over the snow
        private static bool AddOutcrop(in Item item, in Area area, Func<double, double, double> height,
            PartSet rocks, PartSet ground, List<CliffArt.RockCollider> solids)
        {
            OutcropArt.Outcrop outcrop = OutcropArt.Get(item.Variant);
            double yaw = item.Yaw * (Math.PI / 180.0);
            double cos = Math.Cos(yaw), sin = Math.Sin(yaw);
            var right = new Vec3((float)cos, 0f, (float)-sin);
            var forward = new Vec3((float)sin, 0f, (float)cos);

            bool any = false;
            for (int i = 0; i < outcrop.Boulders.Count; i++)
            {
                OutcropArt.Piece piece = outcrop.Boulders[i];
                double x = item.X + cos * piece.X + sin * piece.Z;
                double z = item.Z - sin * piece.X + cos * piece.Z;
                double low = Lowest(height, x, z, piece.Settle);
                if (!Finite(low)) continue;

                var origin = new Vec3((float)(x - area.OriginX), (float)low, (float)(z - area.OriginZ));
                rocks.Append(piece.Model, origin, right, Vec3.Up, forward);
                solids.Add(new CliffArt.RockCollider
                {
                    Centre = origin + right * piece.SolidCentre.X + Vec3.Up * piece.SolidCentre.Y + forward * piece.SolidCentre.Z,
                    HalfSize = piece.SolidHalf,
                    Up = Vec3.Up,
                    Forward = forward
                });
                any = true;
            }
            if (!any) return false;
            if (item.Bare) return true;

            for (int i = 0; i < outcrop.Clumps.Count; i++)
            {
                OutcropArt.Piece piece = outcrop.Clumps[i];
                double x = item.X + cos * piece.X + sin * piece.Z;
                double z = item.Z - sin * piece.X + cos * piece.Z;
                double y = height(x, z);
                if (!Finite(y)) continue;
                ground.Append(piece.Model, new Vec3((float)(x - area.OriginX), (float)y, (float)(z - area.OriginZ)), right, Vec3.Up, forward);
            }

            ground.Drape(outcrop.Skirt, item.X, item.Z, cos, sin, height, area.OriginX, area.OriginZ);
            return true;
        }

        // A stump stands upright with its foot on the lowest snow under it (the uphill side sinks deeper)
        private static bool AddStump(in Item item, in Area area, Func<double, double, double> height,
            PartSet ground, List<CliffArt.RockCollider> solids)
        {
            MarginWoodArt.Stump stump = MarginWoodArt.GetStump(item.Variant);
            double low = Lowest(height, item.X, item.Z, stump.Radius);
            if (!Finite(low)) return false;

            double yaw = item.Yaw * (Math.PI / 180.0);
            var right = new Vec3((float)Math.Cos(yaw), 0f, (float)-Math.Sin(yaw));
            var forward = new Vec3((float)Math.Sin(yaw), 0f, (float)Math.Cos(yaw));
            var origin = new Vec3((float)(item.X - area.OriginX), (float)low, (float)(item.Z - area.OriginZ));
            ground.Append(stump.Model, origin, right, Vec3.Up, forward);

            // Square to the world (a stump is round): every stump's box turns the same way
            solids.Add(new CliffArt.RockCollider
            {
                Centre = origin + Vec3.Up * stump.SolidCentre.Y,
                HalfSize = stump.SolidHalf,
                Up = Vec3.Up,
                Forward = new Vec3(0f, 0f, 1f)
            });
            return true;
        }

        // A log lies from one end's snow to the other's, tilted down the slope with it
        private static bool AddLog(in Item item, in Area area, Func<double, double, double> height,
            PartSet ground, List<CliffArt.RockCollider> solids)
        {
            MarginWoodArt.Log log = MarginWoodArt.GetLog(item.Variant);
            double half = log.HalfLength;
            double tail = height(item.X - item.DirX * half, item.Z - item.DirZ * half);
            double head = height(item.X + item.DirX * half, item.Z + item.DirZ * half);
            if (!Finite(tail) || !Finite(head)) return false;

            Vec3 forward = new Vec3((float)(item.DirX * 2 * half), (float)(head - tail), (float)(item.DirZ * 2 * half)).Normalized();
            Vec3 up = (Vec3.Up - forward * forward.Y).Normalized();
            Vec3 right = Vec3.Cross(up, forward);
            var origin = new Vec3((float)(item.X - area.OriginX), (float)(0.5 * (tail + head)), (float)(item.Z - area.OriginZ));
            ground.Append(log.Model, origin, right, up, forward);

            solids.Add(new CliffArt.RockCollider
            {
                Centre = origin + up * log.SolidCentre.Y,
                HalfSize = log.SolidHalf,
                Up = up,
                Forward = forward
            });
            return true;
        }

        // A span runs from this post's foot to the next one's, sheared so the posts stay upright
        private static bool AddPost(in Item item, in Area area, Func<double, double, double> height, PartSet ground, FenceRuns fences)
        {
            double y = height(item.X, item.Z);
            if (!Finite(y)) return false;
            var origin = new Vec3((float)(item.X - area.OriginX), (float)y, (float)(item.Z - area.OriginZ));

            if (item.Spans)
            {
                double next = height(item.NextX, item.NextZ);
                if (Finite(next))
                {
                    var along = new Vec3((float)((item.NextX - item.X) / FenceSpan), (float)((next - y) / FenceSpan),
                        (float)((item.NextZ - item.Z) / FenceSpan));
                    Vec3 across = new Vec3(along.Z, 0f, -along.X).Normalized();
                    ground.Append(RailFenceArt.Span(), origin, across, Vec3.Up, along);
                    fences.Add(origin, origin + along * (float)FenceSpan, RailFenceArt.PostHeight);
                    return true;
                }
            }

            var forward = new Vec3((float)item.DirX, 0f, (float)item.DirZ);
            ground.Append(RailFenceArt.LonePost(), origin, new Vec3(forward.Z, 0f, -forward.X), Vec3.Up, forward);
            return true;
        }

        // The lowest snow at (x, z) and at eight points round it, reach away
        private static double Lowest(Func<double, double, double> height, double x, double z, double reach)
        {
            double low = height(x, z);
            if (!Finite(low) || !(reach > 0)) return low;

            for (int k = 0; k < 8; k++)
            {
                double angle = k * (Math.PI / 4);
                double y = height(x + Math.Cos(angle) * reach, z + Math.Sin(angle) * reach);
                if (Finite(y) && y < low) low = y;
            }
            return low;
        }

        private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        /// <summary>
        /// The parts of one chunk model, found by name: a copied piece's triangles go into the
        /// part of the same name (made the first time with the piece's colour), so every piece
        /// of a colour shares one mesh.
        /// </summary>
        private sealed class PartSet
        {
            private readonly ArtModel _model;

            // The vertices each part (by index) is to hold
            private readonly List<int> _room = new List<int>();

            public PartSet(ArtModel model)
            {
                _model = model;
            }

            private int IndexOf(ArtPart like)
            {
                List<ArtPart> parts = _model.Parts;
                for (int i = 0; i < parts.Count; i++)
                {
                    if (parts[i].Name == like.Name) return i;
                }

                parts.Add(like.CopyFinish().Borrow());
                _room.Add(0);
                return parts.Count - 1;
            }

            private ArtPart Find(ArtPart like)
            {
                return _model.Parts[IndexOf(like)];
            }

            /// <summary>Counts a model's vertices into the parts they will go to (before any copy).</summary>
            public void Reserve(ArtModel source)
            {
                for (int p = 0; p < source.Parts.Count; p++)
                {
                    ArtPart from = source.Parts[p];
                    if (from.Vertices.Count > 0) _room[IndexOf(from)] += from.Vertices.Count;
                }
            }

            /// <summary>Gives every part the room counted for it (while all are still empty).</summary>
            public void Allocate()
            {
                for (int i = 0; i < _room.Count; i++)
                {
                    ArtPart part = _model.Parts[i];
                    if (part.Vertices.Count > 0) continue;
                    if (part.Vertices.Capacity < _room[i]) part.Vertices.Capacity = _room[i];
                    if (part.Normals.Capacity < _room[i]) part.Normals.Capacity = _room[i];
                }
            }

            /// <summary>
            /// Copies a model in: each point p goes to origin + right p.X + up p.Y + forward p.Z
            /// (any map that keeps the model's handedness: a turn, a tilt or a shear). The normals
            /// are worked out again from the copied triangles, so they stay true under a shear.
            /// </summary>
            public void Append(ArtModel source, Vec3 origin, Vec3 right, Vec3 up, Vec3 forward)
            {
                for (int p = 0; p < source.Parts.Count; p++)
                {
                    ArtPart from = source.Parts[p];
                    if (from.Vertices.Count == 0) continue;

                    ArtPart to = Find(from);
                    List<Vec3> vertices = from.Vertices;
                    for (int i = 0; i + 2 < vertices.Count; i += 3)
                    {
                        Vec3 a = Map(vertices[i], origin, right, up, forward);
                        Vec3 b = Map(vertices[i + 1], origin, right, up, forward);
                        Vec3 c = Map(vertices[i + 2], origin, right, up, forward);
                        Add(to, a, b, c, from, i);
                    }
                }
            }

            /// <summary>
            /// Copies a model in draped over the snow: each point is turned by (cos, sin) about
            /// world (x, z) and stands p.Y above the snow where it lands.
            /// </summary>
            public void Drape(ArtModel source, double x, double z, double cos, double sin,
                Func<double, double, double> height, double originX, double originZ)
            {
                for (int p = 0; p < source.Parts.Count; p++)
                {
                    ArtPart from = source.Parts[p];
                    if (from.Vertices.Count == 0) continue;

                    ArtPart to = Find(from);
                    List<Vec3> vertices = from.Vertices;
                    for (int i = 0; i + 2 < vertices.Count; i += 3)
                    {
                        if (!Lay(vertices[i], x, z, cos, sin, height, originX, originZ, out Vec3 a)) continue;
                        if (!Lay(vertices[i + 1], x, z, cos, sin, height, originX, originZ, out Vec3 b)) continue;
                        if (!Lay(vertices[i + 2], x, z, cos, sin, height, originX, originZ, out Vec3 c)) continue;
                        Add(to, a, b, c, from, i);
                    }
                }
            }

            /// <summary>Once everything is copied: takes out the parts nothing went into, and rounds the soft ones.</summary>
            public void Finish()
            {
                for (int i = _model.Parts.Count - 1; i >= 0; i--)
                {
                    if (_model.Parts[i].Vertices.Count > 0) continue;
                    _model.Parts[i].Release();
                    _model.Parts.RemoveAt(i);
                }
                for (int i = 0; i < _model.Parts.Count; i++)
                {
                    ArtPart part = _model.Parts[i];
                    if (part.CreaseDegrees > 0f) ArtSmoothing.Apply(part, part.CreaseDegrees);
                }
            }

            private static Vec3 Map(Vec3 p, Vec3 origin, Vec3 right, Vec3 up, Vec3 forward)
            {
                return origin + right * p.X + up * p.Y + forward * p.Z;
            }

            private static bool Lay(Vec3 p, double x, double z, double cos, double sin,
                Func<double, double, double> height, double originX, double originZ, out Vec3 laid)
            {
                double wx = x + cos * p.X + sin * p.Z;
                double wz = z - sin * p.X + cos * p.Z;
                double y = height(wx, wz);
                laid = new Vec3((float)(wx - originX), (float)(y + p.Y), (float)(wz - originZ));
                return Finite(y);
            }

            // from's triangle at its vertex i, moved to a, b, c
            private static void Add(ArtPart part, Vec3 a, Vec3 b, Vec3 c, ArtPart from, int i)
            {
                Vec3 normal = Vec3.Cross(b - a, c - a);
                float length = normal.Length;
                if (length < 1e-10f) return;
                normal = normal * (1f / length);

                part.CarryUvs(from, i, 3);
                part.Vertices.Add(a);
                part.Vertices.Add(b);
                part.Vertices.Add(c);
                part.Normals.Add(normal);
                part.Normals.Add(normal);
                part.Normals.Add(normal);
            }
        }

        #endregion
    }
}
