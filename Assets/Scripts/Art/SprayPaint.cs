using System;

namespace Shredsquatch.Art
{
    /// <summary>Paint out of a can: which of the sprayed pictures a part wears instead of its one flat colour.</summary>
    public enum SprayKind
    {
        None = 0,
        /// <summary>The lime of a takeoff (SprayPaint): blended over whatever it was sprayed on, so what lies under shows through where the coat is thin.</summary>
        Coat = 1,
        /// <summary>The trick park's painted boards (SprayBoards in the park's three colours): solid, with a plain spot of every colour for what is not sprayed.</summary>
        Park = 2,
        /// <summary>The same for the boxes that stand about the open mountain, in their own three colours.</summary>
        Boxes = 3,
        /// <summary>Not paint at all: the yellow of what is written in the snow (SoakedSnow), laid over it as the coat is.</summary>
        Soaked = 4
    }

    /// <summary>What the kinds have in common.</summary>
    public static class SprayKinds
    {
        public const int Count = 5;

        /// <summary>It lies over what is under it, with no thickness of its own: no shadow, and nothing where the picture is empty.</summary>
        public static bool IsLaidOver(SprayKind kind) => kind == SprayKind.Coat || kind == SprayKind.Soaked;
    }

    /// <summary>
    /// The lime a takeoff is marked with, as somebody with a spray can does it: a few passes from side to side
    /// that start and stop where the arm did, darker where two of them overlap, thin here and there, with a soft
    /// ragged edge and specks of overspray round it. One small picture of nearly white paint with its cover in
    /// the alpha; the material's colour makes it lime. Engine-free, and the same every time.
    /// Across the picture (u) is across the deck, one edge to the other. Up it (v) is away from the lip: 0 is the
    /// lip's end, where the last pass lies thickest, Proper is where the band ends, and past that only specks.
    /// </summary>
    public static class SprayPaint
    {
        public const int Width = 256, Height = 128;

        /// <summary>The overspray at the band's uphill end, as a share of the band's own length.</summary>
        public const float Over = 0.2f;

        /// <summary>The share of the picture's height that is the band itself.</summary>
        public const float Proper = 1f / (1f + Over);

        /// <summary>The takeoff's lime, and the light it gives off itself so that it still reads at dusk.</summary>
        public static readonly ArtColor Lime = new ArtColor(0.62f, 1.00f, 0.18f);
        public static readonly ArtColor LimeGlow = new ArtColor(0.62f * Glow, 1.00f * Glow, 0.18f * Glow);
        public const float Glow = 0.35f;
        public const float Smoothness = 0.2f;

        private const int Passes = 5, Seed = 4177;

        /// <summary>Chooses the lime coat for what b draws next. Its triangles need places in the picture (At).</summary>
        public static ModelBuilder Paint(ModelBuilder b, string part) => b.Paint(part, Lime, LimeGlow, Smoothness).Spray(SprayKind.Coat);

        /// <summary>The place in the picture back of the lip by a share of the band's length (0 the lip's end, 1 the band's, 1 + Over the last of the specks), across from 0 to 1.</summary>
        public static Vec2 At(float across, float back) => new Vec2(across, back * Proper);

        /// <summary>
        /// A piece of a band that is painted along a long lip, not across a short one: piece k of many, each as long
        /// as the picture is wide. Every other one is laid the other way round, so that they meet in the same paint,
        /// and only the two ends of the whole show where the passes stop.
        /// </summary>
        public static void Along(int k, int many, out float from, out float to)
        {
            const float inner = 0.16f;
            from = k == 0 ? 0f : inner;
            to = k == many - 1 ? 1f : 1f - inner;
            if ((k & 1) == 0) return;
            from = 1f - from;
            to = 1f - to;
        }

        /// <summary>The picture, bottom row first: four bytes a pixel, the paint's shade (grey) and its cover.</summary>
        public static byte[] Build()
        {
            var random = new ArtRandom(Seed);
            var thick = new float[Width * Height];
            Swing(thick, ref random, out float[] pathX, out float[] pathY);

            var patch = new Cloud(ref random, 11, 5);
            var grain = new Cloud(ref random, 46, 20);
            var cover = new float[Width * Height];
            var shade = new float[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int i = y * Width + x;
                    float u = (x + 0.5f) / Width, v = (y + 0.5f) / Height;
                    float laid = thick[i] * (1f + 0.34f * patch.At(u, v) + 0.06f * grain.At(u, v));
                    cover[i] = MathF.Min(0.97f, 1f - MathF.Exp(-laid));
                    // Two coats are a little deeper than one
                    shade[i] = 1f - 0.11f * Smooth(laid, 2.4f, 5.5f) - 0.03f * (1f + grain.At(u, v)) * 0.5f;
                }
            }

            // Pinholes the spray missed
            for (int n = 0; n < 260; n++) Dot(cover, random.Next() * Width, random.Next() * Height * Proper, random.Range(0.4f, 0.95f), -random.Range(0.15f, 0.45f));

            // The drops that flew wide of the can's cone, all the way along: thick at the paint's edge, few further out
            for (int n = 0; n < 3400; n++)
            {
                int at = (int)(random.Next() * pathX.Length);
                float turn = random.Next() * 2f * MathF.PI, far = 0.75f + 0.95f * random.Next() * random.Next();
                float x = pathX[at] + MathF.Cos(turn) * far * NozzleX, y = pathY[at] + MathF.Sin(turn) * far * NozzleY;
                Dot(cover, x, y, random.Range(0.35f, 0.95f) * (1.2f - 0.3f * far), random.Range(0.4f, 0.95f));
            }

            var rgba = new byte[Width * Height * 4];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int i = y * Width + x;
                    byte s = Byte(shade[i]);
                    rgba[4 * i] = s;
                    rgba[4 * i + 1] = s;
                    rgba[4 * i + 2] = s;
                    // Nothing left at the picture's rim but at the lip, where the paint runs off the edge
                    int rim = Math.Min(Math.Min(x, Width - 1 - x), Height - 1 - y);
                    rgba[4 * i + 3] = Byte(cover[i] * Clamp(rim / 3f));
                }
            }
            return rgba;
        }

        // The can's cone on the deck, in pixels (0.55 m of a deck 5 m wide and a band 2.9 m long)
        private const float NozzleX = 27f, NozzleY = 19f;

        // The arm's way over the band, from its uphill end to the lip: from side to side in one go, round at each
        // end, not quite straight, slower here and faster there. What lies thick adds up where it comes twice.
        private static void Swing(float[] thick, ref ArtRandom random, out float[] pathX, out float[] pathY)
        {
            const int steps = 72;
            // The first pass a cone's half inside the band's end, the last nearly on the lip
            float Lies(int k) => Height * Proper * (0.885f + (0.025f - 0.885f) * k / (Passes - 1));
            pathX = new float[Passes * steps];
            pathY = new float[Passes * steps];
            var hand = new Wave(ref random, 13);
            var pace = new Wave(ref random, 17);

            float y0 = Lies(0), x0 = 0.092f + random.Range(-0.015f, 0.015f);
            for (int k = 0; k < Passes; k++)
            {
                bool last = k == Passes - 1;
                float x1 = 1f - 0.092f + random.Range(-0.03f, 0.018f);
                float y1 = Lies(k + 1) + (k < Passes - 2 ? random.Range(-2f, 2f) : 0f);
                for (int i = 0; i < steps; i++)
                {
                    float t = (float)i / steps, all = (k + t) / Passes;
                    // Across, eased out where the arm turns; down to the next pass over the last stretch of this one
                    float across = x0 + (x1 - x0) * (t - 0.03f * MathF.Sin(2f * MathF.PI * t));
                    float x = (k % 2 == 0 ? across : 1f - across) * Width;
                    float y = y0 + (last ? 0f : (y1 - y0) * Smooth(t, 0.86f, 1.05f)) + 2.3f * hand.At(all);
                    pathX[k * steps + i] = x;
                    pathY[k * steps + i] = y;
                    Puff(thick, x, y, (last ? 1.2f : 1f) * (1f + 0.16f * pace.At(all)) * PuffWeight);
                }
                y0 = last ? y0 : y0 + (y1 - y0) * Smooth(1f, 0.86f, 1.05f);
                x0 = 1f - x1;
            }
        }

        private const float PuffWeight = 0.255f;

        // One moment of the can: full in the middle of its cone, gone at the edge
        private static void Puff(float[] thick, float cx, float cy, float weight)
        {
            int y0 = Math.Max(0, (int)(cy - NozzleY)), y1 = Math.Min(Height - 1, (int)(cy + NozzleY) + 1);
            int x0 = Math.Max(0, (int)(cx - NozzleX)), x1 = Math.Min(Width - 1, (int)(cx + NozzleX) + 1);
            for (int y = y0; y <= y1; y++)
            {
                float dy = (y + 0.5f - cy) / NozzleY;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / NozzleX, near = 1f - dx * dx - dy * dy;
                    if (near > 0f) thick[y * Width + x] += weight * near * near;
                }
            }
        }

        // ---- What both pictures are sprayed with ---------------------------------------------------

        internal static float Clamp(float v, float low = 0f, float high = 1f) => v < low ? low : v > high ? high : v;

        internal static byte Byte(float v) => (byte)(Clamp(v) * 255f + 0.5f);

        /// <summary>0 at from and 1 at to, eased, whichever is the greater.</summary>
        internal static float Smooth(float v, float from, float to)
        {
            float t = Clamp((v - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        // A round drop on the cover (by: how much it adds; below 0 it takes away)
        private static void Dot(float[] cover, float cx, float cy, float radius, float by)
        {
            for (int y = Math.Max(0, (int)(cy - radius - 1f)); y <= Math.Min(Height - 1, (int)(cy + radius + 1f)); y++)
            {
                for (int x = Math.Max(0, (int)(cx - radius - 1f)); x <= Math.Min(Width - 1, (int)(cx + radius + 1f)); x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float share = Clamp(radius + 0.5f - MathF.Sqrt(dx * dx + dy * dy));
                    int i = y * Width + x;
                    cover[i] = by < 0f ? cover[i] * (1f + by * share) : Math.Max(cover[i], by * share);
                }
            }
        }

        /// <summary>A soft random line, -1 to 1, that comes round again after 1.</summary>
        internal readonly struct Wave
        {
            private readonly float[] _at;

            public Wave(ref ArtRandom random, int points)
            {
                _at = new float[points];
                for (int i = 0; i < points; i++) _at[i] = random.Range(-1f, 1f);
            }

            public float At(float t)
            {
                t = (t - MathF.Floor(t)) * _at.Length;
                int i = Math.Min((int)t, _at.Length - 1);
                return _at[i] + (_at[(i + 1) % _at.Length] - _at[i]) * Smooth(t - i, 0f, 1f);
            }
        }

        /// <summary>The same over a square: -1 to 1, coming round again after 1 both ways.</summary>
        internal readonly struct Cloud
        {
            private readonly float[] _at;
            private readonly int _across, _up;

            public Cloud(ref ArtRandom random, int across, int up)
            {
                _across = across;
                _up = up;
                _at = new float[across * up];
                for (int i = 0; i < _at.Length; i++) _at[i] = random.Range(-1f, 1f);
            }

            public float At(float u, float v)
            {
                u = (u - MathF.Floor(u)) * _across;
                v = (v - MathF.Floor(v)) * _up;
                int x = Math.Min((int)u, _across - 1), y = Math.Min((int)v, _up - 1);
                int x1 = (x + 1) % _across, y1 = (y + 1) % _up;
                float fx = Smooth(u - x, 0f, 1f), fy = Smooth(v - y, 0f, 1f);
                float a = _at[y * _across + x] + (_at[y * _across + x1] - _at[y * _across + x]) * fx;
                float b = _at[y1 * _across + x] + (_at[y1 * _across + x1] - _at[y1 * _across + x]) * fx;
                return a + (b - a) * fy;
            }
        }
    }
}
