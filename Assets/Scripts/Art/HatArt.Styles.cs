using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    // The seven hats, each in its own space: the brim's lowest round at y 0, the crown up +Y. The head
    // is a ball 12.5 cm in radius with its middle there.
    public static partial class HatArt
    {
        // The ear flaps' ends, where the braids hang from
        private const float FlapX = 0.138f;
        private const float FlapZ = 0f;
        private const float FlapBottom = -0.088f;

        // Where the crown ends, for the pom-pom
        private static float CrownTop(HatStyle style)
        {
            switch (style)
            {
                case HatStyle.EarFlap: return 0.205f;
                case HatStyle.Striped: return 0.192f;
                default: return 0.18f;
            }
        }

        // A fat turned-up cuff in the second colour, points of it running up into the crown
        private static void Bobble(Wool wool)
        {
            Cuff(wool, Yarn.Trim, 0.056f, 0.012f);
            Knit(wool, new[]
            {
                new Round(0.046f, 0.145f, 0.003f), new Round(0.07f, 0.15f, 0.004f), new Round(0.095f, 0.146f, 0.004f),
                new Round(0.125f, 0.13f, 0.005f), new Round(0.152f, 0.1f, 0.006f), new Round(0.172f, 0.06f, 0.004f), new Round(0.18f, 0f)
            }, new Row[] { Yarn.Main, new Row(Yarn.Trim, Yarn.Main), Yarn.Main, Yarn.Main, Yarn.Main, Yarn.Main }, 28, 0.024f);
        }

        // A pointed crown with a row of diamonds, flaps over the ears, and braids (Ties)
        private static void EarFlap(Wool wool)
        {
            Knit(wool, new[]
            {
                new Round(0f, 0.144f, 0.002f), new Round(0.026f, 0.147f, 0.002f), new Round(0.05f, 0.149f, 0.002f),
                new Round(0.074f, 0.147f, 0.002f), new Round(0.122f, 0.124f, 0.004f), new Round(0.17f, 0.068f, 0.005f), new Round(0.205f, 0f)
            }, new Row[]
            {
                Yarn.Trim, new Row(Yarn.Main, Yarn.Trim), new Row(Yarn.Trim, Yarn.Main), Yarn.Main, Yarn.Main, Yarn.Main
            }, 28, 0.024f);

            for (int side = -1; side <= 1; side += 2)
            {
                wool.B.Push().Translate(0f, 0.01f, FlapZ).RotateY(side * 90f).Translate(0f, 0f, FlapX - 0.007f).RotateX(3f);
                Flap(wool, Yarn.Main, Yarn.Fur, 0.13f, 0.098f, 0.016f, 0.02f, 0.45f, 0.024f);
                wool.B.Pop();
            }
        }

        // Close to the head, half of it cuff, one thin line of the second colour over it
        private static void CuffBeanie(Wool wool)
        {
            Cuff(wool, Yarn.Main, 0.074f, 0.015f);
            Knit(wool, new[]
            {
                new Round(0.062f, 0.143f, 0.003f), new Round(0.09f, 0.142f, 0.005f), new Round(0.12f, 0.123f, 0.006f),
                new Round(0.143f, 0.088f, 0.006f), new Round(0.156f, 0.045f, 0.004f), new Round(0.16f, 0f)
            }, new Row[] { Yarn.Trim, Yarn.Main, Yarn.Main, Yarn.Main, Yarn.Main }, 28, 0.024f);
        }

        // More hat than head: the crown stands up, thinks better of it and hangs down behind
        private static void Slouch(Wool wool)
        {
            Cuff(wool, Yarn.Trim, 0.04f, 0.009f);
            Knit(wool, new[]
            {
                new Round(0.032f, 0.143f, 0.003f), new Round(0.074f, 0.153f, 0.004f, 0.008f, 6f), new Round(0.112f, 0.148f, 0.005f, 0.028f, 22f),
                new Round(0.136f, 0.128f, 0.005f, 0.064f, 46f), new Round(0.136f, 0.105f, 0.005f, 0.108f, 72f), new Round(0.118f, 0.083f, 0.004f, 0.15f, 92f),
                new Round(0.094f, 0.053f, 0.003f, 0.184f, 106f), new Round(0.08f, 0f, 0f, 0.2f)
            }, new Row[] { Yarn.Main, Yarn.Main, Yarn.Main, Yarn.Main, Yarn.Main, Yarn.Main, Yarn.Main }, 28, 0.026f);
        }

        // Rings of both colours all the way up
        private static void Striped(Wool wool)
        {
            Cuff(wool, Yarn.Main, 0.048f, 0.011f);
            Knit(wool, new[]
            {
                new Round(0.04f, 0.145f, 0.003f), new Round(0.07f, 0.15f, 0.003f), new Round(0.097f, 0.145f, 0.003f), new Round(0.124f, 0.13f, 0.004f),
                new Round(0.15f, 0.106f, 0.004f), new Round(0.172f, 0.074f, 0.004f), new Round(0.186f, 0.038f, 0.003f), new Round(0.192f, 0f)
            }, new Row[] { Yarn.Trim, Yarn.Main, Yarn.Trim, Yarn.Main, Yarn.Trim, Yarn.Main, Yarn.Main }, 28, 0.024f);
        }

        // A plain cloth crown in a thick roll of fur, with fur-lined flaps down over the ears and the nape
        private static void Trapper(Wool wool)
        {
            // Rounds that stand out by turns, so that the roll is lumpy all over
            Knit(wool, new[]
            {
                new Round(0f, 0.128f), new Round(-0.004f, 0.15f, 0.003f), new Round(0.018f, 0.167f, -0.004f),
                new Round(0.045f, 0.17f, 0.004f), new Round(0.072f, 0.161f, -0.004f), new Round(0.084f, 0.134f, 0.002f)
            }, new Row[] { Yarn.Fur, Yarn.Fur, Yarn.Fur, Yarn.Fur, Yarn.Fur }, 28, 0.03f);

            // The crown's cloth is the knit seen from so far that only its grain is left
            Knit(wool, new[]
            {
                new Round(0.078f, 0.142f), new Round(0.115f, 0.132f, 0.001f), new Round(0.148f, 0.102f, 0.002f), new Round(0.168f, 0.056f, 0.002f), new Round(0.174f, 0f)
            }, new Row[] { Yarn.Main, Yarn.Main, Yarn.Main, Yarn.Main }, 84, 0.011f);

            // Fur outside and in: turned about the head's middle to the left, the back and the right
            for (int side = -1; side <= 1; side++)
            {
                bool nape = side == 0;
                wool.B.Push().Translate(0f, 0.012f, 0f).RotateY(180f + side * 82f).Translate(0f, 0f, nape ? 0.148f : 0.134f).RotateX(nape ? 10f : 5f);
                Flap(wool, nape ? Yarn.Main : Yarn.Fur, Yarn.Fur, nape ? 0.17f : 0.125f, nape ? 0.082f : 0.115f, 0.022f, 0.035f, nape ? 0.18f : 0.3f, 0.03f);
                wool.B.Pop();
            }
        }

        // The helmet's outline, (height, radius) pairs from the rim up
        private static readonly float[] ShellOutline =
        {
            0.004f, 0.128f, 0f, 0.147f, 0.022f, 0.151f, 0.03f, 0.147f, 0.075f, 0.147f, 0.115f, 0.13f, 0.147f, 0.096f, 0.167f, 0.05f, 0.172f, 0f
        };

        // A hard shell with a ridge round its rim, a band and slots in the second colour, and soft pads down over the ears
        private static void Helmet(Wool wool)
        {
            ModelBuilder b = wool.B;
            b.Paint(ShellPart, wool.MainColor, 0.6f).Soft(42f);
            Turned(b, Sides, 0.1f, ShellOutline);

            wool.Take(Yarn.Trim);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(0f, 0.008f, -0.004f).RotateY(side * 90f).Translate(0f, 0f, 0.13f).RotateX(4f);
                Flap(wool, Yarn.Trim, Yarn.Trim, 0.125f, 0.088f, 0.017f, 0.02f, 0.3f, 0.02f);
                b.Pop();

                // Two slots a side, and a band from the forehead to the nape between them
                Strip(b, side * 24f, 20f, 58f, 0.011f);
                Strip(b, side * 24f, 104f, 146f, 0.011f);
            }
            Strip(b, 0f, 18f, 162f, 0.02f);
        }

        // A thin strip lying on the helmet's shell, over the top of it from front to back: at a slant of
        // so many degrees to one side, between two angles counted up from the forehead
        private static void Strip(ModelBuilder b, float slant, float from, float to, float half)
        {
            int steps = Math.Max(3, (int)((to - from) / 11f));
            for (int i = 0; i < steps; i++)
            {
                float t0 = from + (to - from) * i / steps, t1 = from + (to - from) * (i + 1) / steps;
                Vec3 a = OnShell(slant, t0, half), c = OnShell(slant, t1, half), d = OnShell(slant, t1, -half), e = OnShell(slant, t0, -half);
                Vec2 u0 = Cloth(0.5f, i), u1 = Cloth(0.5f, i + 1);
                b.Triangle(a, c, d, u0, u1, u1);
                b.Triangle(a, d, e, u0, u1, u0);
            }
        }

        // The point just over the shell straight out from its middle, half metres to the side of the
        // line that a strip follows
        private static Vec3 OnShell(float slant, float angle, float half)
        {
            const float Middle = 0.035f, Proud = 0.0035f;
            float up = angle * MathF.PI / 180f, lean = slant * MathF.PI / 180f;
            float across = half / 0.145f, y = MathF.Sin(up), z = MathF.Cos(up);
            float x = across * MathF.Cos(lean) + y * MathF.Sin(lean);
            y = y * MathF.Cos(lean) - across * MathF.Sin(lean);

            // Where a ray from the middle leaves the outline: the last side of it that the ray crosses
            float flat = MathF.Sqrt(x * x + z * z), reach = 0f;
            for (int i = 0; i + 3 < ShellOutline.Length; i += 2)
            {
                float y0 = ShellOutline[i] - Middle, r0 = ShellOutline[i + 1], dy = ShellOutline[i + 2] - Middle - y0, dr = ShellOutline[i + 3] - r0;
                float cross = flat * dy - y * dr;
                if (MathF.Abs(cross) < 1e-7f) continue;

                float along = (y * r0 - flat * y0) / cross;
                if (along >= 0f && along <= 1f) reach = MathF.Max(reach, (r0 * dy - y0 * dr) / cross);
            }
            float k = reach + Proud / MathF.Sqrt(flat * flat + y * y);
            return new Vec3(x * k, Middle + y * k, z * k);
        }

        // The rolled edge of a knit hat: in under the brim, out round the roll and in again on the crown
        private static void Cuff(Wool wool, Yarn yarn, float height, float proud)
        {
            const float Crown = 0.144f;
            Knit(wool, new[]
            {
                new Round(0.006f, 0.127f), new Round(0f, Crown + proud * 0.55f, 0.002f), new Round(height * 0.3f, Crown + proud, 0.0035f),
                new Round(height * 0.8f, Crown + proud * 0.92f, 0.0035f), new Round(height, Crown - 0.002f, 0.002f)
            }, new Row[] { yarn, yarn, yarn, yarn }, 28, 0.022f);
        }
    }
}
