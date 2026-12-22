using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Draws the small tiling textures of ArtTexture: square, one shade of grey a pixel, never darker
    /// than Darkest, so that a colour multiplied by one keeps its look and the low-poly shapes stay
    /// what is seen. The textures meet themselves at every edge. The first row is the bottom one.
    /// Cloth and the world's surfaces have a file each (ArtTextureArt.Cloth.cs, ArtTextureArt.World.cs).
    /// </summary>
    public static partial class ArtTextureArt
    {
        /// <summary>Pixels a side.</summary>
        public const int Size = 128;

        /// <summary>The darkest shade any of them holds (of 1, as the screen shows it).</summary>
        public const float Darkest = 0.7f;

        /// <summary>The boards one above the other in the wood's tile.</summary>
        internal const int Boards = 4;

        private const int KindCount = (int)ArtTexture.Asphalt + 1;

        // 0 until worked out
        private static readonly float[] _means = new float[KindCount];
        private static readonly Vec2[] _plain = new Vec2[KindCount];

        /// <summary>True for what the world is built of (wood, bark, rock, brick, shingle, asphalt), false for cloth and None.</summary>
        public static bool IsWorld(ArtTexture kind) => kind >= ArtTexture.Wood && (int)kind < KindCount;

        /// <summary>How large one tile is on the model, in metres.</summary>
        public static float Metres(ArtTexture kind)
        {
            switch (kind)
            {
                case ArtTexture.Knit: return 0.08f;
                case ArtTexture.Rib: return 0.1f;
                case ArtTexture.Fleece: return 0.12f;
                case ArtTexture.Weave: return 0.04f;
                case ArtTexture.Rock: return 4f;
                case ArtTexture.Asphalt: return 2f;
                default: return 1f;
            }
        }

        /// <summary>The texture, Size x Size bytes (0-255 as the screen shows them), row 0 at the bottom. The same bytes every time.</summary>
        public static byte[] Build(ArtTexture kind)
        {
            var shade = new float[Size * Size];
            for (int i = 0; i < shade.Length; i++) shade[i] = 1f;

            switch (kind)
            {
                case ArtTexture.Knit: Knit(shade); break;
                case ArtTexture.Rib: Rib(shade); break;
                case ArtTexture.Fleece: Fleece(shade); break;
                case ArtTexture.Weave: Weave(shade); break;
                case ArtTexture.Wood: Wood(shade); break;
                case ArtTexture.Bark: Bark(shade); break;
                case ArtTexture.Rock: Rock(shade); break;
                case ArtTexture.Brick: Brick(shade); break;
                case ArtTexture.Shingle: Shingle(shade); break;
                case ArtTexture.Asphalt: Asphalt(shade); break;
            }

            float floor = Floor(kind);
            var bytes = new byte[shade.Length];
            for (int i = 0; i < shade.Length; i++)
            {
                bytes[i] = (byte)(Math.Clamp(shade[i], floor, 1f) * 255f + 0.5f);
            }

            if (kind > ArtTexture.None && (int)kind < KindCount)
            {
                float mean = MeanOf(bytes);
                _plain[(int)kind] = PlainSpotOf(bytes, mean);
                _means[(int)kind] = mean;
            }
            return bytes;
        }

        /// <summary>
        /// A place of the tile that is as bright as the whole of it, and so is all around it: a triangle
        /// with this at all three corners shows no pattern and still has the colour the rest has from afar.
        /// </summary>
        public static Vec2 PlainSpot(ArtTexture kind)
        {
            if (kind <= ArtTexture.None || (int)kind >= KindCount) return default;
            if (_means[(int)kind] <= 0f) Build(kind);
            return _plain[(int)kind];
        }

        // The corner of four pixels that are all nearest to the mean
        private static Vec2 PlainSpotOf(byte[] bytes, float mean)
        {
            float shade = ToScreen(mean) * 255f, best = float.MaxValue;
            var spot = default(Vec2);
            for (int y = 1; y < Size; y++)
            {
                for (int x = 1; x < Size; x++)
                {
                    int i = y * Size + x;
                    float off = MathF.Max(MathF.Max(MathF.Abs(bytes[i] - shade), MathF.Abs(bytes[i - 1] - shade)),
                        MathF.Max(MathF.Abs(bytes[i - Size] - shade), MathF.Abs(bytes[i - Size - 1] - shade)));
                    if (off >= best) continue;
                    best = off;
                    spot = new Vec2(x / (float)Size, y / (float)Size);
                }
            }
            return spot;
        }

        /// <summary>What the texture multiplies light by on average (of linear light, not of the bytes).</summary>
        public static float LinearMean(ArtTexture kind)
        {
            if (kind <= ArtTexture.None || (int)kind >= KindCount) return 1f;
            if (_means[(int)kind] <= 0f) Build(kind);
            return _means[(int)kind];
        }

        /// <summary>
        /// The colour a part must be painted for it to look, from far away, like color once the texture
        /// is over it: brighter by the texture's mean. What is nearly white already cannot get all of it.
        /// </summary>
        public static ArtColor Lift(ArtColor color, ArtTexture kind)
        {
            float mean = LinearMean(kind);
            if (mean >= 1f) return color;
            return new ArtColor(
                ToScreen(MathF.Min(1f, ToLinear(color.R) / mean)),
                ToScreen(MathF.Min(1f, ToLinear(color.G) / mean)),
                ToScreen(MathF.Min(1f, ToLinear(color.B) / mean)));
        }

        private static float MeanOf(byte[] bytes)
        {
            double sum = 0;
            for (int i = 0; i < bytes.Length; i++) sum += ToLinear(bytes[i] / 255f);
            return (float)(sum / bytes.Length);
        }

        private static float ToLinear(float s) => s <= 0.04045f ? s / 12.92f : MathF.Pow((s + 0.055f) / 1.055f, 2.4f);

        private static float ToScreen(float l) => l <= 0.0031308f ? l * 12.92f : 1.055f * MathF.Pow(l, 1f / 2.4f) - 0.055f;

        #region Noise that tiles

        /// <summary>Smooth noise from 0 to 1 at (u, v) of the tile, with acrossU by acrossV waves in it.</summary>
        private static float Noise(float u, float v, int acrossU, int acrossV, int seed)
        {
            float x = u * acrossU, y = v * acrossV;
            int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            float bottom = Lattice(x0, y0, acrossU, acrossV, seed) * (1f - fx) + Lattice(x0 + 1, y0, acrossU, acrossV, seed) * fx;
            float top = Lattice(x0, y0 + 1, acrossU, acrossV, seed) * (1f - fx) + Lattice(x0 + 1, y0 + 1, acrossU, acrossV, seed) * fx;
            return bottom * (1f - fy) + top * fy;
        }

        // The same value one tile further on, which is what makes it tile
        private static float Lattice(int x, int y, int acrossU, int acrossV, int seed)
        {
            return Hash(Wrap(x, acrossU), Wrap(y, acrossV), seed);
        }

        /// <summary>A value from 0 to 1 that is always the same for the same three numbers.</summary>
        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) * (1f / 16777216f);
            }
        }

        private static int Wrap(int i, int count) => ((i % count) + count) % count;

        #endregion
    }
}
