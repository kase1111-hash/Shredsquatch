using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// A generated sprite as plain pixels: RGBA, 8 bits a channel, rows from the bottom up (the
    /// order Texture2D.SetPixels32 takes). The shapes are white so an Image's colour tints them;
    /// the dark rims some of them carry stay dark under any tint, which is what keeps a white
    /// crosshair readable on white snow.
    /// </summary>
    public sealed class SpriteImage
    {
        public readonly string Name;
        public readonly int Width;
        public readonly int Height;

        /// <summary>Nine-slice border on every side in pixels; 0 when the sprite stretches whole.</summary>
        public readonly int Border;

        /// <summary>...and the one at its top and bottom: the same, but for a strip that repeats along its length.</summary>
        public readonly int BorderY;

        /// <summary>Icons drawn smaller than their pixels (the crosshair) want mipmaps.</summary>
        public readonly bool Mipmaps;

        public readonly byte[] Pixels;

        public SpriteImage(string name, int width, int height, int border, bool mipmaps, int borderY = -1)
        {
            Name = name;
            Width = width;
            Height = height;
            Border = border;
            BorderY = borderY < 0 ? border : borderY;
            Mipmaps = mipmaps;
            Pixels = new byte[width * height * 4];
        }

        public byte Alpha(int x, int y)
        {
            return Pixels[(y * Width + x) * 4 + 3];
        }

        /// <summary>How white a pixel is (its red channel; all but the Sasquatch's head are grey scale).</summary>
        public byte White(int x, int y)
        {
            return Pixels[(y * Width + x) * 4];
        }

        internal void Set(int x, int y, float white, float alpha)
        {
            int i = (y * Width + x) * 4;
            byte w = ToByte(white);
            Pixels[i] = w;
            Pixels[i + 1] = w;
            Pixels[i + 2] = w;
            Pixels[i + 3] = ToByte(alpha);
        }

        /// <summary>Lay a colour over the pixel as it is.</summary>
        internal void Over(int x, int y, float r, float g, float b, float alpha)
        {
            int i = (y * Width + x) * 4;
            float under = Pixels[i + 3] / 255f * (1f - alpha), all = alpha + under;
            if (all <= 0f) return;
            Pixels[i] = ToByte((r * alpha + Pixels[i] / 255f * under) / all);
            Pixels[i + 1] = ToByte((g * alpha + Pixels[i + 1] / 255f * under) / all);
            Pixels[i + 2] = ToByte((b * alpha + Pixels[i + 2] / 255f * under) / all);
            Pixels[i + 3] = ToByte(all);
        }

        private static byte ToByte(float value)
        {
            if (!(value > 0f)) return 0;
            if (value >= 1f) return 255;
            return (byte)(value * 255f + 0.5f);
        }
    }

    /// <summary>
    /// The UI's generated sprites, drawn from signed distances with a one-pixel soft edge: the
    /// crosshair's ring, dot, reload arc and hit ticks, the speech bubble and its tail, the edge
    /// caption's arrow, the colour chip and its shine, a soft glow, and the touch controls' ring
    /// and disc. Engine-free, so the shapes can be checked without Unity; UiFactory turns them
    /// into textures once.
    /// </summary>
    public static partial class ToySprites
    {
        public const string CrossRing = "crossRing";
        public const string CrossArc = "crossArc";
        public const string CrossDot = "crossDot";
        public const string CrossHit = "crossHit";
        public const string Bubble = "bubble";
        public const string Tail = "tail";
        public const string Arrow = "arrow";
        public const string Chip = "chip";
        public const string ChipShine = "chipShine";
        public const string Glow = "glow";

        /// <summary>
        /// The on-screen touch controls: the stick's ring, and the disc of the stick's knob and
        /// of each button.
        /// </summary>
        public const string TouchRing = "touchRing";
        public const string TouchDisc = "touchDisc";

        /// <summary>A big low sun, sliced by wider and wider gaps toward its foot (behind the credits' cast).</summary>
        public const string RetroSun = "retroSun";

        /// <summary>A four-pointed glint of light.</summary>
        public const string Glint = "glint";

        /// <summary>
        /// What dresses the menus' rows and panels (RowDress says where it goes): the row itself, a slab with round
        /// corners, lit from above; the line round its edge; the snow lying on it; and the hair that grows under the
        /// row the cursor is on. The snow and the hair are strips: their ends keep their shape, and what is between
        /// repeats.
        /// </summary>
        public const string Slab = "slab";
        public const string SlabRim = "slabRim";
        public const string SnowStrip = "snowStrip";
        public const string HairStrip = "hairStrip";

        public static readonly string[] All =
        {
            CrossRing, CrossArc, CrossDot, CrossHit, Bubble, Tail, Arrow, Chip, ChipShine, Glow, TouchRing, TouchDisc, RetroSun, Glint,
            Slab, SlabRim, SnowStrip, HairStrip,
            HudPlate, HudRim, Pill, PillLeft, PillRight, Coin, Medal, Spin, SquatchHead, AvalancheHead, RiderMark
        };

        /// <summary>The crosshair sprites are drawn into this many pixels for the HUD's 36 px box.</summary>
        public const int CrossPixels = 64;

        /// <summary>
        /// The speech bubble's corner radius in pixels; the sprite is nine-sliced with a border a
        /// little wider, so the corners keep their size however big the bubble is.
        /// </summary>
        public const float BubbleRadius = 22f;
        public const int BubbleBorder = 24;

        /// <summary>
        /// The touch sprites' pixels: drawn from about 44 px (the small buttons on a phone) to a
        /// few hundred (the stick on a big screen), so mipmapped from a middling size.
        /// </summary>
        public const int TouchPixels = 128;

        /// <summary>
        /// How solid the touch disc's face is against its edge: the face lets a little more of
        /// the slope through, so a button reads as a disc with a rim and not a blot.
        /// </summary>
        public const float TouchFaceAlpha = 0.75f;

        /// <summary>The slab's corners, and how much of its picture they take.</summary>
        public const float SlabRadius = 14f;
        public const int SlabBorder = 20;

        /// <summary>The strips' height in pixels, and how high up the snow's the row's edge is (it lies over and under it).</summary>
        public const int StripHeight = 32;
        public const int StripEnd = 24;
        public const float SnowEdge = 19f;

        private const float RimAlpha = 0.55f;

        /// <summary>The pixels of a named sprite, or null for a name that is not one.</summary>
        public static SpriteImage Render(string name)
        {
            switch (name)
            {
                case CrossRing:
                    // The reticle: 10 px radius in the 36 px box, a dark rim each side of the line
                    return Ring(name, CrossPixels, 17.8f, 2.4f, 2.0f, RimAlpha);
                case CrossArc:
                    // The reload arc round the outside: Image fill (radial) shows how ready the next throw is
                    return Ring(name, CrossPixels, 27.6f, 2.2f, 1.6f, 0.45f);
                case CrossDot:
                    return Dot(name, 16, 3.4f, 2.0f, RimAlpha);
                case CrossHit:
                    return HitTicks(name, CrossPixels, 22.2f, 38.2f, 2.3f, 1.8f, 0.6f);
                case Bubble:
                    return RoundedBox(name, 64, BubbleRadius, BubbleBorder);
                case Tail:
                    // Points down: the base along the top edge, the tip at the bottom middle
                    return Polygon(name, 32, 64, new[] { 1f, 16f, 31f }, new[] { 68f, 3f, 68f }, 1.2f, 0f, 0f, false);
                case Arrow:
                    // Points right; the caption turns it round for the left edge
                    return Polygon(name, 32, 32, new[] { 7f, 7f, 28f }, new[] { 4f, 28f, 16f }, 3f, 2.5f, 0.6f, true);
                case Chip:
                    return RoundedChip(name, 32, 1.5f, 8f);
                case ChipShine:
                    return Shine(name, 32);
                case Glow:
                    return SoftGlow(name, 64);
                case TouchRing:
                    // The stick's ring
                    return Ring(name, TouchPixels, 58f, 3f, 2f, RimAlpha);
                case TouchDisc:
                    // A button and the stick's knob. Its solid edge band is the ring's line (55 to
                    // 61 px out) and its rim the ring's outer rim, so a ring stretched over a button
                    // lies exactly round its edge
                    return Disc(name, TouchPixels, 61f, 6f, TouchFaceAlpha, 2f, RimAlpha);
                case RetroSun:
                    return SlicedSun(name, 128, 62f, 5);
                case Glint:
                    return FourPoints(name, 64, 30f);
                case Slab:
                    return LitSlab(name, 64);
                case SlabRim:
                    return SlabLine(name, 64, 2.4f);
                case SnowStrip:
                    return SnowOnTop(name, 256);
                case HairStrip:
                    return HairBelow(name, 128);
                default:
                    return RenderHud(name);
            }
        }

        // A shape's coverage of a pixel from its signed distance (negative inside), one pixel soft
        private static float Coverage(float d)
        {
            return Clamp01(0.5f - d);
        }

        /// <summary>
        /// Paint one pixel of a white shape with an optional dark rim rimWidth pixels wide outside
        /// it. Transparent pixels take the colour of what they border (dark next to a rim, white
        /// otherwise) so filtering never draws a fringe of the wrong colour.
        /// </summary>
        private static void Shade(SpriteImage image, int x, int y, float d, float rimWidth, float rimAlpha)
        {
            float core = Coverage(d);
            float rim = rimWidth > 0f ? Coverage(d - rimWidth) * rimAlpha : 0f;
            float alpha = core + rim * (1f - core);
            float white = alpha > 0f ? core / alpha : (rimWidth > 0f ? 0f : 1f);
            image.Set(x, y, white, alpha);
        }

        private static SpriteImage Ring(string name, int size, float radius, float halfWidth, float rimWidth, float rimAlpha)
        {
            var image = new SpriteImage(name, size, size, 0, true);
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Length(x + 0.5f - c, y + 0.5f - c);
                    Shade(image, x, y, Math.Abs(dist - radius) - halfWidth, rimWidth, rimAlpha);
                }
            }
            return image;
        }

        private static SpriteImage Dot(string name, int size, float radius, float rimWidth, float rimAlpha)
        {
            var image = new SpriteImage(name, size, size, 0, true);
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Shade(image, x, y, Length(x + 0.5f - c, y + 0.5f - c) - radius, rimWidth, rimAlpha);
                }
            }
            return image;
        }

        /// <summary>A star of four points with hollow sides (an astroid), round a small full middle.</summary>
        private static SpriteImage FourPoints(string name, int size, float reach)
        {
            var image = new SpriteImage(name, size, size, 0, true);
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Math.Abs(x + 0.5f - c) / reach, py = Math.Abs(y + 0.5f - c) / reach;
                    float hollow = (float)(Math.Pow(px, 0.6) + Math.Pow(py, 0.6)) - 1f;
                    float middle = Length(px, py) - 0.26f;
                    Shade(image, x, y, Math.Min(hollow * 0.62f, middle) * reach, 0f, 0f);
                }
            }
            return image;
        }

        /// <summary>A disc whose lower half is cut by level gaps, each wider than the one above it.</summary>
        private static SpriteImage SlicedSun(string name, int size, float radius, int gaps)
        {
            var image = new SpriteImage(name, size, size, 0, true);
            float c = size * 0.5f;
            float step = radius / gaps;
            for (int y = 0; y < size; y++)
            {
                // Signed distance to the nearest gap, whose middle is a step's end under the disc's middle
                float cut = float.MaxValue;
                for (int i = 1; i <= gaps; i++)
                {
                    cut = Math.Min(cut, Math.Abs(y + 0.5f - (c - step * (i - 0.5f))) - (0.6f + i * 0.75f));
                }
                for (int x = 0; x < size; x++)
                {
                    Shade(image, x, y, Math.Max(Length(x + 0.5f - c, y + 0.5f - c) - radius, -cut), 0f, 0f);
                }
            }
            return image;
        }

        /// <summary>
        /// A filled circle whose face is fainter than the band round its edge, with a dark rim
        /// outside like the crosshair's, so a tinted button still shows on white snow.
        /// </summary>
        private static SpriteImage Disc(string name, int size, float radius, float edgeWidth, float faceAlpha,
            float rimWidth, float rimAlpha)
        {
            var image = new SpriteImage(name, size, size, 0, true);
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Length(x + 0.5f - c, y + 0.5f - c);
                    float core = Coverage(dist - radius);

                    // The face's alpha in the middle, solid across the edge band, one pixel soft
                    float band = Clamp01(dist - (radius - edgeWidth) + 0.5f);
                    float face = core * (faceAlpha + (1f - faceAlpha) * band);
                    float rim = Coverage(dist - radius - rimWidth) * rimAlpha;
                    float alpha = face + rim * (1f - core);

                    // White where the disc is, dark in its rim and in the clear pixels beside it
                    image.Set(x, y, alpha > 0f ? face / alpha : 0f, alpha);
                }
            }
            return image;
        }

        /// <summary>Four short strokes on the diagonals, from inner to outer radius: the hit marker.</summary>
        private static SpriteImage HitTicks(string name, int size, float inner, float outer, float halfWidth,
            float rimWidth, float rimAlpha)
        {
            var image = new SpriteImage(name, size, size, 0, true);
            float c = size * 0.5f;
            const float diagonal = 0.70710678f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - c;
                    float py = y + 0.5f - c;
                    float d = float.MaxValue;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        float ux = (corner & 1) == 0 ? diagonal : -diagonal;
                        float uy = (corner & 2) == 0 ? diagonal : -diagonal;
                        d = Math.Min(d, SegmentDistance(px, py, ux * inner, uy * inner, ux * outer, uy * outer));
                    }
                    Shade(image, x, y, d - halfWidth, rimWidth, rimAlpha);
                }
            }
            return image;
        }

        /// <summary>A white box with round corners filling the sprite, for nine-slicing.</summary>
        private static SpriteImage RoundedBox(string name, int size, float radius, int border)
        {
            var image = new SpriteImage(name, size, size, border, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedBoxDistance(x + 0.5f - half, y + 0.5f - half, half, half, radius);
                    Shade(image, x, y, d, 0f, 0f);
                }
            }
            return image;
        }

        /// <summary>
        /// A row's slab. It is only ever darkened by its tint, so the face is a shade under white and the light on
        /// its upper edge is white: the words on it stand out a little better for that too. Nothing changes along
        /// it, since that part is stretched.
        /// </summary>
        private static SpriteImage LitSlab(string name, int size)
        {
            var image = new SpriteImage(name, size, size, SlabBorder, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half, py = y + 0.5f - half;
                    float d = RoundedBoxDistance(px, py, half, half, SlabRadius);
                    // The front of the slab under its face: the face again, five pixels up
                    float face = RoundedBoxDistance(px, py - 2.5f, half, half - 2.5f, SlabRadius - 1f);
                    float lip = Coverage(face);
                    float light = Coverage(RoundedBoxDistance(px, py + 1.2f, half - 0.4f, half - 0.4f, SlabRadius));
                    float white = 0.91f - 0.09f * Clamp01(0.5f - py / size);
                    white = 1f + (white - 1f) * light;
                    white = 0.52f + (white - 0.52f) * lip;
                    image.Set(x, y, white, Coverage(d));
                }
            }
            return image;
        }

        /// <summary>The line round a slab's edge, just inside it.</summary>
        private static SpriteImage SlabLine(string name, int size, float wide)
        {
            var image = new SpriteImage(name, size, size, SlabBorder, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedBoxDistance(x + 0.5f - half, y + 0.5f - half, half, half, SlabRadius);
                    image.Set(x, y, 1f, Coverage(d) * Clamp01(d + wide + 0.5f));
                }
            }
            return image;
        }

        /// <summary>
        /// Snow lying along an edge: lumps over it and drips under it, shaded at the foot, round at both ends. All
        /// of it comes round again after the length of the middle part, so that the middle can repeat.
        /// </summary>
        private static SpriteImage SnowOnTop(string name, int width)
        {
            var image = new SpriteImage(name, width, StripHeight, StripEnd, false, 0);
            float turn = 2f * MathF.PI / (width - 2 * StripEnd);
            for (int x = 0; x < width; x++)
            {
                float a = (x + 0.5f) * turn;
                float end = Math.Min(x + 0.5f, width - x - 0.5f);
                // A quarter circle at each end, 12 long
                float swell = end >= 12f ? 1f : MathF.Sqrt(1f - (1f - end / 12f) * (1f - end / 12f));
                // Blown thin in one place and heaped in another
                float deep = 0.72f + 0.28f * MathF.Sin(a + 0.8f);
                float top = SnowEdge - 2f + (3.2f + 3.8f * deep + 0.9f * MathF.Sin(4f * a + 1.9f) + 0.6f * MathF.Sin(7f * a)) * swell;
                float drip = 6.5f * MathF.Max(0f, MathF.Sin(5f * a + 0.6f)) * MathF.Max(0f, MathF.Sin(2f * a + 0.2f))
                    + 4.5f * MathF.Max(0f, MathF.Sin(8f * a + 2.4f)) * MathF.Max(0f, MathF.Sin(3f * a + 2f));
                float foot = SnowEdge - 2f - (1.2f + 1.8f * deep + drip) * swell;
                for (int y = 0; y < StripHeight; y++)
                {
                    float d = Math.Max(y + 0.5f - top, foot - y - 0.5f);
                    float shade = Clamp01((y + 0.5f - foot) / 3f);
                    image.Set(x, y, 0.7f + 0.3f * shade, Coverage(d));
                }
            }
            return image;
        }

        /// <summary>A fringe hanging from the strip's top, in tufts of uneven length with a dark edge; it repeats as the snow does.</summary>
        private static SpriteImage HairBelow(string name, int width)
        {
            var image = new SpriteImage(name, width, StripHeight, StripEnd, false, 0);
            // Tufts over the repeating part: where each begins, and how far down its tip is
            var starts = new[] { 0f, 11f, 20f, 33f, 42f, 55f, 65f, 80f };
            var longs = new[] { 25f, 20f, 30f, 22f, 29f, 21f, 30f };
            float period = width - 2 * StripEnd;
            for (int y = 0; y < StripHeight; y++)
            {
                float down = StripHeight - y - 0.5f;
                for (int x = 0; x < width; x++)
                {
                    float at = (x + 0.5f - StripEnd + period) % period;
                    float d = float.MaxValue;
                    for (int i = 0; i < longs.Length; i++)
                    {
                        // All one down to where the row ends, then parted. A tuft bends to the right as it falls
                        float reach = Clamp01((down - 11f) / (longs[i] - 11f));
                        float half = (starts[i + 1] - starts[i]) * 0.5f;
                        float bend = reach * reach * 5f;
                        float left = starts[i] - 1f + bend + reach * half;
                        float right = starts[i + 1] + 1f + bend - reach * half;
                        for (int k = -1; k <= 1; k++)
                        {
                            float p = at + k * period;
                            d = Math.Min(d, Math.Max(Math.Max(left - p, p - right) * 0.9f, down - longs[i]));
                        }
                    }
                    // Shorter toward the ends, where the row's corners are
                    float end = Math.Min(x + 0.5f, width - x - 0.5f);
                    d = Math.Max(d, down - 8f - end);

                    // White where it grows out of the row, to be of its colour, and darker toward the tips, with a
                    // dark line round them
                    float dark = Clamp01((down - 8f) / 6f);
                    float core = Clamp01(0.4f - d);
                    float white = 1f - 0.25f * dark * Clamp01((down - 8f) / 20f) - dark * (1f - core) * 0.62f;
                    image.Set(x, y, white, Coverage(d - 0.9f));
                }
            }
            return image;
        }

        private static SpriteImage RoundedChip(string name, int size, float inset, float radius)
        {
            var image = new SpriteImage(name, size, size, 0, true);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedBoxDistance(x + 0.5f - half, y + 0.5f - half, half - inset, half - inset, radius);
                    Shade(image, x, y, d, 0f, 0f);
                }
            }
            return image;
        }

        /// <summary>The glint on a plastic chip: a soft oval toward the top left, inside the chip's face.</summary>
        private static SpriteImage Shine(string name, int size)
        {
            var image = new SpriteImage(name, size, size, 0, true);
            float half = size * 0.5f;
            float scale = size / 32f;
            float cx = 12.5f * scale;
            float cy = 21.5f * scale;
            float rx = 8f * scale;
            float ry = 4.5f * scale;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float ex = (x + 0.5f - cx) / rx;
                    float ey = (y + 0.5f - cy) / ry;
                    float oval = Clamp01((1f - Length(ex, ey)) * 2.2f);
                    float face = Coverage(RoundedBoxDistance(x + 0.5f - half, y + 0.5f - half, half - 4f * scale, half - 4f * scale, 5f * scale));
                    image.Set(x, y, 1f, oval * face * 0.85f);
                }
            }
            return image;
        }

        /// <summary>White fading out from the middle, for a soft spotlight behind something.</summary>
        private static SpriteImage SoftGlow(string name, int size)
        {
            var image = new SpriteImage(name, size, size, 0, false);
            float c = size * 0.5f;
            float radius = c - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float t = Clamp01(Length(x + 0.5f - c, y + 0.5f - c) / radius);
                    float fade = 1f - t * t * (3f - 2f * t);
                    image.Set(x, y, 1f, fade * fade);
                }
            }
            return image;
        }

        /// <summary>
        /// A convex polygon (counter-clockwise or clockwise), its corners rounded by radius, with
        /// an optional dark rim. Points may lie outside the sprite so an edge runs off it cleanly.
        /// </summary>
        private static SpriteImage Polygon(string name, int width, int height, float[] xs, float[] ys, float radius,
            float rimWidth, float rimAlpha, bool mipmaps)
        {
            var image = new SpriteImage(name, width, height, 0, mipmaps);
            int n = xs.Length;
            var ix = new float[n];
            var iy = new float[n];
            Inset(xs, ys, radius, ix, iy);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = PolygonDistance(x + 0.5f, y + 0.5f, ix, iy) - radius;
                    Shade(image, x, y, d, rimWidth, rimAlpha);
                }
            }
            return image;
        }

        /// <summary>Signed distance to a box of half size (hx, hy) with round corners, centred on the origin.</summary>
        public static float RoundedBoxDistance(float px, float py, float hx, float hy, float radius)
        {
            float qx = Math.Abs(px) - (hx - radius);
            float qy = Math.Abs(py) - (hy - radius);
            float outside = Length(Math.Max(qx, 0f), Math.Max(qy, 0f));
            float inside = Math.Min(Math.Max(qx, qy), 0f);
            return outside + inside - radius;
        }

        /// <summary>Signed distance to a convex polygon: exact, negative inside.</summary>
        public static float PolygonDistance(float px, float py, float[] xs, float[] ys)
        {
            int n = xs.Length;
            float best = float.MaxValue;
            int positive = 0;
            int negative = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                best = Math.Min(best, SegmentDistance(px, py, xs[i], ys[i], xs[j], ys[j]));

                float cross = (xs[j] - xs[i]) * (py - ys[i]) - (ys[j] - ys[i]) * (px - xs[i]);
                if (cross > 0f) positive++;
                else if (cross < 0f) negative++;
            }

            bool inside = positive == 0 || negative == 0;
            return inside ? -best : best;
        }

        /// <summary>Move each corner of a convex polygon inward so that growing it back by radius rounds the corners.</summary>
        private static void Inset(float[] xs, float[] ys, float radius, float[] outX, float[] outY)
        {
            int n = xs.Length;
            for (int i = 0; i < n; i++)
            {
                if (radius <= 0f)
                {
                    outX[i] = xs[i];
                    outY[i] = ys[i];
                    continue;
                }

                int prev = (i + n - 1) % n;
                int next = (i + 1) % n;
                Normalize(xs[prev] - xs[i], ys[prev] - ys[i], out float ax, out float ay);
                Normalize(xs[next] - xs[i], ys[next] - ys[i], out float bx, out float by);
                Normalize(ax + bx, ay + by, out float mx, out float my);

                float cos = Math.Max(-1f, Math.Min(1f, ax * bx + ay * by));
                float sinHalf = MathF.Sqrt((1f - cos) * 0.5f);
                float distance = radius / Math.Max(sinHalf, 0.05f);
                outX[i] = xs[i] + mx * distance;
                outY[i] = ys[i] + my * distance;
            }
        }

        public static float SegmentDistance(float px, float py, float ax, float ay, float bx, float by)
        {
            float abx = bx - ax;
            float aby = by - ay;
            float lengthSq = abx * abx + aby * aby;
            float t = lengthSq > 0f ? Clamp01(((px - ax) * abx + (py - ay) * aby) / lengthSq) : 0f;
            return Length(px - (ax + abx * t), py - (ay + aby * t));
        }

        private static void Normalize(float x, float y, out float nx, out float ny)
        {
            float length = Length(x, y);
            if (length < 1e-6f)
            {
                nx = 0f;
                ny = 0f;
                return;
            }
            nx = x / length;
            ny = y / length;
        }

        private static float Length(float x, float y)
        {
            return MathF.Sqrt(x * x + y * y);
        }

        private static float Clamp01(float value)
        {
            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }
    }
}
