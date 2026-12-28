using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The Milky Way: a broad, bright band of light that climbs out of the mountains ahead, just right of the way down,
    /// leans over the rider and goes down behind them. It is brightest and widest low ahead, where the heart of it stands
    /// warm behind the peaks, blue and violet at its edges, with a dark, ragged lane of dust down its middle and
    /// clouds of light to either side, and thousands of fine stars seem to stand in it. It dims round the moon.
    ///
    /// A strip of a mesh with its own colours for good: it is drawn as it is, stronger or weaker with the night (Strength),
    /// and costs nothing a frame. Like the stars it belongs to the sky and is never pitched to the slope.
    /// </summary>
    public static class SkyMilkyWay
    {
        /// <summary>Points along the band and across it, less one, and on a phone.</summary>
        public const int Along = 230, Across = 30, AlongLight = 120, AcrossLight = 16;

        /// <summary>Fine stars in the band, and on a phone.</summary>
        public const int StarCount = 1500, StarCountLight = 600;

        /// <summary>Degrees from the band's middle to where it is quite gone.</summary>
        public const float HalfWidth = 17f;

        // The band starts under the horizon there (degrees: azimuth and height), going up at this lean to the right
        private const float FromAzimuth = 5f, FromElevation = -16f, Lean = 33f;

        // How long it is, degrees from its start: down behind the rider
        private const float Length = 214f;

        // Where along it its heart is, in degrees from the start: low ahead, over the peaks
        private const float Heart = 27f;

        private const uint CloudStream = 700u, DustStream = 720u, CurlStream = 740u;
        private const float Deg = MathF.PI / 180f;

        /// <summary>How strongly it shows (0-1): in full night only, and in fair weather. It comes later than the stars and goes before them.</summary>
        public static float Strength(SkyState sky, float clear)
        {
            float night = Clamp01((Clamp01(sky.Night) - 0.25f) / 0.75f);
            return night * night * Clamp01(clear);
        }

        /// <summary>A direction on the band: degrees along it from its start, and degrees to its right across it.</summary>
        public static Vec3 Direction(float along, float across)
        {
            float a = FromAzimuth * Deg, e = FromElevation * Deg, lean = Lean * Deg;
            var start = new Vec3(MathF.Sin(a) * MathF.Cos(e), MathF.Sin(e), MathF.Cos(a) * MathF.Cos(e));
            var right = new Vec3(MathF.Cos(a), 0f, -MathF.Sin(a));
            Vec3 up = Vec3.Cross(start, right);
            Vec3 on = up * MathF.Cos(lean) + right * MathF.Sin(lean);
            Vec3 side = right * MathF.Cos(lean) - up * MathF.Sin(lean);

            Vec3 middle = start * MathF.Cos(along * Deg) + on * MathF.Sin(along * Deg);
            return middle * MathF.Cos(across * Deg) + side * MathF.Sin(across * Deg);
        }

        /// <summary>The band's light at a point of it, 0-1, and its colour.</summary>
        public static float Light(float along, float across, out SkyColor color)
        {
            float heart = MathF.Exp(-Square((along - Heart) / 24f));
            float bend = 1.4f * MathF.Sin(along * 0.052f + 0.7f);

            // Everything in it is drawn out along the band and curls a little
            float curl = SkyHash.Cloudy(along * 0.10f, across * 0.13f + 60f, 3, CurlStream) - 0.5f;
            float s = along + 9f * curl, w = across - bend + 3.4f * curl;

            // The glow, in clouds: a bright body with a faint veil to either side
            float wide = 3.6f + 2.5f * heart;
            float body = MathF.Exp(-Square(w / wide)), veil = MathF.Exp(-Square(w / (2.1f * wide)));
            float clouds = SkyHash.Cloudy(s * 0.17f, w * 0.34f, 5, CloudStream);
            float glow = body * (0.34f + 1.9f * Math.Max(0f, clouds - 0.30f)) * (0.72f + 0.55f * heart) + 0.16f * veil * (0.4f + 1.2f * clouds);

            // The dust: a dark lane down the middle that forks and frays, and dark threads that run out of it
            float fray = SkyHash.Cloudy(s * 0.30f, w * 0.55f + 20f, 5, DustStream + 5u);
            float drift = 0.5f + 4.2f * (SkyHash.Cloudy(along * 0.085f, 9f, 3, DustStream) - 0.5f);
            float lane = MathF.Exp(-Square((w - drift) / (0.95f + 0.9f * heart)));
            float fork = MathF.Exp(-Square((w - drift - 3.6f * Smooth((along - 30f) / 26f)) / 0.85f)) * Smooth((along - 20f) / 18f);
            float threads = 0.55f * Smooth((fray - 0.56f) / 0.16f) * MathF.Exp(-Square((w - drift) / 5f));
            float dust = Clamp01(Math.Max(Math.Max(lane, 0.8f * fork) * (0.10f + 1.75f * fray), threads));

            float light = glow * (1f - 0.86f * dust);
            light *= Smooth((HalfWidth - Math.Abs(across)) / 10f) * Smooth(along / 6f) * Smooth((Length - along) / 20f);

            // Warm in the heart, white beside it, blue outside; a rose cloud here and there
            float middle = MathF.Exp(-Square(w / (0.95f * wide)));
            color = SkyColor.Lerp(new SkyColor(0.50f, 0.60f, 1f), new SkyColor(0.86f, 0.88f, 1f), middle);
            color = SkyColor.Lerp(color, new SkyColor(1f, 0.90f, 0.78f), 0.55f * middle * heart);
            color = SkyColor.Lerp(color, new SkyColor(0.66f, 0.60f, 0.76f), 0.45f * dust * heart);
            float rose = Smooth((SkyHash.Noise(s * 0.21f, w * 0.42f, CloudStream + 9u) - 0.74f) / 0.14f);
            color = SkyColor.Lerp(color, new SkyColor(1f, 0.55f, 0.78f), 0.50f * rose * middle);
            return Clamp01(light);
        }

        /// <summary>How much of its light is left at a point of the sky: the haze takes it near the horizon, and the moon near the moon.</summary>
        public static float Left(Vec3 direction)
        {
            float above = SkyStars.Above(direction);
            float moon = MathF.Acos(Math.Max(-1f, Math.Min(1f, Vec3.Dot(direction, MoonPlace)))) / Deg;
            return Smooth((above - 1f) / 10f) * (1f - 0.75f * MathF.Exp(-Square(moon / 13f)));
        }

        // About where the moon stands for most of the night
        private static readonly Vec3 MoonPlace = new Vec3(
            -MathF.Sin(18f * Deg) * MathF.Cos(SkyModel.MoonHeight * Deg), MathF.Sin(SkyModel.MoonHeight * Deg), MathF.Cos(18f * Deg) * MathF.Cos(SkyModel.MoonHeight * Deg));

        /// <summary>The band and its fine stars, as one mesh with its own colours.</summary>
        public static SkyMesh Build(bool light)
        {
            int along = light ? AlongLight : Along, across = light ? AcrossLight : Across;
            var specks = new SkySpecks();
            var random = new ArtRandom(4243);
            int stars = light ? StarCountLight : StarCount;
            for (int i = 0; i < stars; i++)
            {
                // Thickest in the middle: the mean of three throws
                float s = random.Next() * Length, w = (random.Next() + random.Next() + random.Next() - 1.5f) * 0.54f * HalfWidth;
                float size = random.Next(), tint = random.Next();
                Vec3 at = Direction(s, w);
                float left = Left(at);
                if (left <= 0.02f) continue;
                specks.AddSpeck(at, 0.055f + 0.05f * size * size, left * (0.30f + 0.60f * size * size), SkyStars.Tint(tint));
            }
            SkyMesh fine = specks.ToMesh();

            int columns = across + 1, points = (along + 1) * columns;
            var mesh = new SkyMesh
            {
                Vertices = new Vec3[points + fine.Vertices.Length],
                Alpha = new float[points + fine.Vertices.Length],
                Colors = new SkyColor[points + fine.Vertices.Length],
                Triangles = new int[along * across * 6 + fine.Triangles.Length]
            };

            for (int r = 0; r <= along; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    float s = r * Length / along, w = (2f * c / across - 1f) * HalfWidth;
                    int i = r * columns + c;
                    mesh.Vertices[i] = Direction(s, w);
                    mesh.Alpha[i] = Peak * Light(s, w, out mesh.Colors[i]) * Left(mesh.Vertices[i]);
                }
            }

            // The cells are cut one way and the other in turn, so the light runs evenly
            int t = 0;
            for (int r = 0; r < along; r++)
            {
                for (int c = 0; c < across; c++)
                {
                    int a = r * columns + c, b = a + 1, d = a + columns, e = d + 1;
                    bool turn = ((r + c) & 1) == 0;
                    mesh.Triangles[t++] = a;
                    mesh.Triangles[t++] = d;
                    mesh.Triangles[t++] = turn ? b : e;
                    mesh.Triangles[t++] = turn ? b : a;
                    mesh.Triangles[t++] = turn ? d : e;
                    mesh.Triangles[t++] = turn ? e : b;
                }
            }

            // Its stars lie over it
            Array.Copy(fine.Vertices, 0, mesh.Vertices, points, fine.Vertices.Length);
            Array.Copy(fine.Alpha, 0, mesh.Alpha, points, fine.Alpha.Length);
            Array.Copy(fine.Colors, 0, mesh.Colors, points, fine.Colors.Length);
            foreach (int i in fine.Triangles) mesh.Triangles[t++] = points + i;
            return mesh;
        }

        // How solid the brightest of it is
        private const float Peak = 0.68f;

        private static float Square(float v) => v * v;

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        private static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
