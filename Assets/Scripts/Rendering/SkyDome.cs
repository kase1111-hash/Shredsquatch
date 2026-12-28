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

        /// <summary>Per vertex, for the layers that keep their own colours for good (stars, the Milky Way, the lights). White without.</summary>
        public SkyColor[] Colors;

        public int[] Triangles;
    }

    /// <summary>
    /// What is drawn behind the mountain: a sky that deepens from the horizon's haze to the
    /// colour overhead and glows around a low sun, and the sun itself. The moon's face is SkyMoon, the stars are
    /// SkyStars and SkyMilkyWay, and the far mountains SkyRanges, along the skylines kept here. Shapes and colours only,
    /// as plain data, so they can be tested and drawn without a scene; SkyBackdrop turns them into meshes.
    ///
    /// Everything is measured from the slope's own horizon. The mountain falls away downhill,
    /// so the place where fogged snow meets the sky sits below eye level ahead of the rider and
    /// above it behind them. The sky keeps the fog's colour for a band above that line, which
    /// is what lets the far slope fade into it without an edge.
    /// </summary>
    public static class SkyDome
    {
        public const int Segments = 72;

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
            -40f, -8f, 0f, HorizonBand, 5f, 8f, 12f, 16f, 20f, 25f, 30f, 35f, 41f, 48f, 57f, 68f, 79f, 90f
        };

        public const int DiscSegments = 48;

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

        /// <summary>
        /// The unit direction from the rider to the sun or moon as it is seen. The same as TowardLight while it stands in
        /// the sky; as it sets it goes on down behind the mountains, where no light can follow.
        /// </summary>
        public static Vec3 TowardDisc(SkyState sky)
        {
            float e = sky.DiscElevation * Deg;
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
        /// halo. The moon's halo carries nearly all of its shine, so the dark sky round it stays dark.
        /// </summary>
        public static float Glow(SkyState sky, Vec3 direction)
        {
            float d = Vec3.Dot(direction, TowardDisc(sky));
            if (d <= 0f) return 0f;

            float low = 1f - Smooth(sky.LightElevation / 40f);
            float strength = Clamp01(sky.LightIntensity / 0.6f);
            float moon = 1f - 0.72f * Clamp01(sky.Moon);
            return (0.5f * low * moon * MathF.Pow(d, 6f) + 0.4f * moon * MathF.Pow(d, 40f)) * strength;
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
        /// How solid the disc is. It is there from behind the one skyline to behind the other, whatever its light, but
        /// while the sun gives way to the moon and the moon to the sun, and neither shows through a storm.
        /// </summary>
        public static float DiscAlpha(SkyState sky, float clear)
        {
            return Clamp01(sky.DiscShow) * Clamp01(clear);
        }

        /// <summary>The disc's radius as seen, in degrees. Larger than life; the moon a little smaller.</summary>
        public static float DiscRadius(SkyState sky)
        {
            return sky.Moon > 0.5f ? SkyMoon.Radius : 2.6f;
        }

        /// <summary>How bright the stars are (0-1): out at night, in fair weather.</summary>
        public static float StarAlpha(SkyState sky, float clear)
        {
            return Clamp01(sky.Night) * Clamp01(clear);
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

        // The dome's own points, kept from the first time it is coloured
        private static Vec3[] _domePoints;

        /// <summary>
        /// The dome's colours with the dome pitched forward by tiltDegrees (TiltFor): the glow
        /// round the sun or moon is worked out where each vertex then points, so it stays round
        /// the disc, which is not pitched.
        /// </summary>
        public static void ColorDome(SkyState sky, float clear, SkyColor[] colors, float tiltDegrees)
        {
            int columns = Segments + 1;
            if (_domePoints == null) _domePoints = BuildDome().Vertices;
            for (int r = 0; r < Rings.Length; r++)
            {
                for (int s = 0; s < columns; s++)
                {
                    int i = r * columns + s;
                    if (i >= colors.Length) return;
                    Vec3 direction = _domePoints[i];
                    if (tiltDegrees != 0f) direction = Pitch(direction, tiltDegrees);
                    colors[i] = DomeColor(sky, Rings[r], direction, clear);
                }
            }
        }

        /// <summary>
        /// The sun: a disc one unit in radius, one unit along +Z, facing back down it,
        /// with a soft edge and a halo that fades out at HaloRadius. Aim +Z at the light and
        /// scale X and Y by the tangent of the radius it should appear.
        /// </summary>
        public static SkyMesh BuildDisc()
        {
            float[] radii = { 1f, 1.07f, 1.35f, 1.8f, 2.5f, HaloRadius };
            float[] alphas = { 1f, 0.42f, 0.26f, 0.14f, 0.05f, 0f };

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
        internal static void FillGrid(int[] triangles, int at, int firstVertex, int rows, int columns)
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
