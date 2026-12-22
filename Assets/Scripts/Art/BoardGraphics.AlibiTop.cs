using System;

namespace Shredsquatch.Art
{
    // ALIBI's top: near-black, both ends almost plain, and the middle crowded with street art. A big lime
    // eye looks out from under the front foot, a blue splash comes in from the left, the name slants down
    // over the right edge, and chalk skulls and rings fill the gaps.
    //
    // It is drawn on a grid 900 across and 4500 down, from the nose, whose sides follow the board's edge.
    public static partial class BoardGraphics
    {
        private const float AlibiGrid = 1f / 900f;

        private static void AlibiTop(Canvas c)
        {
            c.Fade((0f, 0x2A2A3C), (0.8f, 0x2B293B), (1.9f, 0x2C2639), (2.6f, 0x31263A), (3.3f, 0x241E2D), (3.9f, 0x1C1924), (5f, 0x1E1C28));
            // The ground is not one black: it is cloudy, as if painted over something else
            c.Wash(0x524668, (x, y) => 0.75f * MathF.Max(0f, Clouds(x * 2.2f, y * 1.1f, 21, 3) - 0.5f));
            c.Wash(0x0E0B14, (x, y) => 0.75f * MathF.Max(0f, 0.5f - Clouds(x * 2.2f, y * 1.1f, 21, 3)));

            c.FollowEdge = true;
            c.Frame(0f, 0f, AlibiGrid);
            var rnd = new ArtRandom(7);

            AlibiScuffs(c);
            AlibiHatching(c, ref rnd);
            AlibiSplash(c, ref rnd);
            AlibiSkulls(c);
            AlibiRings(c);
            AlibiEye(c, ref rnd);
            AlibiBolts(c);
            AlibiSmallEyes(c);
            AlibiName(c);

            c.FollowEdge = false;
            c.Frame();
        }

        private static void AlibiScuffs(Canvas c)
        {
            // Long pale scratches near both ends, as on a board that has been ridden
            c.Curve(3f, 300, 470, 400, 520, 520, 560, 700, 570);
            c.Curve(2f, 90, 590, 380, 572, 640, 580, 880, 610);
            c.Curve(2f, 335, 930, 328, 1010, 308, 1088);
            c.Curve(2f, 352, 1000, 410, 928);
            c.Curve(3f, 40, 4260, 230, 4190, 350, 4080, 390, 3960);
            c.Curve(2f, 60, 3985, 330, 3920, 520, 3830, 640, 3790);
            c.Curve(2f, 250, 4120, 520, 4190, 860, 4230);
            c.Ink(0x8A83A0, 0.32f);
            c.Brush(8f, 14f, 2f, 460, 300, 560, 420, 700, 500, 850, 540);
            c.Ink(0x6B5A70, 0.3f);
        }

        // ---- the hatched shade behind it all ---------------------------------------------------------

        private static void AlibiHatching(Canvas c, ref ArtRandom rnd)
        {
            // Olive bars under the eye, rust below them, gone by the middle of the board
            for (int i = 0; i < 24; i++)
            {
                float x = -560f + i * 44f, more = rnd.Range(0f, 160f);
                c.Line(22f, x, 1600, x + 640 + more, 2260 + more);
            }
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0x7F7E48, 0x74432F, Ramp(2.1f, 2.38f, y + x * 0.15f));
                return 0.6f * (1f - Ramp(0.1f, 0.5f, x + 0.35f * MathF.Max(0f, y - 2.1f))) * Ramp(1.84f, 2.02f, y + 0.55f * x)
                    * (1f - Ramp(2.3f, 2.5f, y)) * (0.75f + 0.4f * Noise(x * 4f, y * 4f, 25));
            });

            // Rust bars over the right side of the tail half, drifting left and fading as they go down
            for (int i = 0; i < 25; i++)
            {
                float y = 3180f + i * 34f, mid = 850f - i * 9.5f, half = 165f + rnd.Range(-20f, 24f) - i * 2.6f;
                c.Line(16f, mid - half, y - half * 0.62f, mid + half, y + half * 0.62f);
            }
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0x5C5254, 0x97694B, Ramp(3.6f, 4f, y));
                float left = 0.7f - (y - 3.5f) * 0.14f;
                return 0.62f * Ramp(left - 0.1f, left + 0.08f, x) * Ramp(3.45f, 3.85f, y) * (1f - Ramp(4.1f, 4.42f, y));
            });
        }

        // ---- the blue splash and the other loose paint -----------------------------------------------

        private static void AlibiSplash(Canvas c, ref ArtRandom rnd)
        {
            // A dry smear round the splash first, then the wet paint
            c.Rough = 16f;
            c.RoughEvery = 34f;
            c.Brush(20f, 60f, 10f, 160, 2500, 230, 2540, 290, 2520);
            c.Brush(14f, 34f, 8f, 130, 2590, 190, 2560, 230, 2600);
            c.Brush(8f, 26f, 6f, 320, 2420, 345, 2455, 335, 2495);
            c.Ellipse(450, 2432, 26, 26);
            c.Cutting = true;
            c.Ellipse(442, 2424, 12, 12);
            c.Cutting = false;
            c.Ink(0x33548F, 0.6f);

            c.Rough = 7f;
            c.RoughEvery = 26f;
            c.Blob(-60, 2300, 0, 2312, 70, 2300, 130, 2290, 172, 2268, 200, 2238, 242, 2220, 300, 2228, 370, 2250, 440, 2276, 530, 2304,
                480, 2330, 410, 2342, 330, 2350, 262, 2360, 218, 2374, 236, 2392, 180, 2400, 150, 2416, 176, 2446, 230, 2466, 330, 2476,
                270, 2492, 196, 2500, 128, 2520, 104, 2550, 122, 2590, 108, 2630, 136, 2700, 98, 2676, 66, 2712, 40, 2672, 0, 2700, -60, 2680);
            for (int i = 0; i < 16; i++)
            {
                // Bristle marks where the brush came off the board
                float x = -10f + i * 9f, y = 2640f + rnd.Range(-10f, 20f);
                c.Brush(12f, 7f, 1f, x, y, x + 4, y + 50, x + rnd.Range(-4f, 14f), y + rnd.Range(70f, 150f));
            }
            for (int i = 0; i < 12; i++)
            {
                // Drops flung off it
                float a = rnd.Range(-0.6f, 1.5f), far = rnd.Range(1f, 1.9f), r = rnd.Range(2f, 8f);
                c.Ellipse(150 + MathF.Cos(a) * 190 * far, 2470 + MathF.Sin(a) * 150 * far, r * 1.4f, r, rnd.Range(0f, 90f));
            }
            // Dry places the brush skipped
            c.Cutting = true;
            for (int i = 0; i < 7; i++)
            {
                float x = -20f + rnd.Range(0f, 90f), y = 2590f + i * 17f;
                c.Brush(1f, 5f, 1f, x, y, x + 40, y + 4, x + 90, y - 3);
            }
            c.Cutting = false;
            c.Rough = 0f;
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0x1A62BE, 0x2684EC, Clouds(x * 6f, y * 6f, 31, 2) * 1.3f - 0.15f);
                return 1f;
            });

            // The hatching goes on through it, in the black of the ground
            for (int i = 0; i < 7; i++)
            {
                float x = 205f + i * 40f;
                c.Brush(4f, 10f, 3f, x, 2215, x + 62, 2280, x + 128, 2345);
            }
            for (int i = 0; i < 5; i++)
            {
                float y = 2302f + i * 40f, length = 150f - i * 22f;
                c.Brush(3f, 9f, 2f, -10, y, length * 0.5f, y + length * 0.42f, length, y + length * 0.85f);
            }
            c.Ink(0x1C2038, 0.88f);

            // Yellow dabbed on where the blue ends
            c.Rough = 9f;
            c.RoughEvery = 22f;
            c.Brush(8f, 30f, 6f, 40, 2760, 80, 2726, 158, 2704);
            c.Brush(6f, 26f, 10f, 0, 2768, 80, 2772, 170, 2784);
            c.Brush(6f, 22f, 4f, 30, 2806, 90, 2812, 146, 2794);
            c.Brush(2f, 16f, 2f, 20, 2740, 60, 2700, 90, 2716);
            c.Rough = 3f;
            c.Ellipse(46, 2866, 35, 27);
            c.Ellipse(168, 2822, 9, 8);
            c.Rough = 9f;
            c.Ink(0xD9CC48, 0.95f);
            c.Brush(4f, 12f, 2f, 30, 2782, 90, 2788, 150, 2772);
            c.Brush(2f, 10f, 2f, 70, 2742, 110, 2736, 150, 2722);
            c.Ink(0x7D6A2A, 0.8f);
            c.Brush(4f, 26f, 8f, 124, 2592, 118, 2626, 134, 2652);
            c.Ink(0x5CC6B4, 0.85f);
            c.Rough = 0f;

            // Loose blue strokes: left by the rings, and down the right side past the name
            c.Brush(10f, 26f, 6f, 100, 2836, 150, 2896, 206, 2946);
            c.Brush(3f, 7f, 3f, 196, 2800, 232, 2862, 272, 2904);
            c.Ink(0x2467B4, 0.8f);
            c.Rough = 4f;
            c.RoughEvery = 60f;
            c.Brush(20f, 30f, 34f, 796, 2872, 836, 3040, 852, 3264);
            c.Brush(14f, 24f, 8f, 852, 2880, 880, 3010, 912, 3190);
            c.Brush(6f, 18f, 4f, 892, 2790, 900, 2900, 915, 3010);
            c.Cutting = true;
            for (int i = 0; i < 9; i++)
            {
                float x = 790f + i * 12f + rnd.Range(-5f, 5f);
                c.Brush(1f, 4f, 1f, x, 2880 + i * 9f, x + 26, 3030 + rnd.Range(-20f, 20f), x + 50, 3170 + rnd.Range(-50f, 50f));
            }
            c.Cutting = false;
            c.Rough = 0f;
            c.Ink(0x2563AE, 0.75f);
            c.Brush(10f, 40f, 16f, 752, 2960, 772, 3030, 752, 3130);
            c.Ink(0x2A6FB0, 0.6f);

            c.Rough = 6f;
            c.RoughEvery = 24f;
            c.Blob(706, 3132, 740, 3112, 776, 3130, 784, 3172, 762, 3196, 726, 3200, 728, 3232, 694, 3256, 660, 3254, 634, 3276, 640, 3246, 676, 3226, 706, 3210, 716, 3176);
            c.Ellipse(852, 3264, 24, 28);
            c.Ink(0x1F7CF0);
            c.Rough = 0f;
        }

        // ---- chalk ------------------------------------------------------------------------------------

        // A line gone over again by a hand that is not quite steady
        private static void Chalk(Canvas c, float width, params float[] at)
        {
            c.Brush(width * 0.9f, width * 1.25f, width * 0.75f, at);
            c.Rough = width * 0.9f;
            c.RoughEvery = 40f;
            c.Curve(width * 0.6f, at);
            c.Rough = 0f;
        }

        // Round and round without lifting the chalk, never twice on the same line
        private static void Scribble(Canvas c, float width, float x, float y, float rx, float ry, float turns, int seed)
        {
            const int Steps = 10;
            var at = new float[(int)(turns * Steps) * 2 + 2];
            for (int i = 0; i * 2 < at.Length; i++)
            {
                float a = seed + i * 2f * MathF.PI / Steps, r = 1.08f - 0.62f * Noise(i * 0.33f, seed, 27) * i * 2f / at.Length - 0.2f * Speck(i, seed, 28);
                at[i * 2] = x + MathF.Cos(a) * rx * r;
                at[i * 2 + 1] = y + MathF.Sin(a) * ry * r;
            }
            c.Brush(width * 0.6f, width, width * 0.4f, at);
        }

        // Chalk does not cover: it catches on some places and skips others
        private static void InkChalk(Canvas c, uint rgb, float strength)
        {
            ArtColor chalk = Hex(rgb);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = chalk;
                return strength * (0.62f + 0.55f * Noise(x * 34f, y * 34f, 29));
            });
        }

        private static void AlibiSkulls(Canvas c)
        {
            // The first looks out over the eye, half off the edge. A thin blue haze lies in its hollows.
            c.Blob(690, 1230, 742, 1180, 795, 1240, 760, 1320, 700, 1290);
            c.Blob(600, 1160, 645, 1140, 655, 1190, 615, 1222);
            c.Blob(570, 1240, 625, 1245, 636, 1300, 590, 1300);
            c.Blob(535, 1345, 620, 1370, 640, 1405, 560, 1400);
            c.Ink(0x3C5B78, 0.45f);
            Chalk(c, 6f, 620, 1100, 626, 1058, 648, 1020, 685, 996, 740, 990, 800, 1002, 850, 1030, 910, 1070);
            Chalk(c, 7f, 652, 1112, 610, 1104, 582, 1130, 576, 1168, 562, 1198, 570, 1226);
            Scribble(c, 6f, 625, 1180, 28, 38, 3.2f, 2);
            Chalk(c, 10f, 574, 1232, 586, 1262, 602, 1274, 606, 1250, 624, 1258, 634, 1288, 626, 1306);
            Chalk(c, 7f, 572, 1234, 566, 1272, 546, 1318, 530, 1356, 514, 1386, 522, 1406, 552, 1430, 578, 1452);
            Chalk(c, 8f, 532, 1352, 566, 1384, 604, 1398, 632, 1402);
            Chalk(c, 6f, 548, 1336, 590, 1362, 616, 1386, 640, 1372);
            Scribble(c, 5f, 586, 1372, 38, 22, 2.4f, 5);
            Chalk(c, 5f, 556, 1366, 574, 1390, 588, 1366, 604, 1396, 616, 1370, 626, 1400);
            Scribble(c, 7f, 740, 1252, 52, 68, 3.6f, 4);
            Scribble(c, 5f, 744, 1258, 24, 34, 2.3f, 6);
            Chalk(c, 12f, 692, 1262, 696, 1222, 722, 1192, 752, 1194);
            Chalk(c, 9f, 714, 1296, 740, 1320, 772, 1300);
            Chalk(c, 6f, 690, 1152, 720, 1138, 750, 1142, 778, 1166);
            Chalk(c, 7f, 634, 1354, 664, 1318, 700, 1320, 712, 1350, 736, 1388);
            Chalk(c, 8f, 684, 1346, 662, 1350, 648, 1392, 690, 1398, 712, 1378, 688, 1346);
            Chalk(c, 7f, 640, 1408, 700, 1398, 742, 1396, 780, 1400, 802, 1370, 814, 1354);
            Chalk(c, 7f, 836, 1194, 838, 1236, 820, 1282, 798, 1306, 804, 1330, 832, 1352, 872, 1346, 906, 1306);
            Chalk(c, 5f, 692, 1402, 650, 1444, 610, 1490);
            Chalk(c, 5f, 748, 1406, 722, 1452);
            Chalk(c, 7f, 584, 1442, 600, 1436, 614, 1442);
            InkChalk(c, 0xB4C0DE, 0.96f);

            // The second is fainter and pink, over the name, with blue running out of its teeth
            Chalk(c, 5f, 700, 2098, 652, 2104, 626, 2130, 622, 2162, 608, 2186, 584, 2206, 592, 2242, 584, 2280, 602, 2304, 622, 2322, 620, 2346, 646, 2360);
            Chalk(c, 5f, 590, 2232, 622, 2226, 642, 2250, 628, 2278);
            Chalk(c, 6f, 640, 2302, 656, 2284, 680, 2300, 692, 2320);
            Chalk(c, 5f, 622, 2346, 640, 2336, 652, 2360, 668, 2340, 682, 2364, 700, 2342, 716, 2364, 734, 2342, 752, 2360, 772, 2338);
            Chalk(c, 5f, 912, 2246, 880, 2252, 870, 2290, 850, 2312, 800, 2316, 774, 2338);
            InkChalk(c, 0xC4AEC8, 0.81f);
            Chalk(c, 12f, 742, 2286, 704, 2272, 698, 2246, 722, 2222, 766, 2212);
            Chalk(c, 6f, 742, 2288, 784, 2276, 816, 2248, 800, 2222, 764, 2210);
            InkChalk(c, 0xCFBCD4, 0.95f);

            c.Rough = 5f;
            c.RoughEvery = 20f;
            c.Brush(16f, 24f, 14f, 724, 2362, 728, 2450, 724, 2590);
            c.Brush(8f, 14f, 4f, 748, 2360, 750, 2410, 742, 2470);
            c.Brush(10f, 12f, 3f, 772, 2352, 776, 2380, 768, 2406);
            c.Brush(4f, 14f, 4f, 662, 2392, 664, 2430, 676, 2466);
            c.Ink(0x3C6DB4, 0.8f);
            c.Rough = 0f;
            Chalk(c, 6f, 790, 2350, 806, 2400, 780, 2430, 796, 2478);
            c.Arc(7f, 796, 2508, 33, 30);
            InkChalk(c, 0x9A5A66, 0.67f);

            // The third sits under the rings and looks the other way
            c.Blob(80, 3200, 160, 3150, 300, 3150, 345, 3220, 350, 3360, 250, 3400, 160, 3340, 90, 3280);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = new ArtColor(0.15f, 0.2f, 0.42f);
                return 0.75f * Ramp(0.3f, 0.7f, Noise(x * 7f, y * 7f, 26));
            });
            Chalk(c, 8f, 132, 3134, 84, 3168, 64, 3220, 76, 3270, 112, 3304, 150, 3312, 166, 3334, 204, 3348);
            Chalk(c, 6f, 306, 3128, 326, 3172, 340, 3206, 356, 3250);
            Scribble(c, 7f, 210, 3264, 46, 36, 3.4f, 7);
            Chalk(c, 11f, 168, 3264, 184, 3236, 218, 3228, 246, 3246);
            Scribble(c, 6f, 318, 3252, 28, 32, 3f, 9);
            Chalk(c, 6f, 150, 3222, 144, 3250, 156, 3274);
            Chalk(c, 9f, 284, 3314, 296, 3292, 316, 3300, 330, 3288);
            Chalk(c, 8f, 162, 3330, 200, 3346, 226, 3328, 250, 3344, 274, 3330, 300, 3344, 326, 3328, 350, 3338);
            Chalk(c, 6f, 208, 3352, 226, 3366, 248, 3350, 262, 3372, 284, 3352, 304, 3372, 324, 3352, 344, 3366);
            Chalk(c, 7f, 172, 3352, 200, 3386, 258, 3406, 320, 3402, 350, 3376, 354, 3330);
            InkChalk(c, 0x7E9CE0, 0.99f);
        }

        private static void AlibiRings(Canvas c)
        {
            // Three rings; the outer one runs on in an S to a small one
            c.Arc(6f, 212, 3044, 48, 40);
            c.Arc(7f, 212, 3044, 96, 74);
            c.Curve(7f, 310, 3120, 262, 3146, 200, 3154, 130, 3134, 80, 3088, 64, 3036, 84, 2982, 138, 2946, 210, 2936, 286, 2944, 336, 2976, 356, 3024,
                364, 3068, 392, 3112, 436, 3140, 424, 3166, 384, 3160, 344, 3136, 310, 3120);
            c.Arc(7f, 450, 3084, 47, 38);
            InkChalk(c, 0xBDB4C6, 1.01f);

            // A ghost of a skull between the rings and the name
            Chalk(c, 4f, 300, 2872, 350, 2838, 430, 2834, 500, 2856, 540, 2900);
            Chalk(c, 4f, 440, 2850, 420, 2900, 432, 2950, 412, 3000);
            Chalk(c, 4f, 330, 2880, 380, 2866, 420, 2890);
            c.Arc(6f, 500, 2958, 30, 22);
            InkChalk(c, 0x8F6F78, 0.56f);
            Chalk(c, 5f, 540, 3266, 534, 3224, 566, 3194, 620, 3190, 656, 3212, 654, 3250, 610, 3274, 552, 3264, 520, 3282, 498, 3290);
            Chalk(c, 4f, 536, 3254, 520, 3268, 556, 3276);
            c.Arc(6f, 636, 3218, 25, 21);
            c.Ink(0xA9A6BA, 0.75f);

            // And once more down in the tail, almost gone
            c.Arc(6f, 610, 3686, 172, 122, 60f, 292f);
            c.Arc(6f, 610, 3686, 112, 80, 40f, 300f);
            c.Arc(6f, 610, 3686, 56, 40, 20f, 320f);
            c.Curve(6f, 700, 3790, 760, 3800, 800, 3836, 856, 3842, 862, 3812, 820, 3796, 790, 3750, 740, 3690);
            c.Arc(6f, 886, 3738, 52, 44);
            InkChalk(c, 0x55659C, 0.69f);
        }

        // ---- the big eye -------------------------------------------------------------------------------

        // Lime by the nose of the face, yellow at the outer corner
        private static ArtColor EyeColor(float x) => Mix(0xBEE03E, 0xEADF3C, Ramp(0.42f, 0.78f, x));

        private static void AlibiEye(Canvas c, ref ArtRandom rnd)
        {
            // The dark of the eye, so that it stands clear of the hatching
            c.Blob(230, 1790, 380, 1620, 560, 1520, 760, 1510, 960, 1560, 980, 1740, 800, 1890, 600, 1935, 420, 1920, 290, 1900);
            c.Ink(0x241F36, 0.55f);

            // The iris: strokes from the ring inwards that stop short of the pupil, over a little haze
            const float Ix = 574f, Iy = 1664f, Rx = 197f, Ry = 180f;
            c.Ellipse(Ix, Iy, Rx, Ry);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = new ArtColor(0.52f, 0.6f, 0.3f);
                float dx = ((0.5f + (x - 0.5f) / Sidecut(y)) * 900f - Ix) / Rx, dy = (y * 900f - Iy) / Ry;
                return 0.4f * Ramp(0.5f, 1f, MathF.Sqrt(dx * dx + dy * dy)) * Ramp(-0.75f, -0.1f, dy);
            });
            for (int layer = 0; layer < 2; layer++)
            {
                int count = layer == 0 ? 80 : 62;
                for (int i = 0; i < count; i++)
                {
                    float a = (i + rnd.Range(-0.4f, 0.4f)) * 2f * MathF.PI / count, cos = MathF.Cos(a), sin = MathF.Sin(a);
                    if (sin < -0.62f && cos < 0.55f) continue;
                    float deep = rnd.Range(0.4f, 0.82f), bend = rnd.Range(-0.07f, 0.07f), mid = 0.5f + deep * 0.5f;
                    c.Brush(6f, 4f, 1f, Ix + cos * Rx, Iy + sin * Ry, Ix + (cos - sin * bend) * Rx * mid, Iy + (sin + cos * bend) * Ry * mid,
                        Ix + cos * Rx * deep, Iy + sin * Ry * deep);
                }
                c.Ink(layer == 0 ? 0x7F8C46u : 0xBBD255u, 0.85f);
            }
            c.Rough = 4f;
            c.RoughEvery = 70f;
            c.Arc(9f, Ix, Iy, Rx, Ry, -38f, 200f);
            c.Arc(4f, Ix + 5, Iy - 4, Rx - 9, Ry - 7, -30f, 190f);
            c.Arc(3f, Ix - 2, Iy + 3, Rx + 7, Ry + 4, 10f, 150f);
            c.Rough = 0f;
            c.Ink(0xC4DC4C, 0.95f);

            // The pupil: a dark hole and a bright hook of light round its lower right
            c.Ellipse(556, 1666, 60, 62);
            c.Ink(0x17131F, 0.8f);
            c.Rough = 3f;
            c.RoughEvery = 26f;
            c.Blob(562, 1626, 590, 1614, 614, 1632, 630, 1668, 624, 1708, 600, 1738, 566, 1746, 536, 1732, 514, 1698, 506, 1666, 524, 1682, 540, 1700, 558, 1700, 578, 1686, 590, 1672, 578, 1660, 566, 1646);
            c.Rough = 0f;
            c.Ink(0xCDEA46);
            c.Brush(2f, 6f, 2f, 526, 1658, 540, 1636, 562, 1622);
            c.Ink(0x9FAF55, 0.9f);
            c.Brush(1f, 7f, 1f, 596, 1640, 612, 1674, 602, 1716);
            c.Ink(0xF0FA9C, 0.7f);

            // Lashes: long thin strokes back over the temple, short ones over the lid
            for (int i = 0; i < 30; i++)
            {
                float t = (i + rnd.Range(0f, 0.8f)) / 30f, x = 170f + 270f * t, y = 1772f - 218f * t, reach = rnd.Range(70f, 170f);
                c.Brush(9f, 5f, 1f, x + 36, y - 16, x - reach * 0.4f, y + rnd.Range(-6f, 12f), x - reach, y + rnd.Range(-30f, 24f));
            }
            c.Ink(0x98A84E, 0.6f);
            c.Brush(8f, 7f, 3f, 420, 1562, 480, 1506, 568, 1450);
            c.Brush(8f, 6f, 2f, 380, 1590, 440, 1524, 492, 1488);
            c.Brush(4f, 5f, 1f, 640, 1490, 560, 1480, 440, 1484);
            c.Ink(0xB9B548, 0.85f);
            for (int i = 0; i < 26; i++)
            {
                // The shadow of the lid on the eye, scratched in under it
                float t = i / 25f, x = 440f + 440f * t, y = 1566f - 46f * MathF.Sin(t * 2.6f) + 44f * t * t;
                c.Brush(4f, 5f, 1f, x, y, x + 30, y + 14, x + 44 + rnd.Range(0f, 40f), y + rnd.Range(18f, 50f));
            }
            c.Brush(2f, 5f, 2f, 470, 1592, 560, 1558, 660, 1546, 748, 1562);
            c.Brush(1f, 4f, 1f, 500, 1604, 590, 1580, 700, 1588);
            c.Ink(0x9C8F42, 0.62f);

            // The upper lid: stroke over stroke in three shades, thick in the middle, split at the outer end
            for (int layer = 0; layer < 4; layer++)
            {
                for (int i = 0; i < 9; i++)
                {
                    float spread = layer == 0 ? 1.25f : 1f, w = layer == 3 ? rnd.Range(2f, 5f) : rnd.Range(6f, 12f), late = rnd.Range(0f, 110f);
                    float k = rnd.Range(-1f, 1f) * spread, k1 = rnd.Range(-1f, 1f) * spread, k2 = rnd.Range(-1f, 1f) * spread, k3 = rnd.Range(-1f, 1f);
                    if ((i & 1) == 0)
                    {
                        c.Brush(3f, w * 1.2f, 2f, 152 + late, 1800 + k * 14 - late * 0.66f, 244 + late * 0.4f, 1728 + k * 22 - late * 0.3f, 336, 1650 + k1 * 23, 404, 1590 + k1 * 20,
                            474, 1537 + k1 * 18, 560, 1504 + k2 * 17, 650, 1495 + k2 * 17, 745, 1506 + k2 * 18, 830, 1530 + k3 * 22, 915 - late * 0.5f, 1556 + k3 * 32);
                    }
                    else
                    {
                        c.Brush(2f, w, 2f, 210 + late * 1.4f, 1826 - late * 1.1f + k * 12, 300 + late * 0.3f, 1742 + k * 18, 392, 1630 + k1 * 24, 480, 1544 + k1 * 18,
                            570, 1505 + k2 * 16, 680, 1488 + k2 * 16, 790, 1476 + k3 * 22, 915 - late * 0.4f, 1452 + k3 * 34);
                    }
                }
                int shade = layer;
                c.Ink((float x, float y, ref ArtColor color) =>
                {
                    color = EyeColor(x);
                    if (shade == 0) color = color.Scaled(0.5f);
                    else if (shade == 1) color = color.Scaled(0.8f);
                    else if (shade == 3) color = Mix(color, new ArtColor(0.97f, 1f, 0.6f), 0.5f);
                    return shade == 0 ? 0.75f : 0.95f;
                });
            }

            // The lower lid: a hook in the corner, then two bands that part and meet under the eye and rise at the far end
            for (int layer = 0; layer < 3; layer++)
            {
                for (int i = 0; i < 8; i++)
                {
                    float side = layer == 0 ? rnd.Range(-1f, 1f) : (i % 3) - 1f, n = rnd.Range(-8f, 8f), n1 = rnd.Range(-7f, 7f), w = layer == 2 ? 3.5f : rnd.Range(5f, 9f);
                    c.Brush(5f, w, 3f, 150, 1910 + i * 3, 143 + n * 0.5f, 1944, 168, 1970 + n, 226, 1974 + side * 5 + n, 300, 1954 + side * 13 + n1, 372, 1938 + side * 18 + n1,
                        470, 1938 + side * 22 + n, 560, 1950 + side * 22 + n1, 650, 1952 + side * 25 + n1, 740, 1920 + side * 20 + n, 826, 1864 + side * 17 + n1, 915, 1778 + side * 22 + n);
                }
                if (layer == 1) c.Brush(10f, 24f, 6f, 158, 1954, 206, 1976, 290, 1964);
                int shade = layer;
                c.Ink((float x, float y, ref ArtColor color) =>
                {
                    ArtColor lime = Mix(0xC2DE46, 0xD8D84C, Ramp(0.7f, 0.95f, x));
                    color = Mix(lime, Hex(0x4F9488), 0.85f * Ramp(0.5f, 0.62f, x) * (1f - Ramp(0.74f, 0.84f, x)));
                    if (shade == 0) color = color.Scaled(0.55f);
                    if (shade == 2) color = Mix(color, new ArtColor(0.95f, 1f, 0.7f), 0.35f);
                    return 0.85f;
                });
            }
            c.Brush(2f, 5f, 1f, 448, 1848, 478, 1868, 516, 1880);
            c.Ink(0xB9BE5A, 0.8f);
            c.Rough = 10f;
            c.RoughEvery = 40f;
            c.Brush(10f, 40f, 6f, 566, 1994, 620, 2010, 690, 1990);
            c.Rough = 0f;
            c.Ink(0x2C47A0, 0.5f);

            // Whiskers under the outer corner
            c.Brush(2f, 6f, 5f, 655, 2098, 780, 2050, 912, 1972);
            c.Brush(2f, 10f, 4f, 700, 2106, 800, 2092, 912, 2056);
            c.Brush(3f, 7f, 4f, 834, 2036, 870, 2034, 912, 2026);
            c.Ink(0xD0C24C, 0.9f);
            c.Brush(1f, 5f, 2f, 470, 2122, 590, 2094, 730, 2052);
            c.Ink(0x96788C, 0.7f);
        }

        // The threads the bindings are screwed into: two rows of dots under either foot
        private static void AlibiBolts(Canvas c)
        {
            for (int i = 0; i < 5; i++)
            {
                c.Ellipse(374, 1774 + i * 62, 15, 14);
                c.Ellipse(517, 1774 + i * 62, 15, 14);
                c.Ellipse(374, 3164 + i * 52, 14, 11);
                c.Ellipse(516, 3164 + i * 52, 14, 11);
            }
            c.Ink(0x8C8C9A, 0.8f);
        }

        // ---- the small eyes ------------------------------------------------------------------------------

        private static void AlibiSmallEyes(Canvas c)
        {
            // Two loose eyeballs
            c.Poly(66, 1834, 110, 1820, 110, 1856);
            c.Ellipse(147, 1846, 50, 45);
            c.Ink(0xE8F4FA);
            c.Ellipse(158, 1862, 38, 28);
            c.Ink(0xC9DDEC, 0.55f);
            c.Ellipse(140, 1838, 42, 34);
            c.Ink(0xEEF8FC, 0.8f);
            c.Ellipse(119, 1838, 25, 24);
            c.Ink(0x2A5CB4);
            c.Ellipse(116, 1836, 12, 12);
            c.Ink(0x16295E);

            c.Ellipse(382, 2150, 64, 53);
            c.Ink(0xF8F4DE);
            c.Brush(1f, 9f, 1f, 340, 2178, 384, 2198, 432, 2168);
            c.Ink(0xD8CDB4, 0.7f);
            c.Ellipse(352, 2124, 31, 22, -10f);
            c.Ink(0x9A92A4);
            c.Ellipse(344, 2130, 15, 11);
            c.Ink(0x5D566C);

            // One cat's eye in the hatching
            c.Outline(
                new float[] { 630, 3522, 652, 3488, 706, 3466, 756, 3430, 812, 3424, 876, 3436 },
                new float[] { 876, 3436, 856, 3476, 808, 3512, 742, 3536, 662, 3544, 640, 3540, 630, 3522 });
            c.Ink(0xF6EDD0);
            c.Ellipse(768, 3466, 64, 45, -8f);
            c.Ink(0x8F8A34);
            c.Arc(8f, 768, 3466, 54, 37);
            c.Ink(0xD8CC5C);
            c.Arc(6f, 768, 3466, 38, 26);
            c.Ink(0xC6BC50, 0.9f);
            c.Ellipse(766, 3464, 25, 18);
            c.Ink(0x18130F);
            c.Ellipse(782, 3449, 17, 12);
            c.Ink(0xF6F0DC);
            c.Brush(3f, 9f, 3f, 700, 3464, 758, 3424, 878, 3434);
            c.Ink(0x2A2226, 0.55f);
        }

        // ---- the name --------------------------------------------------------------------------------------

        private static void AlibiName(Canvas c)
        {
            AlibiLetters(c, 5f, 7f);
            c.Ink(0x120E18, 0.55f);
            AlibiLetters(c, 0f, 0f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                // Screen print, a little worn
                float worn = Clouds(x * 26f, y * 26f, 51, 3);
                color = Mix(0xF1EAD9, 0xDCD2C0, Ramp(0.5f, 0.85f, worn));
                return 1f;
            });
        }

        // Fat lowercase letters that almost touch, on a line that falls to the right and leaves the board
        private static void AlibiLetters(Canvas c, float dx, float dy)
        {
            c.Frame(dx * AlibiGrid, dy * AlibiGrid, AlibiGrid);
            c.Outline(
                new float[] { 326, 2542, 350, 2516, 396, 2502, 446, 2510, 492, 2536, 516, 2574, 512, 2606 },
                new float[] { 512, 2606, 424, 2714 },
                new float[] { 424, 2714, 358, 2692 },
                new float[] { 358, 2692, 366, 2682 },
                new float[] { 366, 2682, 322, 2682, 280, 2668, 256, 2636, 256, 2604, 282, 2578, 326, 2568, 380, 2578, 424, 2594 },
                new float[] { 424, 2594, 448, 2592, 450, 2574, 430, 2556, 400, 2550, 378, 2556, 368, 2566 },
                new float[] { 368, 2566, 326, 2542 });
            c.Cutting = true;
            c.Blob(320, 2626, 344, 2610, 382, 2612, 414, 2622, 400, 2646, 368, 2658, 334, 2650);
            c.Cutting = false;

            // The straight letters lean together: a step along the line, a step up the stem
            c.Slant((424 + dx) * AlibiGrid, (2715 + dy) * AlibiGrid, AlibiGrid, 0.5f * AlibiGrid, 165 * AlibiGrid, -198 * AlibiGrid);
            c.Box(3, 0, 59, 1f);
            c.Box(65, 0, 121, 0.72f);
            c.Box(127, 0, 184, 1.06f);
            c.Box(318, 0, 374, 0.72f);

            c.Frame(dx * AlibiGrid, dy * AlibiGrid, AlibiGrid);
            c.Ellipse(669, 2570, 37, 31);
            c.Ellipse(922, 2702, 36, 31);
            c.Ellipse(712, 2762, 122, 96, 14f);
            c.Cutting = true;
            c.Ellipse(711, 2759, 58, 49, 4f);
            c.Cutting = false;
        }
    }
}
