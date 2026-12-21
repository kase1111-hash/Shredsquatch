using System;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// One layer of the sky as points on the unit sphere around the rider (Y up, +Z downhill).
    /// The renderer scales it out toward the far plane.
    /// </summary>
    public sealed class SkyMesh
    {
        public Vec3[] Vertices;

        /// <summary>Per vertex, for the layers that fade at their edges (stars, the sun's halo).</summary>
        public float[] Alpha;

        public int[] Triangles;
    }

    /// <summary>
    /// What is drawn behind the mountain: a sky that deepens from the horizon's haze to the
    /// colour overhead and glows around a low sun, the sun or moon itself, stars at night, and
    /// far ridgelines standing in the haze. Shapes and colours only, as plain data, so they can
    /// be tested and drawn without a scene; SkyBackdrop turns them into meshes.
    ///
    /// Everything is measured from the slope's own horizon. The mountain falls away downhill,
    /// so the place where fogged snow meets the sky sits below eye level ahead of the rider and
    /// above it behind them. The sky keeps the fog's colour for a band above that line, which
    /// is what lets the far slope fade into it without an edge.
    /// </summary>
    public static class SkyDome
    {
        public const int Segments = 48;

        /// <summary>
        /// Degrees above the slope's horizon that stay the fog's colour. Rises in the far
        /// terrain are fully fogged and must not show against the sky.
        /// </summary>
        public const float HorizonBand = 2.5f;

        /// <summary>
        /// The dome's rings, in degrees above the slope's horizon: close together low down,
        /// where the colour changes fastest and where the rider is looking.
        /// </summary>
        public static readonly float[] Rings =
        {
            -40f, -8f, 0f, HorizonBand, 5f, 8f, 12f, 17f, 23f, 30f, 38f, 47f, 57f, 68f, 79f, 90f
        };

        public const int StarCount = 320;

        public const int RidgeLayers = 3;
        public const int RidgeSegments = 144;
        public const int RidgeRows = 3;

        /// <summary>Where a ridge's foot is, in degrees from the slope's horizon: out of sight in the haze.</summary>
        public const float RidgeFoot = -5f;

        /// <summary>Where a ridge has come halfway out of the haze.</summary>
        public const float RidgeShoulder = 1f;

        public const int DiscSegments = 24;

        /// <summary>The sun's halo, in disc radii.</summary>
        public const float HaloRadius = 3.6f;

        private const float Deg = MathF.PI / 180f;

        #region Directions

        /// <summary>
        /// Degrees the slope's horizon sits above eye level in a direction (azimuth 0 = downhill):
        /// below it looking down the mountain, above it looking back up. For the slope the
        /// backdrop is built for, the bunny slope (SkyModel.StartGrade).
        /// </summary>
        public static float HorizonTilt(float azimuthDegrees)
        {
            return HorizonTilt(azimuthDegrees, SkyModel.StartGrade);
        }

        /// <summary>The same for a slope of any grade (metres down per metre forward).</summary>
        public static float HorizonTilt(float azimuthDegrees, float grade)
        {
            return MathF.Atan(-grade * MathF.Cos(azimuthDegrees * Deg)) / Deg;
        }

        /// <summary>
        /// Metres ahead of the camera over which the backdrop takes the slope's fall: about where
        /// the snow that is loaded fades into the fog, so the backdrop's horizon meets its edge.
        /// </summary>
        public const float GradeReach = 400f;

        /// <summary>
        /// The base slope's mean grade over the GradeReach metres ahead of world z (CourseMap):
        /// what the far edge of the snow in view lies on, and so what to pitch the backdrop for.
        /// </summary>
        public static float GradeAhead(double z)
        {
            return GradeAhead(z, GradeReach);
        }

        /// <summary>
        /// The base slope's mean grade over the reach metres ahead of world z: the height it
        /// loses over them, divided by them. The grade at z itself for a reach of 0 or less.
        /// </summary>
        public static float GradeAhead(double z, double reach)
        {
            if (!(reach > 0.0)) return (float)CourseMap.Grade(z);
            return (float)((CourseMap.Drop(z + reach) - CourseMap.Drop(z)) / reach);
        }

        /// <summary>
        /// Degrees the backdrop (the dome, the ridges and the foothills) is pitched forward so that
        /// its horizon, built for the bunny slope, lies on a slope of this grade: the downhill side
        /// goes down and the uphill side up. 0 on the bunny slope, about 4.4 on the main slope.
        /// A plane through the eye turned about its own left-right line is still such a plane, so
        /// the horizon lands exactly where the steeper slope's is, all the way round.
        /// </summary>
        public static float TiltFor(float grade)
        {
            return (MathF.Atan(grade) - MathF.Atan(SkyModel.StartGrade)) / Deg;
        }

        /// <summary>
        /// Where a direction of the backdrop points once the backdrop is pitched forward by
        /// tiltDegrees, as Quaternion.Euler(tiltDegrees, 0, 0) turns it (+Z goes down).
        /// </summary>
        public static Vec3 Pitch(Vec3 v, float tiltDegrees)
        {
            float t = tiltDegrees * Deg;
            float cos = MathF.Cos(t), sin = MathF.Sin(t);
            return new Vec3(v.X, v.Y * cos - v.Z * sin, v.Y * sin + v.Z * cos);
        }

        /// <summary>
        /// The unit direction that many degrees above the slope's horizon. The tilt is taken out
        /// again on the way up, so straight overhead is straight overhead.
        /// </summary>
        public static Vec3 Direction(float aboveHorizon, float azimuthDegrees)
        {
            float tilt = HorizonTilt(azimuthDegrees);
            float elevation = aboveHorizon >= 0f
                ? aboveHorizon + tilt * (1f - Math.Min(1f, aboveHorizon / 90f))
                : Math.Max(-89f, aboveHorizon + tilt);

            float e = elevation * Deg;
            float a = azimuthDegrees * Deg;
            return new Vec3(MathF.Sin(a) * MathF.Cos(e), MathF.Sin(e), MathF.Cos(a) * MathF.Cos(e));
        }

        /// <summary>The unit direction from the rider to the sun or moon: against the way its light travels.</summary>
        public static Vec3 TowardLight(SkyState sky)
        {
            float e = sky.LightElevation * Deg;
            float a = sky.LightAzimuth * Deg;
            return new Vec3(-MathF.Sin(a) * MathF.Cos(e), MathF.Sin(e), -MathF.Cos(a) * MathF.Cos(e));
        }

        #endregion

        #region Colours

        /// <summary>
        /// The sky as it is drawn in weather: the horizon is whatever the fog is, and a storm
        /// closes the whole sky over to that colour.
        /// </summary>
        public static SkyState Overcast(SkyState sky, SkyColor fog, float storm)
        {
            storm = Clamp01(storm);
            sky.Horizon = fog;
            sky.Zenith = SkyColor.Lerp(sky.Zenith, fog, storm);
            return sky;
        }

        /// <summary>The clear sky's colour that many degrees above the slope's horizon.</summary>
        public static SkyColor Gradient(SkyState sky, float aboveHorizon)
        {
            if (aboveHorizon <= HorizonBand) return sky.Horizon;

            float u = Math.Min(1f, (aboveHorizon - HorizonBand) / (90f - HorizonBand));
            float t = 1f - MathF.Pow(1f - u, 3.2f);
            return SkyColor.Lerp(sky.Horizon, sky.Zenith, t);
        }

        /// <summary>
        /// The dome's colour at a point: the gradient, warmed (or silvered) around the sun or
        /// moon. clear is 1 in fair weather and 0 in a storm, which shows no glow at all.
        /// </summary>
        public static SkyColor DomeColor(SkyState sky, float aboveHorizon, Vec3 direction, float clear)
        {
            SkyColor color = Gradient(sky, aboveHorizon);
            if (aboveHorizon <= HorizonBand) return color;   // the fog's colour exactly

            // The glow comes in above the band, so the band keeps matching the fogged snow
            float glow = Glow(sky, direction) * Clamp01(clear) * Smooth((aboveHorizon - HorizonBand) / 5f);
            if (glow <= 0f) return color;

            return SkyColor.Lerp(color, GlowColor(sky), Math.Min(0.9f, glow));
        }

        /// <summary>
        /// How much of the sun's or moon's colour the sky takes in a direction (0-1): a soft
        /// bloom around it always, and a wide wash when the light is low. Both are broad enough
        /// for the dome's facets to carry; the bright ring right round the disc is the disc's own
        /// halo.
        /// </summary>
        public static float Glow(SkyState sky, Vec3 direction)
        {
            float d = Vec3.Dot(direction, TowardLight(sky));
            if (d <= 0f) return 0f;

            float low = 1f - Smooth(sky.LightElevation / 40f);
            float strength = Clamp01(sky.LightIntensity / 0.6f);
            return (0.5f * low * MathF.Pow(d, 6f) + 0.4f * MathF.Pow(d, 40f)) * strength;
        }

        public static SkyColor GlowColor(SkyState sky)
        {
            return SkyColor.Lerp(sky.LightColor, new SkyColor(1f, 1f, 1f), 0.4f);
        }

        /// <summary>The sun's or moon's face: its light's colour, most of the way to white.</summary>
        public static SkyColor DiscColor(SkyState sky)
        {
            return SkyColor.Lerp(sky.LightColor, new SkyColor(1f, 1f, 1f), 0.55f);
        }

        /// <summary>
        /// How solid the disc is. It follows the light's strength, so the sun is gone by the
        /// time the moon takes its place, and neither shows through a storm.
        /// </summary>
        public static float DiscAlpha(SkyState sky, float clear)
        {
            return Clamp01((sky.LightIntensity - 0.05f) / 0.25f) * Clamp01(clear);
        }

        /// <summary>The disc's radius as seen, in degrees. Larger than life; the moon a little smaller.</summary>
        public static float DiscRadius(SkyState sky)
        {
            return 2.6f - 0.6f * Clamp01(sky.Night);
        }

        /// <summary>How bright the stars are (0-1): out at night, in fair weather.</summary>
        public static float StarAlpha(SkyState sky, float clear)
        {
            return Clamp01(sky.Night) * Clamp01(clear);
        }

        /// <summary>
        /// A ridge layer's colour at one of its rows (0 = foot, RidgeRows - 1 = crest). The foot
        /// is the haze itself; further up, the nearer the ridge the more it stands out of it.
        /// In a storm (clear = 0) the ridges are not there.
        /// </summary>
        public static SkyColor RidgeColor(SkyState sky, int layer, int row, float clear)
        {
            if (row <= 0) return sky.Horizon;

            // Distance turns a mountain the colour of the sky above it, only darker
            var shade = new SkyColor(sky.Zenith.R * 0.65f, sky.Zenith.G * 0.65f, sky.Zenith.B * 0.65f);
            float depth = layer <= 0 ? 0.22f : (layer == 1 ? 0.36f : 0.52f);
            float rise = row >= RidgeRows - 1 ? 1f : 0.4f;

            return SkyColor.Lerp(sky.Horizon, shade, depth * rise * Clamp01(clear));
        }

        #endregion

        #region Ridges

        /// <summary>
        /// Degrees a ridge's skyline stands above the slope's horizon at an azimuth (0 = downhill).
        /// Layer 0 is the farthest and tallest and carries the summit the run started from,
        /// straight back up the hill. The same all the way round and every time.
        /// </summary>
        public static float RidgeCrest(int layer, float azimuthDegrees)
        {
            float a = azimuthDegrees * Deg;
            float height;

            switch (layer)
            {
                case 0:
                    height = 2.2f + 5.4f * Peaks(a, 3, 0.4f, 7, 2.1f, 13, 4.4f, 29, 1.3f);
                    break;
                case 1:
                    height = 1.4f + 4.0f * Peaks(a, 5, 1.7f, 11, 0.3f, 23, 3.9f, 31, 5.2f);
                    break;
                default:
                    height = 1.2f + 2.6f * Peaks(a, 4, 2.9f, 9, 5.5f, 19, 0.8f, 27, 3.3f);
                    break;
            }

            if (layer == 0)
            {
                // The summit, behind the rider
                float off = Math.Abs(WrapDegrees(azimuthDegrees - 180f)) / 42f;
                if (off < 1f) height += 15f * MathF.Pow(1f - off, 1.6f);
            }

            return Math.Max(RidgeShoulder + 0.3f, height);
        }

        /// <summary>
        /// Pointed peaks, 0-1: each term is a row of them (1 - |sin|), so the sum has sharp tops
        /// and round valleys like a skyline. Whole-number frequencies close the ring.
        /// </summary>
        private static float Peaks(float a, int f1, float p1, int f2, float p2, int f3, float p3, int f4, float p4)
        {
            float sum = 1.00f * (1f - Math.Abs(MathF.Sin(f1 * a * 0.5f + p1)))
                      + 0.55f * (1f - Math.Abs(MathF.Sin(f2 * a * 0.5f + p2)))
                      + 0.30f * (1f - Math.Abs(MathF.Sin(f3 * a * 0.5f + p3)))
                      + 0.14f * (1f - Math.Abs(MathF.Sin(f4 * a * 0.5f + p4)));
            return sum / 1.99f;
        }

        /// <summary>Degrees above the slope's horizon of a ridge row at an azimuth.</summary>
        public static float RidgeRowHeight(int layer, int row, float azimuthDegrees)
        {
            if (row <= 0) return RidgeFoot;
            if (row < RidgeRows - 1) return RidgeShoulder;
            return RidgeCrest(layer, azimuthDegrees);
        }

        #endregion

        #region Meshes

        /// <summary>The dome: Rings.Length rows of Segments + 1 points (the seam is doubled).</summary>
        public static SkyMesh BuildDome()
        {
            int columns = Segments + 1;
            var mesh = new SkyMesh
            {
                Vertices = new Vec3[Rings.Length * columns],
                Triangles = new int[(Rings.Length - 1) * Segments * 6]
            };

            for (int r = 0; r < Rings.Length; r++)
            {
                for (int s = 0; s < columns; s++)
                {
                    mesh.Vertices[r * columns + s] = Direction(Rings[r], DomeAzimuth(s));
                }
            }

            FillGrid(mesh.Triangles, 0, 0, Rings.Length, columns);
            return mesh;
        }

        public static float DomeAzimuth(int segment)
        {
            return segment * 360f / Segments;
        }

        /// <summary>The dome's colours, one per vertex of BuildDome, in the same order.</summary>
        public static void ColorDome(SkyState sky, float clear, SkyColor[] colors)
        {
            ColorDome(sky, clear, colors, 0f);
        }

        /// <summary>
        /// The dome's colours with the dome pitched forward by tiltDegrees (TiltFor): the glow
        /// round the sun or moon is worked out where each vertex then points, so it stays round
        /// the disc, which is not pitched.
        /// </summary>
        public static void ColorDome(SkyState sky, float clear, SkyColor[] colors, float tiltDegrees)
        {
            int columns = Segments + 1;
            for (int r = 0; r < Rings.Length; r++)
            {
                for (int s = 0; s < columns; s++)
                {
                    int i = r * columns + s;
                    if (i >= colors.Length) return;
                    Vec3 direction = Direction(Rings[r], DomeAzimuth(s));
                    if (tiltDegrees != 0f) direction = Pitch(direction, tiltDegrees);
                    colors[i] = DomeColor(sky, Rings[r], direction, clear);
                }
            }
        }

        /// <summary>The ridges: for each layer, RidgeRows rows of RidgeSegments + 1 points.</summary>
        public static SkyMesh BuildRidges()
        {
            int columns = RidgeSegments + 1;
            int perLayer = RidgeRows * columns;
            var mesh = new SkyMesh
            {
                Vertices = new Vec3[RidgeLayers * perLayer],
                Triangles = new int[RidgeLayers * (RidgeRows - 1) * RidgeSegments * 6]
            };

            for (int layer = 0; layer < RidgeLayers; layer++)
            {
                for (int row = 0; row < RidgeRows; row++)
                {
                    for (int s = 0; s < columns; s++)
                    {
                        float azimuth = s * 360f / RidgeSegments;
                        mesh.Vertices[layer * perLayer + row * columns + s] =
                            Direction(RidgeRowHeight(layer, row, azimuth), azimuth);
                    }
                }

                FillGrid(mesh.Triangles, layer * (RidgeRows - 1) * RidgeSegments * 6, layer * perLayer, RidgeRows, columns);
            }

            return mesh;
        }

        /// <summary>The ridges' colours, one per vertex of BuildRidges, in the same order.</summary>
        public static void ColorRidges(SkyState sky, float clear, SkyColor[] colors)
        {
            int columns = RidgeSegments + 1;
            int i = 0;
            for (int layer = 0; layer < RidgeLayers; layer++)
            {
                for (int row = 0; row < RidgeRows; row++)
                {
                    SkyColor color = RidgeColor(sky, layer, row, clear);
                    for (int s = 0; s < columns; s++)
                    {
                        if (i >= colors.Length) return;
                        colors[i++] = color;
                    }
                }
            }
        }

        /// <summary>
        /// The stars: small four-pointed specks scattered over the sky, each with its own
        /// brightness (the vertex alpha), dimmer toward the horizon. The same every time.
        /// </summary>
        public static SkyMesh BuildStars(int count = StarCount, int seed = 7919)
        {
            var mesh = new SkyMesh
            {
                Vertices = new Vec3[count * 4],
                Alpha = new float[count * 4],
                Triangles = new int[count * 6]
            };

            var random = new ArtRandom(seed);
            float lowest = MathF.Sin(10f * Deg);

            for (int i = 0; i < count; i++)
            {
                // Even over the part of the sphere above ten degrees
                float y = lowest + (1f - lowest) * random.Next();
                float azimuth = random.Next() * 2f * MathF.PI;
                float flat = MathF.Sqrt(Math.Max(0f, 1f - y * y));
                var center = new Vec3(MathF.Sin(azimuth) * flat, y, MathF.Cos(azimuth) * flat);

                // A few bright ones among many faint ones
                float rank = random.Next();
                float size = (0.09f + 0.20f * rank * rank * rank) * Deg;
                float elevation = MathF.Asin(y) / Deg;
                float brightness = (0.35f + 0.65f * rank) * Smooth((elevation - 10f) / 18f);

                Vec3 right = Vec3.Cross(Vec3.Up, center);
                right = right.Length > 1e-4f ? right.Normalized() : new Vec3(1f, 0f, 0f);
                Vec3 up = Vec3.Cross(center, right).Normalized();

                int v = i * 4;
                mesh.Vertices[v] = center + right * size;
                mesh.Vertices[v + 1] = center + up * size;
                mesh.Vertices[v + 2] = center - right * size;
                mesh.Vertices[v + 3] = center - up * size;
                for (int k = 0; k < 4; k++) mesh.Alpha[v + k] = brightness;

                int t = i * 6;
                mesh.Triangles[t] = v;
                mesh.Triangles[t + 1] = v + 1;
                mesh.Triangles[t + 2] = v + 2;
                mesh.Triangles[t + 3] = v;
                mesh.Triangles[t + 4] = v + 2;
                mesh.Triangles[t + 5] = v + 3;
            }

            return mesh;
        }

        /// <summary>
        /// The sun or moon: a disc one unit in radius, one unit along +Z, facing back down it,
        /// with a soft edge and a halo that fades out at HaloRadius. Aim +Z at the light and
        /// scale X and Y by the tangent of the radius it should appear.
        /// </summary>
        public static SkyMesh BuildDisc()
        {
            float[] radii = { 1f, 1.12f, HaloRadius };
            float[] alphas = { 1f, 0.3f, 0f };

            int ring = DiscSegments + 1;
            var mesh = new SkyMesh
            {
                Vertices = new Vec3[1 + radii.Length * ring],
                Alpha = new float[1 + radii.Length * ring],
                Triangles = new int[DiscSegments * 3 + (radii.Length - 1) * DiscSegments * 6]
            };

            mesh.Vertices[0] = new Vec3(0f, 0f, 1f);
            mesh.Alpha[0] = 1f;

            for (int r = 0; r < radii.Length; r++)
            {
                for (int s = 0; s < ring; s++)
                {
                    float a = s * 2f * MathF.PI / DiscSegments;
                    int i = 1 + r * ring + s;
                    mesh.Vertices[i] = new Vec3(MathF.Cos(a) * radii[r], MathF.Sin(a) * radii[r], 1f);
                    mesh.Alpha[i] = alphas[r];
                }
            }

            int t = 0;
            for (int s = 0; s < DiscSegments; s++)
            {
                mesh.Triangles[t++] = 0;
                mesh.Triangles[t++] = 1 + s;
                mesh.Triangles[t++] = 1 + s + 1;
            }

            FillGrid(mesh.Triangles, t, 1, radii.Length, ring);
            return mesh;
        }

        /// <summary>Two triangles for every cell of a grid of rows x columns points.</summary>
        private static void FillGrid(int[] triangles, int at, int firstVertex, int rows, int columns)
        {
            for (int r = 0; r < rows - 1; r++)
            {
                for (int s = 0; s < columns - 1; s++)
                {
                    int a = firstVertex + r * columns + s;
                    int b = a + 1;
                    int c = a + columns;
                    int d = c + 1;

                    triangles[at++] = a;
                    triangles[at++] = c;
                    triangles[at++] = b;
                    triangles[at++] = b;
                    triangles[at++] = c;
                    triangles[at++] = d;
                }
            }
        }

        #endregion

        private static float WrapDegrees(float degrees)
        {
            degrees %= 360f;
            if (degrees > 180f) degrees -= 360f;
            if (degrees < -180f) degrees += 360f;
            return degrees;
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        private static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
