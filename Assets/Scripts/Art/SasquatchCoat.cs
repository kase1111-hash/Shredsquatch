using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The Sasquatch's painted coat: one picture that dresses the whole body, a different one for each skin.
    /// Its larger part is fur, in locks that hang down the picture (and meet themselves above and below), from
    /// the dark of the back on the left to the pale chest on the right: a point of the body picks its shade by
    /// how far across it looks. The narrow part is what is bare: the hide of the face, the palms and the soles
    /// from its creases to its light, and plain strips for lips, mouth, tongue, teeth, nose and claws.
    /// SasquatchBodyArt lays the body on it by these numbers. The first row is the bottom one.
    /// </summary>
    public sealed class SasquatchCoat
    {
        public const int Width = 512, Height = 256;

        /// <summary>How much of the body one whole picture covers, in metres across and down.</summary>
        public const float MetresAcross = 1.25f, MetresDown = 0.62f;

        /// <summary>Where the fur ends and the bare part begins, of the picture's width.</summary>
        public const float FurEnd = 0.78f;

        // The bare part: the hide's darkest and lightest, and the middles of the plain strips
        public const float HideDark = 0.805f, HideLight = 0.895f;
        public const float Lip = 0.917f, Maw = 0.932f, Tongue = 0.947f, Nose = 0.962f, Ivory = 0.977f, Claw = 0.991f;

        private const float StripFrom = 0.9095f, StripWidth = 0.015f;

        /// <summary>Pixels a side of an eye's own picture.</summary>
        public const int EyeSize = 32;

        // Fur: its deepest shadow, the back, the flanks, the chest. Hide: creases and light
        private readonly ArtColor _root, _back, _flank, _chest, _hideDark, _hideLight, _lip, _nose, _claw;

        private static readonly ArtColor MawColor = new ArtColor(0.13f, 0.03f, 0.04f);
        private static readonly ArtColor TongueColor = new ArtColor(0.72f, 0.25f, 0.28f);
        private static readonly ArtColor IvoryColor = new ArtColor(0.95f, 0.91f, 0.79f);

        private SasquatchCoat(uint root, uint back, uint flank, uint chest, uint hideDark, uint hideLight, uint lip, uint nose, uint claw)
        {
            _root = Of(root);
            _back = Of(back);
            _flank = Of(flank);
            _chest = Of(chest);
            _hideDark = Of(hideDark);
            _hideLight = Of(hideLight);
            _lip = Of(lip);
            _nose = Of(nose);
            _claw = Of(claw);
        }

        /// <summary>The coat a skin is painted in. Its flanks are the skin's own colour, which is what is seen from afar.</summary>
        public static SasquatchCoat Of(SasquatchSkinType skin)
        {
            switch (skin)
            {
                // Snow with blue in its shadows, and a slate face
                case SasquatchSkinType.ClassicYeti:
                    return new SasquatchCoat(0x8FA3BC, 0xDCE4EF, 0xF3F6FB, 0xFFFFFF, 0x4A586E, 0x8596AF, 0x3A4458, 0x2B3344, 0x4A5264);
                // Glacier blue, frost on the chest, a face like deep ice
                case SasquatchSkinType.Abominable:
                    return new SasquatchCoat(0x304A68, 0x5F7F9F, 0x86A5C2, 0xCFE4F2, 0x1C2A44, 0x44618A, 0x16203A, 0x111A2E, 0x1B2234);
                // Old gold: amber underneath, pale straw in front
                case SasquatchSkinType.Golden:
                    return new SasquatchCoat(0x6E3706, 0xB26C10, 0xDE9A20, 0xF8CE66, 0x4A2710, 0x91592A, 0x3A1C0C, 0x2A150A, 0x3B2410);
                // The one of the hunt: bark brown, rust where the light goes through, a tan chest
                default:
                    return new SasquatchCoat(0x1E1108, 0x432A15, 0x5E3B1E, 0x93683C, 0x2C1C14, 0x6B4A37, 0x24140F, 0x17100D, 0x1C1713);
            }
        }

        /// <summary>How light the coat is as a whole, 0 to 1: a white one needs less of a flush to look red.</summary>
        public float Lightness => 0.3f * _flank.R + 0.59f * _flank.G + 0.11f * _flank.B;

        private static ArtColor Of(uint hex) => new ArtColor((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        /// <summary>The picture, Width x Height pixels of red, green, blue and 255. The same bytes every time.</summary>
        public byte[] Paint()
        {
            var pixels = new byte[Width * Height * 4];
            int furWidth = (int)(FurEnd * Width);
            for (int y = 0; y < Height; y++)
            {
                float v = (y + 0.5f) / Height;
                for (int x = 0; x < Width; x++)
                {
                    float u = (x + 0.5f) / Width;
                    ArtColor color = x < furWidth ? Fur(u, v) : u < StripFrom ? Hide(u, v) : Strip(u, v);
                    int at = (y * Width + x) * 4;
                    pixels[at] = Byte(color.R);
                    pixels[at + 1] = Byte(color.G);
                    pixels[at + 2] = Byte(color.B);
                    pixels[at + 3] = 255;
                }
            }
            return pixels;
        }

        /// <summary>
        /// An eye seen from in front, EyeSize a side: a burning ring round a dark pupil, in greys, for the eye's colour
        /// and its glow to be multiplied by.
        /// </summary>
        public static byte[] PaintEye()
        {
            var pixels = new byte[EyeSize * EyeSize * 4];
            for (int y = 0; y < EyeSize; y++)
            {
                for (int x = 0; x < EyeSize; x++)
                {
                    float dx = (x + 0.5f) / EyeSize * 2f - 1f, dy = (y + 0.5f) / EyeSize * 2f - 1f;
                    float r = MathF.Sqrt(dx * dx + dy * dy);
                    float shade = 1f - 0.72f * Smooth(0.42f, 0.78f, r);
                    shade *= 0.02f + 0.98f * Smooth(0.20f, 0.28f, r);
                    // The spark that makes it look at you
                    float sx = dx + 0.13f, sy = dy - 0.15f;
                    shade = MathF.Max(shade, 1f - Smooth(0.05f, 0.10f, MathF.Sqrt(sx * sx + sy * sy)));
                    byte b = Byte(shade);
                    int at = (y * EyeSize + x) * 4;
                    pixels[at] = pixels[at + 1] = pixels[at + 2] = b;
                    pixels[at + 3] = 255;
                }
            }
            return pixels;
        }

        // How many locks lie side by side across the fur, and how many rows of them one picture is deep
        private const int Locks = 17, Rows = 5;

        private ArtColor Fur(float u, float v)
        {
            float across = u / FurEnd;

            // The shade: from the back to the chest, its edges as ragged as fur is
            float t = Math.Clamp(across + 0.10f * (Noise(across * 9f, v, 3, 1) - 0.5f) + 0.06f * (Noise(across * 60f, v, 6, 2) - 0.5f), 0f, 1f);
            ArtColor color = t < 0.5f ? Mix(_back, _flank, Smooth(0f, 1f, t * 2f)) : Mix(_flank, _chest, Smooth(0f, 1f, t * 2f - 1f));

            float light = LockLight(across, v);
            // Single hairs, long down the lock, some in the light and some in the dark
            float hair = Noise(across * 190f, v, 9, 3) * 0.55f + Noise(across * 96f, v, 6, 4) * 0.45f;
            light += 1.15f * (hair - 0.5f);

            // Into the roots' colour where it is dark, and up a little over its own where a tip catches the light
            if (light < 0.5f) return Mix(_root, color, Math.Clamp(0.12f + light * 1.76f, 0f, 1f));
            float lift = 1f + 0.26f * (MathF.Min(1f, light) - 0.5f);
            return new ArtColor(MathF.Min(1f, color.R * lift), MathF.Min(1f, color.G * lift), MathF.Min(1f, color.B * lift));
        }

        // Locks like slates: each hangs from its row, over the one below, dark at the root and at its edges and
        // light toward the tip. 0 to 1.
        private static float LockLight(float across, float v)
        {
            float x = across * Locks, y = (1f - v) * Rows;     // the picture's top is where the fur grows from
            int row = (int)MathF.Floor(y), column = (int)MathF.Floor(x);
            // The highest row whose lock is here lies on top: they are some two rows long
            for (int r = row - 2; r <= row; r++)
            {
                int wrapped = ((r % Rows) + Rows) % Rows;
                float offset = (wrapped & 1) == 0 ? 0f : 0.5f;
                for (int c = column - 1; c <= column + 1; c++)
                {
                    float jitter = Hash(c, wrapped, 11), long1 = 1.9f + 0.6f * Hash(c, wrapped, 12);
                    float s = (y - r - 0.25f * jitter) / long1;
                    if (s < 0f || s > 1f) continue;
                    float lean = (Hash(c, wrapped, 13) - 0.5f) * 0.5f;
                    float middle = c + 0.5f + offset - 0.5f + (jitter - 0.5f) * 0.3f + lean * s * s + 0.06f * MathF.Sin(s * 7f + c);
                    float half = 0.66f * MathF.Pow(1f - s, 0.62f);
                    float off = MathF.Abs(x - middle);
                    if (off > half) continue;
                    float edge = off / half;
                    return Math.Clamp((0.42f + 0.42f * s) * (1f - 0.34f * edge * edge * edge) + 0.10f, 0f, 1f);
                }
            }
            return 0.4f;
        }

        private ArtColor Hide(float u, float v)
        {
            float t = Math.Clamp((u - HideDark) / (HideLight - HideDark), 0f, 1f);
            // Weathered: soft blotches and fine creases
            float worn = 0.16f * (Noise(u * 90f, v, 9, 5) - 0.5f) + 0.10f * (Noise(u * 260f, v, 34, 6) - 0.5f);
            return Mix(_hideDark, _hideLight, Math.Clamp(t + worn, 0f, 1f));
        }

        private ArtColor Strip(float u, float v)
        {
            int strip = Math.Clamp((int)((u - StripFrom) / StripWidth), 0, 5);
            // Up and down the strip it is a little lighter in the middle: a claw or a tooth laid along it has a shine
            float shine = 0.5f - 0.5f * MathF.Cos(2f * MathF.PI * v);
            switch (strip)
            {
                case 0: return _lip;
                case 1: return MawColor;
                case 2: return Mix(TongueColor, MawColor, 0.35f * (1f - shine));
                case 3: return Mix(_nose, _hideLight, 0.25f * shine);
                case 4: return Mix(new ArtColor(0.78f, 0.66f, 0.44f), IvoryColor, 0.25f + 0.75f * shine);
                default: return Mix(_claw, _hideLight, 0.55f * shine * shine);
            }
        }

        #region Sums

        private static byte Byte(float value) => (byte)(Math.Clamp(value, 0f, 1f) * 255f + 0.5f);

        private static float Smooth(float from, float to, float at)
        {
            float t = Math.Clamp((at - from) / (to - from), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private static ArtColor Mix(ArtColor a, ArtColor b, float t)
        {
            return new ArtColor(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }

        // Smooth noise from 0 to 1 that meets itself above and below, down waves of it in the picture's height
        private static float Noise(float x, float v, int down, int seed)
        {
            float y = v * down;
            int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int low = y0 % down, high = (y0 + 1) % down;
            float bottom = Hash(x0, low, seed) * (1f - fx) + Hash(x0 + 1, low, seed) * fx;
            float top = Hash(x0, high, seed) * (1f - fx) + Hash(x0 + 1, high, seed) * fx;
            return bottom * (1f - fy) + top * fy;
        }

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

        #endregion
    }
}
