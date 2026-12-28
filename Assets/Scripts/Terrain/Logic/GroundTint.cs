using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The colour of the ground, with no new shader and no extra draw call. URP Lit never reads
    /// vertex colours, but it always samples its _BaseMap with UV0, which the chunks had and nothing
    /// used. So every chunk vertex carries coordinates into a tiny palette (Columns x Rows) in its
    /// UV0, and the chunks draw with their own copy of the snow material that has the palette as
    /// its _BaseMap (TerrainGenerator.Tint.cs). The snow tracks colour their marks the same way
    /// (TrackPalette).
    ///
    /// U is exposure, how much earth and rock show through: snow at 0, earth and scree at 1. V is
    /// the snow's tone: packed or lying in a hollow (row 0, cool), open snow (row 1, whose first
    /// texel is exactly the snow material's colour), the forest's edge (row 2) and the forest
    /// floor (row 3: darker, cooler snow in the trees' shade, and brown needle litter and earth
    /// where it thins). So earth shows on ground steep for its place on the course (chute walls,
    /// drop and cliff landings: the thresholds follow CourseMap's grade), the couloir's rock is
    /// bare, the moraine's stones and the scree at the couloir's walls are a cooler grey, a little earth shows on sharp crests, hollows and troughs are blue-white, the
    /// groomed runs are packed, the snow in the forest bands beside the runs and under the
    /// thickets is the forest floor's, with litter showing through it at a thicket's heart, and
    /// the snow among the groves' scattered trees is a little greyer than the open snow, no
    /// more: they stand tens of metres apart, and a forest floor laid under all of them turned
    /// whole fields grey-green.
    ///
    /// Every input comes from world positions and the chunk's apron height map, so two chunks
    /// agree exactly along the edge they share. Colours are display (sRGB) values, and the
    /// palette is an sRGB texture.
    /// </summary>
    public static class GroundTint
    {
        public const int Columns = 8;   // exposure, 0 to 1
        public const int Rows = 4;      // tone

        public const int PackedRow = 0;
        public const int OpenRow = 1;
        public const int EdgeRow = 2;
        public const int FloorRow = 3;

        /// <summary>The plain snow: the centre of texel (0, OpenRow), U(0) and V(1/3).</summary>
        public const float PlainU = 0.0625f;
        public const float PlainV = 0.375f;

        // Earth starts to show at this total slope (the mountain's grade included) and is bare by
        // the second, on the bunny slope's 0.15 grade: chute walls reach 0.47-0.64, drop and cliff
        // landings 0.45-0.72. Both move up with the course's grade (SteepShift).
        public const double SteepFrom = 0.30;
        public const double SteepTo = 0.55;

        /// <summary>The fastest SteepShift changes down the slope, per metre (the couloir's exit: 0.00227).</summary>
        public const double MaxShiftPerMetre = 0.0024;

        // The couloir's rock (CourseMap.CouloirRock) shows from the first share and is bare by the second
        public const double CouloirRockFrom = 0.35;
        public const double CouloirRockTo = 0.65;

        // Crests and hollows by the Laplacian of the height, in 1/m: roller crests and troughs
        // reach 0.0175, chute rims and floors 0.125, the relief's spurs 0.0064, the base noise 0.0003
        public const double CurveFrom = 0.004;
        public const double CurveTo = 0.02;

        /// <summary>How much earth a sharp crest shows, where the wind strips the snow.</summary>
        public const double CrestExposure = 0.35;

        // Earth shows less in the gentle Tutorial zone and more in the Extreme one
        public const double RockTutorial = 0.8;
        public const double RockForest = 1.0;
        public const double RockExtreme = 1.15;

        // The trees each zone plants (TerrainGenerator.GetTreeDensity), blended across the zone
        // edges: the zones change per chunk row, and a tint that did would step at the chunk edges
        public const double TreesTutorial = 0.3;
        public const double TreesForest = 1.0;
        public const double TreesExtreme = 0.6;

        // The moraine (MoraineLayout) shows this much of its earth and stone at most, and the scree of the couloir (ScreeLayout) this much of its gravel;
        // that takes the tone so far toward the packed row, whose bare end is grey
        public const double MoraineBare = 0.85, ScreeBare = 0.9;
        public const double MoraineGrey = 0.6;

        // The groves' scattered trees take the tone only this far toward the forest floor (at a
        // full grove in the Forest zone, about two thirds of the way to the forest's edge)
        public const double GroveShare = 0.35;

        // A thicket's floor (ForestLayout's thickets): the forest floor's tone to ThicketFloorFull
        // from its centre, fading out by ThicketFloorEdge, past its rim of saplings but inside its
        // cell (ForestLayout.ThicketCentre); and needle litter through the snow, an exposure of
        // ThicketLitter at the centre, gone by ThicketLitterEdge
        public const double ThicketFloorFull = 6;
        public const double ThicketFloorEdge = 12.5;
        public const double ThicketLitter = 0.25;
        public const double ThicketLitterEdge = 8;

        // The forest bands stand from BandNear to BandFar of the centre of every groomed run (the
        // same as ForestLayout.BandNear and BandFar); this is the share of their stations that
        // keep a tree in each zone
        public const double BandNear = 22;
        public const double BandFar = 40;
        public const double BandTutorial = 0.80;
        public const double BandForest = 0.85;
        public const double BandExtreme = 0.70;

        // The bands' floor rises over the run's margin (where the stumps and logs lie) to their
        // first row, and fades out beyond their last
        public const double BandRise = 4;
        public const double BandFall = 6;

        // A groomed run's snow is packed to 2 m inside its edge and gone 1 m outside it
        public const double GroomedInside = 2;
        public const double GroomedOutside = 1;

        // A vertex this near (m) a vertical step's own rows is one of them
        private const double EdgeReach = 0.1;

        // The zones' edges, blended as TerrainFeatures grows the rollers and chutes
        private const double ForestFrom = 1800;
        private const double ForestTo = 2200;
        private const double ExtremeFrom = 4800;
        private const double ExtremeTo = 5200;

        // Display colours at exposure 0, 2/7, 4/7 and 1 (columns 0, 2, 4 and 7) in each row; the
        // columns between are blended from the two either side
        private static readonly int[] AnchorColumns = { 0, 2, 4, 7 };
        private static readonly float[,] Anchors =
        {
            // Row 0, packed or in a hollow: cool snow, then grey, then cool scree
            { 0.85f, 0.90f, 0.99f,   0.80f, 0.85f, 0.93f,   0.62f, 0.62f, 0.64f,   0.44f, 0.45f, 0.48f },
            // Row 1, open snow: the snow material itself, thin wind-crusted snow, snow and earth, earth and scree
            { 0.95f, 0.97f, 1.00f,   0.91f, 0.89f, 0.86f,   0.68f, 0.58f, 0.46f,   0.45f, 0.37f, 0.29f },
            // Row 2, the forest's edge: snow a little in the trees' shade, then litter and earth
            { 0.88f, 0.90f, 0.94f,   0.80f, 0.77f, 0.73f,   0.55f, 0.45f, 0.35f,   0.36f, 0.28f, 0.20f },
            // Row 3, the forest floor: darker, cool snow in the shade (never green: under a warm
            // sun a green-grey snow reads as a field of grass), then brown needle litter and earth
            { 0.80f, 0.83f, 0.88f,   0.66f, 0.60f, 0.53f,   0.45f, 0.36f, 0.26f,   0.30f, 0.23f, 0.16f }
        };

        /// <summary>The display colour of palette texel (column, row).</summary>
        public static void Texel(int column, int row, out float r, out float g, out float b)
        {
            if (column < 0 || column >= Columns) throw new ArgumentOutOfRangeException(nameof(column));
            if (row < 0 || row >= Rows) throw new ArgumentOutOfRangeException(nameof(row));

            int a = 0;
            while (AnchorColumns[a + 1] < column) a++;

            int from = AnchorColumns[a];
            int to = AnchorColumns[a + 1];
            if (column == from || column == to)
            {
                int k = 3 * (column == from ? a : a + 1);
                r = Anchors[row, k];
                g = Anchors[row, k + 1];
                b = Anchors[row, k + 2];
                return;
            }

            float t = (float)(column - from) / (to - from);
            r = Anchors[row, 3 * a] + (Anchors[row, 3 * a + 3] - Anchors[row, 3 * a]) * t;
            g = Anchors[row, 3 * a + 1] + (Anchors[row, 3 * a + 4] - Anchors[row, 3 * a + 1]) * t;
            b = Anchors[row, 3 * a + 2] + (Anchors[row, 3 * a + 5] - Anchors[row, 3 * a + 2]) * t;
        }

        /// <summary>The palette's U for an exposure (0 to 1): from the first column's centre to the last's.</summary>
        public static float U(double exposure)
        {
            return (float)((0.5 + (Columns - 1) * Clamp01(exposure)) / Columns);
        }

        /// <summary>
        /// The palette's U on snow a groomer has combed (0 to 1): below the first column's centre, down
        /// to the palette's very edge. The palette is clamped, so the colour is the first column's all
        /// the way, and SnowGround.shader can tell a groomed run by it and draw the comb's lines there.
        /// </summary>
        public static float Combed(float u, double combed)
        {
            return u - PlainU * (float)Clamp01(combed);
        }

        /// <summary>The palette's V for a tone (0 to 1): from the first row's centre to the last's.</summary>
        public static float V(double tone)
        {
            return (float)((0.5 + (Rows - 1) * Clamp01(tone)) / Rows);
        }

        /// <summary>
        /// How much earth shows, 0 to 1: on steep ground and, a little, on sharp crests (laplacian
        /// below zero), more so further down the mountain. None on groomed snow, nor on ice, which
        /// has its own material.
        /// </summary>
        public static double Exposure(double slope, double laplacian, double z, double groomed, double ice)
        {
            return ExposureWith(slope, laplacian, ZoneRock(z), groomed, ice, 0, SteepShift(z));
        }

        /// <summary>
        /// As Exposure, with needle litter (an exposure, from ThicketFloor) showing through the snow
        /// too: whichever shows more, and neither on groomed snow or ice.
        /// </summary>
        public static double Exposure(double slope, double laplacian, double z, double groomed, double ice, double litter)
        {
            return ExposureWith(slope, laplacian, ZoneRock(z), groomed, ice, litter, SteepShift(z));
        }

        /// <summary>
        /// How much steeper than the bunny slope the course's base slope is at z (CourseMap.Grade less
        /// BunnyGrade): 0 on the first 600 m, 0.08 on the main slope, up to 0.308 in the couloir's
        /// drop-in. SteepFrom and SteepTo move up by this, so earth shows on ground as much steeper
        /// than its own slope as it did on the old 0.15 mountain. Never below 0: on the Alpine Lodge's
        /// gentler floor earth still waits for the slopes it needs on the bunny slope.
        /// </summary>
        public static double SteepShift(double z)
        {
            return Math.Max(0, CourseMap.Grade(z) - CourseMap.BunnyGrade);
        }

        /// <summary>How bare the couloir's rock shows at (x, z), 0 to 1: Smooth(CouloirRockFrom, CouloirRockTo, CourseMap.CouloirRock).</summary>
        public static double CouloirRockShare(int seed, double x, double z)
        {
            return TerrainFeatures.Smooth(CouloirRockFrom, CouloirRockTo, CourseMap.CouloirRock(seed, x, z));
        }

        /// <summary>
        /// The snow's tone, 0 to 1 (row 0 to row 3): open snow is a third, the forest (0 to 1) takes
        /// it toward the forest floor, and hollows (laplacian above zero) and groomed snow toward
        /// the packed row. No trees stand on a groomed run, so there the forest is 0 and the snow
        /// is packed.
        /// </summary>
        public static double Tone(double forest, double laplacian, double groomed)
        {
            double hollow = TerrainFeatures.Smooth(CurveFrom, CurveTo, laplacian);
            return Clamp01((1 + 2 * Clamp01(forest) - Math.Max(hollow, Clamp01(groomed))) / 3);
        }

        /// <summary>How thickly the zone at z is planted with trees, blended smoothly across the zone edges.</summary>
        public static double ForestDensity(double z)
        {
            return ZoneBlend(z, TreesTutorial, TreesForest, TreesExtreme);
        }

        /// <summary>How much more (or less) earth the zone at z shows on the same ground.</summary>
        public static double ZoneRock(double z)
        {
            return ZoneBlend(z, RockTutorial, RockForest, RockExtreme);
        }

        /// <summary>How thick the forest bands beside the groomed runs are at z.</summary>
        public static double BandCover(double z)
        {
            return ZoneBlend(z, BandTutorial, BandForest, BandExtreme);
        }

        /// <summary>How much of a forest band's ground lies this far from a groomed run's centre, 0 to 1.</summary>
        public static double BandProfile(double distance)
        {
            return TerrainFeatures.Smooth(BandNear - BandRise, BandNear, distance)
                * (1 - TerrainFeatures.Smooth(BandFar, BandFar + BandFall, distance));
        }

        /// <summary>
        /// How much of world (x, z) is a thicket's floor, 0 to 1, and how much needle litter shows
        /// through the snow there (an exposure, 0 to ThicketLitter). grove is the groves' cover
        /// (TerrainGenerator.GroveCover), which decides with the zone's chance whether a cell has a
        /// thicket at all (ForestLayout.HasThicket). Only the cell (x, z) lies in can reach it: a
        /// floor never leaves its thicket's cell. None on the start lane, which keeps its trees off.
        /// Where the trees are cleared (runs, ice) is the caller's to check, as for the groves.
        /// </summary>
        public static double ThicketFloor(int seed, double x, double z, Func<double, double, double> grove, out double litter)
        {
            litter = 0;
            if (grove == null || !ForestLayout.KeepsStartLane(x, z, 0)) return 0;

            int i = (int)Math.Floor(x / ForestLayout.ThicketCell);
            int j = (int)Math.Floor(z / ForestLayout.ThicketCell);
            ForestLayout.ThicketCentre(seed, i, j, out double cx, out double cz);
            if (!ForestLayout.HasThicket(seed, i, j, cx, cz, grove)) return 0;

            double dx = x - cx, dz = z - cz;
            return ThicketProfile(Math.Sqrt(dx * dx + dz * dz), out litter);
        }

        /// <summary>A thicket's floor this far (m) from its centre, 0 to 1, and its needle litter (an exposure).</summary>
        public static double ThicketProfile(double distance, out double litter)
        {
            litter = ThicketLitter * (1 - TerrainFeatures.Smooth(0, ThicketLitterEdge, distance));
            return 1 - TerrainFeatures.Smooth(ThicketFloorFull, ThicketFloorEdge, distance);
        }

        /// <summary>How much of a groomed run's packed snow lies this far from its centre, 0 to 1.</summary>
        public static double GroomedProfile(double distance)
        {
            return 1 - TerrainFeatures.Smooth(RunLayout.HalfWidth - GroomedInside, RunLayout.HalfWidth + GroomedOutside, distance);
        }

        /// <summary>How groomed the snow at world (x, z) is, 0 to 1: packed on an open, fenced or lit run, along a town's or the resort's streets, down the light show's drives and between the trick park's fences.</summary>
        public static double Groomed(int seed, TerrainFeatureSettings s, double x, double z)
        {
            double groomed = TrackRow.At(seed, s, RunLayout.TrackOf(x), z).GroomedAt(x);
            CourseSection section = CourseMap.SectionAt(z);
            if (section == CourseSection.TrickPark) groomed = Math.Max(groomed, TrickParkLayout.Packed(x, z));
            if (section == CourseSection.LightShow) groomed = Math.Max(groomed, LightShowLayout.Packed(seed, x, z));
            if (section == CourseSection.Resort) groomed = Math.Max(groomed, ResortLayout.Packed(seed, x, z));
            return section == CourseSection.Town ? Math.Max(groomed, TownLayout.Packed(seed, x, z)) : groomed;
        }

        /// <summary>How much of world (x, z) is the ground of a groomed run's forest bands, 0 to 1.</summary>
        public static double ForestBand(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return TrackRow.At(seed, s, RunLayout.TrackOf(x), z).BandAt(x);
        }

        /// <summary>
        /// Palette coordinates for every vertex of chunk (coordX, coordZ), into uv: two floats (U, V)
        /// per vertex, row by row (vertex (x, y) at 2 (y width + x)), as TerrainChunk lays its
        /// vertices out. apron is the chunk's apron height map (apron[x + 1, y + 1] is vertex (x, y),
        /// in units of heightMultiplier metres) and its world positions are the ones
        /// TerrainGenerator.GenerateHeightMap uses, from global vertex indices, so neighbouring
        /// chunks agree bit for bit on the edge they share. grove gives the share of trees that
        /// stand at a world position (TerrainGenerator.GroveCover). Run lookups are made once per
        /// row and track, and thicket lookups once per row and cell; the grove is read once per
        /// vertex, and not at all where trees are cleared.
        /// whole: the snow over a tunnel through a ridge, not its floor (SnowTunnelLid).
        /// Throws on a null or misfit apron or uv; the caller then draws the plain snow (FillPlain).
        /// </summary>
        public static void Build(int seed, TerrainFeatureSettings s, int coordX, int coordZ, double chunkSize,
            float[,] apron, double heightMultiplier, Func<double, double, double> grove, float[] uv, bool whole = false)
        {
            if (apron == null) throw new ArgumentNullException(nameof(apron));
            if (grove == null) throw new ArgumentNullException(nameof(grove));
            if (uv == null) throw new ArgumentNullException(nameof(uv));

            int width = apron.GetLength(0) - 2;
            int height = apron.GetLength(1) - 2;
            if (width < 2 || height != width)
            {
                throw new ArgumentException("The apron must be square, one vertex wider than the chunk all round.", nameof(apron));
            }
            if (uv.Length != 2 * width * height) throw new ArgumentException("uv needs two floats per vertex.", nameof(uv));
            if (!(chunkSize > 0)) throw new ArgumentOutOfRangeException(nameof(chunkSize));

            int span = width - 1;
            double spacing = chunkSize / span;
            double half = chunkSize * 0.5;
            int baseX = coordX * span;
            int baseZ = coordZ * span;
            double slopeScale = heightMultiplier / (2 * spacing);
            double curveScale = heightMultiplier / (spacing * spacing);

            int firstTrack = RunLayout.TrackOf(baseX * spacing - half);
            int lastTrack = RunLayout.TrackOf((baseX + span) * spacing - half);
            var tracks = new TrackRow[lastTrack - firstTrack + 1];

            // The thicket cell last looked up, and what it holds (ThicketFloor, cached)
            int cellI = int.MinValue, cellJ = int.MinValue;
            bool cellThicket = false;
            double thicketX = 0, thicketZ = 0;

            // The drop cell last looked up, and its drop
            int dropI = int.MinValue, dropJ = int.MinValue;
            bool hasDrop = false;
            DropFeature drop = default;

            // The couloir's fans of scree that reach into the chunk
            double low = baseZ * spacing - half, high = (baseZ + span) * spacing - half;
            var scree = new List<ScreeLayout.Fan>();
            ScreeLayout.InRect(seed, s, baseX * spacing - half - 3 * ScreeLayout.Out, low - ScreeLayout.HalfLong, (baseX + span) * spacing - half + 3 * ScreeLayout.Out, high + ScreeLayout.HalfLong, scree);

            int i = 0;
            for (int y = 0; y < height; y++)
            {
                double wz = (baseZ + y) * spacing - half;
                double density = ForestDensity(wz);
                double rock = ZoneRock(wz);
                double shift = SteepShift(wz);
                double bandCover = BandCover(wz);
                // In the boulder field the ice is creek by creek, so each vertex asks for its own below
                bool iceVaries = GlacierLayout.IceVariesAcross(s, wz);
                double iceAmount = iceVaries ? 0 : GlacierLayout.IceAmount(seed, s, 0, wz);
                double ice = Clamp01(iceAmount);
                bool iced = iceAmount > 0;

                // The couloir shows its rock; it and the other treeless sections have no scattered trees
                // or thickets, so no forest floor either
                CourseSection section = CourseMap.SectionAt(wz);
                bool couloir = section == CourseSection.Couloir;
                bool town = section == CourseSection.Town;
                bool park = section == CourseSection.TrickPark;
                bool show = section == CourseSection.LightShow;
                bool resort = section == CourseSection.Resort;
                bool river = section == CourseSection.IceRiver;
                bool cliffs = section == CourseSection.Cliffs;
                bool glacier = section == CourseSection.Glacier && MoraineLayout.IsReserved(seed, s, 0, wz);
                bool treeless = iced || CourseMap.HasFlag(section, SectionFlags.Treeless);
                for (int t = 0; t < tracks.Length; t++)
                {
                    tracks[t] = TrackRow.At(seed, s, firstTrack + t, wz);
                }

                int ya = y + 1;
                for (int x = 0; x < width; x++, i++)
                {
                    double wx = (baseX + x) * spacing - half;
                    TrackRow run = tracks[RunLayout.TrackOf(wx) - firstTrack];

                    // The slope (the mountain's grade included) and the Laplacian, from the apron as
                    // TerrainChunk's normals are, so an edge vertex reads the same on both chunks
                    int xa = x + 1;
                    double here = apron[xa, ya];
                    double left = apron[xa - 1, ya];
                    double right = apron[xa + 1, ya];
                    double back = apron[xa, ya - 1];
                    double front = apron[xa, ya + 1];
                    double gx = (right - left) * slopeScale;
                    double gz = (front - back) * slopeScale;
                    double slope = Math.Sqrt(gx * gx + gz * gz);
                    double laplacian = (left + right + back + front - 4 * here) * curveScale;

                    // The lip and foot rows of a vertical step stand under its cap and its rock face: the
                    // step is not a steep slope of earth, and its snow is plain up to the edge
                    int di = (int)Math.Floor(wx / TerrainFeatures.DropCellX);
                    int dj = (int)Math.Floor(wz / TerrainFeatures.DropCellZ);
                    if (di != dropI || dj != dropJ)
                    {
                        dropI = di;
                        dropJ = dj;
                        hasDrop = TerrainFeatures.TryGetDrop(seed, s, di, dj, out drop);
                    }
                    if ((hasDrop && CliffStep.InStep(seed, in drop, wx, wz, EdgeReach))
                        || SnowEdge.IsBreak(left * heightMultiplier, here * heightMultiplier, right * heightMultiplier, spacing)
                        || SnowEdge.IsBreak(back * heightMultiplier, here * heightMultiplier, front * heightMultiplier, spacing))
                    {
                        slope = 0;
                        laplacian = 0;
                    }

                    // The river's banks and bed are snow all through; the bed under the ice lies in its shade, and the wood on the banks has a wood's floor
                    if (river)
                    {
                        slope = 0;
                        laplacian = 0;
                    }

                    // Wherever trees may stand (TerrainGenerator.IsTreeCleared: not on or beside a run,
                    // nor where there is any ice, nor in the course's treeless sections)
                    // the groves' share of the forest floor and the thickets' floor and litter
                    // (ThicketFloor); and the bands' floor beside the groomed runs
                    double forest = 0, litter = 0;
                    if (!treeless && !run.ClearsTrees(wx))
                    {
                        forest = GroveShare * density * Clamp01(grove(wx, wz));

                        int ci = (int)Math.Floor(wx / ForestLayout.ThicketCell);
                        int cj = (int)Math.Floor(wz / ForestLayout.ThicketCell);
                        if (ci != cellI || cj != cellJ)
                        {
                            cellI = ci;
                            cellJ = cj;
                            ForestLayout.ThicketCentre(seed, ci, cj, out thicketX, out thicketZ);
                            cellThicket = ForestLayout.HasThicket(seed, ci, cj, thicketX, thicketZ, grove);
                        }
                        if (cellThicket && ForestLayout.KeepsStartLane(wx, wz, 0))
                        {
                            double dx = wx - thicketX, dz = wz - thicketZ;
                            forest = Math.Max(forest, ThicketProfile(Math.Sqrt(dx * dx + dz * dz), out litter));
                        }
                    }
                    forest = Math.Max(forest, bandCover * run.BandAt(wx));
                    if (river) forest = Math.Max(forest, Math.Max(IceRiverLayout.BedShade(seed, s, wx, wz), IceRiverWood.FloorShare(seed, s, wx, wz)));

                    // Broken rock shows through the snow round the foot of the couloir's faces, as the litter does
                    if (couloir && (whole || !(s.SnowTunnels && SnowTunnelThrough.InSlot(seed, wx, wz)))) litter = Math.Max(litter, CouloirRockShare(seed, wx, wz));

                    // The bank of stones where the glacier ends, and the gravel at the foot of the couloir's walls
                    double grey = 0;
                    if (glacier)
                    {
                        double stony = MoraineLayout.Stoniness(seed, s, wx, wz);
                        litter = Math.Max(litter, MoraineBare * stony);
                        grey = MoraineGrey * stony;
                    }
                    for (int f = 0; f < scree.Count; f++)
                    {
                        double gravel = ScreeLayout.Share(seed, scree[f], wx, wz);
                        if (gravel <= 0) continue;
                        litter = Math.Max(litter, ScreeBare * gravel);
                        grey = Math.Max(grey, gravel);
                    }

                    if (iceVaries) ice = Clamp01(GlacierLayout.IceAmount(seed, s, wx, wz));

                    double groomed = run.GroomedAt(wx);
                    if (town) groomed = Math.Max(groomed, TownLayout.Packed(seed, wx, wz));
                    if (park) groomed = Math.Max(groomed, TrickParkLayout.Packed(wx, wz));
                    if (show) groomed = Math.Max(groomed, LightShowLayout.Packed(seed, wx, wz));
                    if (resort) groomed = Math.Max(groomed, ResortLayout.Packed(seed, wx, wz));
                    if (cliffs) groomed = Math.Max(groomed, SkiJumpLayout.Packed(seed, wx, wz));

                    // A town's and the resort's streets are packed by their traffic, and ice takes no comb
                    double combed = town || resort ? 0 : groomed * (1 - ice);
                    uv[2 * i] = Combed(U(ExposureWith(slope, laplacian, rock, groomed, ice, litter, shift)), combed);
                    uv[2 * i + 1] = V(Tone(forest, laplacian, groomed) * (1 - grey));
                }
            }
        }

        /// <summary>
        /// Every vertex at the plain snow's texel (PlainU, PlainV), two floats each: what a chunk is
        /// drawn with when its tint could not be built. A null or short array would not do: the
        /// chunk would fall back to its 0-1 grid and stretch the whole palette across itself.
        /// </summary>
        public static void FillPlain(float[] uv)
        {
            if (uv == null) return;
            for (int i = 0; i + 1 < uv.Length; i += 2)
            {
                uv[i] = PlainU;
                uv[i + 1] = PlainV;
            }
        }

        private static double ExposureWith(double slope, double laplacian, double rock, double groomed, double ice, double litter,
            double shift)
        {
            double crest = TerrainFeatures.Smooth(CurveFrom, CurveTo, -laplacian);
            double bare = Math.Max(TerrainFeatures.Smooth(SteepFrom + shift, SteepTo + shift, slope), CrestExposure * crest);
            return Math.Max(Clamp01(bare * rock), Clamp01(litter)) * (1 - Clamp01(groomed)) * (1 - Clamp01(ice));
        }

        private static double ZoneBlend(double z, double tutorial, double forest, double extreme)
        {
            return tutorial
                + (forest - tutorial) * TerrainFeatures.Smooth(ForestFrom, ForestTo, z)
                + (extreme - forest) * TerrainFeatures.Smooth(ExtremeFrom, ExtremeTo, z);
        }

        // 0 for NaN as well as below 0
        private static double Clamp01(double value)
        {
            return value > 0 ? (value < 1 ? value : 1) : 0;
        }

        private static bool IsGroomed(RunKind kind)
        {
            return kind == RunKind.Open || kind == RunKind.Fenced || kind == RunKind.Lit;
        }

        /// <summary>
        /// One run track at one z: what every vertex of a chunk row on that track needs to know
        /// about its run. Groomed and ForestBand ask for it point by point; Build once per row.
        /// </summary>
        private struct TrackRow
        {
            private bool _groomed;         // an open, fenced or lit segment: packed snow and forest bands
            private double _centre;        // its centre line
            private double _clearCentre;   // the line the scattered trees keep clear of...
            private double _clearWidth;    // ...and how far either side (0 where nothing is cleared)

            public static TrackRow At(int seed, TerrainFeatureSettings s, int track, double z)
            {
                var row = new TrackRow();
                int segment = RunLayout.SegmentOf(z);
                RunKind kind = RunLayout.KindOf(seed, s, track, segment);
                if (kind == RunKind.None) return row;

                // Where the scattered trees are cleared, exactly as RunLayout.ClearsTrees has it
                if (kind == RunKind.TreeRun)
                {
                    double start = segment * RunLayout.SegmentLength + RunLayout.TreeRunInset;
                    double end = (segment + 1) * RunLayout.SegmentLength - RunLayout.TreeRunInset;
                    double clear = RunLayout.TreeRunHalfWidth + RunLayout.TreeRunClearance;
                    if (z < start) clear += RunLayout.TreeRunApronFlare * (start - z) / RunLayout.TreeRunInset;
                    else if (z >= end) clear += RunLayout.TreeRunApronFlare * (z - end) / RunLayout.TreeRunInset;
                    row._clearCentre = RunLayout.TreeRunCentreX(seed, track, z);
                    row._clearWidth = clear;
                    return row;
                }

                row._groomed = IsGroomed(kind);
                row._centre = RunLayout.CentreX(seed, track, z);
                row._clearCentre = row._centre;
                row._clearWidth = RunLayout.HalfWidth + RunLayout.TreeClearance;
                return row;
            }

            public double GroomedAt(double x)
            {
                return _groomed ? GroomedProfile(Math.Abs(x - _centre)) : 0;
            }

            public double BandAt(double x)
            {
                return _groomed ? BandProfile(Math.Abs(x - _centre)) : 0;
            }

            public bool ClearsTrees(double x)
            {
                return _clearWidth > 0 && Math.Abs(x - _clearCentre) < _clearWidth;
            }
        }
    }
}
