using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What fills the sides of the light show beyond the hedges: figures drawn in rope light on frames, as people who dress a whole slope
    /// draw them, trees that are nothing but light, arcades that lead off to the side, a big wheel, a train, and a few soft things that burst.
    /// Everything stands on y = 0 and looks along +z. There is much of it, so each is a few hundred triangles at the most and
    /// has only a handful of lamps.
    /// </summary>
    public static partial class LightShowArt
    {
        /// <summary>The big wheel: how high its axle is, how far its rim is from it (m), and how many seats it has.</summary>
        public const float WheelAxle = 9.2f, WheelRadius = 7.2f;
        private const int WheelSeats = 8;

        #region Drawing in rope light

        // A line of rope light on the plane of z = at: x, y, x, y ...
        private static void Draw(LightShowKit k, float radius, ShowLight light, int turn, bool run, float at, params float[] xy)
        {
            var points = new Vec3[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = V(xy[i * 2], xy[i * 2 + 1], at);
            Tape(k, radius, light, turn, run, V(0f, 0f, 1f), points);
        }

        // A ring of it on that plane
        private static void Ring(LightShowKit k, float x, float y, float rx, float ry, float radius, int pieces, ShowLight light, int turn, bool run, float a0 = 0f, float a1 = 360f)
        {
            var points = new Vec3[pieces + 1];
            for (int i = 0; i <= pieces; i++)
            {
                float a = (a0 + (a1 - a0) * i / pieces) * MathF.PI / 180f;
                points[i] = V(x + rx * MathF.Cos(a), y + ry * MathF.Sin(a), 0f);
            }
            Tape(k, radius, light, turn, run, V(0f, 0f, 1f), points);
        }

        // Rope light as a tape that shows its breadth along facing and against it. What shines looks the same round or flat, and a third of the
        // triangles are saved. Each piece reaches a little over its ends, so that no corner is open
        private static void Tape(LightShowKit k, float radius, ShowLight light, int turn, bool run, Vec3 facing, params Vec3[] points)
        {
            for (int i = 0; i + 1 < points.Length; i++)
            {
                k.Shine(light, run ? (turn + i) % LightShowPalette.Chase : turn);
                Vec3 along = (points[i + 1] - points[i]).Normalized() * (radius * 0.5f), side = Vec3.Cross(along, facing).Normalized() * radius;
                Vec3 a = points[i] - along, b = points[i + 1] + along;
                foreach (float f in new[] { -1f, 1f })
                {
                    k.B.Triangle(a - side, a + side, b + side, facing * f);
                    k.B.Triangle(a - side, b + side, b - side, facing * f);
                }
            }
        }

        // The stakes a figure is tied to
        private static void Stakes(LightShowKit k, float high, params float[] xs)
        {
            k.Paint(ShowPaint.Steel);
            foreach (float x in xs) k.B.Tube(V(x, -0.2f, 0.12f), V(x, high, 0.12f), 0.06f, 0.05f, 3, false, false);
        }

        // Of that colour whatever happens
        private const int On = LightShowPalette.Steady, Slow = LightShowPalette.Breathe, WinkA = LightShowPalette.BlinkA, WinkB = LightShowPalette.BlinkB;

        #endregion

        #region Figures

        private static void EdgeFigure(LightShowKit k, int variant)
        {
            switch (variant)
            {
                case 0: FigureDeer(k); break;
                case 1: FigureBoarder(k); break;
                case 2: FigurePenguin(k); break;
                case 3: FigureBigfoot(k); break;
                case 4: FigureBiscuit(k); break;
                case 5: FigureBells(k); break;
                case 6: FigureStocking(k); break;
                default: FigureOwl(k); break;
            }
        }

        private static void FigureDeer(LightShowKit k)
        {
            // It stands with a foot up and listens
            Stakes(k, 2.6f, -1.2f, 1.1f);
            Draw(k, 0.09f, ShowLight.Warm, On, false, 0f, -1.7f, 3.0f, -1.45f, 3.5f, -0.2f, 3.36f, 0.9f, 3.6f, 1.45f, 4.75f, 1.75f, 5.05f, 2.5f, 4.72f, 2.35f, 4.45f, 1.85f, 4.4f, 1.62f, 3.4f, 1.35f, 2.75f, 0.3f, 2.4f, -0.95f, 2.45f, -1.5f, 2.55f, -1.7f, 3.0f);
            Draw(k, 0.08f, ShowLight.Warm, On, false, 0f, 1.25f, 2.7f, 1.3f, 1.4f, 1.12f, 0.1f);
            Draw(k, 0.08f, ShowLight.Warm, On, false, 0f, 0.95f, 2.55f, 1.95f, 1.95f, 1.7f, 1.1f);
            Draw(k, 0.08f, ShowLight.Warm, On, false, 0f, -1.35f, 2.55f, -1.65f, 1.5f, -1.4f, 0.1f);
            Draw(k, 0.08f, ShowLight.Warm, On, false, 0f, -0.95f, 2.45f, -0.75f, 1.4f, -0.95f, 0.1f);
            Draw(k, 0.08f, ShowLight.Gold, 0, true, 0f, 1.6f, 5.05f, 1.15f, 5.75f, 1.35f, 6.45f);
            Draw(k, 0.07f, ShowLight.Gold, 2, true, 0f, 1.15f, 5.75f, 0.55f, 6.15f);
            Draw(k, 0.08f, ShowLight.Gold, 0, true, 0f, 1.8f, 5.05f, 2.1f, 5.75f, 1.95f, 6.4f);
            Draw(k, 0.07f, ShowLight.Gold, 2, true, 0f, 2.1f, 5.75f, 2.65f, 6.15f);
            Draw(k, 0.10f, ShowLight.Red, 0, true, 0f, 1.28f, 4.3f, 1.8f, 4.05f);
            Draw(k, 0.08f, ShowLight.Warm, On, false, 0f, -1.62f, 3.3f, -2.05f, 3.55f);
            k.Lamp(V(1.6f, 6.0f, 0f), 2.0f, ShowLight.Gold, Slow);
            k.Lamp(V(-0.2f, 3f, 0f), 2.6f, ShowLight.Warm, On);
            k.Pool(0f, 0f, 4f, ShowLight.Warm, Slow);
        }

        private static void FigureBoarder(LightShowKit k)
        {
            // Off the lip with a hand on the board
            Stakes(k, 2.2f, 1.1f, -0.4f);
            Draw(k, 0.09f, ShowLight.Ice, 0, true, 0f, -2.6f, 0.12f, -1.5f, 0.2f, -0.7f, 0.5f, -0.2f, 1.05f, -0.2f, 0.12f);
            Draw(k, 0.12f, ShowLight.Pink, 0, true, 0f, -1.5f, 2.55f, -1.15f, 2.15f, 0.3f, 2.5f, 1.75f, 2.9f, 2.0f, 3.35f);
            Draw(k, 0.09f, ShowLight.Blue, On, false, 0f, -0.55f, 2.4f, -0.75f, 3.25f, 0.35f, 3.6f, 1.25f, 3.8f, 1.1f, 2.85f);
            Draw(k, 0.09f, ShowLight.Green, On, false, 0f, 0.1f, 3.55f, 0.3f, 4.8f, 1.1f, 4.85f, 0.95f, 3.7f, 0.1f, 3.55f);
            Draw(k, 0.09f, ShowLight.Green, On, false, 0f, 1.05f, 4.75f, 1.9f, 4.0f, 1.55f, 3.05f);
            Draw(k, 0.09f, ShowLight.Green, On, false, 0f, 0.35f, 4.7f, -0.6f, 5.2f, -1.35f, 5.85f);
            Ring(k, 0.85f, 5.4f, 0.44f, 0.46f, 0.08f, k.Light ? 6 : 8, ShowLight.Warm, On, false);
            Draw(k, 0.09f, ShowLight.Red, On, false, 0f, 0.42f, 5.62f, 0.75f, 6.25f, 1.3f, 5.55f, 0.42f, 5.62f);
            for (int i = 0; i < 5; i++) k.Bulb(V(-0.9f - 0.42f * i, 1.7f - 0.18f * i + 0.25f * (i % 2), 0f), V(0f, 0f, 1f), 0.12f, ShowLight.Ice, i);
            k.Lamp(V(0.3f, 2.5f, 0f), 2.0f, ShowLight.Pink, 2);
            k.Lamp(V(0.7f, 4.4f, 0f), 2.4f, ShowLight.Green, On);
            k.Pool(0f, 0f, 4f, ShowLight.Pink, Slow);
        }

        private static void FigurePenguin(LightShowKit k)
        {
            // It flaps: each wing has two places and is lit in one after the other
            Stakes(k, 1.1f, -0.5f, 0.5f);
            Ring(k, 0f, 2.5f, 1.35f, 2.0f, 0.10f, k.Light ? 10 : 14, ShowLight.Blue, On, false);
            Ring(k, 0f, 2.1f, 0.85f, 1.35f, 0.08f, k.Light ? 8 : 10, ShowLight.Ice, On, false);
            Ring(k, 0f, 4.75f, 0.85f, 0.8f, 0.10f, k.Light ? 8 : 10, ShowLight.Blue, On, false, -60f, 240f);
            Draw(k, 0.10f, ShowLight.Orange, On, false, 0f, -0.28f, 4.65f, 0.28f, 4.65f, 0f, 4.25f, -0.28f, 4.65f);
            Draw(k, 0.12f, ShowLight.Red, 0, true, 0f, -0.8f, 3.95f, 0f, 3.75f, 0.8f, 3.95f);
            Draw(k, 0.12f, ShowLight.Red, 2, true, 0f, 0.45f, 3.8f, 0.7f, 2.9f);
            foreach (float s in new[] { -1f, 1f })
            {
                Draw(k, 0.09f, ShowLight.Blue, WinkA, false, 0f, s * 1.0f, 3.7f, s * 2.0f, 4.3f, s * 1.3f, 2.9f);
                Draw(k, 0.09f, ShowLight.Blue, WinkB, false, 0f, s * 1.0f, 3.7f, s * 1.95f, 2.1f, s * 1.25f, 2.3f);
                Draw(k, 0.10f, ShowLight.Orange, On, false, 0f, s * 0.2f, 0.45f, s * 0.95f, 0.15f, s * 1.1f, 0.5f);
                k.Bulb(V(s * 0.33f, 5.0f, 0.02f), V(0f, 0f, 1f), 0.13f, ShowLight.Ice, On);
            }
            Draw(k, 0.10f, ShowLight.Red, On, false, 0f, -0.85f, 5.4f, 0f, 6.3f, 0.85f, 5.4f, -0.85f, 5.4f);
            k.Bulb(V(0f, 6.25f, 0f), Vec3.Up, 0.17f, ShowLight.Ice, Slow);
            k.Lamp(V(0f, 5.9f, 0f), 1.7f, ShowLight.Red, On);
            k.Lamp(V(0f, 2.4f, 0f), 2.8f, ShowLight.Blue, On);
            k.Pool(0f, 0f, 4f, ShowLight.Blue, Slow);
        }

        private static void FigureBigfoot(LightShowKit k)
        {
            // The slope's own: shaggy, in a hat, and waving
            Stakes(k, 1.4f, -0.8f, 0.8f);
            Draw(k, 0.10f, ShowLight.Ice, On, false, 0f, -1.45f, 0.12f, -0.35f, 0.12f, -0.3f, 1.35f, 0.3f, 1.35f, 0.35f, 0.12f, 1.45f, 0.12f, 1.2f, 1.1f, 1.6f, 1.2f, 1.35f, 2.1f, 1.8f, 2.3f, 1.45f, 3.3f, 1.35f, 4.0f);
            Draw(k, 0.10f, ShowLight.Ice, On, false, 0f, -1.45f, 0.12f, -1.2f, 1.1f, -1.6f, 1.2f, -1.35f, 2.1f, -1.8f, 2.3f, -1.45f, 3.3f);
            Draw(k, 0.10f, ShowLight.Ice, On, false, 0f, 1.35f, 4.0f, 0.9f, 4.35f, 1.3f, 4.6f, 1.0f, 5.0f, 1.2f, 5.35f, 0.6f, 5.75f, -0.6f, 5.75f, -1.2f, 5.35f, -1.0f, 5.0f, -1.3f, 4.6f, -0.9f, 4.35f, -1.35f, 4.0f);
            Draw(k, 0.10f, ShowLight.Ice, On, false, 0f, -1.35f, 4.0f, -1.95f, 3.7f, -1.9f, 3.2f, -2.35f, 2.9f, -2.2f, 2.3f, -2.5f, 1.85f, -1.95f, 1.75f);
            // The arm that waves
            Draw(k, 0.10f, ShowLight.Ice, WinkA, false, 0f, 1.35f, 4.0f, 2.2f, 4.2f, 2.1f, 5.5f, 2.5f, 5.75f);
            Draw(k, 0.10f, ShowLight.Ice, WinkB, false, 0f, 1.35f, 4.0f, 2.2f, 4.0f, 2.8f, 4.9f, 2.75f, 5.35f);
            Draw(k, 0.10f, ShowLight.Pink, 0, true, 0f, -0.75f, 5.8f, -0.55f, 6.6f, 0.55f, 6.6f, 0.75f, 5.8f, -0.75f, 5.8f);
            Draw(k, 0.08f, ShowLight.Warm, On, false, 0f, -0.45f, 4.75f, -0.15f, 4.55f, 0.15f, 4.55f, 0.45f, 4.75f);
            Draw(k, 0.09f, ShowLight.Gold, 0, true, 0f, -0.75f, 3.9f, -0.35f, 3.5f, 0.35f, 3.5f, 0.75f, 3.9f);
            foreach (float s in new[] { -1f, 1f }) k.Bulb(V(s * 0.42f, 5.15f, 0f), V(0f, 0f, 1f), 0.17f, ShowLight.Gold, On);
            k.Lamp(V(0f, 6.2f, 0f), 1.8f, ShowLight.Pink, On);
            k.Lamp(V(0f, 3f, 0f), 3.0f, ShowLight.Ice, On);
            k.Pool(0f, 0f, 4.2f, ShowLight.Ice, Slow);
        }

        private static void FigureBiscuit(LightShowKit k)
        {
            // A gingerbread fellow in a hurry
            Stakes(k, 1.3f, -0.6f, 0.6f);
            Draw(k, 0.11f, ShowLight.Orange, On, false, 0f, -0.55f, 4.0f, -2.0f, 4.35f, -2.2f, 3.55f, -0.95f, 3.0f, -1.0f, 1.95f, -1.75f, 0.55f, -0.95f, 0.2f, 0f, 1.5f, 0.95f, 0.2f, 1.75f, 0.55f, 1.0f, 1.95f, 0.95f, 3.0f, 2.2f, 3.55f, 2.0f, 4.35f, 0.55f, 4.0f);
            Ring(k, 0f, 4.95f, 1.05f, 1.02f, 0.11f, k.Light ? 8 : 11, ShowLight.Orange, On, false, -58f, 238f);
            foreach (float s in new[] { -1f, 1f })
            {
                Draw(k, 0.07f, ShowLight.Ice, 0, true, 0f, s * 1.55f, 4.15f, s * 1.75f, 3.9f, s * 1.6f, 3.65f);
                Draw(k, 0.07f, ShowLight.Ice, 0, true, 0f, s * 0.8f, 0.8f, s * 1.1f, 0.95f, s * 1.3f, 0.65f);
                k.Bulb(V(s * 0.38f, 5.2f, 0f), V(0f, 0f, 1f), 0.14f, ShowLight.Ice, On);
            }
            Draw(k, 0.08f, ShowLight.Ice, On, false, 0f, -0.45f, 4.75f, -0.18f, 4.5f, 0.18f, 4.5f, 0.45f, 4.75f);
            for (int i = 0; i < 3; i++) k.Bulb(V(0f, 3.6f - 0.62f * i, 0f), V(0f, 0f, 1f), 0.17f, i == 1 ? ShowLight.Green : ShowLight.Red, LightShowPalette.Twinkle + i);
            k.Lamp(V(0f, 4.9f, 0f), 2.2f, ShowLight.Orange, On);
            k.Lamp(V(0f, 2.7f, 0f), 2.4f, ShowLight.Orange, On);
            k.Pool(0f, 0f, 4f, ShowLight.Orange, Slow);
        }

        private static void FigureBells(LightShowKit k)
        {
            // Two of them, and they ring: the clapper is on one side and then on the other
            Stakes(k, 5.0f, -1.35f, 1.35f);
            foreach (float s in new[] { -1f, 1f })
            {
                k.B.Push().Translate(s * 1.35f, 4.9f, 0f).RotateZ(s * 16f);
                Draw(k, 0.10f, ShowLight.Gold, On, false, 0f, -1.4f, -3.0f, -1.05f, -2.3f, -0.85f, -0.9f, -0.4f, -0.25f, 0.4f, -0.25f, 0.85f, -0.9f, 1.05f, -2.3f, 1.4f, -3.0f, -1.4f, -3.0f);
                Draw(k, 0.08f, ShowLight.Red, 0, true, 0f, -0.95f, -1.75f, 0f, -1.5f, 0.95f, -1.75f);
                k.Rope(0.17f, ShowLight.Orange, WinkA, false, V(-0.35f, -3.05f, 0f), V(-0.55f, -3.5f, 0f));
                k.Rope(0.17f, ShowLight.Orange, WinkB, false, V(0.35f, -3.05f, 0f), V(0.55f, -3.5f, 0f));
                k.Lamp(V(0f, -1.8f, 0f), 2.5f, ShowLight.Gold, s > 0f ? WinkA : WinkB);
                k.B.Pop();
                Draw(k, 0.11f, ShowLight.Red, On, false, 0f, 0f, 5.1f, s * 1.3f, 5.85f, s * 1.3f, 4.85f, 0f, 5.1f, s * 0.75f, 4.1f);
            }
            k.Lamp(V(0f, 5.2f, 0f), 2.0f, ShowLight.Red, On);
            k.Pool(0f, 0f, 4f, ShowLight.Gold, Slow);
        }

        private static void FigureStocking(LightShowKit k)
        {
            Stakes(k, 5.0f, -0.6f, 0.4f);
            Draw(k, 0.11f, ShowLight.Red, On, false, 0f, -1.1f, 4.4f, -1.05f, 2.2f, -0.6f, 1.2f, 0.6f, 0.45f, 1.7f, 0.45f, 2.15f, 1.1f, 1.8f, 1.75f, 0.75f, 2.2f, 0.65f, 4.4f);
            Draw(k, 0.10f, ShowLight.Ice, 0, true, 0f, -1.4f, 4.4f, -1.4f, 5.15f, 0.95f, 5.15f, 0.95f, 4.4f, -1.4f, 4.4f);
            Draw(k, 0.08f, ShowLight.Green, On, false, 0f, 1.25f, 0.5f, 1.15f, 1.1f, 1.5f, 1.85f);
            Draw(k, 0.08f, ShowLight.Green, On, false, 0f, -1.05f, 2.3f, -0.45f, 2.15f, -0.5f, 1.15f);
            // What sticks out at the top: a cane and a gift
            Draw(k, 0.10f, ShowLight.Pink, 0, true, 0f, -0.75f, 5.2f, -0.75f, 6.1f, -1.0f, 6.45f, -1.4f, 6.4f, -1.5f, 6.0f);
            Draw(k, 0.09f, ShowLight.Blue, On, false, 0f, -0.2f, 5.2f, -0.2f, 6.1f, 0.75f, 6.1f, 0.75f, 5.2f);
            Draw(k, 0.08f, ShowLight.Gold, Slow, false, 0f, 0.27f, 5.2f, 0.27f, 6.1f, -0.05f, 6.45f, 0.27f, 6.1f, 0.6f, 6.45f);
            // Snowflakes on its leg
            for (int i = 0; i < 4; i++) k.Bulb(V(i % 2 == 0 ? -0.5f : 0.1f, 3.9f - 0.5f * i, 0f), V(0f, 0f, 1f), 0.13f, ShowLight.Ice, LightShowPalette.Twinkle + i);
            k.Lamp(V(-0.2f, 4.8f, 0f), 2.2f, ShowLight.Ice, On);
            k.Lamp(V(0.1f, 2.4f, 0f), 2.6f, ShowLight.Red, On);
            k.Pool(0f, 0f, 4f, ShowLight.Red, Slow);
        }

        private static void FigureOwl(LightShowKit k)
        {
            // It sits on a branch and winks, one eye and then the other
            Stakes(k, 1.2f, -1.6f, 1.6f);
            Draw(k, 0.12f, ShowLight.Orange, 0, true, 0f, -2.5f, 1.05f, -1.2f, 1.25f, 0.4f, 1.15f, 2.4f, 1.4f);
            Draw(k, 0.08f, ShowLight.Green, On, false, 0f, 1.6f, 1.3f, 2.0f, 2.0f, 2.35f, 1.65f, 1.6f, 1.3f);
            Ring(k, 0f, 3.35f, 1.5f, 2.05f, 0.10f, k.Light ? 10 : 14, ShowLight.Pink, On, false, 118f, 422f);
            Draw(k, 0.10f, ShowLight.Pink, On, false, 0f, -0.7f, 5.15f, -1.2f, 6.0f, -0.3f, 5.45f, 0.3f, 5.45f, 1.2f, 6.0f, 0.7f, 5.15f);
            foreach (float s in new[] { -1f, 1f })
            {
                Ring(k, s * 0.6f, 4.45f, 0.55f, 0.55f, 0.09f, k.Light ? 6 : 8, ShowLight.Gold, s > 0f ? WinkA : WinkB, false);
                k.Bulb(V(s * 0.52f, 4.45f, 0f), V(0f, 0f, 1f), 0.2f, ShowLight.Ice, s > 0f ? WinkA : WinkB);
                Draw(k, 0.09f, ShowLight.Blue, On, false, 0f, s * 1.35f, 3.9f, s * 0.75f, 3.0f, s * 1.1f, 1.95f);
                Draw(k, 0.09f, ShowLight.Orange, On, false, 0f, s * 0.35f, 1.4f, s * 0.6f, 1.05f);
            }
            Draw(k, 0.10f, ShowLight.Orange, On, false, 0f, -0.18f, 4.1f, 0f, 3.7f, 0.18f, 4.1f);
            for (int i = 0; i < 2; i++) Draw(k, 0.07f, ShowLight.Ice, i * 2, true, 0f, -0.5f, 3.1f - i * 0.6f, -0.25f, 2.85f - i * 0.6f, 0f, 3.1f - i * 0.6f, 0.25f, 2.85f - i * 0.6f, 0.5f, 3.1f - i * 0.6f);
            foreach (float s in new[] { -1f, 1f }) k.Lamp(V(s * 0.6f, 4.45f, 0f), 1.5f, ShowLight.Gold, s > 0f ? WinkA : WinkB);
            k.Lamp(V(0f, 3f, 0f), 2.6f, ShowLight.Pink, On);
            k.Pool(0f, 0f, 4f, ShowLight.Pink, Slow);
        }

        #endregion

        #region Pictures that move

        // Several figures side by side, lit one after the other: from the drive it is one that jumps
        private static void EdgeLeap(LightShowKit k, int variant)
        {
            switch (variant)
            {
                case 0: LeapBoarder(k); break;
                case 1: LeapDeer(k); break;
                default: LeapSnowball(k); break;
            }
        }

        private static void LeapBoarder(LightShowKit k)
        {
            Stakes(k, 3.4f, -4.9f, -1.7f, 1.7f, 4.9f);
            // Up one kicker, right round, and down the other
            Draw(k, 0.10f, ShowLight.Ice, On, false, 0f, -8f, 0.15f, -6.6f, 0.4f, -5.9f, 1.3f, -5.9f, 0.15f);
            Draw(k, 0.10f, ShowLight.Ice, On, false, 0f, 8f, 0.15f, 6.6f, 0.4f, 5.9f, 1.3f, 5.9f, 0.15f);
            float[] xs = { -4.9f, -1.7f, 1.7f, 4.9f }, ys = { 3.0f, 5.2f, 5.2f, 3.0f }, turned = { 18f, 115f, -115f, -18f };
            ShowLight[] coats = { ShowLight.Pink, ShowLight.Gold, ShowLight.Green, ShowLight.Pink };
            for (int i = 0; i < 4; i++)
            {
                int turn = i * 2;
                k.B.Push().Translate(xs[i], ys[i], 0f).RotateZ(turned[i]);
                Draw(k, 0.12f, ShowLight.Red, turn, false, 0f, -1.45f, -1.0f, -1.1f, -1.25f, 1.1f, -1.25f, 1.45f, -1.0f);
                Draw(k, 0.10f, ShowLight.Blue, turn, false, 0f, -0.6f, -1.2f, -0.75f, -0.5f, 0f, -0.1f, 0.75f, -0.5f, 0.6f, -1.2f);
                Draw(k, 0.12f, coats[i], turn, false, 0f, 0f, -0.1f, 0.1f, 0.9f);
                Draw(k, 0.09f, coats[i], turn, false, 0f, -1.15f, 1.0f, 0.1f, 0.75f, 1.0f, 0.1f);
                Ring(k, 0.15f, 1.3f, 0.34f, 0.34f, 0.09f, 6, ShowLight.Warm, turn, false);
                k.Lamp(V(0f, 0f, 0f), 2.6f, coats[i], turn);
                k.B.Pop();
            }
            // The way it flies
            for (int i = 0; i < 9; i++)
            {
                float t = (i + 0.5f) / 9f, x = -5.9f + 11.8f * t;
                k.Bulb(V(x, 1.5f + 2.1f * 4f * t * (1f - t), 0f), V(0f, 0f, 1f), 0.12f, ShowLight.Ice, i % 8);
            }
            k.Pool(-4f, 0f, 4.5f, ShowLight.Pink, 0);
            k.Pool(4f, 0f, 4.5f, ShowLight.Green, 5);
        }

        private static void LeapDeer(LightShowKit k)
        {
            Stakes(k, 2.6f, -5.2f, 5.2f);
            Stakes(k, 4.6f, -0.9f, 0.9f);
            // Over a fir
            Draw(k, 0.10f, ShowLight.Green, On, false, 0f, 0f, 3.5f, -0.9f, 2.3f, -0.45f, 2.3f, -1.3f, 1.2f, -0.6f, 1.2f, -1.7f, 0.15f, 1.7f, 0.15f, 0.6f, 1.2f, 1.3f, 1.2f, 0.45f, 2.3f, 0.9f, 2.3f, 0f, 3.5f);
            k.Star(V(0f, 3.75f, 0f), 0.36f, 0.1f, ShowLight.Gold, Slow);
            float[] xs = { -5.3f, 0f, 5.3f }, ys = { 2.3f, 5.4f, 2.3f }, turned = { 24f, 0f, -24f };
            for (int i = 0; i < 3; i++)
            {
                int turn = i * 3;
                k.B.Push().Translate(xs[i], ys[i], 0f).RotateZ(turned[i]);
                Draw(k, 0.10f, ShowLight.Warm, turn, false, 0f, -1.5f, 0.1f, -1.2f, 0.5f, 0.7f, 0.5f, 1.3f, 1.4f, 1.95f, 1.2f, 1.45f, 0.9f, 1.1f, 0f, -1.3f, -0.15f, -1.5f, 0.1f);
                Draw(k, 0.09f, ShowLight.Warm, turn, false, 0f, 1.0f, 0f, 1.75f, -0.15f, 1.5f, -0.75f);
                Draw(k, 0.09f, ShowLight.Warm, turn, false, 0f, -1.3f, -0.1f, -1.85f, -0.6f, -2.55f, -0.75f);
                Draw(k, 0.09f, ShowLight.Gold, turn, false, 0f, 1.25f, 1.4f, 0.85f, 2.05f, 1.1f, 2.5f);
                Draw(k, 0.08f, ShowLight.Gold, turn, false, 0f, 0.85f, 2.05f, 0.3f, 2.2f);
                k.Lamp(V(0f, 0.4f, 0f), 2.6f, ShowLight.Gold, turn);
                k.B.Pop();
            }
            k.Lamp(V(0f, 1.6f, 0f), 2.4f, ShowLight.Green, On);
            k.Pool(-4f, 0f, 4.5f, ShowLight.Gold, 0);
            k.Pool(4f, 0f, 4.5f, ShowLight.Gold, 6);
        }

        private static void LeapSnowball(LightShowKit k)
        {
            // One throws, the ball flies, and the snowman's hat goes up
            Stakes(k, 1.4f, -6.4f, -5.4f, 5.6f);
            Draw(k, 0.10f, ShowLight.Blue, On, false, 0f, -6.6f, 0.15f, -5.9f, 1.6f, -5.1f, 0.15f);
            Draw(k, 0.12f, ShowLight.Red, On, false, 0f, -5.9f, 1.6f, -6.3f, 2.2f, -6.0f, 3.1f, -5.4f, 2.9f, -5.5f, 1.7f, -5.9f, 1.6f);
            Ring(k, -5.6f, 3.65f, 0.48f, 0.48f, 0.09f, k.Light ? 6 : 8, ShowLight.Warm, On, false);
            Draw(k, 0.10f, ShowLight.Green, On, false, 0f, -6.15f, 3.95f, -5.5f, 4.75f, -5.1f, 3.95f);
            Draw(k, 0.10f, ShowLight.Red, WinkA, false, 0f, -5.8f, 2.9f, -7.0f, 3.2f, -7.4f, 4.0f);
            Draw(k, 0.10f, ShowLight.Red, WinkB, false, 0f, -5.6f, 2.8f, -4.5f, 3.1f, -3.8f, 3.4f);
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f, x = -3.2f + 6.9f * t, y = 3.6f + 1.9f * 4f * t * (1f - t);
                k.Shine(ShowLight.Ice, i);
                k.B.Push().Translate(x, y, 0f).Ball(0.24f, 0);
                k.B.Pop();
                if (i % 2 == 0) k.Lamp(V(x, y, 0f), 1.4f, ShowLight.Ice, i);
            }
            Ring(k, 5.6f, 1.25f, 1.3f, 1.15f, 0.10f, k.Light ? 8 : 12, ShowLight.Ice, On, false);
            Ring(k, 5.6f, 3.1f, 0.85f, 0.8f, 0.10f, k.Light ? 7 : 10, ShowLight.Ice, On, false);
            Draw(k, 0.09f, ShowLight.Orange, On, false, 0f, 5.5f, 3.2f, 4.7f, 3.05f);
            Draw(k, 0.10f, ShowLight.Gold, 7, false, 0f, 4.8f, 4.6f, 6.6f, 5.3f);
            Draw(k, 0.10f, ShowLight.Gold, 7, false, 0f, 5.1f, 4.8f, 4.75f, 5.85f, 5.8f, 6.3f, 6.2f, 5.15f);
            Draw(k, 0.10f, ShowLight.Red, 3, false, 0f, 4.7f, 3.95f, 6.5f, 3.95f);
            Draw(k, 0.10f, ShowLight.Red, 3, false, 0f, 5.05f, 3.95f, 5.05f, 4.9f, 6.15f, 4.9f, 6.15f, 3.95f);
            foreach (float s in new[] { -1f, 1f }) k.Bulb(V(5.5f + s * 0.27f, 3.4f, 0f), V(0f, 0f, 1f), 0.12f, ShowLight.Red, On);
            k.Lamp(V(-5.7f, 2.6f, 0f), 2.4f, ShowLight.Red, On);
            k.Lamp(V(5.6f, 2f, 0f), 2.8f, ShowLight.Ice, On);
            k.Pool(-5.5f, 0f, 4f, ShowLight.Red, Slow);
            k.Pool(5.5f, 0f, 4f, ShowLight.Ice, Slow);
        }

        private static void EdgeTrain(LightShowKit k)
        {
            // Engine, tender and two wagons drawn in one line each: x is the way it goes, the light runs back along it
            Stakes(k, 1.6f, -6.3f, -2.4f, 1.6f, 5.4f);
            Draw(k, 0.09f, ShowLight.Ice, 0, true, 0f, 8.0f, 0.2f, 5.4f, 0.2f, 2.7f, 0.2f, 0f, 0.2f, -2.7f, 0.2f, -5.4f, 0.2f, -8.0f, 0.2f);
            Draw(k, 0.11f, ShowLight.Red, On, false, 0f, 2.6f, 1.2f, 2.6f, 4.2f, 4.2f, 4.2f, 4.2f, 2.9f, 7.0f, 2.9f, 7.0f, 1.3f, 7.7f, 0.5f, 6.6f, 1.2f, 2.6f, 1.2f);
            Draw(k, 0.10f, ShowLight.Red, On, false, 0f, 2.3f, 4.35f, 4.5f, 4.35f);
            Draw(k, 0.10f, ShowLight.Gold, On, false, 0f, 6.1f, 2.95f, 5.85f, 4.0f, 6.75f, 4.0f, 6.5f, 2.95f);
            Draw(k, 0.09f, ShowLight.Gold, Slow, false, 0f, 3.0f, 3.0f, 3.0f, 3.8f, 3.8f, 3.8f, 3.8f, 3.0f, 3.0f, 3.0f);
            Draw(k, 0.08f, ShowLight.Gold, 0, true, 0f, 6.95f, 2.15f, 4.3f, 2.15f, 2.7f, 2.15f);
            k.Bulb(V(7.05f, 2.45f, 0f), V(1f, 0f, 0f), 0.26f, ShowLight.Warm, On);
            // Puffs, one after the other
            for (int i = 0; i < 3; i++)
            {
                float r = 0.42f + 0.2f * i;
                Ring(k, 5.9f - 1.35f * i, 4.75f + 0.75f * i, r, r * 0.85f, 0.08f, k.Light ? 6 : 8, ShowLight.Ice, i * 2, false);
            }
            ShowLight[] sides = { ShowLight.Green, ShowLight.Blue };
            for (int w = 0; w < 2; w++)
            {
                float x = -0.3f - 4.1f * w;
                Draw(k, 0.09f, ShowLight.Ice, On, false, 0f, x + 2.9f, 1.1f, x + 1.7f, 1.1f);
                Draw(k, 0.11f, sides[w], On, false, 0f, x + 1.7f, 1.1f, x + 1.7f, 2.6f, x - 1.7f, 2.6f, x - 1.7f, 1.1f, x + 1.7f, 1.1f);
                if (w == 0)
                {
                    // Gifts
                    Draw(k, 0.09f, ShowLight.Pink, Slow, false, 0f, x + 1.3f, 2.7f, x + 1.3f, 3.8f, x + 0.2f, 3.8f, x + 0.2f, 2.7f);
                    Draw(k, 0.09f, ShowLight.Gold, Slow, false, 0f, x - 0.1f, 2.7f, x - 0.1f, 4.2f, x - 1.3f, 4.2f, x - 1.3f, 2.7f);
                    Draw(k, 0.08f, ShowLight.Red, On, false, 0f, x - 0.7f, 2.7f, x - 0.7f, 4.2f, x - 1.05f, 4.65f, x - 0.7f, 4.2f, x - 0.35f, 4.65f);
                }
                else
                {
                    // A fir on its way home
                    Draw(k, 0.09f, ShowLight.Green, On, false, 0f, x + 1.2f, 2.7f, x + 0.5f, 3.6f, x + 0.85f, 3.6f, x, 4.8f, x - 0.85f, 3.6f, x - 0.5f, 3.6f, x - 1.2f, 2.7f);
                    k.Star(V(x, 5.0f, 0f), 0.36f, 0.1f, ShowLight.Gold, Slow);
                }
                foreach (float s in new[] { -1f, 1f }) Wheel(k, x + s * 1.0f, 0.5f);
                k.Lamp(V(x, 2.6f, 0f), 2.4f, sides[w], On);
            }
            Wheel(k, 3.3f, 0.75f);
            Wheel(k, 5.0f, 0.75f);
            Wheel(k, 6.4f, 0.45f);
            k.Lamp(V(7.3f, 2.45f, 0f), 2.6f, ShowLight.Warm, On);
            k.Lamp(V(4.0f, 2.4f, 0f), 2.8f, ShowLight.Red, On);
            k.Lamp(V(4.6f, 5.4f, 0f), 1.8f, ShowLight.Ice, 2);
            k.Pool(4.5f, 0f, 4.5f, ShowLight.Red, Slow);
            k.Pool(-3f, 0f, 4.5f, ShowLight.Blue, Slow);
        }

        // Light runs round it the way it turns
        private static void Wheel(LightShowKit k, float x, float radius)
        {
            k.Hoop(V(x, radius + 0.25f, 0f), V(1f, 0f, 0f), V(0f, -1f, 0f), radius, radius, 0.09f, k.Light ? 5 : 6, ShowLight.Gold, 0, true);
        }

        private static void EdgeWheel(LightShowKit k)
        {
            // Its rim is a chase of light, so it seems to turn; its seats swing where they are
            const float axle = WheelAxle, rim = WheelRadius;
            foreach (float z in new[] { -1f, 1f })
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    k.Stripes(V(s * 4.6f, 0f, z * 1.25f), V(0f, axle, z * 0.75f), 0.2f, k.Light ? 5 : 7, 4, ShowPaint.Red, ShowPaint.White);
                    k.Blob(ShowPaint.Snow, s * 4.6f, 0.05f, z * 1.25f, 0.8f, 0.45f, 0.8f, 0);
                }
                k.Hoop(V(0f, axle, z * 0.55f), V(1f, 0f, 0f), Vec3.Up, rim, rim, 0.12f, 16, ShowLight.Pink, 0, true);
                k.Hoop(V(0f, axle, z * 0.55f), V(1f, 0f, 0f), Vec3.Up, rim * 0.55f, rim * 0.55f, 0.09f, 8, ShowLight.Ice, 0, true);
            }
            k.Block(ShowPaint.DarkBlue, 0f, 0.35f, 0f, 10.4f, 0.5f, 3.4f);
            for (int i = 0; i < WheelSeats; i++)
            {
                float a = 2f * MathF.PI * (i + 0.5f) / WheelSeats, x = rim * MathF.Cos(a), y = axle + rim * MathF.Sin(a);
                // Spokes of two colours, one after the other
                k.Rope(0.09f, (i & 1) == 0 ? ShowLight.Gold : ShowLight.Green, i, false, V(0f, axle, 0f), V(x * 0.55f, axle + (y - axle) * 0.55f, 0f), V(x, y, 0f));
                k.Paint((i & 1) == 0 ? ShowPaint.Red : ShowPaint.Green);
                k.B.Push().Translate(x, y - 0.95f, 0f).TaperedBox(0.9f, 0.9f, 0.6f, 1.25f, 1.1f);
                k.B.Pop();
                k.Paint(ShowPaint.White);
                k.B.Push().Translate(x, y + 0.02f, 0f).Cone(0.8f, 0f, 0.4f, 4, false, false);
                k.B.Pop();
                k.Lamp(V(x, y - 0.3f, 0f), 2.2f, Many[i % Many.Length], i);
            }
            k.Star(V(0f, axle, -0.95f), 1.0f, 0.2f, ShowLight.Gold, On);
            k.Star(V(0f, axle, 0.95f), 1.0f, 0.2f, ShowLight.Gold, On);
            k.Lamp(V(0f, axle, 0f), 5f, ShowLight.Gold, Slow);
            foreach (float s in new[] { -1f, 1f }) k.Pool(s * 3f, 0f, 6f, s > 0f ? ShowLight.Pink : ShowLight.Gold, Slow);
        }

        #endregion

        #region Trees and arches of light

        private static void EdgeLightTree(LightShowKit k, int variant)
        {
            // Strings from a mast to a ring on the snow: a fir made of nothing but light
            ShowLight[][] sets = { Candy, Icy, Many, Golden, Sea };
            ShowLight[] colors = sets[variant % sets.Length];
            const float high = 9.2f, wide = 2.9f;
            k.Paint(ShowPaint.Steel);
            k.B.Tube(V(0f, -0.3f, 0f), V(0f, high, 0f), 0.08f, 0.06f, 3, false, false);
            // They hang a little: a tent's roof, not a cone
            float Reach(float t) => (1f - t) * (1f - 0.35f * t);
            int strings = k.Light ? 7 : 10;
            const int pieces = 3;
            var points = new Vec3[pieces + 1];
            for (int i = 0; i < strings; i++)
            {
                float a = 2f * MathF.PI * i / strings;
                for (int p = 0; p <= pieces; p++)
                {
                    float t = p / (float)pieces, r = wide * Reach(t);
                    points[p] = V(r * MathF.Cos(a), 0.1f + (high - 0.1f) * t, r * MathF.Sin(a));
                }
                // The light climbs, each string a turn behind the one beside it
                Tape(k, 0.09f, colors[i % colors.Length], i * 2 % LightShowPalette.Chase, true, V(MathF.Cos(a), 0.3f, MathF.Sin(a)), points);
            }
            // And a garland that winds up round them
            int steps = k.Light ? 14 : 20;
            var round = new Vec3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = 0.03f + 0.85f * i / steps, a = 2f * MathF.PI * 3f * i / steps, r = wide * Reach(t) + 0.1f;
                round[i] = V(r * MathF.Cos(a), 0.1f + (high - 0.1f) * t, r * MathF.Sin(a));
            }
            for (int i = 0; i < steps; i++) Tape(k, 0.11f, colors[(variant == 1 ? 2 : 1) % colors.Length], i % LightShowPalette.Chase, false, V(round[i].X + round[i + 1].X, 0f, round[i].Z + round[i + 1].Z).Normalized(), round[i], round[i + 1]);
            k.Star(V(0f, high + 0.45f, 0f), 0.85f, 0.2f, ShowLight.Gold, On);
            k.Lamp(V(0f, high + 0.45f, 0f), 2.8f, ShowLight.Gold, Slow);
            k.Lamp(V(0f, 2.2f, 0f), 3.4f, colors[0], Slow);
            k.Lamp(V(0f, 5.6f, 0f), 2.2f, colors[1 % colors.Length], Slow);
            k.Pool(0f, 0f, 5.5f, colors[0], Slow);
        }

        private static void EdgeGlowTree(LightShowKit k, int variant)
        {
            // Bare branches, wrapped to the last twig, with a blossom of light at every end
            ShowLight[] woods = { ShowLight.Warm, ShowLight.Ice, ShowLight.Pink, ShowLight.Blue }, buds = { ShowLight.Red, ShowLight.Blue, ShowLight.Gold, ShowLight.Pink };
            ShowLight wood = woods[variant % 4], bud = buds[variant % 4];
            k.Paint(ShowPaint.WoodDark);
            k.B.Tube(V(0f, -0.4f, 0f), V(0f, 0.6f, 0f), 0.4f, 0.27f, 5, false, false);
            Vec3 crown = V(0.12f, 3.0f, -0.05f);
            k.Rope(0.21f, wood, 0, true, V(0f, 0.55f, 0f), V(0.1f, 1.3f, 0.05f), V(-0.05f, 2.1f, 0f), crown);
            int limbs = k.Light ? 5 : 6;
            for (int i = 0; i < limbs; i++)
            {
                float a = 2f * MathF.PI * (i + 0.15f * (variant + 1)) / limbs, up = 1.55f + 0.5f * (i * 3 % limbs) / limbs;
                var way = V(MathF.Cos(a), 0f, MathF.Sin(a));
                Vec3 from = V(crown.X, 2.3f + 0.7f * (i * 2 % limbs) / limbs, crown.Z), elbow = from + way * 1.25f + V(0f, 0.95f * up, 0f), tip = elbow + way * 0.95f + V(0f, 1.0f * up, 0f);
                k.Rope(0.11f, wood, 3, true, from, elbow, tip);
                var side = V(-way.Z, 0f, way.X);
                Vec3 left = elbow + side * 0.95f + V(0f, 0.95f, 0f) + way * 0.35f, right = elbow - side * 0.85f + V(0f, 1.25f, 0f);
                Tape(k, 0.08f, wood, 5, false, way, left, elbow, right);
                Bud(k, tip, tip - crown, 0.15f, bud, LightShowPalette.Twinkle + i % LightShowPalette.Twinkles);
                foreach (Vec3 end in new[] { left, right }) k.Bulb(end, end - crown, 0.13f, bud, LightShowPalette.Twinkle + (i + 1) % LightShowPalette.Twinkles);
                if (i % 2 == 0) k.Lamp(tip, 1.9f, bud, LightShowPalette.Twinkle + i % LightShowPalette.Twinkles);
            }
            k.Lamp(V(0f, 4.6f, 0f), 3.6f, wood, Slow);
            k.Pool(0f, 0f, 4.5f, wood, Slow);
        }

        // Pointed both ways: from everywhere it is a gem
        private static void Bud(LightShowKit k, Vec3 at, Vec3 outward, float size, ShowLight light, int turn)
        {
            k.Bulb(at, outward, size, light, turn);
            k.Bulb(at, outward * -1f, size, light, turn);
        }

        private static void EdgeArcade(LightShowKit k, int variant)
        {
            // A little tunnel of its own that leads off from the drive (along z): four hoops with a star over the first and the last
            ShowLight[] ropes = { ShowLight.Red, ShowLight.Blue, ShowLight.Gold, ShowLight.Pink }, others = { ShowLight.Green, ShowLight.Ice, ShowLight.Pink, ShowLight.Ice };
            ShowLight one = ropes[variant % 4], two = others[variant % 4];
            int pieces = k.Light ? 8 : 10;
            for (int i = 0; i < 4; i++)
            {
                float z = -4.2f + 2.8f * i;
                ShowLight light = (i & 1) == 0 ? one : two;
                // Pointed at the top, as a church's window is
                var points = new Vec3[pieces + 1];
                for (int p = 0; p <= pieces; p++)
                {
                    float t = p / (float)pieces, a = MathF.PI * t, x = -3.3f * MathF.Cos(a);
                    points[p] = V(x, 4.6f * MathF.Pow(MathF.Max(0f, MathF.Sin(a)), 0.72f) + 0.8f * MathF.Max(0f, 1f - MathF.Abs(x) / 1.3f), z);
                }
                Tape(k, 0.13f, light, i * 2, false, V(0f, 0f, 1f), points);
                k.Lamp(V(0f, 5.1f, z), 1.8f, light, i * 2);
                if (i % 2 == 0) foreach (float s in new[] { -1f, 1f }) k.Lamp(V(s * 2.9f, 2.6f, z), 1.8f, light, i * 2);
            }
            foreach (float z in new[] { -4.2f, 4.2f }) k.Star(V(0f, 6.0f, z), 0.6f, 0.15f, ShowLight.Gold, On);
            k.Pool(0f, -2.5f, 4.2f, one, 0);
            k.Pool(0f, 2.5f, 4.2f, two, 4);
        }

        private static void EdgeString(LightShowKit k, int variant)
        {
            // A string of coloured globes from pole to pole, along z; the next one takes over where this one ends
            ShowLight[] colors = variant % 2 == 0 ? Many : Golden;
            const float half = 6f, high = 5.2f;
            foreach (float z in new[] { -half, half })
            {
                k.Paint(ShowPaint.WoodDark);
                k.B.Tube(V(0f, -0.3f, z), V(0f, high, z), 0.10f, 0.07f, 3, false, false);
                Bud(k, V(0f, high + 0.2f, z), Vec3.Up, 0.2f, ShowLight.Warm, On);
            }
            k.Lamp(V(0f, high + 0.2f, -half), 1.7f, ShowLight.Warm, On);
            int globes = k.Light ? 7 : 11;
            Vec3 last = V(0f, high - 0.1f, -half);
            for (int i = 0; i <= globes; i++)
            {
                float t = (i + 1f) / (globes + 1f);
                Vec3 at = V(0f, high - 0.1f - 1.15f * 4f * t * (1f - t), -half + 2f * half * t);
                k.Paint(ShowPaint.Black);
                if (i % 3 == 2 || i == globes)
                {
                    k.B.Tube(last, at, 0.025f, 0.025f, 3, false, false);
                    last = at;
                }
                if (i == globes) break;
                k.Bulb(at - V(0f, 0.02f, 0f), V(0f, -1f, 0f), 0.17f, colors[i % colors.Length], i % LightShowPalette.Chase);
                if (i % 5 == 2) k.Lamp(at - V(0f, 0.2f, 0f), 1.5f, colors[i % colors.Length], i % LightShowPalette.Chase);
            }
        }

        private static void EdgeStars(LightShowKit k, int variant)
        {
            // Shooting stars on poles, a tail of light behind each
            ShowLight[] tails = { ShowLight.Ice, ShowLight.Pink, ShowLight.Orange };
            ShowLight tail = tails[variant % 3];
            float way = (variant & 1) == 0 ? 1f : -1f;
            float[] xs = { -1.5f, 0.4f, 1.9f }, ys = { 5.2f, 8.2f, 6.2f }, sizes = { 0.75f, 1.15f, 0.6f };
            for (int i = 0; i < 3; i++)
            {
                float x = way * xs[i], y = ys[i], r = sizes[i];
                k.Paint(ShowPaint.Steel);
                k.B.Tube(V(x, -0.3f, 0.05f), V(x, y - 0.4f * r, 0.05f), 0.07f, 0.05f, 3, false, false);
                k.Star(V(x, y, 0f), r, r * 0.2f, ShowLight.Gold, LightShowPalette.Twinkle + i);
                foreach (float off in new[] { -0.32f, 0.05f, 0.42f })
                {
                    Vec3 from = V(x - way * 0.6f * r, y + off * r + 0.1f, 0f), to = from + V(-way * (off == 0.05f ? 2.3f : 1.6f) * r, 0.85f * r + off * 0.5f * r, 0f);
                    Tape(k, 0.07f, tail, i * 2, true, V(0f, 0f, 1f), from, Vec3.Lerp(from, to, 0.5f), to);
                }
                k.Lamp(V(x, y, 0f), 1.0f + 1.5f * r, ShowLight.Gold, LightShowPalette.Twinkle + i);
            }
            k.Pool(0f, 0f, 3.8f, tail, Slow);
        }

        private static void EdgeBushes(LightShowKit k, int variant)
        {
            // Three round bushes under a net of lights
            ShowLight[][] sets = { Many, Icy, Berry, Golden };
            ShowLight[] colors = sets[variant % sets.Length];
            float[] xs = { -1.35f, 0.15f, 1.5f }, zs = { 0.1f, -0.25f, 0.2f }, rs = { 0.8f, 1.0f, 0.7f };
            for (int i = 0; i < 3; i++)
            {
                float r = rs[i];
                k.Paint(i == 1 ? ShowPaint.Hedge : ShowPaint.HedgeDark);
                k.B.Push().Translate(xs[i], r * 0.55f, zs[i]).Scale(r, r * 0.85f, r).Ball(1f, 0);
                k.B.Pop();
                k.B.Push().Translate(xs[i], r * 0.55f, zs[i]);
                k.Wrap(r, r * 0.85f, r, 2.6f, i == 1 ? 16 : 11, 0.12f, colors, 0, 0.9f, -0.2f);
                k.B.Pop();
                k.Lamp(V(xs[i], r, zs[i] + r * 0.6f), 1.3f, colors[i % colors.Length], LightShowPalette.Twinkle + i);
            }
            k.Pool(0f, 0f, 3.2f, colors[0], Slow);
        }

        #endregion

        #region Sweets, houses and snow people

        private static void EdgeCandy(LightShowKit k, int variant)
        {
            // Lollipops as high as a door, and gumdrops at their feet
            ShowLight[] rims = { ShowLight.Pink, ShowLight.Green, ShowLight.Orange };
            ShowPaint[] sweets = { ShowPaint.Pink, ShowPaint.Green, ShowPaint.Orange };
            float[] xs = { -1.3f, 0.2f, 1.45f }, ys = { 2.4f, 3.5f, 2.0f }, rs = { 0.72f, 0.95f, 0.6f };
            const int wedges = 8;
            for (int i = 0; i < 3; i++)
            {
                int c = (i + variant) % 3;
                var middle = V(xs[i], ys[i], 0f);
                k.Paint(ShowPaint.White);
                k.B.Tube(V(xs[i], -0.2f, 0f), middle, 0.07f, 0.07f, 3, false, false);
                for (int w = 0; w < wedges; w++)
                {
                    k.Paint((w & 1) == 0 ? sweets[c] : ShowPaint.White);
                    float a0 = 2f * MathF.PI * w / wedges, a1 = 2f * MathF.PI * (w + 1) / wedges, r = rs[i];
                    Vec3 a = middle + V(r * MathF.Cos(a0), r * MathF.Sin(a0), 0f), b = middle + V(r * MathF.Cos(a1), r * MathF.Sin(a1), 0f);
                    foreach (float f in new[] { -1f, 1f }) k.B.Triangle(middle + V(0f, 0f, f * 0.14f), a, b, V(0f, 0f, f));
                }
                Ring(k, xs[i], ys[i], rs[i], rs[i], 0.075f, wedges, rims[c], 0, true);
                k.Lamp(middle, 1.2f + rs[i], rims[c], Slow);
            }
            for (int i = 0; i < 4; i++)
            {
                k.Shine(Many[(i + variant) % Many.Length], LightShowPalette.Twinkle + i);
                k.B.Push().Translate(-1.9f + 1.25f * i, 0f, 0.55f + 0.2f * (i % 2)).Cone(0.36f, 0.16f, 0.5f, 5, true, false);
                k.B.Pop();
            }
            k.Pool(0f, 0.5f, 3.4f, rims[variant % 3], Slow);
        }

        private static void EdgeGingerHouse(LightShowKit k, int variant)
        {
            // Walls of gingerbread, icing that drips from the eaves, gumdrops along the ridge. The front is the gable (+z)
            ShowPaint[] roofs = { ShowPaint.Snow, ShowPaint.Pink, ShowPaint.DarkRed };
            const float w = 4.4f, d = 3.8f, h = 2.5f, ridge = 5.1f, front = d * 0.5f;
            k.Blob(ShowPaint.Snow, 0f, 0f, 0f, 3.2f, 0.45f, 2.7f, 1, 0.05f, 61);
            k.Block(ShowPaint.Plank, 0f, h * 0.5f, 0f, w, h, d);
            foreach (float s in new[] { -1f, 1f })
            {
                k.Paint(ShowPaint.Plank);
                k.B.Triangle(V(-w * 0.5f, h, s * front), V(w * 0.5f, h, s * front), V(0f, ridge - 0.15f, s * front), V(0f, 0f, s));
                k.Paint(roofs[variant % 3]);
                Slab(k, V(s * (w * 0.5f + 0.45f), h - 0.45f, -front - 0.35f), V(0f, ridge, -front - 0.35f), V(0f, ridge, front + 0.35f), V(s * (w * 0.5f + 0.45f), h - 0.45f, front + 0.35f), 0.24f, V(s, 1f, 0f));
                // The icing: a line of light down the gable, and drops along the eaves
                k.Rope(0.10f, ShowLight.Warm, On, false, V(s * (w * 0.5f + 0.45f), h - 0.4f, front + 0.42f), V(0f, ridge + 0.1f, front + 0.42f));
                k.Line(new[] { V(s * (w * 0.5f + 0.46f), h - 0.4f, front + 0.3f), V(s * (w * 0.5f + 0.46f), h - 0.4f, -front - 0.3f) }, V(s * 0.6f, -0.8f, 0f), 0.62f, 0.13f, Many, 0f, 0);
                k.Line(new[] { V(s * w * 0.5f, h + 0.02f, front + 0.5f), V(0f, ridge - 0.3f, front + 0.5f) }, V(0f, 0f, 1f), 0.62f, 0.14f, Many, 0f, 3);
                // Canes for doorposts, windows with a bar across
                k.Stripes(V(s * 0.72f, 0f, front + 0.2f), V(s * 0.72f, 1.85f, front + 0.2f), 0.11f, 4, 4, ShowPaint.Red, ShowPaint.White);
                k.Shine(ShowLight.Warm, s > 0f ? On : Slow);
                k.B.Push().Translate(s * 1.5f, 1.45f, front + 0.03f).Box(0.75f, 0.8f, 0.08f);
                k.B.Pop();
                k.Block(ShowPaint.White, s * 1.5f, 1.45f, front + 0.08f, 0.09f, 0.8f, 0.06f);
                k.Block(ShowPaint.Snow, s * 1.5f, 0.98f, front + 0.12f, 1.0f, 0.14f, 0.22f);
                k.Lamp(V(s * 1.5f, 1.45f, front + 0.4f), 1.6f, ShowLight.Warm, On);
            }
            k.Block(ShowPaint.WoodDark, 0f, 0.85f, front + 0.05f, 1.15f, 1.7f, 0.12f);
            k.Bulb(V(0.36f, 0.9f, front + 0.12f), V(0f, 0f, 1f), 0.08f, ShowLight.Gold, On);
            // A star over the door
            k.Star(V(0f, 3.2f, front + 0.04f), 0.55f, 0.12f, ShowLight.Red, Slow);
            for (int i = 0; i < 5; i++)
            {
                k.Shine(Many[(i + variant) % Many.Length], LightShowPalette.Twinkle + i % LightShowPalette.Twinkles);
                k.B.Push().Translate(0f, ridge + 0.3f, -front + i * d / 4f).Ball(0.24f, 0);
                k.B.Pop();
            }
            k.Stripes(V(1.25f, 3.6f, -0.9f), V(1.25f, 5.3f, -0.9f), 0.27f, 4, 5, ShowPaint.White, ShowPaint.Red);
            k.Lamp(V(0f, ridge, front), 2.4f, ShowLight.Gold, Slow);
            k.Pool(0f, front + 1f, 4.5f, ShowLight.Warm, On);
        }

        private static void EdgeSnowFamily(LightShowKit k, int variant)
        {
            // Four of them in a row, large to small, a string of lights in their hands, and the dog
            float[] xs = { -2.7f, -0.75f, 0.95f, 2.3f }, sizes = { 1f, 0.88f, 0.62f, 0.48f };
            ShowPaint[] scarves = { ShowPaint.Red, ShowPaint.Purple, ShowPaint.Green, ShowPaint.Orange };
            for (int i = 0; i < 4; i++)
            {
                float s = sizes[i], x = xs[i];
                int c = (i + variant) % 4;
                k.B.Push().Translate(x, 0f, i % 2 * 0.25f).Scale(s);
                k.Blob(ShowPaint.Snow, 0f, 0.95f, 0f, 1.15f, 1.05f, 1.1f, i < (k.Light ? 1 : 2) ? 1 : 0, 0.02f, 62 + i);
                k.Blob(ShowPaint.Snow, 0f, 2.55f, 0f, 0.82f, 0.78f, 0.8f, i < (k.Light ? 1 : 2) ? 1 : 0, 0.02f, 66 + i);
                k.Paint(scarves[c]);
                k.B.Tube(V(0f, 1.74f, 0f), V(0f, 2.08f, 0f), 0.86f, 0.74f, 7, false, false);
                k.Block(scarves[c], 0.32f, 1.45f, 0.95f, 0.3f, 0.75f, 0.14f);
                k.Shine(ShowLight.Orange, On);
                k.B.Tube(V(0f, 2.55f, 0.7f), V(0.03f, 2.48f, 1.4f), 0.12f, 0.02f, 4);
                k.Paint(ShowPaint.Black);
                foreach (float e in new[] { -1f, 1f }) k.B.Tube(V(e * 0.27f, 2.78f, 0.6f), V(e * 0.3f, 2.8f, 0.86f), 0.11f, 0.07f, 4, false, true);
                if (i == 0)
                {
                    k.Limb(ShowPaint.Black, V(0f, 3.12f, 0f), V(0f, 3.22f, 0f), 0.95f, 0.95f, 9);
                    k.B.Tube(V(0f, 3.22f, 0f), V(0f, 4.2f, 0f), 0.58f, 0.64f, 9, false, true);
                    k.Hoop(V(0f, 3.4f, 0f), V(1f, 0f, 0f), V(0f, 0f, 1f), 0.65f, 0.65f, 0.08f, 8, ShowLight.Red, 0, true);
                }
                else
                {
                    // Knitted, with a bobble that shines
                    k.Paint(scarves[(c + 1) % 4]);
                    k.B.Tube(V(0f, 2.98f, 0f), V(0f, 3.75f, 0f), 0.72f, 0.18f, 7, false, false);
                    k.Shine(Many[i], Slow);
                    k.B.Push().Translate(0f, 3.88f, 0f).Ball(0.25f, 0);
                    k.B.Pop();
                    k.Lamp(V(0f, 3.88f, 0f), 1.5f, Many[i], Slow);
                }
                for (int b = 0; b < 2; b++) k.Bulb(V(0f, 1.45f - b * 0.45f, 1.02f + b * 0.06f), V(0f, 0f, 1f), 0.13f, Many[(i + b) % Many.Length], LightShowPalette.Twinkle + b);
                k.B.Pop();
            }
            k.Line(new[] { V(-3.75f, 2.1f, 0.6f), V(-1.7f, 1.95f, 0.95f), V(0.1f, 1.6f, 1.0f), V(1.65f, 1.15f, 0.95f), V(2.95f, 1.0f, 0.6f) }, V(0f, -0.3f, 1f), 0.45f, 0.12f, Many, 0.18f, 6);
            // The dog has the end of the string
            k.Blob(ShowPaint.Snow, 3.7f, 0.42f, 0.4f, 0.34f, 0.36f, 0.55f, 0);
            k.Blob(ShowPaint.Snow, 3.62f, 0.95f, 0.8f, 0.28f, 0.27f, 0.32f, 0);
            foreach (float e in new[] { -1f, 1f }) k.Blob(ShowPaint.WoodDark, 3.62f + e * 0.25f, 0.98f, 0.72f, 0.08f, 0.24f, 0.14f, 0);
            k.Blob(ShowPaint.Black, 3.6f, 0.95f, 1.13f, 0.07f, 0.06f, 0.05f, 0);
            k.Lamp(V(-2.7f, 3.5f, 0.6f), 1.7f, ShowLight.Red, Slow);
            k.Pool(-1.4f, 0.8f, 4.5f, ShowLight.Ice, Slow);
            k.Pool(2.4f, 0.8f, 3.5f, ShowLight.Pink, Slow);
        }

        private static void EdgeSnowGlobe(LightShowKit k)
        {
            // A shaken globe: ribs of light for the glass, a cottage and a fir in it, and the flakes still falling
            const float y = 4.1f, r = 2.9f;
            k.Limb(ShowPaint.DarkRed, V(0f, -0.1f, 0f), V(0f, 1.05f, 0f), 2.85f, 2.3f, 12);
            k.Limb(ShowPaint.Gold, V(0f, 1.05f, 0f), V(0f, 1.35f, 0f), 2.4f, 2.2f, 12);
            k.Line(RoundPoints(0.55f, 2.72f, 8), V(0f, 0.3f, 1f), 0.75f, 0.15f, Many, 0f, 5);
            k.Blob(ShowPaint.Snow, 0f, 1.75f, 0f, 2.0f, 0.75f, 2.0f, 1, 0.05f, 71);
            int ribs = k.Light ? 3 : 4, pieces = k.Light ? 9 : 12;
            for (int i = 0; i < ribs; i++)
            {
                float a = MathF.PI * i / ribs;
                k.Hoop(V(0f, y, 0f), V(MathF.Cos(a), 0f, MathF.Sin(a)), Vec3.Up, r, r, 0.05f, pieces, ShowLight.Ice, On, false, -68f, 248f);
            }
            k.Hoop(V(0f, y, 0f), V(1f, 0f, 0f), V(0f, 0f, 1f), r, r, 0.05f, pieces, ShowLight.Blue, 0, true);
            // Inside
            k.Block(ShowPaint.Red, -0.65f, 2.85f, 0f, 1.3f, 1.1f, 1.2f);
            k.Paint(ShowPaint.Snow);
            foreach (float s in new[] { -1f, 1f }) Slab(k, V(-0.65f + s * 0.95f, 3.25f, -0.8f), V(-0.65f, 4.2f, -0.8f), V(-0.65f, 4.2f, 0.8f), V(-0.65f + s * 0.95f, 3.25f, 0.8f), 0.14f, V(s, 1f, 0f));
            k.Shine(ShowLight.Warm, Slow);
            foreach (float s in new[] { -1f, 1f }) k.B.Push().Translate(-0.65f + s * 0.33f, 2.9f, 0.62f).Box(0.38f, 0.45f, 0.06f).Pop();
            for (int i = 0; i < 2; i++)
            {
                k.Paint(ShowPaint.Needle);
                k.B.Push().Translate(1.0f, 2.35f + 0.85f * i, 0.1f).Cone(0.78f - 0.25f * i, 0f, 1.35f, 6, true, false);
                k.B.Pop();
            }
            k.WrapTube(V(1.0f, 2.45f, 0.1f), V(1.0f, 4.3f, 0.1f), 0.78f, 0.1f, 2.5f, 12, 0.10f, Many, 0);
            k.Star(V(1.0f, 4.65f, 0.1f), 0.28f, 0.08f, ShowLight.Gold, On);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 2.4f, up = -0.35f + 1.05f * (i * 5 % 12) / 12f, at = r * 0.82f * MathF.Sqrt(MathF.Max(0f, 1f - up * up)) * (0.55f + 0.45f * (i % 3) / 2f);
                k.Bulb(V(at * MathF.Cos(a), y + r * 0.82f * up, at * MathF.Sin(a)), V(0f, -1f, 0.2f), 0.09f, ShowLight.Ice, LightShowPalette.Twinkle + i % LightShowPalette.Twinkles);
            }
            k.Limb(ShowPaint.Gold, V(0f, y + r - 0.05f, 0f), V(0f, y + r + 0.3f, 0f), 0.22f, 0.1f, 5);
            k.Lamp(V(0f, y, 0f), 4.6f, ShowLight.Ice, Slow);
            k.Lamp(V(-0.65f, 2.9f, 0.9f), 1.8f, ShowLight.Warm, On);
            k.Lamp(V(1.0f, 4.65f, 0.2f), 1.3f, ShowLight.Gold, On);
            k.Pool(0f, 0f, 5.5f, ShowLight.Ice, Slow);
        }

        private static Vec3[] RoundPoints(float y, float r, int count)
        {
            var points = new Vec3[count + 1];
            for (int i = 0; i <= count; i++) points[i] = V(r * MathF.Cos(2f * MathF.PI * i / count), y, r * MathF.Sin(2f * MathF.PI * i / count));
            return points;
        }

        private static void EdgeBaubles(LightShowKit k, int variant)
        {
            // Three that rolled off some giant's tree
            ShowPaint[] glass = { ShowPaint.Red, ShowPaint.Blue, ShowPaint.Green, ShowPaint.Purple };
            ShowLight[] bands = { ShowLight.Gold, ShowLight.Ice, ShowLight.Red, ShowLight.Pink };
            float[] xs = { -1.75f, 0.75f, 2.35f }, zs = { -0.2f, 0.1f, 0.75f }, rs = { 1.1f, 1.5f, 0.75f }, lean = { 24f, -14f, 52f };
            for (int i = 0; i < 3; i++)
            {
                int c = (i + variant) % 4;
                float r = rs[i];
                k.B.Push().Translate(xs[i], r * 0.94f, zs[i]).RotateZ(lean[i]).RotateX(18f);
                k.Paint(glass[c]);
                k.B.Ball(r, 1);
                int pieces = k.Light ? 8 : 10;
                var zig = new Vec3[pieces + 1];
                for (int p = 0; p <= pieces; p++)
                {
                    float a = 2f * MathF.PI * p / pieces, up = (p & 1) == 0 ? 0.26f : -0.26f, at = r * 1.02f;
                    zig[p] = V(at * MathF.Cos(a), r * up, at * MathF.Sin(a));
                }
                k.Rope(0.065f + 0.02f * r, bands[c], 0, true, zig);
                k.Hoop(V(0f, r * 0.5f, 0f), V(1f, 0f, 0f), V(0f, 0f, 1f), r * 0.9f, r * 0.9f, 0.05f, 8, bands[c], On, false);
                if (i == 1) k.Hoop(V(0f, -r * 0.5f, 0f), V(1f, 0f, 0f), V(0f, 0f, 1f), r * 0.9f, r * 0.9f, 0.05f, 8, bands[c], On, false);
                k.Limb(ShowPaint.Gold, V(0f, r * 0.94f, 0f), V(0f, r * 1.2f, 0f), r * 0.24f, r * 0.24f, 7);
                k.Lamp(V(0f, 0.2f * r, 0f), 1.2f + r * 1.1f, bands[c], Slow);
                k.B.Pop();
            }
            k.Pool(0.3f, 0f, 4.4f, bands[(1 + variant) % 4], Slow);
        }

        #endregion
    }
}
