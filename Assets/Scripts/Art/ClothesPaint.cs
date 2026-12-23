using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>The large pieces of cloth a garment is cut from: what goes round the trunk, the upper limb and the lower one.</summary>
    public enum ClothArea
    {
        Trunk,
        Upper,
        Lower
    }

    /// <summary>Small pieces of one kind of cloth, for what is sewn on.</summary>
    internal enum ClothSwatch
    {
        Main,
        Trim
    }

    /// <summary>
    /// The cloth of a jacket or a pair of pants: one picture of Width x Height a style, in two colours that
    /// the player picks. Paint works out, once a style, how much of the trim's colour each pixel has and how
    /// light it is; Dye turns that into colours, fast enough to follow a finger on the colour wheel.
    /// Nothing is drawn by hand and nothing is a file: a pattern is a sum over the way round the body and
    /// the way up it, so that it meets itself at the back. No UnityEngine.
    /// </summary>
    public static partial class ClothesPaint
    {
        /// <summary>The picture in pixels. Row 0 is the bottom one.</summary>
        public const int Width = 256, Height = 384;

        /// <summary>Bytes a pixel of what Paint gives: the trim's part of the colour (0-255), and the shade (Even is unchanged).</summary>
        public const int MaskBytes = 2;

        /// <summary>The shade that leaves a colour as it was picked. Folds are darker, seams' edges lighter.</summary>
        public const int Even = 200;

        // Where the pieces lie. Between two of them the pattern runs on for a few pixels, so that a far
        // rider, seen in a small copy of the picture, does not get one's colour on the other's edge
        private const int TrunkRows = 208, LimbRows = 144, SwatchRows = Height - TrunkRows - LimbRows, Gutter = 4;

        // Heights each piece has room for (m), in its socket's space
        private const float TrunkLow = -0.2f, TrunkHigh = 0.66f, LimbLow = -0.09f, LimbHigh = 0.49f;

        /// <summary>Half the way round, in metres, that a pattern counts by: near enough what the clothes measure.</summary>
        private const float TrunkHalf = 0.48f, LegHalf = 0.24f, ArmHalf = 0.17f;

        #region Where things lie

        /// <summary>The place on the picture of a point this far round (-1 and 1 are the back, 0 the front) and this high.</summary>
        public static Vec2 Place(ClothArea area, float turn, float y)
        {
            Room(area, out int x, out int width, out int row, out int rows, out float low, out float high);
            float across = (turn + 1f) * 0.5f, up = Math.Clamp((y - low) / (high - low), 0f, 1f);
            return new Vec2((x + Gutter + across * (width - 2 * Gutter)) / Width, (row + Gutter + up * (rows - 2 * Gutter)) / Height);
        }

        /// <summary>The place on a swatch, (0, 0) to (1, 1) across it.</summary>
        internal static Vec2 Place(ClothSwatch swatch, float s, float t)
        {
            const int Wide = Width / 2;
            return new Vec2(((int)swatch * Wide + Gutter + s * (Wide - 2 * Gutter)) / Width,
                (TrunkRows + LimbRows + Gutter + t * (SwatchRows - 2 * Gutter)) / Height);
        }

        private static void Room(ClothArea area, out int x, out int width, out int row, out int rows, out float low, out float high)
        {
            bool trunk = area == ClothArea.Trunk;
            x = area == ClothArea.Lower ? Width / 2 : 0;
            width = trunk ? Width : Width / 2;
            row = trunk ? 0 : TrunkRows;
            rows = trunk ? TrunkRows : LimbRows;
            low = trunk ? TrunkLow : LimbLow;
            high = trunk ? TrunkHigh : LimbHigh;
        }

        #endregion

        /// <summary>
        /// The pattern of a style: MaskBytes for each pixel, the bottom row first. The same bytes every time.
        /// </summary>
        public static byte[] Paint(JacketStyle style)
        {
            return Paint((area, turn, y) => JacketCloth(style, area, turn, y));
        }

        public static byte[] Paint(PantsStyle style)
        {
            return Paint((area, turn, y) => PantsCloth(style, area, turn, y));
        }

        /// <summary>
        /// The pattern in two colours, as R, G, B and A for each pixel, written over what is in rgba. Makes
        /// nothing new.
        /// </summary>
        public static void Dye(byte[] mask, uint main, uint trim, byte[] rgba)
        {
            int r0 = (int)(main >> 16 & 255), g0 = (int)(main >> 8 & 255), b0 = (int)(main & 255);
            int r1 = (int)(trim >> 16 & 255) - r0, g1 = (int)(trim >> 8 & 255) - g0, b1 = (int)(trim & 255) - b0;
            int pixels = Math.Min(mask.Length / MaskBytes, rgba.Length / 4);
            const int Full = 255 * Even;
            for (int i = 0, m = 0, p = 0; i < pixels; i++, m += MaskBytes, p += 4)
            {
                int part = mask[m], shade = mask[m + 1];
                rgba[p] = Lit((r0 * 255 + r1 * part) * shade / Full);
                rgba[p + 1] = Lit((g0 * 255 + g1 * part) * shade / Full);
                rgba[p + 2] = Lit((b0 * 255 + b1 * part) * shade / Full);
                rgba[p + 3] = 255;
            }
        }

        private static byte Lit(int value) => (byte)(value > 255 ? 255 : value);

        // What a place of the cloth looks like: how much of it is the trim's colour, and its shade (1 is even)
        private struct Cloth
        {
            public float Trim, Shade;

            public Cloth(float trim, float shade)
            {
                Trim = trim;
                Shade = shade;
            }
        }

        private static byte[] Paint(Func<ClothArea, float, float, Cloth> cloth)
        {
            var mask = new byte[Width * Height * MaskBytes];
            for (int i = 0; i <= (int)ClothArea.Lower; i++)
            {
                var area = (ClothArea)i;
                Room(area, out int x0, out int width, out int row, out int rows, out float low, out float high);
                for (int y = 0; y < rows; y++)
                {
                    float up = (y + 0.5f - Gutter) / (rows - 2 * Gutter), height = low + (high - low) * up;
                    for (int x = 0; x < width; x++)
                    {
                        // Past the seam it goes on as it does on the other side
                        float turn = (x + 0.5f - Gutter) / (width - 2 * Gutter) * 2f - 1f;
                        if (turn < -1f) turn += 2f;
                        else if (turn > 1f) turn -= 2f;
                        Put(mask, x0 + x, row + y, cloth(area, turn, height));
                    }
                }
            }

            const int Wide = Width / 2;
            for (int y = 0; y < SwatchRows; y++)
            {
                for (int x = 0; x < Width; x++) Put(mask, x, TrunkRows + LimbRows + y, new Cloth(x / Wide, 1f));
            }
            return mask;
        }

        private static void Put(byte[] mask, int x, int y, Cloth cloth)
        {
            int at = (y * Width + x) * MaskBytes;
            mask[at] = (byte)(Math.Clamp(cloth.Trim, 0f, 1f) * 255f + 0.5f);
            mask[at + 1] = (byte)Math.Clamp(cloth.Shade * Even + 0.5f, 60f, 255f);
        }

        #region Ways to draw

        // About one pixel of the picture, in metres: how soft an edge is
        private const float Soft = 0.0045f;

        // 1 where d is well below 0, 0 where it is well above: the inside of a shape
        private static float In(float d) => Math.Clamp(0.5f - d / Soft, 0f, 1f);

        // 1 between two heights (or ways round, in metres)
        private static float Band(float at, float from, float to) => In(from - at) * In(at - to);

        // 1 on a thin line at d = 0
        private static float Line(float d, float width) => In(MathF.Abs(d) - width * 0.5f);

        private static float Mix(float a, float b, float t) => a + (b - a) * t;

        // 0 to 1 and back to 0, once every period, in straight lines
        private static float Zig(float at, float period)
        {
            float t = at / period;
            t -= MathF.Floor(t);
            return t < 0.5f ? t * 2f : 2f - t * 2f;
        }

        private static float Repeat(float at, float period)
        {
            float t = at / period;
            return (t - MathF.Floor(t)) * period;
        }

        // Smooth noise from 0 to 1 over the body, which has no seam: it is looked up in space, on a round body
        private static float Noise(float turn, float y, float half, float size, float seed)
        {
            float angle = turn * MathF.PI, r = half / MathF.PI / size;
            return Noise(MathF.Sin(angle) * r + seed, y / size + seed * 1.7f, MathF.Cos(angle) * r + seed * 0.6f);
        }

        private static float Noise(float x, float y, float z)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y), iz = (int)MathF.Floor(z);
            float fx = Ease(x - ix), fy = Ease(y - iy), fz = Ease(z - iz);
            float low = Mix(Mix(Hash(ix, iy, iz), Hash(ix + 1, iy, iz), fx), Mix(Hash(ix, iy + 1, iz), Hash(ix + 1, iy + 1, iz), fx), fy);
            float high = Mix(Mix(Hash(ix, iy, iz + 1), Hash(ix + 1, iy, iz + 1), fx), Mix(Hash(ix, iy + 1, iz + 1), Hash(ix + 1, iy + 1, iz + 1), fx), fy);
            return Mix(low, high, fz);
        }

        private static float Ease(float t) => t * t * (3f - 2f * t);

        private static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791);
                h = (h ^ h >> 13) * 1274126177u;
                return (h ^ h >> 16 & 0xFFFF) / 4294967296f;
            }
        }

        // Soft folds, as cloth that is worn has: shallow, longer across than up
        private static float Folds(float turn, float y, float half, float deep)
        {
            float n = Noise(turn, y * 1.9f, half, 0.075f, 3.1f) * 0.7f + Noise(turn, y * 1.6f, half, 0.035f, 7.7f) * 0.3f;
            return 1f + (n - 0.5f) * 2f * deep;
        }

        // The ribs of a knitted end: count of them all the way round
        private static float Ribs(float turn, int count) => 0.93f + 0.13f * MathF.Cos(turn * MathF.PI * count);

        // On the round end over an elbow or a knee lines that run down the limb would meet in a star: there
        // they keep their distance, and run off to the sides
        private static float OverTheJoint(ClothArea area, float across, float y, float deep)
        {
            return area == ClothArea.Lower && y < 0f ? across * MathF.Sqrt(MathF.Max(0f, 1f - y * y / (deep * deep))) : across;
        }

        // Checks: a band every period both ways, stronger where two cross, with a thin line between them
        private static Cloth Checks(float across, float up, float period, float shade)
        {
            float a = Band(Repeat(across + period * 0.25f, period), 0f, period * 0.5f), b = Band(Repeat(up, period), 0f, period * 0.5f);
            float thin = MathF.Max(Line(Repeat(across + period * 0.5f, period) - period * 0.5f, 0.007f),
                Line(Repeat(up + period * 0.25f, period) - period * 0.5f, 0.007f));
            return new Cloth(MathF.Max((a + b) * 0.5f, thin * 0.55f), shade * (1f - 0.06f * a * b));
        }

        #endregion
    }
}
