using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// A ring of wooded foothills between the rider and the far ridges. They rise out of the
    /// haze dark with conifers, end in a saw-tooth of tree tips at the tree line, and the higher
    /// ones go on above it as broken, pointed peaks of bare rock and snow. The far ridges are made of the sky's own
    /// colours; these hills are lit like the land, by the sky and a share of the sun, so they
    /// keep green and grey in view after the fog has taken the snow: green by day, olive at
    /// dusk, dark at night, and gone in a storm like the ridges.
    ///
    /// Shapes and colours only, as plain data, like SkyDome. SkyBackdrop draws them after the
    /// ridges, so they cover the far ranges' lower slopes and the far ranges show above them,
    /// and turns them a little as the rider crosses the mountain, so the near hills slide
    /// against the far ones (ParallaxDegrees).
    /// </summary>
    public static class SkyFoothills
    {
        /// <summary>Columns round the ring, five eighths of a degree each: fine enough for a pointed peak. The mesh repeats the first at the seam.</summary>
        public const int Segments = 576;

        /// <summary>Points up each column: foot, haze line, forest top, rock line, snow line, crest.</summary>
        public const int Rows = 6;

        public const int FootRow = 0;
        public const int HazeRow = 1;
        public const int ForestRow = 2;
        public const int RockRow = 3;
        public const int SnowLineRow = 4;
        public const int CrestRow = 5;

        /// <summary>Degrees above the slope's horizon of the hills' foot: out of sight in the haze, like the ridges' feet.</summary>
        public const float FootHeight = -5f;

        /// <summary>Where the hills come out of the haze: the slope's horizon itself.</summary>
        public const float HazeLine = 0f;

        /// <summary>Degrees above the slope's horizon where the trees give out.</summary>
        public const float TreeLine = 1.8f;

        /// <summary>Every other column's trees stand this much taller, so the tree line is a saw-tooth of tips.</summary>
        public const float TreeTip = 0.35f;

        /// <summary>A crest lower than the tree line plus this is wooded to the top: no rock or snow on it.</summary>
        public const float WoodedMargin = 0.3f;

        // Where a crest is low, the trees stop this far under it (degrees)
        private const float TreesUnderCrest = 0.15f;

        // Bare rock begins this far above the trees, and the snow line is at least twice as far
        // above them, or this far under the crest, whichever is higher (degrees)
        private const float RockAboveTrees = 0.05f;
        private const float SnowAboveTrees = 0.1f;
        private const float SnowUnderCrest = 0.45f;

        // ...and a rock wall runs up between two snow gullies to this much more under it, by the column (degrees)
        private const float SnowGully = 1.3f;

        /// <summary>
        /// Conifers seen from afar: a dark, yellowish green, so the bluish light of midday leaves
        /// them green rather than teal. Each column is shaded a little lighter or darker (Shade).
        /// </summary>
        public static readonly SkyColor ForestAlbedo = new SkyColor(0.13f, 0.30f, 0.11f);

        /// <summary>
        /// How much lighter or darker a column's trees are at most, as a fraction of every channel
        /// alike: enough to mottle the forest, not so much that the columns read as stripes. (A
        /// brown clearing in one column in six, tried before, showed as red and orange streaks.)
        /// </summary>
        public const float ShadeSpread = 0.08f;

        /// <summary>Bare rock: the cool grey of the crags and cliffs on the mountain itself.</summary>
        public static readonly SkyColor RockAlbedo = new SkyColor(0.32f, 0.33f, 0.39f);
        public static readonly SkyColor SnowAlbedo = new SkyColor(0.95f, 0.97f, 1.00f);

        /// <summary>
        /// A peak's two sides: the one that climbs to the right is lighter than its rock and snow by up to
        /// this much, the one that falls away darker, so every peak has an edge down its middle.
        /// </summary>
        public const float SideShade = 0.3f;

        /// <summary>
        /// The share of the sun's (or moon's) light the hills get on average: they face every
        /// way, most of them across the light or away from it, and the sky lights them all round.
        /// </summary>
        public const float SunShare = 0.35f;

        // How much haze lies over each row. The haze line is all haze: the land's far edge sits
        // a little under the slope's horizon, fogged nearly to the horizon's colour, so the hills
        // must rise out of that very colour. Any forest showing there draws the edge, and the
        // chunks loading in along it, as a hard line. The forest stands clear of the haze, and
        // the bare tops are a little farther off
        private const float LineHaze = 1.00f;
        private const float ForestHaze = 0.25f;
        private const float TopHaze = 0.35f;

        /// <summary>
        /// Metres the hills seem to stand from the rider, for parallax: crossing 288 m of the
        /// mountain (one chute lane) turns them about 8 degrees.
        /// </summary>
        public const float ParallaxDistance = 2000f;

        /// <summary>
        /// The axis the hills turn about for parallax: the built slope's own up (its normal), so they
        /// turn in the plane of the slope's horizon and stay seated on it at any angle (within
        /// 0.06 degrees). Turned about the world's up instead, hills built for the side or the
        /// back of the slope, where its horizon is level or raised, would come round to the
        /// front, where it falls away, and stand that much higher than built: almost 4 degrees
        /// with the rider a kilometre across, 12 at a quarter turn.
        /// </summary>
        public static readonly Vec3 ParallaxAxis = new Vec3(0f, 1f, SkyModel.StartGrade).Normalized();

        private const float Deg = MathF.PI / 180f;

        #region Shape

        /// <summary>The azimuth of a column (0 = downhill), in degrees. The seam column is at 360.</summary>
        public static float ColumnAzimuth(int column)
        {
            return column * 360f / Segments;
        }

        /// <summary>
        /// Degrees the hills' skyline stands above the slope's horizon at an azimuth (0 = downhill):
        /// massifs of broken, pointed peaks with low wooded hills between them, 1.3 to 5.5 high, so the
        /// far ridges and the sky stay in view over them and the setting sun and the moon stay well
        /// clear. The same all the way round and every time.
        /// </summary>
        public static float Crest(float azimuthDegrees)
        {
            float mass = Mass(azimuthDegrees * Deg);
            float peaks = Math.Max(Tooth(azimuthDegrees, 53, 0.31f, 0.42f),
                Math.Max(0.84f * Tooth(azimuthDegrees, 79, 0.77f, 0.60f), 0.60f * Tooth(azimuthDegrees, 127, 0.12f, 0.45f)));
            return 1.3f + 4.0f * mass * (0.10f + 0.90f * peaks);
        }

        // Where the high ground is, 0-1: a few massifs round the ring
        private static float Mass(float a)
        {
            float m = 0.62f - 0.40f * MathF.Cos(7f * a + 0.35f) + 0.25f * MathF.Sin(12f * a + 0.4f);
            return Clamp01(m);
        }

        /// <summary>
        /// One row of pointed peaks, 0 to 1: straight up over a share rise of its width and straight down over
        /// the rest, each peak its own height. count of them close the ring.
        /// </summary>
        private static float Tooth(float azimuthDegrees, int count, float phase, float rise)
        {
            float t = azimuthDegrees * count / 360f + phase;
            int k = (int)MathF.Floor(t);
            float f = t - k;
            k = ((k % count) + count) % count;
            float up = f < rise ? f / rise : (1f - f) / (1f - rise);
            return up * (0.45f + 0.55f * Unit(k, PeakStream + (uint)count));
        }

        /// <summary>A column whose crest is too low to clear the trees: wooded to the top, with no rock or snow.</summary>
        public static bool IsWoodedToTheTop(int column)
        {
            return Crest(ColumnAzimuth(Wrap(column))) < TreeLine + WoodedMargin;
        }

        /// <summary>
        /// Degrees above the slope's horizon of the top of a column's trees: the tree line, or
        /// just under a lower crest, and every other column a tip taller.
        /// </summary>
        public static float ForestTop(int column)
        {
            column = Wrap(column);
            float top = Math.Min(Crest(ColumnAzimuth(column)) - TreesUnderCrest, TreeLine);
            return (column & 1) == 0 ? top + TreeTip : top;
        }

        /// <summary>
        /// Degrees above the slope's horizon of a row in a column. A column that is wooded to the
        /// top gathers its rock line, snow line and crest onto the crest. No row ever sits below
        /// the one under it (a tall tip can stand over a low crest), so the hills never fold
        /// over themselves.
        /// </summary>
        public static float RowHeight(int row, int column)
        {
            column = Wrap(column);
            float crest = Crest(ColumnAzimuth(column));
            float forest = ForestTop(column);
            bool wooded = crest < TreeLine + WoodedMargin;

            float height = FootHeight;
            for (int r = HazeRow; r <= row && r < Rows; r++)
            {
                float h;
                switch (r)
                {
                    case HazeRow:
                        h = HazeLine;
                        break;
                    case ForestRow:
                        h = forest;
                        break;
                    case RockRow:
                        h = wooded ? crest : forest + RockAboveTrees;
                        break;
                    case SnowLineRow:
                        h = wooded ? crest : Math.Max(forest + SnowAboveTrees, crest - SnowUnderCrest - SnowGully * Unit(column, GullyStream));
                        break;
                    default:
                        h = crest;
                        break;
                }

                height = Math.Max(height, h);
            }

            return height;
        }

        #endregion

        #region Colours

        /// <summary>
        /// How a column's trees are shaded: 1 - ShadeSpread to 1 + ShadeSpread, by a fixed hash,
        /// so the forest is mottled rather than one flat green. The same hills every run.
        /// </summary>
        public static float Shade(int column)
        {
            return 1f + ShadeSpread * (2f * Unit(Wrap(column), ShadeStream) - 1f);
        }

        /// <summary>
        /// A row's colour in a column. The foot and the haze line are the haze itself, so the
        /// hills come out of the fogged snow without an edge. Above them the ground is lit by
        /// the sky and a share of the sun, then hazed by its distance; a column that is wooded
        /// to the top keeps the colour of its forest top up to its crest. clear is 1 in fair
        /// weather and 0 in a storm, which hides the hills in the fog's colour.
        /// </summary>
        public static SkyColor FoothillColor(SkyState sky, int row, int column, float clear)
        {
            return Paint(sky, Light(sky), row, Looks[Wrap(column)], Clamp01(clear));
        }

        /// <summary>The hills' colours, one per vertex of Build, in the same order.</summary>
        public static void ColorFoothills(SkyState sky, float clear, SkyColor[] colors)
        {
            if (colors == null) return;

            Look[] looks = Looks;
            SkyColor light = Light(sky);
            clear = Clamp01(clear);

            int columns = Segments + 1;
            for (int r = 0; r < Rows; r++)
            {
                for (int s = 0; s < columns; s++)
                {
                    int i = r * columns + s;
                    if (i >= colors.Length) return;
                    colors[i] = Paint(sky, light, r, looks[s % Segments], clear);
                }
            }
        }

        // What a column is made of. Neither its crest nor its hash ever changes, so this is
        // worked out once, on first use. Not in a static field initialiser: one declared above
        // the colours it reads would read them as zero
        private struct Look
        {
            public SkyColor Cover;    // the forest, shaded: the haze line to the forest top
            public bool Wooded;       // wooded to the top: the rock line, snow line and crest keep that cover
            public float Side;        // how much lighter or darker its rock and snow are (SideShade)
        }

        private static Look[] _looks;

        private static Look[] Looks
        {
            get
            {
                if (_looks == null)
                {
                    var looks = new Look[Segments];
                    for (int c = 0; c < Segments; c++)
                    {
                        float shade = Shade(c);
                        looks[c] = new Look
                        {
                            Cover = new SkyColor(ForestAlbedo.R * shade, ForestAlbedo.G * shade, ForestAlbedo.B * shade),
                            Wooded = IsWoodedToTheTop(c),
                            Side = 1f + SideShade * Slant(c)
                        };
                    }

                    _looks = looks;
                }

                return _looks;
            }
        }

        // Which way a column's side of its peak faces, -1 (falling away to the right) to 1 (climbing)
        private static float Slant(int column)
        {
            float climb = Crest(ColumnAzimuth(Wrap(column + 1))) - Crest(ColumnAzimuth(Wrap(column - 1)));
            return Math.Max(-1f, Math.Min(1f, climb * 1.1f));
        }

        private static SkyColor Paint(SkyState sky, SkyColor light, int row, Look look, float clear)
        {
            if (row <= FootRow) return sky.Horizon;

            SkyColor albedo;
            float haze;
            if (row <= ForestRow || look.Wooded)
            {
                albedo = look.Cover;
                haze = row == HazeRow ? LineHaze : ForestHaze;
            }
            else
            {
                albedo = row == RockRow ? RockAlbedo
                    : (row == SnowLineRow ? SkyColor.Lerp(RockAlbedo, SnowAlbedo, 0.12f) : SnowAlbedo);
                // The snow on a crest less than the rock under it: it takes the light from all round
                float side = row == CrestRow ? 1f + 0.4f * (look.Side - 1f) : look.Side;
                albedo = new SkyColor(albedo.R * side, albedo.G * side, albedo.B * side);
                haze = TopHaze;
            }

            var lit = new SkyColor(
                Clamp01(albedo.R * light.R),
                Clamp01(albedo.G * light.G),
                Clamp01(albedo.B * light.B));

            SkyColor hazed = SkyColor.Lerp(lit, sky.Horizon, haze);
            return SkyColor.Lerp(sky.Horizon, hazed, clear);
        }

        /// <summary>The light on the hills: the sky's all round, and a share of the sun's or moon's.</summary>
        private static SkyColor Light(SkyState sky)
        {
            float sun = sky.LightIntensity * SunShare;
            return new SkyColor(
                sky.Ambient.R + sky.LightColor.R * sun,
                sky.Ambient.G + sky.LightColor.G * sun,
                sky.Ambient.B + sky.LightColor.B * sun);
        }

        // What a column's hash decides: its shade and how far down its snow reaches; and a peak's, its height
        private const uint ShadeStream = 1u, GullyStream = 2u, PeakStream = 16u;

        /// <summary>A fixed hash of a column, 0 (inclusive) to 1 (exclusive).</summary>
        private static float Unit(int column, uint stream)
        {
            unchecked
            {
                uint h = (uint)column * 0x9E3779B1u ^ stream * 0x85EBCA77u;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return (h >> 8) * (1f / 16777216f);
            }
        }

        #endregion

        #region Parallax

        /// <summary>
        /// Degrees to turn the hills about ParallaxAxis with the camera cameraX metres across the
        /// mountain, as if they stood ParallaxDistance away: the hills ahead slide the other way
        /// to the rider (left as they cross to the right) against far ridges that stay put. A
        /// turn rather than a rebuilt mesh: it is right straight ahead, where the rider looks,
        /// and only roughly right to the sides and behind.
        /// </summary>
        public static float ParallaxDegrees(float cameraX)
        {
            if (float.IsNaN(cameraX)) return 0f;
            return -MathF.Atan(cameraX / ParallaxDistance) / Deg;
        }

        #endregion

        #region Mesh

        /// <summary>The hills: Rows rows of Segments + 1 points (the seam is doubled), foot to crest.</summary>
        public static SkyMesh Build()
        {
            int columns = Segments + 1;
            var mesh = new SkyMesh
            {
                Vertices = new Vec3[Rows * columns],
                Triangles = new int[(Rows - 1) * Segments * 6]
            };

            for (int r = 0; r < Rows; r++)
            {
                for (int s = 0; s < columns; s++)
                {
                    mesh.Vertices[r * columns + s] = SkyDome.Direction(RowHeight(r, s), ColumnAzimuth(s));
                }
            }

            // Two triangles for every cell, wound as the dome's and the ridges' are
            int at = 0;
            for (int r = 0; r < Rows - 1; r++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    int a = r * columns + s;
                    int b = a + 1;
                    int c = a + columns;
                    int d = c + 1;

                    mesh.Triangles[at++] = a;
                    mesh.Triangles[at++] = c;
                    mesh.Triangles[at++] = b;
                    mesh.Triangles[at++] = b;
                    mesh.Triangles[at++] = c;
                    mesh.Triangles[at++] = d;
                }
            }

            return mesh;
        }

        #endregion

        private static int Wrap(int column)
        {
            column %= Segments;
            return column < 0 ? column + Segments : column;
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}
