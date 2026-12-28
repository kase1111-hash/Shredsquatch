using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// A few plump toy clouds over the mountain: flat underneath, piled up on top, each a heap of discs with soft rims.
    /// They stand above the foothills and in the rider's picture, drift slowly round, take the hour's light (white at
    /// midday, pink and gold when the sun is low, a dim blue-grey at night), are more of them at dawn and at dusk than at
    /// midday or at night, and are not there in a storm.
    ///
    /// Shapes and colours only, as plain data, like SkyDome. SkyBackdrop draws them after the sun and the moon and before
    /// the ridges, so they pass over the one and go behind the others. Laid out in degrees above the bunny slope's
    /// horizon and pitched with the dome for the rest.
    /// </summary>
    public static class SkyClouds
    {
        /// <summary>Points round a puff.</summary>
        public const int Around = 14;

        /// <summary>A puff's points: its middle, the ring where it begins to fade, and its rim.</summary>
        public const int PuffVertices = 1 + 2 * Around;

        public const int PuffTriangles = 3 * Around;

        /// <summary>Degrees above the slope's horizon that no cloud reaches below or above, wherever it has drifted.</summary>
        public const float Lowest = 6f, Highest = 32f;

        /// <summary>Degrees a second the clouds go round by, in still air and in a gale.</summary>
        public const float Drift = 0.15f, GaleDrift = 0.4f;

        /// <summary>A wind of this much (EnvironmentController.WindX, m/s) is a gale to them.</summary>
        public const float Gale = 8f;

        /// <summary>How much they stand out of the sky at night.</summary>
        public const float NightStrength = 0.55f;

        // Solid out to here, of a puff's radius: a firm, drawn edge and not a smear
        private const float Firm = 0.76f;

        // Below a cloud's base its puffs are pressed nearly flat
        private const float UnderBase = 0.12f;

        private const float Deg = MathF.PI / 180f;

        private readonly struct Cloud
        {
            /// <summary>Degrees: its middle (0 = downhill), its base above the slope's horizon, and its size.</summary>
            public readonly float Azimuth, Base, Width, Height;

            /// <summary>0-1: it is out when the hour has at least this many.</summary>
            public readonly float Rank;

            public readonly int Shape;

            public Cloud(float azimuth, float above, float width, float height, float rank, int shape)
            {
                Azimuth = azimuth;
                Base = above;
                Width = width;
                Height = height;
                Rank = rank;
                Shape = shape;
            }
        }

        // Five of them ahead of a rider going down, the sun's place at the start (about -95) left free. The higher the
        // rank, the sooner a cloud is gone from the middle of the day and from the night
        private static readonly Cloud[] Clouds =
        {
            new Cloud(-24f, 12f, 25f, 6.6f, 0.05f, 0),
            new Cloud(33f, 15f, 19f, 5.2f, 0.20f, 1),
            new Cloud(4f, 22f, 12f, 3.2f, 0.62f, 2),
            new Cloud(62f, 10f, 27f, 6.8f, 0.78f, 3),
            new Cloud(-57f, 19f, 16f, 4.4f, 0.70f, 1),
            new Cloud(112f, 14f, 24f, 6.2f, 0.32f, 0),
            new Cloud(158f, 24f, 14f, 3.6f, 0.55f, 2),
            new Cloud(-158f, 23f, 18f, 4.6f, 0.85f, 3),
            new Cloud(-129f, 11f, 13f, 3.6f, 0.40f, 1)
        };

        // The puffs of a cloud, of its half width and its height: across, up, how wide, how tall. The lower ones first and the crown last
        private static readonly float[][] Shapes =
        {
            // A big one: two shoulders and a high crown
            new[]
            {
                -0.64f, 0.14f, 0.36f, 0.24f, 0.66f, 0.12f, 0.34f, 0.22f, 0.02f, 0.18f, 0.56f, 0.28f,
                -0.36f, 0.38f, 0.32f, 0.34f, 0.42f, 0.32f, 0.31f, 0.32f, 0.06f, 0.56f, 0.38f, 0.44f
            },
            // Leaning: the crown over one end
            new[]
            {
                0.62f, 0.12f, 0.38f, 0.20f, 0.10f, 0.20f, 0.48f, 0.30f, -0.60f, 0.16f, 0.40f, 0.26f,
                0.24f, 0.40f, 0.30f, 0.30f, -0.28f, 0.54f, 0.40f, 0.46f
            },
            // A little one
            new[]
            {
                -0.52f, 0.20f, 0.48f, 0.32f, 0.54f, 0.18f, 0.46f, 0.28f, 0.22f, 0.44f, 0.36f, 0.36f, -0.16f, 0.58f, 0.40f, 0.42f
            },
            // A long bank: three heads, none of them alike
            new[]
            {
                -0.74f, 0.12f, 0.26f, 0.20f, 0.76f, 0.12f, 0.24f, 0.20f, -0.28f, 0.16f, 0.42f, 0.24f, 0.30f, 0.16f, 0.44f, 0.24f,
                -0.50f, 0.42f, 0.27f, 0.36f, 0.50f, 0.36f, 0.25f, 0.32f, 0.03f, 0.56f, 0.33f, 0.44f
            }
        };

        public static int Count => Clouds.Length;

        /// <summary>How many puffs all the clouds have.</summary>
        public static int Puffs
        {
            get
            {
                int puffs = 0;
                foreach (Cloud cloud in Clouds) puffs += Shapes[cloud.Shape].Length / 4;
                return puffs;
            }
        }

        /// <summary>Which way a cloud's middle is, in degrees (0 = downhill), before it has drifted.</summary>
        public static float Azimuth(int cloud) => Clouds[cloud].Azimuth;

        /// <summary>Degrees across.</summary>
        public static float Width(int cloud) => Clouds[cloud].Width;

        #region Shape

        /// <summary>
        /// The clouds as one mesh on the unit sphere, facing in, puff by puff (PuffVertices points each) in the order they
        /// are drawn. Alpha is each point's own: 1 inside, 0 at the rim; ColorClouds gives it with the hour in it.
        /// </summary>
        public static SkyMesh Build()
        {
            int puffs = Puffs;
            var mesh = new SkyMesh
            {
                Vertices = new Vec3[puffs * PuffVertices],
                Alpha = new float[puffs * PuffVertices],
                Triangles = new int[puffs * PuffTriangles * 3]
            };

            int v = 0, t = 0;
            foreach (Cloud cloud in Clouds)
            {
                float[] shape = Shapes[cloud.Shape];
                // The slope's horizon leans to either side of straight down; a cloud's base is level all the same
                float level = SkyDome.HorizonTilt(cloud.Azimuth) * (1f - cloud.Base / 90f);
                for (int p = 0; p < shape.Length; p += 4)
                {
                    int first = v;
                    for (int i = 0; i < PuffVertices; i++, v++)
                    {
                        Point(shape, p, i, out float x, out float y);
                        float up = (level + cloud.Base + y * cloud.Height) * Deg;
                        // As wide high up as low down: a degree of azimuth is less of the sky up there
                        float round = (cloud.Azimuth + x * cloud.Width * 0.5f / MathF.Cos(cloud.Base * Deg)) * Deg;
                        mesh.Vertices[v] = new Vec3(MathF.Sin(round) * MathF.Cos(up), MathF.Sin(up), MathF.Cos(round) * MathF.Cos(up));
                        mesh.Alpha[v] = i <= Around ? 1f : 0f;
                    }

                    for (int s = 0; s < Around; s++)
                    {
                        int a = first + 1 + s, b = first + 1 + (s + 1) % Around;
                        int c = a + Around, d = b + Around;
                        mesh.Triangles[t++] = first;
                        mesh.Triangles[t++] = b;
                        mesh.Triangles[t++] = a;
                        mesh.Triangles[t++] = a;
                        mesh.Triangles[t++] = b;
                        mesh.Triangles[t++] = c;
                        mesh.Triangles[t++] = b;
                        mesh.Triangles[t++] = d;
                        mesh.Triangles[t++] = c;
                    }
                }
            }
            return mesh;
        }

        // A puff's point in its cloud: x -1 to 1 across, y 0 at the base to 1 at the crown
        private static void Point(float[] shape, int puff, int point, out float x, out float y)
        {
            x = shape[puff];
            y = shape[puff + 1];
            if (point > 0)
            {
                float a = (point - 1) % Around * 2f * MathF.PI / Around;
                float far = point <= Around ? Firm : 1f;
                x += MathF.Cos(a) * shape[puff + 2] * far;
                y += MathF.Sin(a) * shape[puff + 3] * far;
            }
            if (y < 0f) y *= UnderBase;
        }

        #endregion

        #region Hour and weather

        /// <summary>How many of the clouds are out, 0-1: all of them while the sun is low, about half at midday and at night.</summary>
        public static float Cover(SkyState sky)
        {
            float day = 1f - 0.52f * Smooth((sky.LightElevation - 22f) / 16f);
            return day + (0.5f - day) * Clamp01(sky.Night);
        }

        /// <summary>How much the clouds that are out stand out of the sky: less at night, not at all in a storm (clear 0).</summary>
        public static float Strength(SkyState sky, float clear)
        {
            return (1f + (NightStrength - 1f) * Clamp01(sky.Night)) * Clamp01(clear);
        }

        /// <summary>How far one cloud is out, 0-1: it comes and goes as the hour's Cover passes its rank.</summary>
        public static float Out(int cloud, SkyState sky)
        {
            return Smooth((Cover(sky) - Clouds[cloud].Rank) / 0.15f);
        }

        /// <summary>Where a cloud's top stands in the light: mostly white, with the sun's or moon's colour and strength.</summary>
        public static SkyColor Crown(SkyState sky)
        {
            // The moon hangs low and is the stronger for it, for the snow's sake: the clouds take it as the dim light it is
            float light = 0.75f * Clamp01(sky.LightIntensity * (1f - 0.38f * Clamp01(sky.Night)) / 1.1f);
            SkyColor sun = SkyColor.Lerp(sky.LightColor, new SkyColor(1f, 1f, 1f), 0.42f);
            return new SkyColor(
                Clamp01(0.75f * sky.Ambient.R + light * sun.R),
                Clamp01(0.75f * sky.Ambient.G + light * sun.G),
                Clamp01(0.75f * sky.Ambient.B + light * sun.B));
        }

        /// <summary>A cloud's shaded underside: between the sky's light and the haze.</summary>
        public static SkyColor Underside(SkyState sky)
        {
            return SkyColor.Lerp(sky.Ambient, sky.Horizon, 0.5f);
        }

        /// <summary>
        /// Every point's colour and alpha, for the mesh Build gives. The colour goes by the height above the cloud's base
        /// and by the side the light is on, never by the puff, so puffs that overlap have one colour where they do and
        /// their rims do not show. A cloud that is faint is for the same reason not see-through (it would be twice as solid
        /// where two puffs overlap): it takes the colour of the sky behind it, and only then goes. turn: the degrees the
        /// clouds have drifted by; tiltDegrees: the degrees they are pitched by with the dome (SkyDome.TiltFor).
        /// </summary>
        public static void ColorClouds(SkyMesh clouds, SkyState sky, float clear, float turn, float tiltDegrees, SkyColor[] colors, float[] alphas)
        {
            SkyColor crown = Crown(sky), under = Underside(sky);
            float strength = Strength(sky, clear);
            float toward = sky.LightAzimuth + 180f;

            int v = 0;
            for (int c = 0; c < Clouds.Length; c++)
            {
                Cloud cloud = Clouds[c];
                float[] shape = Shapes[cloud.Shape];
                float there = strength * Out(c, sky);
                float alpha = Clamp01(there * 4f);
                // Which side of this cloud the light is on: -1 its left, 1 its right
                float side = MathF.Sin((toward - cloud.Azimuth - turn) * Deg);
                for (int p = 0; p < shape.Length; p += 4)
                {
                    for (int i = 0; i < PuffVertices; i++, v++)
                    {
                        if (v >= colors.Length || v >= alphas.Length) return;
                        if (alpha <= 0f)
                        {
                            colors[v] = sky.Horizon;
                            alphas[v] = 0f;
                            continue;
                        }

                        Point(shape, p, i, out float x, out float y);
                        SkyColor color = SkyColor.Lerp(under, crown, Clamp01(0.12f + 0.9f * y + 0.22f * side * x));
                        if (there < 1f)
                        {
                            Vec3 at = SkyDome.Pitch(Turned(clouds.Vertices[v], turn), tiltDegrees);
                            color = SkyColor.Lerp(SkyDome.DomeColor(sky, cloud.Base + y * cloud.Height, at, clear), color, there);
                        }
                        colors[v] = color;
                        alphas[v] = i <= Around ? alpha : 0f;
                    }
                }
            }
        }

        /// <summary>A direction turned by degrees about the built slope's own up (SkyFoothills.ParallaxAxis), as Quaternion.AngleAxis turns it: the way the clouds drift.</summary>
        public static Vec3 Turned(Vec3 v, float degrees)
        {
            Vec3 axis = SkyFoothills.ParallaxAxis;
            float cos = MathF.Cos(degrees * Deg), sin = MathF.Sin(degrees * Deg);
            return v * cos + Vec3.Cross(axis, v) * sin + axis * (Vec3.Dot(axis, v) * (1f - cos));
        }

        /// <summary>The degrees the clouds stand turned after seconds more in a wind of windX (m/s across; its way is the way they go).</summary>
        public static float Turn(float turn, float seconds, float windX)
        {
            if (!(seconds > 0f)) return turn;
            float gale = Clamp01(Math.Abs(windX) / Gale);
            float rate = (Drift + (GaleDrift - Drift) * gale) * (windX < -0.5f ? -1f : 1f);
            return (turn + rate * seconds) % 360f;
        }

        #endregion

        private static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
