using System;

namespace Shredsquatch.Art
{
    /// <summary>The needles there are, a column each of NeedleColours' picture. New ones go at the end.</summary>
    public enum NeedleTone
    {
        Pine,
        Spruce,
        Fir,
        // A blue spruce's, one a variant: silver, bluer, greener
        BlueSilver,
        BlueDeep,
        BlueGreen,
        // A ponderosa's: warm yellow green, lit on top and dark below
        Ponderosa
    }

    /// <summary>
    /// The colours of the evergreens' needles as one very small picture, so that every tall tree of a chunk's
    /// forest is one mesh in one draw however many kinds stand in it, and is drawn once into each shadow map.
    /// A column is a kind; up it runs from the tips of the boughs (0) to deep inside the tree (1). Pine, spruce
    /// and fir are one green all the way, as they always were; a blue spruce is silver at its tips and a dark
    /// blue green within, and a ponderosa's tufts are lit above and dark below. A part marked ArtPart.Needles is
    /// drawn with it (NeedleMaterial), and every one of its vertices says where in it it lies. No engine: the
    /// same bytes every time.
    /// </summary>
    public static class NeedleColours
    {
        /// <summary>A column is this many pixels wide, so the two smaller copies of the picture still keep the kinds apart.</summary>
        public const int Column = 4;

        /// <summary>The picture and its copies of half and a quarter the size: at a quarter a column is one pixel.</summary>
        public const int Mips = 3;

        public const int Width = 32, Height = 16;

        /// <summary>One finish for all of them.</summary>
        public const float Smoothness = 0.1f;

        // Each kind's tips, half way in, and deep inside
        private static readonly ArtColor[][] Tones =
        {
            Plain(0.20f, 0.42f, 0.18f),
            Plain(0.13f, 0.33f, 0.18f),
            Plain(0.26f, 0.46f, 0.17f),
            new[] { new ArtColor(0.70f, 0.83f, 0.87f), new ArtColor(0.44f, 0.61f, 0.67f), new ArtColor(0.20f, 0.35f, 0.41f) },
            new[] { new ArtColor(0.63f, 0.77f, 0.84f), new ArtColor(0.38f, 0.55f, 0.63f), new ArtColor(0.17f, 0.31f, 0.38f) },
            new[] { new ArtColor(0.62f, 0.80f, 0.78f), new ArtColor(0.38f, 0.58f, 0.57f), new ArtColor(0.17f, 0.34f, 0.34f) },
            new[] { new ArtColor(0.50f, 0.58f, 0.22f), new ArtColor(0.36f, 0.47f, 0.18f), new ArtColor(0.21f, 0.32f, 0.13f) }
        };

        /// <summary>How many kinds of needles there are.</summary>
        public static int Count => Tones.Length;

        private static ArtColor[] Plain(float r, float g, float b)
        {
            var one = new ArtColor(r, g, b);
            return new[] { one, one, one };
        }

        /// <summary>Where in the picture a kind's needles are, deep (0 to 1) into the tree from the tips of its boughs.</summary>
        public static Vec2 At(NeedleTone tone, float deep = 0f)
        {
            float d = deep < 0f ? 0f : (deep > 1f ? 1f : deep);
            return new Vec2(((int)tone + 0.5f) * Column / Width, d);
        }

        /// <summary>The colour at that place.</summary>
        public static ArtColor Of(NeedleTone tone, float deep = 0f)
        {
            ArtColor[] steps = Tones[(int)tone];
            float d = deep < 0f ? 0f : (deep > 1f ? 1f : deep);
            return d < 0.5f ? ArtColor.Lerp(steps[0], steps[1], d * 2f) : ArtColor.Lerp(steps[1], steps[2], d * 2f - 1f);
        }

        /// <summary>The picture: Width x Height pixels of four bytes, the first row the bottom one (the tips).</summary>
        public static byte[] Build()
        {
            var rgba = new byte[Width * Height * 4];
            for (int y = 0; y < Height; y++)
            {
                // The outer rows are the very ends, so that the ends of the picture are the ends of the scale
                float deep = y / (Height - 1f);
                for (int x = 0; x < Width; x++)
                {
                    ArtColor c = Of((NeedleTone)Math.Min(x / Column, Count - 1), deep);
                    int at = (y * Width + x) * 4;
                    rgba[at] = Byte(c.R);
                    rgba[at + 1] = Byte(c.G);
                    rgba[at + 2] = Byte(c.B);
                    rgba[at + 3] = 255;
                }
            }
            return rgba;
        }

        private static byte Byte(float v) => (byte)Math.Max(0, Math.Min(255, (int)(v * 255f + 0.5f)));
    }
}
