using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>The hedges clipped into shapes: every one stands on y = 0 and looks along +z.</summary>
    public static partial class LightShowArt
    {
        private static readonly ShowLight[] Many = { ShowLight.Red, ShowLight.Gold, ShowLight.Green, ShowLight.Blue, ShowLight.Pink, ShowLight.Ice };
        private static readonly ShowLight[] Golden = { ShowLight.Gold, ShowLight.Warm };
        private static readonly ShowLight[] Icy = { ShowLight.Ice, ShowLight.Ice, ShowLight.Blue };
        private static readonly ShowLight[] Candy = { ShowLight.Red, ShowLight.Ice };
        private static readonly ShowLight[] Berry = { ShowLight.Pink, ShowLight.Red, ShowLight.Gold };
        private static readonly ShowLight[] Sea = { ShowLight.Blue, ShowLight.Green, ShowLight.Ice };

        private static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);

        private static void HedgeReindeer(LightShowKit k)
        {
            // It leaps over a bank of snow with a trail of sparks behind it
            k.Blob(ShowPaint.Snow, 0f, 0.15f, 0.1f, 1.5f, 1.15f, 2.4f, 1, 0.05f, 3);
            k.Rope(0.10f, ShowLight.Ice, 0, true, V(0f, 1.0f, -3.6f), V(0f, 1.9f, -2.9f), V(0f, 2.1f, -2.2f), V(0f, 1.7f, -1.4f), V(0f, 1.35f, -0.4f), V(0f, 1.3f, 0.6f));

            k.B.Push().Translate(0f, 3.6f, 0f).RotateX(-16f);
            k.Bush(ShowPaint.Hedge, 0f, 0f, 0f, 0.98f, 1.02f, 1.85f, Golden, 6f, 60, 5);
            k.Limb(ShowPaint.Hedge, V(0f, 0.3f, 1.25f), V(0f, 1.75f, 2.0f), 0.62f, 0.40f, 7);
            k.WrapTube(V(0f, 0.5f, 1.35f), V(0f, 1.7f, 1.97f), 0.62f, 0.42f, 2.5f, 16, 0.10f, Golden);
            k.Blob(ShowPaint.HedgePale, 0f, 2.05f, 2.45f, 0.46f, 0.46f, 0.72f, 1, 0.04f, 7);
            // Folded and stretched legs
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 0.5f;
                k.Limb(ShowPaint.Hedge, V(x, -0.4f, 1.2f), V(x, -0.6f, 2.35f), 0.34f, 0.22f, 5);
                k.Limb(ShowPaint.HedgePale, V(x, -0.6f, 2.35f), V(x, -1.35f, 1.95f), 0.22f, 0.16f, 5);
                k.Limb(ShowPaint.Hedge, V(x, -0.3f, -1.25f), V(x, -0.95f, -2.25f), 0.42f, 0.24f, 5);
                k.Limb(ShowPaint.HedgePale, V(x, -0.95f, -2.25f), V(x, -0.95f, -3.3f), 0.22f, 0.14f, 5);
                k.Rope(0.07f, ShowLight.Gold, 0, true, V(x + s * 0.3f, -0.4f, 1.3f), V(x + s * 0.24f, -0.6f, 2.35f), V(x + s * 0.2f, -1.35f, 1.95f));
                k.Rope(0.07f, ShowLight.Gold, 0, true, V(x + s * 0.4f, -0.3f, -1.3f), V(x + s * 0.24f, -0.95f, -2.25f), V(x + s * 0.18f, -0.95f, -3.3f));

                // Antlers in rope light, an ear, an eye
                Vec3 root = V(s * 0.2f, 2.4f, 2.2f), bend = V(s * 0.75f, 3.1f, 1.9f), top = V(s * 0.95f, 4.0f, 2.1f);
                k.Rope(0.09f, ShowLight.Warm, LightShowPalette.Steady, false, root, bend, top);
                k.Rope(0.08f, ShowLight.Warm, LightShowPalette.Steady, false, bend, V(s * 0.55f, 3.75f, 2.5f));
                k.Rope(0.08f, ShowLight.Warm, LightShowPalette.Steady, false, V(s * 0.86f, 3.6f, 2.0f), V(s * 1.45f, 4.05f, 1.8f));
                k.Lamp(top, 1.1f, ShowLight.Warm, LightShowPalette.Steady);
                k.Limb(ShowPaint.HedgePale, V(s * 0.3f, 2.3f, 2.1f), V(s * 0.95f, 2.45f, 1.85f), 0.16f, 0.03f, 4);
                k.Blob(ShowPaint.Black, s * 0.36f, 2.22f, 2.75f, 0.10f, 0.13f, 0.10f, 0);
            }
            k.Shine(ShowLight.Red, LightShowPalette.Breathe);
            k.B.Push().Translate(0f, 2.05f, 3.2f).Ball(0.27f, 1);
            k.B.Pop();
            k.Lamp(V(0f, 2.05f, 3.3f), 1.8f, ShowLight.Red, LightShowPalette.Breathe);
            k.Limb(ShowPaint.Red, V(0f, 0.92f, 1.55f), V(0f, 1.16f, 1.68f), 0.62f, 0.58f, 8);
            k.Blob(ShowPaint.Snow, 0f, 0.35f, -1.75f, 0.26f, 0.3f, 0.3f, 0);
            k.B.Pop();
            k.Pool(0f, 0f, 5f, ShowLight.Gold, LightShowPalette.Breathe);
        }

        private static void HedgeBear(LightShowKit k)
        {
            // It sits and waves
            k.Bush(ShowPaint.Hedge, 0f, 1.95f, 0f, 1.75f, 1.95f, 1.55f, Many, 7f, 74, 11);
            k.Blob(ShowPaint.HedgePale, 0f, 1.85f, 0.72f, 1.18f, 1.35f, 0.98f, 1, 0.03f, 12);
            k.Bush(ShowPaint.Hedge, 0f, 4.45f, 0.1f, 1.22f, 1.08f, 1.05f, Many, 3f, 26, 13);
            k.Blob(ShowPaint.HedgePale, 0f, 4.18f, 0.95f, 0.58f, 0.44f, 0.46f, 1);
            k.Blob(ShowPaint.Black, 0f, 4.38f, 1.38f, 0.22f, 0.16f, 0.14f, 0);
            k.Rope(0.05f, ShowLight.Warm, LightShowPalette.Steady, false, V(-0.42f, 4.08f, 1.36f), V(-0.2f, 3.94f, 1.46f), V(0.2f, 3.94f, 1.46f), V(0.42f, 4.08f, 1.36f));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Blob(ShowPaint.Hedge, s * 0.92f, 5.35f, 0f, 0.42f, 0.42f, 0.28f, 1);
                k.Hoop(V(s * 0.92f, 5.35f, 0.27f), V(1f, 0f, 0f), V(0f, 1f, 0f), 0.36f, 0.36f, 0.06f, 7, ShowLight.Pink, LightShowPalette.Breathe, false);
                k.Blob(ShowPaint.Black, s * 0.42f, 4.66f, 1.02f, 0.15f, 0.19f, 0.10f, 0);
                k.Bulb(V(s * 0.38f, 4.74f, 1.10f), V(0f, 0f, 1f), 0.05f, ShowLight.Ice, LightShowPalette.Steady);

                // Feet with lit soles
                k.Blob(ShowPaint.Hedge, s * 1.15f, 0.62f, 1.45f, 0.62f, 0.68f, 0.85f, 1, 0.05f, 15);
                k.Hoop(V(s * 1.15f, 0.62f, 2.32f), V(1f, 0f, 0f), V(0f, 1f, 0f), 0.36f, 0.40f, 0.06f, 7, ShowLight.Gold, LightShowPalette.Breathe, false);
            }
            // One arm waves, the other holds a candy cane
            k.Limb(ShowPaint.Hedge, V(1.35f, 2.9f, 0.1f), V(2.5f, 4.3f, 0.35f), 0.58f, 0.48f, 7);
            k.Blob(ShowPaint.HedgePale, 2.6f, 4.5f, 0.38f, 0.55f, 0.55f, 0.48f, 1);
            k.WrapTube(V(1.35f, 2.9f, 0.1f), V(2.5f, 4.3f, 0.35f), 0.6f, 0.5f, 2.5f, 14, 0.1f, Many);
            k.Limb(ShowPaint.Hedge, V(-1.35f, 2.9f, 0.1f), V(-1.85f, 1.9f, 1.25f), 0.56f, 0.46f, 7);
            Cane(k, V(-1.95f, 0.1f, 1.6f), 3.1f, 0.16f, 1);
            // A scarf
            k.Limb(ShowPaint.Red, V(0f, 3.42f, 0.02f), V(0f, 3.78f, 0.05f), 1.22f, 1.12f, 10);
            k.Block(ShowPaint.Red, 0.55f, 2.85f, 1.42f, 0.5f, 1.25f, 0.14f);
            k.Pool(0f, 1f, 5f, ShowLight.Gold, LightShowPalette.Steady);
        }

        private static void HedgeSnowman(LightShowKit k)
        {
            k.Bush(ShowPaint.Snow, 0f, 1.45f, 0f, 1.75f, 1.6f, 1.75f, Icy, 5f, 54, 21);
            k.Bush(ShowPaint.Snow, 0f, 3.55f, 0f, 1.28f, 1.15f, 1.28f, Icy, 4f, 36, 22);
            k.Blob(ShowPaint.Snow, 0f, 5.05f, 0f, 0.95f, 0.90f, 0.95f, 1, 0.02f, 23);
            // Hat with a lit band
            k.Limb(ShowPaint.Black, V(0f, 5.62f, 0f), V(0f, 5.72f, 0f), 1.35f, 1.35f, 12);
            k.Limb(ShowPaint.Black, V(0f, 5.72f, 0f), V(0.08f, 7.1f, -0.1f), 0.84f, 0.94f, 12);
            k.Hoop(V(0f, 5.95f, 0f), V(1f, 0f, 0f), V(0f, 0f, 1f), 0.92f, 0.92f, 0.11f, 12, ShowLight.Red, 0, true);
            k.Lamp(V(0f, 5.95f, 0.95f), 1.5f, ShowLight.Red, LightShowPalette.Breathe);
            // Carrot, eyes and a smile of coloured bulbs
            k.Shine(ShowLight.Orange, LightShowPalette.Steady);
            k.B.Tube(V(0f, 5.05f, 0.85f), V(0.06f, 4.95f, 2.0f), 0.17f, 0.02f, 6);
            k.Lamp(V(0f, 5f, 1.5f), 0.9f, ShowLight.Orange, LightShowPalette.Steady);
            for (int s = -1; s <= 1; s += 2) k.Blob(ShowPaint.Black, s * 0.34f, 5.32f, 0.83f, 0.13f, 0.17f, 0.10f, 0);
            for (int i = 0; i < 6; i++)
            {
                float a = (i - 2.5f) * 0.24f;
                k.Bulb(V(MathF.Sin(a) * 0.9f, 4.86f - 0.16f * MathF.Cos(a * 1.9f), MathF.Cos(a) * 0.92f), V(MathF.Sin(a), 0f, MathF.Cos(a)), 0.08f, Many[i], LightShowPalette.Twinkle + i % 4);
            }
            for (int i = 0; i < 3; i++)
            {
                k.Shine(Many[i], LightShowPalette.Breathe);
                k.B.Push().Translate(0f, 4.1f - i * 0.5f, 1.17f + (i == 1 ? 0.12f : i == 2 ? 0.08f : 0f)).Ball(0.16f, 0);
                k.B.Pop();
            }
            // Scarf, and arms of sticks in mittens
            k.Limb(ShowPaint.Green, V(0f, 4.28f, 0f), V(0f, 4.62f, 0f), 0.98f, 0.92f, 10);
            k.Block(ShowPaint.Green, -0.62f, 3.75f, 1.12f, 0.46f, 1.2f, 0.16f);
            k.Limb(ShowPaint.WoodDark, V(1.1f, 3.7f, 0f), V(2.75f, 4.9f, 0.2f), 0.10f, 0.07f, 5);
            k.Limb(ShowPaint.WoodDark, V(-1.1f, 3.7f, 0f), V(-2.75f, 3.3f, 0.7f), 0.10f, 0.07f, 5);
            k.Blob(ShowPaint.Red, 2.85f, 5.05f, 0.2f, 0.32f, 0.40f, 0.22f, 1);
            k.Blob(ShowPaint.Red, -2.85f, 3.25f, 0.75f, 0.32f, 0.36f, 0.24f, 1);
            k.Pool(0f, 0.6f, 5.5f, ShowLight.Ice, LightShowPalette.Breathe);
        }

        private static void HedgeMoose(LightShowKit k)
        {
            // Long legs, a hump, a nose that never ends, and a string of lights caught in its antlers
            k.Bush(ShowPaint.HedgeDark, 0f, 3.35f, 0f, 1.15f, 1.2f, 2.05f, Berry, 6f, 64, 31);
            k.Blob(ShowPaint.HedgeDark, 0f, 4.2f, 0.95f, 0.85f, 0.85f, 1.05f, 1, 0.05f, 32);
            k.Limb(ShowPaint.HedgeDark, V(0f, 4.2f, 1.5f), V(0f, 4.55f, 2.6f), 0.72f, 0.5f, 7);
            k.Blob(ShowPaint.Hedge, 0f, 4.45f, 3.05f, 0.52f, 0.52f, 0.75f, 1, 0.03f, 33);
            k.Blob(ShowPaint.HedgePale, 0f, 4.05f, 3.85f, 0.46f, 0.50f, 0.66f, 1, 0.03f, 34);
            k.Limb(ShowPaint.HedgeDark, V(0f, 3.9f, 2.7f), V(0f, 3.05f, 2.85f), 0.24f, 0.05f, 5);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Blob(ShowPaint.Black, s * 0.24f, 4.12f, 4.42f, 0.10f, 0.12f, 0.08f, 0);
                k.Blob(ShowPaint.Snow, s * 0.42f, 4.72f, 3.3f, 0.17f, 0.20f, 0.14f, 1);
                k.Blob(ShowPaint.Black, s * 0.48f, 4.72f, 3.42f, 0.09f, 0.11f, 0.09f, 0);
                foreach (float z in new[] { 1.25f, -1.35f })
                {
                    float step = z > 0f ? s * 0.32f : -s * 0.3f;
                    k.Limb(ShowPaint.HedgeDark, V(s * 0.62f, 3f, z), V(s * 0.66f, 1.5f, z + step), 0.42f, 0.24f, 6);
                    k.Limb(ShowPaint.HedgePale, V(s * 0.66f, 1.5f, z + step), V(s * 0.66f, 0f, z + step * 0.4f), 0.23f, 0.27f, 6);
                    k.WrapTube(V(s * 0.62f, 2.8f, z), V(s * 0.66f, 0.2f, z + step * 0.6f), 0.40f, 0.29f, 3f, 12, 0.09f, Berry, 0);
                }

                // Shovels for antlers
                k.Paint(ShowPaint.Cream);
                Vec3 a = V(s * 0.35f, 4.95f, 2.9f), b = V(s * 1.35f, 5.25f, 2.7f), c = V(s * 2.55f, 6.55f, 2.45f), d = V(s * 1.7f, 6.25f, 2.55f), e = V(s * 1.0f, 5.75f, 2.7f);
                k.B.Tube(a, b, 0.16f, 0.14f, 5);
                foreach (float f in new[] { -1f, 1f })
                {
                    var n = V(0f, 0f, f);
                    var o = V(0f, 0f, f * 0.07f);
                    k.B.Triangle(b + o, c + o, d + o, n);
                    k.B.Triangle(b + o, d + o, e + o, n);
                }
                k.Rope(0.09f, ShowLight.Gold, 0, true, a, b, V(s * 2.15f, 5.55f, 2.6f), V(s * 2.05f, 5.85f, 2.55f), V(s * 2.65f, 6.1f, 2.5f), V(s * 2.4f, 6.3f, 2.5f),
                    V(s * 2.6f, 6.8f, 2.45f), V(s * 2.05f, 6.5f, 2.5f), V(s * 1.75f, 6.95f, 2.5f), V(s * 1.55f, 6.3f, 2.55f), V(s * 1.1f, 6.5f, 2.6f), V(s * 1.0f, 5.75f, 2.7f), b);
                k.Lamp(V(s * 2.1f, 6.3f, 2.4f), 1.9f, ShowLight.Gold, 4);
                k.Limb(ShowPaint.HedgeDark, V(s * 0.4f, 4.8f, 2.7f), V(s * 1.05f, 4.75f, 2.45f), 0.17f, 0.03f, 4);
            }
            // The string it took along from somewhere, hanging between the antlers
            k.Line(new[] { V(-1.9f, 6.5f, 2.6f), V(0f, 5.7f, 3.1f), V(1.9f, 6.5f, 2.6f) }, V(0f, 0f, 1f), 0.34f, 0.12f, Many, 0.25f, 3);
            // And a knitted hat, too small for it
            k.Limb(ShowPaint.Red, V(0f, 4.95f, 3.05f), V(0f, 5.45f, 2.95f), 0.42f, 0.22f, 8);
            k.Limb(ShowPaint.White, V(0f, 4.86f, 3.07f), V(0f, 5.02f, 3.04f), 0.46f, 0.46f, 8);
            k.Blob(ShowPaint.White, 0f, 5.55f, 2.93f, 0.2f, 0.2f, 0.2f, 0);
            k.Pool(0f, 0.5f, 5.5f, ShowLight.Pink, LightShowPalette.Breathe);
        }

        private static void HedgeTrain(LightShowKit k)
        {
            // The engine in front (+z), the light running from its chimney to the last wagon
            Rails(k, -7.6f, 6.4f);
            k.Limb(ShowPaint.Hedge, V(0f, 2.15f, 1.5f), V(0f, 2.15f, 5.2f), 1.12f, 1.12f, 10);
            k.Limb(ShowPaint.Black, V(0f, 2.15f, 5.2f), V(0f, 2.15f, 5.35f), 0.95f, 0.95f, 10);
            for (int i = 0; i < 4; i++) k.Hoop(V(0f, 2.15f, 5.1f - i * 1.1f), V(1f, 0f, 0f), V(0f, 1f, 0f), 1.17f, 1.17f, 0.075f, k.Light ? 7 : 9, Many[i], i, false);
            k.Limb(ShowPaint.Black, V(0f, 3f, 4.3f), V(0f, 4.6f, 4.3f), 0.32f, 0.36f, 8);
            k.Limb(ShowPaint.Gold, V(0f, 4.6f, 4.3f), V(0f, 5.0f, 4.3f), 0.42f, 0.62f, 8);
            k.Blob(ShowPaint.Gold, 0f, 3.3f, 2.9f, 0.45f, 0.5f, 0.45f, 1);
            // Puffs of smoke, lit from inside
            for (int i = 0; i < 3; i++)
            {
                float y = 5.7f + i * 0.85f, z = 4.0f - i * 0.95f, r = 0.45f + i * 0.17f;
                k.Blob(ShowPaint.Snow, 0f, y, z, r, r * 0.85f, r, 1, 0.08f, 40 + i);
                k.B.Push().Translate(0f, y, z);
                k.Wrap(r, r * 0.85f, r, 2f, 9, 0.09f, Icy, 5);
                k.B.Pop();
            }
            // Head lamp, cow catcher, cab
            k.Shine(ShowLight.Warm, LightShowPalette.Steady);
            k.B.Tube(V(0f, 2.55f, 5.3f), V(0f, 2.55f, 5.6f), 0.30f, 0.36f, 8);
            k.Lamp(V(0f, 2.55f, 5.8f), 3.2f, ShowLight.Warm, LightShowPalette.Steady);
            k.Paint(ShowPaint.Red);
            k.B.Push().Translate(0f, 0.35f, 5.9f).RotateX(-28f).Box(2.1f, 0.9f, 0.22f);
            k.B.Pop();
            k.Block(ShowPaint.DarkRed, 0f, 1.15f, 2.9f, 1.9f, 0.5f, 5.6f);
            k.Block(ShowPaint.Red, 0f, 2.55f, 0.55f, 2.5f, 2.9f, 2.0f);
            k.Block(ShowPaint.Snow, 0f, 4.15f, 0.55f, 3.0f, 0.3f, 2.6f);
            k.Shine(ShowLight.Warm, LightShowPalette.Breathe);
            foreach (float s in new[] { -1f, 1f }) k.B.Push().Translate(s * 1.27f, 2.95f, 0.55f).Box(0.06f, 1.0f, 1.2f).Pop();
            k.Lamp(V(0f, 3f, 0.55f), 2.4f, ShowLight.Warm, LightShowPalette.Breathe);

            foreach (float z in new[] { 4.6f, 3.1f, 1.6f, 0.1f }) Wheels(k, z, z > 4f ? 0.55f : 0.72f);

            // Two wagons, one of gifts and one with a passenger
            for (int w = 0; w < 2; w++)
            {
                float z = -2.6f - w * 3.6f;
                ShowPaint side = w == 0 ? ShowPaint.Green : ShowPaint.Blue;
                k.Limb(ShowPaint.Black, V(0f, 1.0f, z + 1.4f), V(0f, 1.0f, z + 2.4f), 0.10f, 0.10f, 4);
                k.Block(side, 0f, 1.55f, z, 2.3f, 1.3f, 2.9f);
                foreach (float s in new[] { -1f, 1f }) k.Line(new[] { V(s * 1.17f, 2.2f, z + 1.45f), V(s * 1.17f, 2.2f, z - 1.45f) }, V(s, 0f, 0f), 0.36f, 0.13f, Many, 0f, 3, w * 4);
                Wheels(k, z + 0.9f, 0.5f);
                Wheels(k, z - 0.9f, 0.5f);
                if (w == 0)
                {
                    GiftAt(k, -0.45f, 2.1f, z + 0.55f, 12f, 1.15f, 1.0f, ShowPaint.Red, ShowPaint.Gold, ShowLight.Gold, true);
                    GiftAt(k, 0.4f, 2.1f, z - 0.6f, -18f, 1.2f, 1.45f, ShowPaint.Purple, ShowPaint.White, ShowLight.Ice, true);
                }
                else
                {
                    // A small hedge bear off to see the world
                    k.Bush(ShowPaint.HedgePale, 0f, 2.6f, z, 0.75f, 0.85f, 0.7f, Golden, 3f, 14, 45);
                    k.Blob(ShowPaint.HedgePale, 0f, 3.75f, z, 0.62f, 0.56f, 0.56f, 1);
                    k.Blob(ShowPaint.Snow, 0f, 3.65f, z + 0.5f, 0.28f, 0.2f, 0.2f, 0);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        k.Blob(ShowPaint.HedgePale, s * 0.5f, 4.2f, z, 0.24f, 0.24f, 0.18f, 0);
                        k.Blob(ShowPaint.Black, s * 0.22f, 3.88f, z + 0.5f, 0.08f, 0.1f, 0.07f, 0);
                        k.Limb(ShowPaint.HedgePale, V(s * 0.6f, 2.9f, z), V(s * 1.15f, s > 0f ? 3.7f : 2.5f, z + 0.2f), 0.22f, 0.2f, 5);
                    }
                }
            }
            k.Pool(0f, 4f, 5f, ShowLight.Warm, LightShowPalette.Steady);
            k.Pool(0f, -1.5f, 4.5f, ShowLight.Red, 0);
            k.Pool(0f, -6f, 4.5f, ShowLight.Blue, 4);
        }

        private static void Rails(LightShowKit k, float z0, float z1)
        {
            foreach (float s in new[] { -0.75f, 0.75f }) k.Block(ShowPaint.Steel, s, 0.16f, (z0 + z1) * 0.5f, 0.12f, 0.12f, z1 - z0);
            for (float z = z0 + 0.4f; z < z1; z += 1.9f) k.Block(ShowPaint.Wood, 0f, 0.05f, z, 2.3f, 0.12f, 0.35f);
        }

        // A pair of wheels with a ring of light that runs round them
        private static void Wheels(LightShowKit k, float z, float radius)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                k.Limb(ShowPaint.Black, V(s * 0.85f, radius + 0.2f, z), V(s * 1.05f, radius + 0.2f, z), radius, radius, 7);
                k.Hoop(V(s * 1.08f, radius + 0.2f, z), V(0f, 0f, 1f), V(0f, -1f, 0f), radius * 0.82f, radius * 0.82f, 0.07f, k.Light ? 5 : 6, ShowLight.Gold, 0, true);
            }
        }

        private static void GiftAt(LightShowKit k, float x, float y, float z, float turned, float wide, float high, ShowPaint paper, ShowPaint ribbon, ShowLight glow, bool lit)
        {
            k.B.Push().Translate(x, y, z).RotateY(turned);
            k.Gift(wide, high, wide * 0.92f, paper, ribbon, glow, lit);
            k.B.Pop();
        }

        private static void HedgeGifts(LightShowKit k, int variant)
        {
            // A stack that leans, as stacks do
            ShowPaint[] papers = { ShowPaint.Red, ShowPaint.Green, ShowPaint.Blue, ShowPaint.Purple, ShowPaint.White };
            ShowLight[] ribbons = { ShowLight.Gold, ShowLight.Red, ShowLight.Ice, ShowLight.Pink, ShowLight.Red };
            float y = 0f;
            float[] wides = { 3.3f, 2.5f, 1.75f, 1.1f }, highs = { 2.0f, 1.7f, 1.35f, 0.95f }, turns = { 8f, -14f, 19f, -30f }, off = { 0f, 0.18f, -0.12f, 0.2f };
            for (int i = 0; i < 4; i++)
            {
                int c = (i + variant) % papers.Length;
                GiftAt(k, off[i], y, 0f, turns[i], wides[i], highs[i], papers[c], ShowPaint.Gold, ribbons[c], true);
                k.B.Push().Translate(off[i], y + highs[i], 0f).RotateY(turns[i]);
                float h = wides[i] * 0.5f + 0.03f, d = h * 0.92f;
                k.Line(new[] { V(-h, 0f, d), V(h, 0f, d), V(h, 0f, -d), V(-h, 0f, -d), V(-h, 0f, d) }, V(0f, 0.6f, 0.8f), 0.4f, 0.10f, Many, 0f, 5);
                k.B.Pop();
                y += highs[i];
            }
            k.Star(V(0.2f, y + 1.0f, 0f), 0.75f, 0.2f, ShowLight.Gold, LightShowPalette.Steady);
            k.Lamp(V(0.2f, y + 1.0f, 0f), 2.6f, ShowLight.Gold, LightShowPalette.Steady);
            // Two that fell off
            GiftAt(k, 2.5f, 0f, 0.8f, 40f, 1.1f, 0.85f, papers[(variant + 2) % 5], ShowPaint.Gold, ShowLight.Gold, true);
            GiftAt(k, -2.35f, 0f, 1.1f, 15f, 0.9f, 1.15f, papers[(variant + 4) % 5], ShowPaint.Gold, ShowLight.Green, true);
            k.Pool(0f, 1f, 5f, ShowLight.Pink, LightShowPalette.Breathe);
        }

        private static void HedgeYeti(LightShowKit k)
        {
            // Sideways on a board over a kicker of snow: the board runs along z, the rider looks along +z over its shoulder
            k.Paint(ShowPaint.Snow);
            k.B.Push().Translate(0f, 0f, -0.6f).TaperedBox(3.2f, 6.2f, 1.3f, 1.8f, 4.2f);
            k.B.Pop();
            k.Rope(0.08f, ShowLight.Ice, 0, true, V(0.95f, 1.33f, -2.6f), V(0.95f, 1.33f, -1.2f), V(0.95f, 1.33f, 0.2f), V(0.95f, 1.33f, 1.4f));
            k.Rope(0.08f, ShowLight.Ice, 0, true, V(-0.95f, 1.33f, -2.6f), V(-0.95f, 1.33f, -1.2f), V(-0.95f, 1.33f, 0.2f), V(-0.95f, 1.33f, 1.4f));

            k.B.Push().Translate(0f, 2.2f, 0.2f).RotateX(-14f).RotateZ(-7f);
            // The board: deck, turned up ends, a rope of light all round
            k.Block(ShowPaint.Orange, 0f, 0f, 0f, 1.15f, 0.14f, 4.6f);
            foreach (float s in new[] { -1f, 1f })
            {
                k.Paint(ShowPaint.Orange);
                k.B.Push().Translate(0f, 0.17f, s * 2.6f).RotateX(-s * 24f).Box(1.1f, 0.13f, 0.75f);
                k.B.Pop();
                k.Rope(0.075f, ShowLight.Pink, 0, true, V(s * 0.6f, 0.02f, -2.3f), V(s * 0.6f, 0.02f, -1.1f), V(s * 0.6f, 0.02f, 0f), V(s * 0.6f, 0.02f, 1.1f), V(s * 0.6f, 0.02f, 2.3f), V(s * 0.5f, 0.32f, 2.95f), V(0f, 0.36f, 3.02f));
                k.Rope(0.075f, ShowLight.Pink, 0, true, V(0f, 0.36f, -3.02f), V(s * 0.5f, 0.32f, -2.95f), V(s * 0.6f, 0.02f, -2.3f));
                // Bent legs with big feet
                k.Limb(ShowPaint.Frost, V(0.1f, 0.35f, s * 1.0f), V(0.45f, 1.25f, s * 0.85f), 0.42f, 0.48f, 7);
                k.Limb(ShowPaint.Frost, V(0.45f, 1.25f, s * 0.85f), V(0f, 1.95f, s * 0.35f), 0.5f, 0.6f, 7);
                k.Blob(ShowPaint.Snow, 0.25f, 0.28f, s * 1.0f, 0.68f, 0.3f, 0.42f, 1);
            }
            k.Lamp(V(0f, 0f, 2.6f), 2.0f, ShowLight.Pink, 4);
            k.Bush(ShowPaint.Frost, 0f, 2.75f, 0f, 1.2f, 1.25f, 1.1f, Sea, 6f, 54, 51);
            k.Blob(ShowPaint.Snow, 0.62f, 2.65f, 0f, 0.72f, 0.95f, 0.8f, 1, 0.03f, 52);
            // The head, turned the way it goes, with the grin of its life
            k.Bush(ShowPaint.Frost, 0.12f, 4.35f, 0.3f, 0.95f, 0.92f, 0.95f, Sea, 3f, 18, 53);
            k.Blob(ShowPaint.Blue, 0.28f, 4.2f, 0.98f, 0.66f, 0.58f, 0.36f, 1);
            k.Rope(0.06f, ShowLight.Ice, LightShowPalette.Steady, false, V(-0.2f, 4.06f, 1.3f), V(0.02f, 3.88f, 1.38f), V(0.3f, 3.83f, 1.42f), V(0.58f, 3.88f, 1.36f), V(0.78f, 4.06f, 1.24f));
            foreach (float s in new[] { -1f, 1f })
            {
                k.Blob(ShowPaint.White, 0.28f + s * 0.27f, 4.5f, 1.24f, 0.19f, 0.22f, 0.12f, 1);
                k.Blob(ShowPaint.Black, 0.31f + s * 0.27f, 4.49f, 1.35f, 0.09f, 0.11f, 0.06f, 0);
                k.Limb(ShowPaint.Cream, V(0.12f + s * 0.6f, 4.95f, 0.25f), V(0.12f + s * 0.95f, 5.55f, 0.3f), 0.2f, 0.02f, 5);
            }
            // Arms out for balance, mittens on
            k.Limb(ShowPaint.Frost, V(0.1f, 3.3f, 0.85f), V(0.5f, 3.95f, 2.25f), 0.46f, 0.36f, 7);
            k.Limb(ShowPaint.Frost, V(0.1f, 3.3f, -0.85f), V(-0.2f, 4.35f, -2.05f), 0.46f, 0.36f, 7);
            k.WrapTube(V(0.1f, 3.3f, 0.85f), V(0.5f, 3.95f, 2.25f), 0.48f, 0.38f, 2.5f, 12, 0.09f, Sea, 0);
            k.WrapTube(V(0.1f, 3.3f, -0.85f), V(-0.2f, 4.35f, -2.05f), 0.48f, 0.38f, 2.5f, 12, 0.09f, Sea, 0);
            k.Blob(ShowPaint.Red, 0.55f, 4.05f, 2.45f, 0.42f, 0.42f, 0.46f, 1);
            k.Blob(ShowPaint.Red, -0.25f, 4.5f, -2.25f, 0.42f, 0.42f, 0.46f, 1);
            k.B.Pop();
            k.Pool(0f, 0.5f, 5.5f, ShowLight.Blue, LightShowPalette.Breathe);
        }

        private static void HedgePenguins(LightShowKit k)
        {
            // Three in a row that pass a snowball along; the middle one wears the hat
            for (int i = -1; i <= 1; i++)
            {
                float size = i == 0 ? 1.15f : 0.92f;
                k.B.Push().Translate(i * 2.25f, 0f, i == 0 ? 0.3f : 0f).RotateZ(i * 4f).Scale(size);
                k.Bush(ShowPaint.DarkBlue, 0f, 1.75f, 0f, 1.0f, 1.65f, 0.95f, i == 0 ? Candy : Icy, 4f, 25, 61 + i, 0.11f);
                k.Blob(ShowPaint.White, 0f, 1.6f, 0.34f, 0.76f, 1.32f, 0.72f, 1);
                k.Blob(ShowPaint.DarkBlue, 0f, 3.5f, 0.05f, 0.76f, 0.7f, 0.72f, 1);
                k.Blob(ShowPaint.White, 0f, 3.42f, 0.34f, 0.56f, 0.48f, 0.46f, 1);
                k.Shine(ShowLight.Orange, LightShowPalette.Steady);
                k.B.Tube(V(0f, 3.35f, 0.72f), V(0f, 3.28f, 1.22f), 0.17f, 0.02f, 5);
                foreach (float s in new[] { -1f, 1f })
                {
                    k.Blob(ShowPaint.Black, s * 0.24f, 3.58f, 0.74f, 0.09f, 0.12f, 0.07f, 0);
                    k.Blob(ShowPaint.Orange, s * 0.42f, 0.12f, 0.6f, 0.36f, 0.14f, 0.5f, 0);
                    float up = i == 0 ? 0.9f : s * i < 0f ? 0.7f : -0.5f;
                    k.Limb(ShowPaint.DarkBlue, V(s * 0.85f, 2.3f, 0.1f), V(s * 1.55f, 2.2f + up, 0.35f), 0.26f, 0.12f, 5);
                }
                if (i == 0)
                {
                    k.Limb(ShowPaint.Red, V(0f, 3.95f, 0f), V(0.35f, 5.1f, -0.2f), 0.68f, 0.08f, 8);
                    k.Limb(ShowPaint.White, V(0f, 3.85f, 0f), V(0.02f, 4.12f, 0f), 0.76f, 0.74f, 9);
                    k.Shine(ShowLight.Gold, LightShowPalette.BlinkA);
                    k.B.Push().Translate(0.36f, 5.15f, -0.2f).Ball(0.22f, 0);
                    k.B.Pop();
                    k.Lamp(V(0.36f, 5.15f, -0.2f), 1.3f, ShowLight.Gold, LightShowPalette.BlinkA);
                }
                k.B.Pop();
            }
            // The snowball on its way, seen five times over
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f, x = -3.0f + 6.0f * t;
                k.Shine(ShowLight.Ice, i);
                k.B.Push().Translate(x, 4.7f + 2.2f * 4f * t * (1f - t), 0.7f).Ball(0.26f, 0);
                k.B.Pop();
                k.Lamp(V(x, 4.7f + 2.2f * 4f * t * (1f - t), 0.7f), 1.1f, ShowLight.Ice, i);
            }
            k.Pool(0f, 0.8f, 5.5f, ShowLight.Ice, LightShowPalette.Breathe);
        }

        private static void HedgeMug(LightShowKit k)
        {
            // Hot chocolate as big as a hut, marshmallows and all
            k.Limb(ShowPaint.Red, V(0f, 0f, 0f), V(0f, 3.6f, 0f), 1.75f, 2.0f, 14);
            k.Limb(ShowPaint.White, V(0f, 3.5f, 0f), V(0f, 3.85f, 0f), 2.08f, 2.08f, 14);
            k.Limb(ShowPaint.WoodDark, V(0f, 3.78f, 0f), V(0f, 3.88f, 0f), 1.85f, 1.85f, 14);
            k.Limb(ShowPaint.White, V(0f, 0f, 0f), V(0f, 0.3f, 0f), 1.85f, 1.85f, 14);
            k.B.Push().Translate(0f, 1.9f, 0f);
            k.WrapTube(V(0f, -1.3f, 0f), V(0f, 1.4f, 0f), 1.84f, 1.98f, 3f, 48, 0.13f, Candy, 5);
            k.B.Pop();
            // Handle
            k.Paint(ShowPaint.Red);
            for (int i = 0; i < 6; i++)
            {
                float a = (-75f + i * 25f) * MathF.PI / 180f, b = (-75f + (i + 1) * 25f) * MathF.PI / 180f;
                k.B.Tube(V(1.75f + 1.25f * MathF.Cos(a), 1.95f + 1.25f * MathF.Sin(a), 0f), V(1.75f + 1.25f * MathF.Cos(b), 1.95f + 1.25f * MathF.Sin(b), 0f), 0.27f, 0.27f, 6);
            }
            k.B.Push().Translate(0.55f, 4.1f, 0.5f).RotateZ(20f);
            k.Limb(ShowPaint.White, V(0f, -0.3f, 0f), V(0f, 0.5f, 0f), 0.55f, 0.55f, 9);
            k.B.Pop();
            k.B.Push().Translate(-0.75f, 4.05f, 0.2f).RotateX(35f);
            k.Limb(ShowPaint.Pink, V(0f, -0.3f, 0f), V(0f, 0.5f, 0f), 0.55f, 0.55f, 9);
            k.B.Pop();
            Cane(k, V(0.1f, 3.4f, -0.8f), 3.2f, 0.18f, 1);
            // Steam that climbs
            foreach (float x in new[] { -0.9f, 0.1f, 1.1f })
            {
                k.Rope(0.10f, ShowLight.Ice, x > 0.5f ? 2 : x < -0.5f ? 5 : 0, true, V(x, 4.9f, 0.4f), V(x + 0.32f, 5.4f, 0.4f), V(x - 0.05f, 5.95f, 0.4f), V(x + 0.32f, 6.5f, 0.4f), V(x, 7.05f, 0.4f), V(x + 0.25f, 7.5f, 0.4f));
                k.Lamp(V(x + 0.1f, 6.2f, 0.4f), 1.6f, ShowLight.Ice, 3);
            }
            // A face, because it can
            foreach (float s in new[] { -1f, 1f }) k.Blob(ShowPaint.Black, s * 0.55f, 2.35f, 1.86f, 0.17f, 0.24f, 0.1f, 0);
            k.Rope(0.07f, ShowLight.Warm, LightShowPalette.Steady, false, V(-0.5f, 1.72f, 1.88f), V(-0.25f, 1.5f, 1.92f), V(0.25f, 1.5f, 1.92f), V(0.5f, 1.72f, 1.88f));
            k.Pool(0f, 1f, 5f, ShowLight.Red, LightShowPalette.Breathe);
        }

        private static void StandingSnowflake(LightShowKit k, int variant)
        {
            // Clipped box hedge for a foot, and a snowflake as high as a house on it
            k.Bush(ShowPaint.Hedge, 0f, 0.35f, 0f, 1.9f, 0.85f, 0.95f, Icy, 2f, 16, 71);
            k.Limb(ShowPaint.Steel, V(0f, 0.9f, 0f), V(0f, 4.2f, 0f), 0.12f, 0.10f, 5);
            k.B.Push().Translate(0f, 4.2f, 0f);
            k.Snowflake(Vec3.Zero, 3.0f, 0.11f, variant % 2 == 0 ? ShowLight.Ice : ShowLight.Blue, variant % 3 == 0 ? ShowLight.Blue : variant % 3 == 1 ? ShowLight.Pink : ShowLight.Ice);
            k.B.Pop();
            k.Pool(0f, 0f, 4f, ShowLight.Ice, 0);
        }
    }
}
