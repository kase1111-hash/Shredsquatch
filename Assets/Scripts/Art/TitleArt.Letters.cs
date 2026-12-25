using System.Collections.Generic;

namespace Shredsquatch.Art
{
    public static partial class TitleArt
    {
        /// <summary>
        /// One letter as it is cut before the hair grows: closed lines in letter units, y up, the foot of the
        /// letter at 0 and its top at 100. The first line is the outside and the others are its holes.
        /// </summary>
        private sealed class Glyph
        {
            public readonly float Wide;
            public readonly float[][] Lines;

            public Glyph(float wide, params float[][] lines)
            {
                Wide = wide;
                Lines = lines;
            }
        }

        // Fat slabs with cut corners. A stroke is about 27 thick and a gap never under 13, which is what is left
        // of it once hair hangs into it: at 48 px high that is still four pixels of background
        private static Glyph Cut(char letter)
        {
            switch (letter)
            {
                case 'S':
                    return new Glyph(86f, new[]
                    {
                        2f, 1f, 62f, -1f, 87f, 19f, 87f, 43f, 66f, 60f, 32f, 63f, 32f, 74f, 82f, 73f, 84f, 100f, 24f, 101f,
                        0f, 82f, 0f, 58f, 21f, 40f, 55f, 37f, 55f, 26f, 0f, 27f
                    });
                case 'H':
                    return new Glyph(90f, new[]
                    {
                        -2f, 0f, 30f, 0f, 30f, 36f, 60f, 36f, 60f, 0f, 92f, 0f, 90f, 100f, 60f, 100f, 60f, 63f, 30f, 63f,
                        30f, 100f, 0f, 100f
                    });
                case 'R':
                    return new Glyph(91f, new[]
                    {
                        -2f, 0f, 29f, 0f, 29f, 30f, 42f, 30f, 58f, 0f, 95f, 0f, 74f, 35f, 89f, 50f, 89f, 81f, 68f, 100f, 0f, 100f
                    }, new[]
                    {
                        29f, 52f, 55f, 52f, 61f, 58f, 61f, 71f, 55f, 78f, 29f, 78f
                    });
                case 'E':
                    return new Glyph(79f, new[]
                    {
                        0f, 0f, 80f, -1f, 79f, 25f, 29f, 24f, 29f, 39f, 68f, 38f, 68f, 61f, 29f, 60f, 29f, 76f, 77f, 75f,
                        78f, 101f, 0f, 100f
                    });
                case 'D':
                    return new Glyph(90f, new[]
                    {
                        0f, 0f, 58f, 0f, 90f, 28f, 90f, 72f, 58f, 100f, 0f, 100f
                    }, new[]
                    {
                        29f, 26f, 47f, 26f, 60f, 38f, 60f, 62f, 47f, 74f, 29f, 74f
                    });
                case 'Q':
                    return new Glyph(104f, new[]
                    {
                        31f, -1f, 73f, -1f, 104f, 28f, 104f, 73f, 73f, 102f, 31f, 102f, 0f, 73f, 0f, 28f
                    }, new[]
                    {
                        39f, 23f, 65f, 23f, 79f, 37f, 79f, 65f, 65f, 78f, 39f, 78f, 25f, 65f, 25f, 37f
                    });
                case 'U':
                    return new Glyph(89f, new[]
                    {
                        27f, -1f, 62f, -1f, 89f, 27f, 90f, 100f, 60f, 100f, 60f, 35f, 52f, 26f, 37f, 26f, 29f, 35f, 29f, 100f,
                        -1f, 100f, 0f, 27f
                    });
                case 'A':
                    return new Glyph(102f, new[]
                    {
                        -2f, 0f, 30f, 0f, 35f, 17f, 67f, 17f, 72f, 0f, 104f, 0f, 69f, 100f, 33f, 100f
                    }, new[]
                    {
                        38f, 36f, 64f, 36f, 51f, 76f
                    });
                case 'T':
                    return new Glyph(90f, new[]
                    {
                        29f, 0f, 61f, 0f, 60f, 73f, 91f, 72f, 90f, 101f, 0f, 100f, -1f, 72f, 30f, 73f
                    });
                default:    // C
                    return new Glyph(86f, new[]
                    {
                        29f, -1f, 64f, -1f, 87f, 18f, 86f, 39f, 58f, 39f, 56f, 29f, 49f, 26f, 38f, 26f, 29f, 35f, 29f, 65f,
                        38f, 74f, 49f, 74f, 56f, 71f, 58f, 61f, 86f, 61f, 87f, 82f, 64f, 101f, 29f, 101f, 0f, 73f, 0f, 27f
                    });
            }
        }

        // The leg the Q stands on, instead of a tail: it steps out in front of the U
        private static readonly float[] Leg = { 60f, 20f, 82f, 30f, 98f, 9f, 116f, 3f, 121f, -11f, 72f, -12f };

        // Its toes: x and y in letter units, and how big in the picture's
        private static readonly float[] Toes = { 90f, -8.5f, 7f, 99f, -9f, 8f, 109f, -9f, 9f, 121f, -7f, 11.5f };

        // How each letter sits: up or down by art units, and its lean in degrees. A row of beasts, not of type
        private static readonly float[] Lift = { 0f, 3f, -2f, 2f, -3f, 1f, 3f, -2f, 2f, 5f, -1f, 0f };
        private static readonly float[] Lean = { -3f, 1.4f, -1.2f, 1.6f, -1.4f, 2.4f, 0f, 1.4f, -1.2f, 1.8f, -2.2f, 2.4f };
        private const float Gap = 12f;

        // Letters that lean away from each other stand closer, or the word falls apart there
        private static float Kern(char left, char right)
        {
            if (left == 'A' && right == 'T') return -24f;
            if (left == 'U' && right == 'A') return -9f;
            return 0f;
        }

        /// <summary>From where a letter of the word begins to where the next one does, or to the word's end.</summary>
        private static float Step(int index)
        {
            float wide = Cut(Word[index]).Wide;
            return index + 1 < Word.Length ? wide + Gap + Kern(Word[index], Word[index + 1]) : wide;
        }

        private static float WordWide()
        {
            float wide = 0f;
            for (int i = 0; i < Word.Length; i++) wide += Step(i);
            return wide;
        }

        /// <summary>
        /// A closed line with its corners cut round and points about every step along it. In and out are x and y
        /// by turns.
        /// </summary>
        private static List<P> Smooth(List<P> corners, float radius, float step)
        {
            var round = new List<P>(corners.Count * 5);
            int n = corners.Count;
            for (int i = 0; i < n; i++)
            {
                P at = corners[i];
                P from = P.Toward(at, corners[(i + n - 1) % n], radius);
                P to = P.Toward(at, corners[(i + 1) % n], radius);
                for (int k = 0; k <= 4; k++)
                {
                    float t = k * 0.25f;
                    round.Add(P.Mix(P.Mix(from, at, t), P.Mix(at, to, t), t));
                }
            }
            return Along(round, step);
        }

        /// <summary>A closed line walked in equal steps.</summary>
        private static List<P> Along(List<P> line, float step)
        {
            float length = 0f;
            int n = line.Count;
            for (int i = 0; i < n; i++) length += P.Length(line[(i + 1) % n] - line[i]);
            int count = System.Math.Max(3, (int)(length / step + 0.5f));
            float each = length / count;

            var walked = new List<P>(count);
            float left = 0f;
            for (int i = 0; i < n && walked.Count < count; i++)
            {
                P a = line[i], b = line[(i + 1) % n];
                float side = P.Length(b - a);
                while (left < side && walked.Count < count)
                {
                    walked.Add(P.Mix(a, b, left / side));
                    left += each;
                }
                left -= side;
            }
            return walked;
        }
    }
}
