using System;

namespace Shredsquatch.Art
{
    // ALIBI's base: mint at the nose running to lime at the tail. White scribble slants across the front
    // third, two fans of fine lines cross under it like a net, and the name fills the back half in letters
    // cut by hand out of dark blue, read from the tail towards the nose.
    //
    // On the same grid as the top: 900 across, 4500 down from the nose, sides along the board's edge.
    public static partial class BoardGraphics
    {
        private static void AlibiBase(Canvas c)
        {
            c.Fade((0f, 0xA5E3B4), (1.2f, 0xA4DFAE), (2.4f, 0xAFE4A3), (3.4f, 0xB6EB98), (5f, 0xBCEE92));
            c.Wash(0x9ED499, (x, y) => 0.3f * Ramp(0.45f, 0.75f, Clouds(x * 1.6f, y * 0.9f, 61, 2)));

            var rnd = new ArtRandom(31);
            c.FollowEdge = true;
            c.Frame(0f, 0f, AlibiGrid);
            NetLines(c);
            ScribbleBands(c, ref rnd);
            BigLetters(c, ref rnd);
            c.FollowEdge = false;
            c.Frame();
        }

        // The scribble ends and the net begins along this line, which rises to the right
        private static float NetEdge(float x) => 1500f - 0.26f * x - 0.00012f * x * x;

        private const float BandStep = 64f;

        private static void ScribbleBands(Canvas c, ref ArtRandom rnd)
        {
            const int Bands = 25, Teeth = 128;
            for (int b = 0; b < Bands; b++)
            {
                // Where it bunches up the side of the chalk has touched too
                float[] middles = { 690f - b * 13f, 860f - b * 5f, 60f + b * 12f };
                foreach (float x in middles) c.Brush(8f, 26f, 10f, x - 46, BandAt(b, x - 46), x, BandAt(b, x), x + 40, BandAt(b, x + 40));
            }
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = new ArtColor(0.92f, 1f, 0.95f);
                return 0.5f * Noise(x * 30f, y * 30f, 84) * Ramp(40f, 700f, y * 900f);
            });

            var at = new float[Teeth * 2];
            for (int b = 0; b < Bands; b++)
            {
                // Each band is one long zigzag that swells and shrinks as it goes
                float seed = b * 3.7f;
                bool loose = b > 5 && b < 12;
                for (int i = 0; i < Teeth; i++)
                {
                    float x = -20f + 940f * i / (Teeth - 1) + rnd.Range(-3f, 3f);
                    float swell = Noise(x / 90f, seed, 81), bunch = Bunches(x, b);
                    float tall = (3f + 14f * swell + 7f * bunch) * rnd.Range(0.55f, 1.2f);
                    if (loose && x < 400f) tall *= 0.4f;
                    // The teeth lean back, like writing
                    float side = (i & 1) == 0 ? 1f : -1f;
                    at[i * 2] = x - side * tall * 0.45f;
                    at[i * 2 + 1] = BandAt(b, x) + side * tall + 14f * (Noise(x / 170f, seed, 82) - 0.5f);
                }
                c.Line(3f, at);
                // More lines run along with it where the hand was quick
                if (loose)
                {
                    float y = BandAt(b, 0f);
                    c.Brush(5f, 5f, 1f, -10, y, 160, y - 40 - rnd.Range(0f, 26f), 300, y - 100, 430, y - 150 - rnd.Range(0f, 16f));
                    c.Brush(1f, 3f, 1f, 60, y - 10, 210, y - 78, 380, y - 120);
                }
            }
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = new ArtColor(0.92f, 1f, 0.95f);
                float gx = x * 900f, gy = y * 900f, band = MathF.Round((1500f - gy - 0.33f * gx) / BandStep - 0.5f);
                return Math.Min(0.95f, 0.45f + 0.3f * Noise(x * 9f, y * 9f, 83) + 0.45f * Bunches(gx, band)) * Ramp(20f, 330f, gy);
            });
        }

        // How far down band b lies at x: they rise to the right, a little steeper towards the nose
        private static float BandAt(float b, float x) => 1500f - (b + 0.5f) * BandStep - (0.31f + 0.004f * b) * x;

        // Three places in a band where the scribble bunches up, further left the nearer the nose
        private static float Bunches(float x, float b)
        {
            return Bunch(x, 690f - b * 13f) + Bunch(x, 860f - b * 5f) + Bunch(x, 60f + b * 12f);
        }

        // 1 where a band of scribble is thickest
        private static float Bunch(float x, float at)
        {
            float d = (x - at) / 46f;
            return d * d > 1f ? 0f : 1f - d * d;
        }

        private static void NetLines(Canvas c)
        {
            // A big oval sliding down the board draws a bright edge along its left side, and a net where its
            // upper and lower halves cross. Two of them, one behind the other.
            c.Cutting = false;
            for (int i = 0; i < 54; i++)
            {
                float t = i / 53f, x = -30f + 365f * t * (0.72f + 0.28f * t), y = 1500f + 850f * t;
                Oval(c, x, y, 780f - 60f * t, 255f + 70f * t);
            }
            ClipNet(c);
            c.Ink(0xEDFBE4, 0.7f);

            for (int i = 0; i < 60; i++)
            {
                float t = i / 59f, x = 665f - 275f * t - 26f * MathF.Sin(t * MathF.PI), y = 1240f + 900f * t;
                Oval(c, x, y, 620f + 80f * t, 235f + 150f * t);
            }
            ClipNet(c);
            c.Ink(0xF2FCEA, 0.68f);

            // Wide shallow bowls under the net, wider apart
            for (int i = 0; i < 17; i++)
            {
                float t = i / 16f, y = 1760f + 640f * t;
                c.Curve(3f, -40, y, 60, y + 190 - 20 * t, 220, y + 350 - 90 * t, 460, y + 455 - 180 * t, 700, y + 470 - 215 * t, 940, y + 440 - 230 * t);
            }
            ClipNet(c);
            c.Ink(0xEAF9D8, 0.5f);

            // The bright edges themselves
            c.Brush(3f, 16f, 2f, -10, 1520, 60, 1740, 130, 1930, 205, 2110, 290, 2290);
            c.Brush(5f, 20f, 2f, 648, 1300, 648, 1420, 596, 1600, 520, 1800, 440, 1990, 396, 2140);
            c.Ink(0xF4FDF0, 0.4f);
        }

        private static void Oval(Canvas c, float left, float y, float rx, float ry)
        {
            c.Arc(3f, left + rx, y, rx, ry, 60f, 300f);
        }

        private static void ClipNet(Canvas c)
        {
            c.Cutting = true;
            c.Poly(-60, -10, 960, -10, 960, NetEdge(960), 640, NetEdge(640), 320, NetEdge(320), -60, NetEdge(-60));
            c.Box(-60, 2700, 960, 3300);
            c.Cutting = false;
        }

        // ---- the name --------------------------------------------------------------------------------------

        private static void BigLetters(Canvas c, ref ArtRandom rnd)
        {
            // Drawn as they lie on the board: the tops of the letters to the left, their feet on the right edge
            const float Down = 0.962f;
            c.Slant(0f, (2722f * (1f - Down) - 30f) * AlibiGrid, AlibiGrid, 0f, 0f, Down * AlibiGrid);

            float[][][] shapes =
            {
                // i and its dot
                new[] { new float[] { 205, 2722, 960, 2726 }, new float[] { 960, 2726, 960, 2892 }, new float[] { 960, 2892, 205, 2896 }, new float[] { 205, 2896, 205, 2722 } },
                new[] { new float[] { -60, 2716, 20, 2720, 82, 2742, 124, 2788, 134, 2832, 112, 2878, 62, 2912, 0, 2926, -60, 2930 }, new float[] { -60, 2930, -60, 2716 } },
                // b: its bowl, then its stem
                new[]
                {
                    new float[] { 490, 2888, 370, 2936, 258, 3006, 202, 3092, 188, 3190, 204, 3282, 246, 3342, 312, 3392 },
                    new float[] { 312, 3392, 960, 3392 }, new float[] { 960, 3392, 960, 2972 },
                    new float[] { 960, 2972, 850, 2926, 720, 2888 }, new float[] { 720, 2888, 490, 2888 }
                },
                new[] { new float[] { -60, 3384, 960, 3380 }, new float[] { 960, 3380, 960, 3546 }, new float[] { 960, 3546, -60, 3548 }, new float[] { -60, 3548, -60, 3384 } },
                // i and its dot
                new[] { new float[] { 222, 3584, 960, 3580 }, new float[] { 960, 3580, 960, 3750 }, new float[] { 960, 3750, 230, 3754 }, new float[] { 230, 3754, 222, 3584 } },
                new[] { new float[] { -60, 3566, 30, 3570, 88, 3586, 134, 3626, 152, 3672, 132, 3720, 84, 3758, 30, 3772, -60, 3776 }, new float[] { -60, 3776, -60, 3566 } },
                // l
                new[] { new float[] { -60, 3800, 960, 3804 }, new float[] { 960, 3804, 960, 3970 }, new float[] { 960, 3970, -60, 3968 }, new float[] { -60, 3968, -60, 3800 } },
                // a
                new[]
                {
                    new float[] { 960, 4000, 430, 4002, 344, 4022, 284, 4058, 246, 4120, 228, 4200, 222, 4290, 236, 4368, 276, 4420, 352, 4446, 472, 4452 },
                    new float[] { 472, 4452, 476, 4358 },
                    new float[] { 476, 4358, 420, 4342, 382, 4306, 368, 4250, 376, 4202, 402, 4176, 442, 4166, 480, 4182, 502, 4234, 520, 4300, 542, 4372, 574, 4414, 634, 4438, 724, 4452, 830, 4456, 960, 4440 },
                    new float[] { 960, 4440, 960, 4000 }
                }
            };

            c.Rough = 5f;
            c.RoughEvery = 55f;
            foreach (float[][] shape in shapes) c.Outline(shape);
            c.Cutting = true;
            c.Rough = 3f;
            Counters(c);
            c.Rough = 1.2f;
            // Where the knife slipped along the strokes the lime shows through
            for (int i = 0; i < Slips.Length; i += 4)
            {
                float x = Slips[i], y = Slips[i + 1], length = Slips[i + 2], sag = (i & 4) == 0 ? 2f : -2f;
                c.Brush(3f, Slips[i + 3], 2.5f, x, y, x + length * 0.5f, y + sag, x + length, y - 3f);
            }
            for (int i = 0; i < 34; i++)
            {
                float x = rnd.Range(20f, 860f), y = rnd.Range(2740f, 4430f), length = rnd.Range(14f, 60f);
                c.Brush(1f, 3.5f, 1f, x, y, x + length, y + rnd.Range(-4f, 4f));
            }
            c.Cutting = false;
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                // Printed blue, rubbed a little paler where the snow has had it
                float worn = Clouds(x * 5f, y * 4f, 91, 3);
                color = Mix(0x323D60, 0x44557C, worn * 1.5f - 0.35f);
                return 0.97f;
            });

            // A second, thinner cut a little outside most of the edges
            c.Rough = 6f;
            c.RoughEvery = 90f;
            foreach (float[][] shape in shapes)
            {
                foreach (float[] run in shape)
                {
                    if (run[0] < -50f && run[run.Length - 2] < -50f) continue;
                    if (run[0] > 950f && run[run.Length - 2] > 950f) continue;
                    c.Brush(1f, 4.5f, 1f, Beside(run, 7f));
                }
            }
            c.Ink(0x3A476B, 0.75f);
            c.Rough = 0f;

            c.Frame(0f, 0f, AlibiGrid);
        }

        // The holes in b and a, and the slit under a's shoulder
        private static void Counters(Canvas c)
        {
            c.Blob(364, 3240, 384, 3160, 450, 3104, 550, 3080, 660, 3084, 768, 3108, 838, 3166, 856, 3240, 838, 3316, 770, 3362, 660, 3386, 550, 3384, 452, 3358, 384, 3318);
            c.Outline(
                new float[] { 612, 4164, 690, 4164, 750, 4172, 790, 4210, 816, 4270, 818, 4326, 786, 4358, 720, 4360, 676, 4340, 650, 4290, 632, 4230, 612, 4164 });
            c.Brush(2f, 7f, 3f, 540, 4166, 566, 4186, 584, 4200);
        }

        // Slips of the knife: x, y, how long, how wide
        private static readonly float[] Slips =
        {
            470, 2802, 230, 8,    670, 2752, 78, 13,   220, 2752, 34, 5,    262, 2876, 104, 5,   462, 2890, 40, 9,    800, 2814, 90, 6,   268, 2842, 30, 6,
            530, 3026, 170, 8,    340, 3090, 40, 8,    440, 3046, 44, 7,    690, 2894, 100, 10,  355, 3352, 40, 5,
            392, 3448, 152, 9,    690, 3440, 170, 8,   620, 3446, 44, 5,    0, 3514, 140, 6,     430, 3540, 60, 9,   670, 3468, 60, 5,    340, 3410, 66, 4,
            420, 3620, 250, 5,    410, 3670, 220, 4,   752, 3634, 56, 5,    520, 3722, 22, 9,    238, 3608, 26, 8,   320, 3696, 50, 5,    760, 3688, 26, 6,
            82, 3862, 110, 7,     84, 3880, 116, 5,    406, 3866, 186, 9,   516, 3906, 106, 9,   186, 3944, 56, 6,   424, 3808, 54, 5,    520, 3928, 120, 4,
            716, 4042, 126, 8,    390, 4090, 170, 5,   620, 4090, 140, 4,   745, 4064, 70, 7,    354, 4066, 52, 6,   246, 4226, 16, 12,   770, 4152, 44, 7,
            30, 2790, 30, 7,      50, 2830, 34, 9,     20, 2862, 40, 6,     30, 3660, 40, 8,     84, 3652, 26, 9,     40, 3700, 40, 6,
            570, 4386, 40, 8,     390, 4392, 20, 6
        };

        // The same line, moved out to its left by a distance that comes and goes
        private static float[] Beside(float[] at, float away)
        {
            int n = at.Length / 2;
            var moved = new float[at.Length];
            for (int i = 0; i < n; i++)
            {
                int a = Math.Max(i - 1, 0), b = Math.Min(i + 1, n - 1);
                float dx = at[b * 2] - at[a * 2], dy = at[b * 2 + 1] - at[a * 2 + 1], over = away / MathF.Max(1f, MathF.Sqrt(dx * dx + dy * dy));
                float k = 0.35f + 0.9f * Speck(i, (int)at[0], 95);
                moved[i * 2] = at[i * 2] + dy * over * k;
                moved[i * 2 + 1] = at[i * 2 + 1] - dx * over * k;
            }
            return moved;
        }
    }
}
