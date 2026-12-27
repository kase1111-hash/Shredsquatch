using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Yellow snow, as one small picture for everything that is written with it (SnowWritingArt): the left half is the way a
    /// line goes, uneven at its edges, deeper in the middle where it melted in, and it repeats up the picture; the right half
    /// holds a few splashes, one above the other. Shades of the material's own yellow with their cover in the alpha.
    /// Engine-free and the same every time.
    /// </summary>
    public static class SoakedSnow
    {
        public const int Width = 128, Height = 256, Splashes = 4;

        /// <summary>The share of the strip's width that is the line itself: the rest is its frayed edge and stray drops.</summary>
        public const float Core = 0.62f;

        public static readonly ArtColor Yellow = new ArtColor(1.00f, 0.82f, 0.10f);
        public static readonly ArtColor Glow = new ArtColor(0.13f, 0.10f, 0.01f);
        public const float Smoothness = 0.42f;

        private const int Seed = 1979, Half = Width / 2;

        /// <summary>A place on the line: across it from 0 to 1, along it in pictures.</summary>
        public static Vec2 Line(float across, float along) => new Vec2((1f + across * (Half - 2f)) / Width, along);

        /// <summary>A corner of a splash (0 or 1 each way).</summary>
        public static Vec2 Splash(int which, float x, float y)
        {
            int k = ((which % Splashes) + Splashes) % Splashes;
            return new Vec2((Half + 1f + x * (Half - 2f)) / Width, (k * Half + 1f + y * (Half - 2f)) / Height);
        }

        /// <summary>The picture, bottom row first, four bytes a pixel.</summary>
        public static byte[] Build()
        {
            var random = new ArtRandom(Seed);
            var rgba = new byte[Width * Height * 4];

            Ripple left = new Ripple(ref random, 5, 23), right = new Ripple(ref random, 5, 23), deep = new Ripple(ref random, 2, 9);
            for (int y = 0; y < Height; y++)
            {
                float v = (y + 0.5f) / Height;
                for (int x = 0; x < Half; x++)
                {
                    float u = 2f * (x + 0.5f) / Half - 1f;
                    float edge = Core * (1f + 0.17f * (u < 0f ? left : right).At(v)) - MathF.Abs(u);
                    Set(rgba, x, y, SprayPaint.Smooth(edge, -0.05f, 0.09f), SprayPaint.Smooth(edge, 0.05f, 0.4f) * (0.75f + 0.25f * deep.At(v)));
                }
            }
            // Drops beside the line; they come round where the picture repeats
            for (int n = 0; n < 46; n++)
            {
                float side = random.Next() < 0.5f ? -1f : 1f, away = Core + 0.12f + 0.2f * random.Next();
                Drop(rgba, 0, Height, Half * 0.5f * (1f + side * away), random.Next() * Height, random.Range(0.7f, 2.1f), true);
            }

            for (int k = 0; k < Splashes; k++)
            {
                var rim = new Ripple(ref random, 3, 11);
                float middle = Half * 0.5f;
                for (int y = 0; y < Half; y++)
                {
                    for (int x = 0; x < Half; x++)
                    {
                        float dx = (x + 0.5f - middle) / middle, dy = (y + 0.5f - middle) / middle;
                        float turn = MathF.Atan2(dy, dx) / (2f * MathF.PI) + 0.5f;
                        float edge = Core * (1f + 0.2f * rim.At(turn)) - MathF.Sqrt(dx * dx + dy * dy);
                        Set(rgba, Half + x, k * Half + y, SprayPaint.Smooth(edge, -0.05f, 0.1f), SprayPaint.Smooth(edge, 0.05f, 0.45f));
                    }
                }
                for (int n = 0; n < 9; n++)
                {
                    float turn = random.Next() * 2f * MathF.PI, away = (Core + 0.14f + 0.16f * random.Next()) * middle;
                    Drop(rgba, k * Half, Half, Half + middle + MathF.Cos(turn) * away, middle + MathF.Sin(turn) * away, random.Range(0.9f, 2.4f), false);
                }
            }
            return rgba;
        }

        // Deeper is more amber: the shade is what the material's yellow is multiplied by
        private static void Set(byte[] rgba, int x, int y, float cover, float deep)
        {
            int i = 4 * (y * Width + x);
            rgba[i] = SprayPaint.Byte(1f - 0.05f * deep);
            rgba[i + 1] = SprayPaint.Byte(1f - 0.15f * deep);
            rgba[i + 2] = SprayPaint.Byte(1f - 0.45f * deep);
            rgba[i + 3] = SprayPaint.Byte(cover * (0.80f + 0.16f * deep));
        }

        // A round drop in the rows from first on; only ever more cover
        private static void Drop(byte[] rgba, int first, int rows, float cx, float cy, float radius, bool round)
        {
            int from = cx < Half ? 1 : Half + 1, to = from + Half - 3;
            for (int y = (int)MathF.Floor(cy - radius - 1f); y <= cy + radius + 1f; y++)
            {
                int row = round ? ((y % rows) + rows) % rows : y;
                if (row < 1 && !round || row >= rows - 1 && !round) continue;
                for (int x = Math.Max(from, (int)(cx - radius - 1f)); x <= Math.Min(to, (int)(cx + radius + 1f)); x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    byte cover = SprayPaint.Byte(0.82f * SprayPaint.Clamp(radius + 0.5f - MathF.Sqrt(dx * dx + dy * dy)));
                    int i = 4 * ((first + row) * Width + x) + 3;
                    if (cover > rgba[i]) rgba[i] = cover;
                }
            }
        }

        // A few sines of whole waves, about -1 to 1: it meets itself after 1
        private readonly struct Ripple
        {
            private const int Many = 6;
            private readonly float[] _waves, _phases;

            public Ripple(ref ArtRandom random, int from, int to)
            {
                _waves = new float[Many];
                _phases = new float[Many];
                for (int i = 0; i < Many; i++)
                {
                    _waves[i] = random.Range(from, to + 1);
                    _phases[i] = random.Next();
                }
            }

            public float At(float t)
            {
                float sum = 0f;
                for (int i = 0; i < Many; i++) sum += MathF.Sin(2f * MathF.PI * (_waves[i] * t + _phases[i]));
                return sum / 2.6f;
            }
        }
    }
}
