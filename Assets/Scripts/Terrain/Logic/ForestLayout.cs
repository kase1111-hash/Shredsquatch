using System;
using System.Collections.Generic;
using Shredsquatch.Props;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The forest the art builds per chunk (ForestArt), as pure functions of the seed and world
    /// position, like RunLayout:
    ///
    /// Bands: three staggered rows of trees down both sides of every open, fenced and lit run
    /// segment, 22 to 37 m from the run's centre line, so a groomed run reads as a lane cut
    /// through forest. Each row has a station every 5.5 to 8 m down the slope; a station holds a
    /// tree unless its 48 m block of the row's side is a glade or the zone's share leaves it out.
    ///
    /// Thickets: tight clumps of six to twelve trees in 64 m cells where the groves are thick,
    /// more of them in the first 600 m so the opening view reads green, none within 22 m of a
    /// groomed run's centre.
    ///
    /// Two of the kinds are few and stand out: ponderosas low on the mountain, where it is open and
    /// dry, and blue spruces all the way down it.
    ///
    /// Every tree keeps off the runs and the strips cleared beside them, the glacier's ice, the
    /// start lane, the course's sections (InCourseSection), which dress themselves, and whatever
    /// the caller's blocked test says (park features, structures, coins, props). A tree belongs
    /// to the chunk its trunk stands in, half-open [min, max), so neighbouring chunks never both
    /// build it.
    /// </summary>
    public static class ForestLayout
    {
        /// <summary>The kinds of tree the forest is made of (ForestArt builds them).</summary>
        public enum Species
        {
            Pine,       // forest pine: the common tree
            Spruce,     // a narrow dark spire
            Fir,        // full and blunt
            Sapling,    // a young fir under 4 m: no trunk to hit
            Broadleaf,  // a bare broadleaf tree: brown branches
            BlueSpruce, // silver blue and dense, whole to the snow
            Ponderosa   // tall: a bare orange trunk with a few round tufts high up
        }

        /// <summary>One tree of the forest.</summary>
        public struct Tree
        {
            /// <summary>World position of the trunk.</summary>
            public double X;
            public double Z;

            public Species Species;
            public int Variant;
            public float Scale;

            /// <summary>Turn about the trunk, degrees.</summary>
            public float Yaw;

            /// <summary>
            /// 0 to 3, higher first: which trees a chunk keeps when it has more than it can draw.
            /// A band's front row is kept first, its back row last.
            /// </summary>
            public float Keep;
        }

        /// <summary>
        /// The bands stand between these distances from the centre of every open, fenced and lit
        /// run (m): the trunks from 22 to 37 m, the crowns out to about 40 m. Other work reads
        /// them (the ground tint's forest floor).
        /// </summary>
        public const double BandNear = 22, BandFar = 40;

        /// <summary>How many rows of trees each side of a run has, and how far apart they are (m).</summary>
        public const int BandRows = 3;
        public const double RowPitch = 6;

        /// <summary>Each tree stands up to this much further out than its row (m).</summary>
        public const double RowJitter = 3;

        /// <summary>A row's trees stand this far apart down the slope (m).</summary>
        public const double StationMin = 5.5, StationMax = 8;

        /// <summary>Each side of a run is cut into blocks this long, and this share of them are glades.</summary>
        public const double GladeBlock = 48;
        public const double GladeShare = 0.22;

        /// <summary>This share of a band's front row are saplings (in front of the full-grown trees).</summary>
        public const double FrontSaplings = 0.22;

        public const float ScaleMin = 0.85f, ScaleMax = 1.30f;

        /// <summary>Thickets: one may stand in each cell this size (m), its trees within Radius of its centre.</summary>
        public const double ThicketCell = 64;
        public const double ThicketRadius = 10;

        /// <summary>Only where the groves' cover at the thicket's centre is at least this.</summary>
        public const double ThicketCover = 0.6;

        /// <summary>No thicket tree stands nearer a groomed run's centre than this (m): past the stumps and logs on its margin.</summary>
        public const double ThicketClear = 22;

        /// <summary>Above this (m down the mountain) a cell is likelier to hold a thicket: the opening view.</summary>
        public const double OpeningZ = 600;
        public const double OpeningChance = 0.6;

        public const int ThicketMin = 6, ThicketMax = 12;

        /// <summary>Out on a thicket's rim (past RimFrom m from its centre) this share of the trees are saplings.</summary>
        public const double RimFrom = 7;
        public const double RimSaplings = 0.35;

        /// <summary>A groomed run and the strip cleared beside it: no tree stands nearer its centre (m).</summary>
        public const double RunClear = RunLayout.HalfWidth + RunLayout.TreeClearance;

        /// <summary>How many variants of each species there are.</summary>
        public const int Variants = 3;

        // Hash salts (the forest's block is 121-129; TreeMix has 121)
        public const int SaltStation = 122;
        public const int SaltGlade = 123;
        public const int SaltKeep = 124;
        public const int SaltLook = 125;
        public const int SaltSpecies = 126;
        public const int SaltThicket = 127;
        public const int SaltThicketTree = 128;
        public const int SaltThicketLook = 129;

        // Room for every station of one row of one segment (384 m at the closest spacing is 70)
        private const int MaxStations = 128;

        // The blocks of one side of one segment (384 m / 48 m)
        internal const int BlocksPerSide = 8;

        // A thicket's trees, hashed by (cell column, cell row * 16 + tree): 15 is the centre's
        private const int ThicketSlots = 16;

        // A trunk keeps this far off the caller's blocked ground (m)
        private const double TrunkClear = 1;

        private const double ForestStartZ = 2000;
        private const double ExtremeStartZ = 5000;

        // Shares of the band trees that are pine, spruce and fir (the rest broadleaf) in the
        // Tutorial, Forest and Extreme zones: spruce rises toward the tree line
        private static readonly double[,] BandMix =
        {
            { 0.40, 0.22, 0.30 },
            { 0.42, 0.32, 0.18 },
            { 0.34, 0.50, 0.10 }
        };

        // Out of those shares, by zone: how much of the pine is ponderosa, and how much of the spruce and
        // of the fir is blue spruce. About one tree in ten each, no ponderosa from the tree line up. They
        // are taken out of the one draw that picks the species, so every other tree is what it always was
        private static readonly double[] PonderosaOfPine = { 0.40, 0.25, 0 };
        private static readonly double[] BlueOfSpruce = { 0, 0.10, 0.16 };
        private static readonly double[] BlueOfFir = { 0.35, 0.40, 0 };

        // Share of each band station that holds a tree, and chance of a thicket in a cell, by zone
        private static readonly double[] BandKeep = { 0.80, 0.85, 0.70 };
        private static readonly double[] ThicketChance = { 0.25, 0.45, 0.35 };

        // A thicket is 45 % spruce, 30 % pine and 25 % fir; this much of its spruce is blue, and of the pine
        // in its middle, where a tall tree does not stand alone, ponderosa (as far down as the bands have any)
        private const double ThicketSpruce = 0.45;
        private const double ThicketPine = 0.30;
        private const double ThicketBlue = 0.20;
        private const double ThicketPonderosa = 0.30;

        /// <summary>The zone a tree at z is in: 0 Tutorial (to 2 km), 1 Forest (to 5 km), 2 Extreme.</summary>
        public static int ZoneOf(double z)
        {
            return z < ForestStartZ ? 0 : (z < ExtremeStartZ ? 1 : 2);
        }

        /// <summary>
        /// How far a tree of species reaches out from its trunk before its scale (m): its widest
        /// tier or limb. ForestArt's models stay inside it (its tests hold them to it).
        /// </summary>
        public static double Reach(Species species)
        {
            switch (species)
            {
                case Species.Spruce: return 1.75;
                case Species.Fir: return 2.65;
                case Species.Sapling: return 1.0;
                case Species.Broadleaf: return 3.0;
                case Species.BlueSpruce: return 2.45;
                case Species.Ponderosa: return 2.95;
                default: return 2.15;
            }
        }

        /// <summary>
        /// The band trees a stretch of groomed run has per 100 m of its length (both sides) in a
        /// zone, before anything is kept clear: rows times stations, less the glades and the share
        /// left out.
        /// </summary>
        public static double BandTreesPer100m(int zone)
        {
            double stations = 100 / ((StationMin + StationMax) * 0.5);
            return 2 * BandRows * stations * (1 - GladeShare) * BandKeep[ClampZone(zone)];
        }

        /// <summary>
        /// Adds the band and thicket trees whose trunks stand inside the world rectangle
        /// [minX, maxX) x [minZ, maxZ) to output (not cleared first) and returns how many it added.
        /// groveCover gives the groves' cover (0 to 1) at a world point; blocked (optional) says
        /// where no tree may stand.
        /// </summary>
        public static int Plan(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            Func<double, double, double> groveCover, Func<double, double, bool> blocked, List<Tree> output)
        {
            return Bands(seed, s, minX, minZ, maxX, maxZ, blocked, output)
                + Thickets(seed, s, minX, minZ, maxX, maxZ, groveCover, blocked, output);
        }

        /// <summary>The band trees whose trunks stand inside the rectangle (see Plan).</summary>
        public static int Bands(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            Func<double, double, bool> blocked, List<Tree> output)
        {
            if (output == null || !RunLayout.Enabled(s) || !(maxX > minX) || !(maxZ > minZ)) return 0;

            double reach = RunLayout.Meander + BandNear + (BandRows - 1) * RowPitch + RowJitter + 1;
            int t0 = RunLayout.TrackOf(minX - reach);
            int t1 = RunLayout.TrackOf(maxX + reach);
            int s0 = RunLayout.SegmentOf(minZ);
            int s1 = RunLayout.SegmentOf(maxZ);

            int added = 0;
            for (int track = t0; track <= t1; track++)
            {
                double baseX = RunLayout.BaseX(track);
                if (baseX + reach < minX || baseX - reach >= maxX) continue;

                for (int index = s0; index <= s1; index++)
                {
                    RunKind kind = RunLayout.KindOf(seed, s, track, index);
                    if (kind != RunKind.Open && kind != RunKind.Fenced && kind != RunKind.Lit) continue;

                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int row = 0; row < BandRows; row++)
                        {
                            added += AddRow(seed, s, track, index, side, row, minX, minZ, maxX, maxZ, blocked, output);
                        }
                    }
                }
            }
            return added;
        }

        // One row of one side of a segment: its stations from the top of the segment down
        private static int AddRow(int seed, TerrainFeatureSettings s, int track, int index, int side, int row,
            double minX, double minZ, double maxX, double maxZ, Func<double, double, bool> blocked, List<Tree> output)
        {
            double top = index * RunLayout.SegmentLength;
            double bottom = top + RunLayout.SegmentLength;
            if (bottom <= minZ || top >= maxZ) return 0;

            int sideRow = index * 2 + (side > 0 ? 1 : 0);
            int line = (sideRow * BandRows + row) * MaxStations;
            int added = 0;

            // The first station stands up to StationMax below the top of the segment
            uint first = TerrainFeatures.Hash(seed, track, line, SaltStation);
            double z = top + StationMax * ((first >> 16) / 65536.0);

            for (int k = 0; k < MaxStations && z < bottom; k++)
            {
                int station = line + k;
                uint step = k == 0 ? first : TerrainFeatures.Hash(seed, track, station, SaltStation);
                double next = z + StationMin + (StationMax - StationMin) * ((step & 0xFFFF) / 65536.0);

                if (z >= minZ && z < maxZ && !Glade(seed, track, sideRow, (int)((z - top) / GladeBlock)))
                {
                    int zone = ZoneOf(z);
                    uint look = TerrainFeatures.Hash(seed, track, station, SaltLook);
                    double offset = BandNear + row * RowPitch + RowJitter * ((look & 0xFF) / 256.0);
                    double x = RunLayout.CentreX(seed, track, z) + side * offset;

                    if (x >= minX && x < maxX && TerrainFeatures.U01(seed, track, station, SaltKeep) < BandKeep[zone])
                    {
                        uint pick = TerrainFeatures.Hash(seed, track, station, SaltSpecies);
                        Species species = BandSpecies(zone, row, (pick >> 8) * (1.0 / 16777216.0));
                        var tree = new Tree
                        {
                            X = x,
                            Z = z,
                            Species = species,
                            Variant = (int)(((look >> 8) & 0xFF) % Variants),
                            Scale = ScaleMin + (ScaleMax - ScaleMin) * (((look >> 16) & 0xFF) / 255f),
                            Yaw = 360f * ((look >> 24) / 256f),
                            Keep = (BandRows - 1 - row) + (pick & 0xFF) / 256f
                        };

                        if (Stands(seed, s, tree, RunClear, blocked))
                        {
                            output.Add(tree);
                            added++;
                        }
                    }
                }

                z = next;
            }
            return added;
        }

        /// <summary>Whether a block (0 to 7, GladeBlock long) of one side of a segment is left open as a glade, all three rows. sideRow: segment * 2, and 1 more on the side of the larger x.</summary>
        internal static bool Glade(int seed, int track, int sideRow, int block)
        {
            return TerrainFeatures.U01(seed, track, sideRow * BlocksPerSide + block, SaltGlade) < GladeShare;
        }

        // The species of a band tree: saplings first in the front row, then the zone's mix
        private static Species BandSpecies(int zone, int row, double u)
        {
            if (row == 0)
            {
                if (u < FrontSaplings) return Species.Sapling;
                u = (u - FrontSaplings) / (1 - FrontSaplings);
            }

            double pine = BandMix[zone, 0], spruce = BandMix[zone, 1], fir = BandMix[zone, 2];
            if (u < pine) return Of(u, pine, PonderosaOfPine[zone], Species.Ponderosa, Species.Pine);
            u -= pine;
            if (u < spruce) return Of(u, spruce, BlueOfSpruce[zone], Species.BlueSpruce, Species.Spruce);
            u -= spruce;
            return u < fir ? Of(u, fir, BlueOfFir[zone], Species.BlueSpruce, Species.Fir) : Species.Broadleaf;
        }

        // Which of two kinds, where one has part of the other's share of the draw: u runs from 0 to share
        private static Species Of(double u, double share, double part, Species few, Species many)
        {
            return u < share * part ? few : many;
        }

        /// <summary>The thicket trees whose trunks stand inside the rectangle (see Plan).</summary>
        public static int Thickets(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            Func<double, double, double> groveCover, Func<double, double, bool> blocked, List<Tree> output)
        {
            if (output == null || groveCover == null || !(maxX > minX) || !(maxZ > minZ)) return 0;

            // Cells whose thicket can reach into the rectangle
            int i0 = (int)Math.Floor((minX - ThicketRadius) / ThicketCell);
            int i1 = (int)Math.Floor((maxX + ThicketRadius) / ThicketCell);
            int j0 = (int)Math.Floor((minZ - ThicketRadius) / ThicketCell);
            int j1 = (int)Math.Floor((maxZ + ThicketRadius) / ThicketCell);

            int added = 0;
            for (int i = i0; i <= i1; i++)
            {
                for (int j = j0; j <= j1; j++)
                {
                    added += AddThicket(seed, s, i, j, minX, minZ, maxX, maxZ, groveCover, blocked, output);
                }
            }
            return added;
        }

        /// <summary>
        /// Where the thicket of cell (i, j) would stand (the cells are ThicketCell square, cell i
        /// running from i ThicketCell to (i + 1) ThicketCell): its centre, anywhere in the middle
        /// 60 % of the cell, so its trees, and anything drawn up to 0.2 ThicketCell round it (the
        /// ground tint's thicket floor), stay inside the cell. Whether it is there is HasThicket.
        /// </summary>
        public static void ThicketCentre(int seed, int i, int j, out double cx, out double cz)
        {
            uint centre = TerrainFeatures.Hash(seed, i, j * ThicketSlots + ThicketSlots - 1, SaltThicketTree);
            cx = (i + 0.2 + 0.6 * ((centre & 0xFFFF) / 65536.0)) * ThicketCell;
            cz = (j + 0.2 + 0.6 * ((centre >> 16) / 65536.0)) * ThicketCell;
        }

        /// <summary>
        /// True if cell (i, j) holds a thicket, centred at (cx, cz) as ThicketCentre gives it: the
        /// zone's chance came up and the groves are thick there (groveCover is
        /// TerrainGenerator.GroveCover). Some of its trees may still be kept off by the runs, the
        /// ice, the start lane or the caller's blocked ground.
        /// </summary>
        public static bool HasThicket(int seed, int i, int j, double cx, double cz, Func<double, double, double> groveCover)
        {
            if (groveCover == null) return false;

            uint on = TerrainFeatures.Hash(seed, i, j, SaltThicket);
            double chance = cz < OpeningZ ? OpeningChance : ThicketChance[ZoneOf(cz)];
            if ((on >> 8) * (1.0 / 16777216.0) >= chance) return false;

            double cover = groveCover(cx, cz);
            return cover >= ThicketCover;
        }

        // The thicket of cell (i, j), if it has one: the trees of it inside the rectangle
        private static int AddThicket(int seed, TerrainFeatureSettings s, int i, int j, double minX, double minZ,
            double maxX, double maxZ, Func<double, double, double> groveCover, Func<double, double, bool> blocked, List<Tree> output)
        {
            ThicketCentre(seed, i, j, out double cx, out double cz);
            if (cx + ThicketRadius < minX || cx - ThicketRadius >= maxX || cz + ThicketRadius < minZ || cz - ThicketRadius >= maxZ)
            {
                return 0;
            }
            if (!HasThicket(seed, i, j, cx, cz, groveCover)) return 0;

            uint on = TerrainFeatures.Hash(seed, i, j, SaltThicket);
            int count = ThicketMin + (int)((on & 0xFF) % (uint)(ThicketMax - ThicketMin + 1));
            int added = 0;
            for (int k = 0; k < count; k++)
            {
                int slot = j * ThicketSlots + k;
                uint at = TerrainFeatures.Hash(seed, i, slot, SaltThicketTree);
                double angle = 2 * Math.PI * ((at & 0xFFFF) / 65536.0);
                double r = ThicketRadius * Math.Sqrt((at >> 16) / 65536.0);
                double x = cx + r * Math.Sin(angle);
                double z = cz + r * Math.Cos(angle);
                if (x < minX || x >= maxX || z < minZ || z >= maxZ) continue;

                uint pick = TerrainFeatures.Hash(seed, i, slot, SaltThicketLook);
                uint look = TerrainFeatures.Hash(unchecked((int)pick), i, slot, SaltThicketLook);
                var tree = new Tree
                {
                    X = x,
                    Z = z,
                    Species = ThicketSpecies(r, ZoneOf(z), (pick >> 8) * (1.0 / 16777216.0)),
                    Variant = (int)((look & 0xFF) % Variants),
                    Scale = ScaleMin + (ScaleMax - ScaleMin) * (((look >> 8) & 0xFF) / 255f),
                    Yaw = 360f * (((look >> 16) & 0xFF) / 256f),
                    Keep = (r > RimFrom ? 0f : 1f) + (pick & 0xFF) / 256f
                };

                if (Stands(seed, s, tree, ThicketClear, blocked))
                {
                    output.Add(tree);
                    added++;
                }
            }
            return added;
        }

        // The species of a thicket tree r metres from its centre: saplings come in on the rim
        private static Species ThicketSpecies(double r, int zone, double u)
        {
            bool rim = r > RimFrom;
            if (rim)
            {
                if (u < RimSaplings) return Species.Sapling;
                u = (u - RimSaplings) / (1 - RimSaplings);
            }

            if (u < ThicketSpruce) return Of(u, ThicketSpruce, ThicketBlue, Species.BlueSpruce, Species.Spruce);
            u -= ThicketSpruce;
            if (u >= ThicketPine) return Species.Fir;
            return Of(u, ThicketPine, rim || PonderosaOfPine[zone] <= 0 ? 0 : ThicketPonderosa, Species.Ponderosa, Species.Pine);
        }

        /// <summary>
        /// True where a tree may stand: off the start lane (its whole crown), out of the course's
        /// sections (its whole crown), off the ice, at least runClear from any groomed run's
        /// centre, off every run and the strip cleared beside it, and off the caller's blocked
        /// ground (its trunk and a metre round it).
        /// </summary>
        private static bool Stands(int seed, TerrainFeatureSettings s, in Tree tree, double runClear,
            Func<double, double, bool> blocked)
        {
            double x = tree.X, z = tree.Z;
            double r = Reach(tree.Species) * tree.Scale;
            if (!KeepsStartLane(x, z, r)) return false;
            if (InCourseSection(z - r) || InCourseSection(z + r)) return false;
            if (GlacierLayout.IceAmount(seed, s, x, z - r) > 0 || GlacierLayout.IceAmount(seed, s, x, z) > 0
                || GlacierLayout.IceAmount(seed, s, x, z + r) > 0)
            {
                return false;
            }
            if (NearGroomedCentre(seed, s, x, z, runClear) || RunLayout.ClearsTrees(seed, s, x, z)) return false;

            if (blocked == null) return true;
            for (int k = 0; k < 5; k++)
            {
                double px = x + (k == 1 ? TrunkClear : (k == 2 ? -TrunkClear : 0));
                double pz = z + (k == 3 ? TrunkClear : (k == 4 ? -TrunkClear : 0));
                if (blocked(px, pz)) return false;
            }
            return true;
        }

        /// <summary>
        /// True in the sections the course dresses itself (SectionFlags.NoForest: all but the glacier):
        /// no band, thicket or outcrop stands there.
        /// </summary>
        public static bool InCourseSection(double z)
        {
            return CourseMap.HasFlagAt(z, SectionFlags.NoForest);
        }

        /// <summary>
        /// The start rule every solid keeps (PropLayout's): nothing reaching above the spawn's
        /// line, and nothing reaching into the straight lane down from the spawn. r is how far the
        /// tree reaches out from its trunk.
        /// </summary>
        public static bool KeepsStartLane(double x, double z, double r)
        {
            if (z - r < PropLayout.SpawnZ) return false;
            return !(z - r < PropLayout.StartLaneZ && Math.Abs(x) < PropLayout.StartLaneHalfWidth + r);
        }

        /// <summary>
        /// True within distance of the centre line of a groomed run (open, fenced or lit),
        /// measured as RunLayout measures a run's width: straight across the run beside it, and
        /// from the end of its centre line beyond the end, where the run stops.
        /// </summary>
        public static bool NearGroomedCentre(int seed, TerrainFeatureSettings s, double x, double z, double distance)
        {
            if (!RunLayout.Enabled(s)) return false;

            // Tracks are a lane apart, so only the one whose lane x is in can be near
            int track = RunLayout.TrackOf(x);
            int s0 = RunLayout.SegmentOf(z - distance);
            int s1 = RunLayout.SegmentOf(z + distance);
            for (int index = s0; index <= s1; index++)
            {
                RunKind kind = RunLayout.KindOf(seed, s, track, index);
                if (kind != RunKind.Open && kind != RunKind.Fenced && kind != RunKind.Lit) continue;

                double top = index * RunLayout.SegmentLength;
                double along = z < top ? top : (z >= top + RunLayout.SegmentLength ? top + RunLayout.SegmentLength : z);
                double dx = x - RunLayout.CentreX(seed, track, along);
                double dz = z - along;
                if (dx * dx + dz * dz < distance * distance) return true;
            }
            return false;
        }

        private static int ClampZone(int zone)
        {
            return zone < 0 ? 0 : (zone > 2 ? 2 : zone);
        }
    }
}
