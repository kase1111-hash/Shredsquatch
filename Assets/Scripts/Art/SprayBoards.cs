using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The boards that were painted with a spray can: one sheet for three colours, solid (no blending). For
    /// each colour it holds a coat for the faces one rides (uneven, the white board shining through where it is
    /// thin), a coat that ran in drips for the upright ones, and a white board with that colour's overspray
    /// along one edge. Every colour has a plain spot too, and so has the white, so that everything in those four
    /// colours can be one part and one draw. No words and no signs. Engine-free, and the same every time.
    /// Along the sheet (u) goes round again every Metres; up it lie the strips.
    /// </summary>
    public static class SprayBoards
    {
        public const int Size = 256;

        /// <summary>How much board one round of the sheet covers (m).</summary>
        public const float Metres = 5.2f;

        /// <summary>How far down an upright face its strip reaches (m): the paint, its drips and bare board under them.</summary>
        public const float DripTall = 0.9f;

        /// <summary>The colours of a sheet, and the plain spot that is the bare white board.</summary>
        public const int Colours = 3, White = 3;

        /// <summary>The board under the paint.</summary>
        public static readonly ArtColor Board = new ArtColor(0.96f, 0.95f, 0.91f);

        public enum Strip
        {
            /// <summary>White board: 0 clean, 1 against the painted edge.</summary>
            Dust = 0,
            /// <summary>A painted face, from one side of it (0) to the other (1).</summary>
            Coat = 1,
            /// <summary>An upright face: 1 its top edge, 0 DripTall under it.</summary>
            Drip = 2
        }

        /// <summary>The colours of the boxes on the open mountain: the fun box, the flat one and the one that goes down.</summary>
        public static readonly ArtColor[] BoxColours =
        {
            new ArtColor(0.18f, 0.66f, 1.00f),
            new ArtColor(1.00f, 0.54f, 0.12f),
            new ArtColor(1.00f, 0.82f, 0.12f)
        };

        /// <summary>The crisp line of plain colour along each side of a box's painted face (m): what one aims at.</summary>
        public const float EdgeLine = 0.12f;

        // Rows of the sheet: three strips for each colour, then the plain spots. A strip's first and last rows
        // repeat their neighbours, so that nothing of the next strip shows at its edges
        private const int DustRows = 18, CoatRows = 38, DripRows = 24, Block = DustRows + CoatRows + DripRows, SpotRow = Colours * Block;

        private static int Rows(Strip strip) => strip == Strip.Dust ? DustRows : strip == Strip.Coat ? CoatRows : DripRows;
        private static int First(Strip strip) => strip == Strip.Dust ? 0 : strip == Strip.Coat ? DustRows : DustRows + CoatRows;

        /// <summary>Chooses the sheet for what b draws next; what gives no places of its own is plain white until Spot says another colour.</summary>
        public static ModelBuilder Paint(ModelBuilder b, string part, SprayKind kind)
        {
            return b.Paint(part, new ArtColor(1f, 1f, 1f), 0.2f).Spray(kind).Spot(Plain(White));
        }

        /// <summary>The place of a point on a strip of a colour, metres along the face and share up the strip.</summary>
        public static Vec2 At(Strip strip, int colour, float metres, float share)
        {
            float row = colour * Block + First(strip) + 1 + SprayPaint.Clamp(share) * (Rows(strip) - 2);
            return new Vec2(metres / Metres, row / Size);
        }

        /// <summary>The middle of a colour's plain spot (White: the board's).</summary>
        public static Vec2 Plain(int colour) => new Vec2((colour * 32 + 16f) / Size, (SpotRow + (Size - SpotRow) * 0.5f) / Size);

        /// <summary>The place on the drip strip of a point down metres under its face's top edge.</summary>
        public static Vec2 Drip(int colour, float metres, float down) => At(Strip.Drip, colour, metres, 1f - down / DripTall);

        /// <summary>
        /// A box's painted deck, width by height by length metres, drawn as a cube of one metre round the origin that
        /// whoever stands it up scales to that size (as the engine's own cube is): on top the coat between two crisp
        /// lines, runs of paint down the end that faces downhill, the rest plain. It has no bottom.
        /// </summary>
        public static ModelBuilder Slab(ModelBuilder b, int colour, float width, float height, float length)
        {
            Vec2 plain = Plain(colour);
            float line = EdgeLine / width;
            const float h = 0.5f;
            var up = new Vec3(0f, 1f, 0f);
            b.Spot(plain);
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = side * h, inside = side * (h - line);
                Face(b, new Vec3(edge, h, -h), new Vec3(edge, h, h), new Vec3(inside, h, h), new Vec3(inside, h, -h), up, plain, plain, plain, plain);
                Face(b, new Vec3(edge, h, -h), new Vec3(edge, h, h), new Vec3(edge, -h, h), new Vec3(edge, -h, -h), new Vec3(side, 0f, 0f), plain, plain, plain, plain);
            }
            Face(b, new Vec3(-h, h, -h), new Vec3(h, h, -h), new Vec3(h, -h, -h), new Vec3(-h, -h, -h), new Vec3(0f, 0f, -1f), plain, plain, plain, plain);

            Face(b, new Vec3(-h + line, h, -h), new Vec3(-h + line, h, h), new Vec3(h - line, h, h), new Vec3(h - line, h, -h), up,
                At(Strip.Coat, colour, 0f, 0f), At(Strip.Coat, colour, length, 0f), At(Strip.Coat, colour, length, 1f), At(Strip.Coat, colour, 0f, 1f));

            // As far down as the strip goes, then bare board into the snow
            float run = Math.Min(1f, DripTall / height), low = h - run;
            var toward = new Vec3(0f, 0f, 1f);
            Face(b, new Vec3(-h, h, h), new Vec3(h, h, h), new Vec3(h, low, h), new Vec3(-h, low, h), toward,
                Drip(colour, 0f, 0f), Drip(colour, width, 0f), Drip(colour, width, run * height), Drip(colour, 0f, run * height));
            if (run < 1f)
            {
                Vec2 bare = Plain(White);
                Face(b, new Vec3(-h, low, h), new Vec3(h, low, h), new Vec3(h, -h, h), new Vec3(-h, -h, h), toward, bare, bare, bare, bare);
            }
            return b;
        }

        /// <summary>A four-sided face with a place in the sheet at each corner, seen from the side outward points to.</summary>
        public static void Face(ModelBuilder b, Vec3 p0, Vec3 p1, Vec3 p2, Vec3 p3, Vec3 outward, Vec2 u0, Vec2 u1, Vec2 u2, Vec2 u3)
        {
            b.Triangle(p0, p1, p2, outward, u0, u1, u2);
            b.Triangle(p0, p2, p3, outward, u0, u2, u3);
        }

        /// <summary>The sheet in these three colours, bottom row first, four bytes a pixel (the last always 255).</summary>
        public static byte[] Build(ArtColor[] colours)
        {
            var rgba = new byte[Size * Size * 4];
            for (int c = 0; c < Colours; c++)
            {
                var random = new ArtRandom(6011 + 97 * c);
                Lay(rgba, c, Strip.Dust, colours[c], ref random);
                Lay(rgba, c, Strip.Coat, colours[c], ref random);
                Lay(rgba, c, Strip.Drip, colours[c], ref random);
            }
            for (int y = SpotRow; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int spot = Math.Min(x / 32, White);
                    Put(rgba, y * Size + x, spot == White ? Board : colours[spot]);
                }
            }
            return rgba;
        }

        // One strip: how much paint lies where, then the board seen through it
        private static void Lay(byte[] rgba, int block, Strip strip, ArtColor colour, ref ArtRandom random)
        {
            int inner = Rows(strip) - 2;
            var cover = new float[Size * inner];
            var deep = new float[Size * inner];
            switch (strip)
            {
                case Strip.Coat: Coat(cover, deep, inner, ref random); break;
                case Strip.Drip: Drips(cover, deep, inner, ref random); break;
                default: Dust(cover, inner, ref random); break;
            }

            for (int row = 0; row < inner + 2; row++)
            {
                int from = Math.Min(inner - 1, Math.Max(0, row - 1)), at = (block * Block + First(strip) + row) * Size;
                for (int x = 0; x < Size; x++)
                {
                    int i = from * Size + x;
                    Put(rgba, at + x, ArtColor.Lerp(Board, colour.Scaled(1f - 0.07f * deep[i]), SprayPaint.Clamp(cover[i])));
                }
            }
        }

        private static void Put(byte[] rgba, int at, ArtColor c)
        {
            rgba[4 * at] = SprayPaint.Byte(c.R);
            rgba[4 * at + 1] = SprayPaint.Byte(c.G);
            rgba[4 * at + 2] = SprayPaint.Byte(c.B);
            rgba[4 * at + 3] = 255;
        }

        // Three passes along the face, one beside the other, heavier and lighter as the arm went, with a lap in
        // each where the next stroke began
        private static void Coat(float[] cover, float[] deep, int rows, ref ArtRandom random)
        {
            const int passes = 3;
            var edge = new SprayPaint.Wave(ref random, 8);
            var hand = new SprayPaint.Wave(ref random, 5);
            var patch = new SprayPaint.Cloud(ref random, 14, 3);
            var lap = new float[passes];
            for (int k = 0; k < passes; k++) lap[k] = (k + random.Next()) / passes;

            for (int y = 0; y < rows; y++)
            {
                float v = (y + 0.5f) / rows;
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size, bare = 1f, laid = 0f;
                    for (int k = 0; k < passes; k++)
                    {
                        float middle = (k + 0.5f) / passes + 0.04f * edge.At(u + 0.37f * k);
                        float p = SprayPaint.Smooth(1.2f - Math.Abs(v - middle) * passes * 1.5f, 0f, 0.8f);
                        p *= 0.86f + 0.14f * hand.At(u + 0.61f * k);
                        // Where a stroke ends and the next one starts, both lie over each other
                        float from = Math.Abs(u - lap[k]);
                        p *= 1f + 0.25f * (1f - SprayPaint.Smooth(Math.Min(from, 1f - from), 0f, 0.045f));
                        laid += p;
                        bare *= 1f - 0.97f * Math.Min(1f, p);
                    }
                    int i = y * Size + x;
                    cover[i] = (1f - bare) * SprayPaint.Clamp(0.95f + 0.14f * patch.At(u, v), 0.6f, 1f);
                    deep[i] = SprayPaint.Smooth(laid, 0.95f, 1.75f);
                }
            }
            for (int n = 0; n < 150; n++) Dot(cover, rows, random.Next() * Size, random.Next() * rows, random.Range(0.05f, 0.45f), -random.Range(0.25f, 0.6f));
        }

        // Paint along the top edge, soft and uneven below, and here and there too much of it, that ran
        private static void Drips(float[] cover, float[] deep, int rows, ref ArtRandom random)
        {
            var edge = new SprayPaint.Wave(ref random, 19);
            var patch = new SprayPaint.Cloud(ref random, 16, 3);
            float row = DripTall / rows;
            for (int y = 0; y < rows; y++)
            {
                float down = (rows - y - 0.5f) * row;
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size, low = 0.27f + 0.055f * edge.At(u);
                    int i = y * Size + x;
                    cover[i] = (1f - SprayPaint.Smooth(down, low - 0.09f, low + 0.09f)) * (0.93f + 0.07f * patch.At(u, down));
                    deep[i] = 0.6f * (1f - SprayPaint.Smooth(down, 0.02f, 0.12f));
                }
            }
            for (int n = 0; n < 11; n++)
            {
                // A drip: thin, a little thicker at its end
                float at = (n + random.Range(0.1f, 0.9f)) / 11f, long_ = 0.27f + random.Range(0.08f, 0.27f), wide = random.Range(0.10f, 0.42f);
                for (float down = 0.12f; down <= long_; down += row * 0.4f)
                {
                    float end = down > long_ - 0.045f ? 0.22f : 0f;
                    Dot(cover, rows, at * Size, rows - down / row, wide + end, 0.95f);
                }
            }
            for (int n = 0; n < 70; n++)
            {
                float down = 0.3f + 0.45f * random.Next() * random.Next();
                Dot(cover, rows, random.Next() * Size, rows - down / row, random.Range(0.02f, 0.35f), random.Range(0.3f, 0.7f));
            }
        }

        // What blew over onto the white board: a haze at the edge, and specks that get fewer away from it
        private static void Dust(float[] cover, int rows, ref ArtRandom random)
        {
            var edge = new SprayPaint.Wave(ref random, 13);
            for (int y = 0; y < rows; y++)
            {
                float v = (y + 0.5f) / rows;
                for (int x = 0; x < Size; x++)
                {
                    cover[y * Size + x] = 0.55f * SprayPaint.Smooth(v, 0.80f + 0.08f * edge.At((x + 0.5f) / Size), 1.12f);
                }
            }
            for (int n = 0; n < 230; n++)
            {
                float v = 1f - 0.75f * random.Next() * random.Next();
                Dot(cover, rows, random.Next() * Size, v * rows, random.Range(0.02f, 0.38f), random.Range(0.25f, 0.65f));
            }
        }

        // A round drop on a strip that goes round again at its ends: adds by, or below 0 takes away. Its radius is
        // in rows, which are about twice as wide on the board as the sheet's columns
        private static void Dot(float[] cover, int rows, float cx, float cy, float radius, float by)
        {
            for (int y = Math.Max(0, (int)(cy - radius - 1f)); y <= Math.Min(rows - 1, (int)(cy + radius + 1f)); y++)
            {
                for (int x = (int)MathF.Floor(cx - 2f * radius - 1f); x <= (int)(cx + 2f * radius + 1f); x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float share = SprayPaint.Clamp(radius + 0.5f - MathF.Sqrt(0.25f * dx * dx + dy * dy));
                    int i = y * Size + ((x % Size) + Size) % Size;
                    cover[i] = by < 0f ? cover[i] * (1f + by * share) : Math.Max(cover[i], by * share);
                }
            }
        }
    }
}
