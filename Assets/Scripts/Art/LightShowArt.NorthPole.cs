using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>Santa's North Pole, the back half of the light show. The workshop looks along +z like everything else.</summary>
    public static partial class LightShowArt
    {
        /// <summary>The workshop's walls, from end to end, front to back and up to the eaves (m); and its floor over the snow at its middle.</summary>
        public const float ShopWide = 22f, ShopDeep = 11f, ShopHigh = 6.4f;

        /// <summary>Where the workshop's cogs turn (its own space) and how large they are, and where the belt of gifts runs, from in the wall to the packing machine (BeltIn behind the front wall).</summary>
        public const float CogY = 8.6f, CogRadius = 1.9f, SmallCogX = 3f, SmallCogUp = -0.5f, SmallCogRadius = 1.15f, BeltY = 1.15f, BeltFrom = 9.5f, BeltTo = 19.5f, GiftPitch = 2f, BeltIn = 1.6f;
        public const int CogTeeth = 14, SmallCogTeeth = 8;

        /// <summary>The giant tree: how high the tip of its star is, how far its lowest branches reach and how thick the trunk is (m).</summary>
        public const float TreeHigh = 29f, TreeReach = 7.6f, TreeTrunk = 0.95f, StarAt = TreeHigh - 2.1f;

        /// <summary>The striped pole (m).</summary>
        public const float PoleHigh = 15f, PoleRadius = 0.62f;

        private static void PoleWorkshop(LightShowKit k)
        {
            const float w = ShopWide, d = ShopDeep, h = ShopHigh, front = d * 0.5f;
            // Stone under it, for the hill falls away
            k.Block(ShowPaint.Stone, 0f, -1.2f, 0f, w + 0.8f, 3.2f, d + 0.8f);
            // Walls of planks, a white frame, corner posts like sticks of rock
            k.Block(ShowPaint.Red, 0f, 0.4f + h * 0.5f, 0f, w, h, d);
            foreach (float x in new[] { -w * 0.5f, w * 0.5f })
            {
                foreach (float z in new[] { -front, front }) k.Stripes(V(x, 0.4f, z), V(x, 0.4f + h, z), 0.34f, 6, 5, ShowPaint.White, ShowPaint.DarkRed);
            }
            k.Block(ShowPaint.White, 0f, 0.4f + h, front + 0.05f, w, 0.35f, 0.2f);
            k.Block(ShowPaint.White, 0f, 3.75f, front + 0.05f, w, 0.18f, 0.16f);

            // The roof: ridge along x, thick with snow, and a gable with the cogs in the middle of the front
            const float eave = 0.4f + h, ridge = eave + 4.6f, over = 0.9f;
            Roof(k, ShowPaint.Snow, w * 0.5f + over, front + over, eave, ridge, 0.55f);
            Roof(k, ShowPaint.Plank, w * 0.5f + over * 0.7f, front + over * 0.7f, eave - 0.18f, ridge - 0.4f, 0.3f);
            foreach (float s in new[] { -1f, 1f })
            {
                k.Paint(ShowPaint.Red);
                k.B.Triangle(V(s * w * 0.5f, eave, -front), V(s * w * 0.5f, eave, front), V(s * w * 0.5f, ridge - 0.3f, 0f), V(s, 0f, 0f));
            }
            const float gable = 4.4f, gz = front + 0.6f, peak = 12.6f;
            k.Block(ShowPaint.Red, 0f, eave + 0.6f, gz * 0.5f, gable * 2f, 3.4f, gz);
            k.Paint(ShowPaint.Red);
            k.B.Triangle(V(-gable, eave + 2.3f, gz), V(gable, eave + 2.3f, gz), V(0f, peak, gz), V(0f, 0f, 1f));
            foreach (float s in new[] { -1f, 1f })
            {
                k.Paint(ShowPaint.Snow);
                Vec3 a = V(s * (gable + 0.8f), eave + 1.85f, gz + 0.7f), b = V(0f, peak + 0.35f, gz + 0.7f), c = V(0f, peak + 0.35f, 0f), e = V(s * (gable + 0.8f), eave + 1.85f, 0f);
                Slab(k, a, b, c, e, 0.45f, V(s * 0.6f, 1f, 0f));
                k.Rope(0.10f, ShowLight.Gold, LightShowPalette.Steady, false, a - V(0f, 0.3f, -0.06f), b - V(0f, 0.3f, -0.06f));
                k.Line(new[] { a - V(0f, 0.32f, -0.12f), b - V(0f, 0.32f, -0.12f) }, V(0f, -0.4f, 1f), k.Light ? 0.8f : 0.7f, 0.19f, Many, 0f, 3);
            }

            // Windows, two rows: somebody is always still at work
            foreach (float y in new[] { 2.3f, 5.25f })
            {
                foreach (float x in new[] { -9.1f, -6.6f, 6.6f, 9.1f }) Window(k, x, y, front, 1.55f, 1.6f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -2.7f, 2.7f })
                {
                    k.B.Push().RotateY(s * 90f);
                    Window(k, -s * z, 3.2f, w * 0.5f, 1.7f, 1.9f);
                    k.B.Pop();
                }
            }

            // The door, under a porch on two canes
            k.Block(ShowPaint.Green, 0f, 2.0f, front + 0.06f, 3.0f, 3.2f, 0.2f);
            k.Shine(ShowLight.Warm, LightShowPalette.Breathe);
            foreach (float x in new[] { -0.7f, 0.7f }) k.B.Push().Translate(x, 2.5f, front + 0.14f).Box(0.95f, 1.5f, 0.1f).Pop();
            k.Lamp(V(0f, 2.4f, front + 0.6f), 4.2f, ShowLight.Warm, LightShowPalette.Breathe);
            k.Block(ShowPaint.Stone, 0f, 0.1f, front + 1.4f, 5.0f, 0.9f, 2.6f);
            foreach (float s in new[] { -1f, 1f }) k.Stripes(V(s * 2.2f, 0.5f, front + 2.3f), V(s * 2.2f, 4.1f, front + 2.3f), 0.2f, 6, 5, ShowPaint.Red, ShowPaint.White);
            k.Paint(ShowPaint.Snow);
            k.B.Push().Translate(0f, 4.1f, front + 1.4f).TaperedBox(5.6f, 3.2f, 0.7f, 4.6f, 2.2f);
            k.B.Pop();

            // The name, on the board between the rows of windows
            k.Block(ShowPaint.DarkBlue, 0f, 5.75f, gz + 0.08f, 9.3f, 1.5f, 0.14f);
            k.B.Push().Translate(0f, 5.75f, gz + 0.2f).RotateY(180f);
            k.Letters("TOY WORKSHOP", 0.112f, ShowLight.Gold, LightShowPalette.Steady);
            k.B.Pop();
            k.Line(new[] { V(-4.55f, 5.0f, gz + 0.18f), V(-4.55f, 6.5f, gz + 0.18f), V(4.55f, 6.5f, gz + 0.18f), V(4.55f, 5.0f, gz + 0.18f), V(-4.55f, 5.0f, gz + 0.18f) }, V(0f, 0f, 1f), 0.5f, 0.14f, Many, 0f, 6);

            // The plate behind the cogs
            k.Limb(ShowPaint.Cream, V(0f, CogY, gz), V(0f, CogY, gz + 0.1f), CogRadius + 0.45f, CogRadius + 0.45f, 16);

            // Lights along the eaves, dripping
            foreach (float s in new[] { -1f, 1f })
            {
                float x0 = s * (gable + 0.9f), x1 = s * (w * 0.5f + over);
                k.Line(new[] { V(x0, eave - 0.25f, front + over), V(x1, eave - 0.25f, front + over), V(x1, eave - 0.25f, -front - over) }, V(0f, -0.5f, 1f), 0.7f, 0.19f, Many, 0f, 3);
                k.Line(new[] { V(s * 1.0f, ridge + 0.42f, 0f), V(s * (w * 0.5f + over), ridge + 0.42f, 0f) }, V(0f, 1f, 0f), 0.75f, 0.18f, Golden, 0f, 3);
                int drops = k.Light ? 3 : 6;
                for (int i = 0; i < drops; i++) Icicle(k, V(x0 + (x1 - x0) * (i + 0.5f) / drops, eave - 0.35f, front + over), 0.8f + 0.35f * (i * 5 % 3), i * 3);
            }

            // Chimneys: one of brick, one like a sweet
            k.Block(ShowPaint.DarkRed, -7f, ridge + 0.4f, -1.6f, 1.5f, 3.4f, 1.5f);
            k.Block(ShowPaint.Snow, -7f, ridge + 2.2f, -1.6f, 1.8f, 0.4f, 1.8f);
            k.Stripes(V(7f, ridge - 1.4f, -1.4f), V(7f, ridge + 2.6f, -1.4f), 0.5f, 6, 8, ShowPaint.White, ShowPaint.Green);
            for (int i = 0; i < 3; i++)
            {
                float r = 0.6f + i * 0.28f;
                k.Blob(ShowPaint.SnowShade, -7f + i * 0.7f, ridge + 3.4f + i * 1.25f, -1.6f, r, r * 0.8f, r, 1, 0.1f, 90 + i);
            }

            // The belt from the wall to the machine that ties the ribbons
            k.Block(ShowPaint.Black, (BeltFrom + BeltTo) * 0.5f, BeltY - 0.14f, front - BeltIn, BeltTo - BeltFrom, 0.2f, 1.5f);
            for (float x = BeltFrom + 2.2f; x < BeltTo; x += 2f) k.Block(ShowPaint.Steel, x, -0.1f, front - BeltIn, 0.2f, 2.3f, 1.2f);
            k.Block(ShowPaint.Black, w * 0.5f + 0.03f, 1.95f, front - BeltIn, 0.1f, 1.7f, 1.8f);
            k.B.Push().Translate(BeltTo + 1.1f, 0f, front - BeltIn);
            k.Block(ShowPaint.Blue, 0f, 1.2f, 0f, 2.8f, 4.0f, 2.8f);
            k.Block(ShowPaint.Snow, 0f, 3.3f, 0f, 3.1f, 0.35f, 3.1f);
            k.Limb(ShowPaint.Gold, V(0f, 3.4f, 0f), V(0f, 4.6f, 0f), 0.3f, 0.75f, 8);
            for (int i = 0; i < 3; i++)
            {
                k.Shine(Many[i], i * 3);
                k.B.Push().Translate(-0.8f + i * 0.8f, 2.3f, 1.45f).Ball(0.24f, 0);
                k.B.Pop();
                k.Lamp(V(-0.8f + i * 0.8f, 2.3f, 1.7f), 1.1f, Many[i], i * 3);
            }
            k.B.Pop();

            k.Pool(0f, front + 4.5f, 8f, ShowLight.Warm, LightShowPalette.Breathe);
            k.Pool(-8f, front + 3f, 6f, ShowLight.Warm, LightShowPalette.Steady);
            k.Pool(8f, front + 3f, 6f, ShowLight.Warm, LightShowPalette.Steady);
        }

        private static void Roof(LightShowKit k, ShowPaint paint, float halfX, float halfZ, float eave, float ridge, float thick)
        {
            k.Paint(paint);
            foreach (float s in new[] { -1f, 1f })
            {
                Slab(k, V(-halfX, eave - 0.3f, s * halfZ), V(-halfX, ridge, 0f), V(halfX, ridge, 0f), V(halfX, eave - 0.3f, s * halfZ), thick, V(0f, 1f, s * 0.7f));
            }
        }

        // A plate through four corners, thick metres up from them
        private static void Slab(LightShowKit k, Vec3 a, Vec3 b, Vec3 c, Vec3 d, float thick, Vec3 outward)
        {
            var up = V(0f, thick, 0f);
            Vec3 middle = (a + b + c + d) * 0.25f + up * 0.5f;
            Face(k, a + up, b + up, c + up, d + up, outward);
            Face(k, a, b, c, d, outward * -1f);
            Face(k, a, b, b + up, a + up, (a + b) * 0.5f - middle);
            Face(k, b, c, c + up, b + up, (b + c) * 0.5f - middle);
            Face(k, c, d, d + up, c + up, (c + d) * 0.5f - middle);
            Face(k, d, a, a + up, d + up, (d + a) * 0.5f - middle);
        }

        private static void Face(LightShowKit k, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            k.B.Triangle(a, b, c, outward);
            k.B.Triangle(a, c, d, outward);
        }

        // A lit window in the wall at z = at, a white frame and snow on its sill
        private static void Window(LightShowKit k, float x, float y, float at, float wide, float high)
        {
            k.Shine(ShowLight.Warm, ((int)MathF.Round(x * 3f + y * 7f) & 3) == 0 ? LightShowPalette.Breathe : LightShowPalette.Steady);
            k.B.Push().Translate(x, y, at + 0.03f).Box(wide, high, 0.08f);
            k.B.Pop();
            k.Block(ShowPaint.White, x, y, at + 0.09f, 0.12f, high, 0.08f);
            k.Block(ShowPaint.White, x, y, at + 0.09f, wide, 0.12f, 0.08f);
            foreach (float s in new[] { -1f, 1f }) k.Block(ShowPaint.Green, x + s * (wide * 0.5f + 0.2f), y, at + 0.06f, 0.36f, high + 0.2f, 0.12f);
            k.Block(ShowPaint.Snow, x, y - high * 0.5f - 0.1f, at + 0.2f, wide + 0.5f, 0.22f, 0.42f);
            k.Lamp(V(x, y, at + 0.4f), 2.3f, ShowLight.Warm, LightShowPalette.Steady);
        }

        /// <summary>A cog that turns on the workshop: flat on z, its middle at the origin.</summary>
        private static void PoleCog(LightShowKit k, float radius, int teeth, ShowPaint paint, ShowLight light)
        {
            k.Limb(paint, V(0f, 0f, 0f), V(0f, 0f, 0.22f), radius * 0.82f, radius * 0.82f, 16);
            for (int i = 0; i < teeth; i++)
            {
                k.B.Push().RotateZ(360f * i / teeth);
                k.Block(paint, 0f, radius * 0.9f, 0.11f, radius * 0.24f, radius * 0.24f, 0.22f);
                k.Bulb(V(0f, radius * 0.66f, 0.23f), V(0f, 0f, 1f), 0.12f, light, i % LightShowPalette.Chase);
                k.B.Pop();
            }
            k.Limb(ShowPaint.Red, V(0f, 0f, 0.2f), V(0f, 0f, 0.36f), radius * 0.28f, radius * 0.24f, 8);
        }

        /// <summary>The gifts on the belt, GiftPitch apart from x = 0 on: moved on by a pitch they look as they did.</summary>
        private static void PoleBeltGifts(LightShowKit k)
        {
            int count = (int)((BeltTo - BeltFrom) / GiftPitch);
            for (int i = 0; i < count; i++) GiftAt(k, i * GiftPitch, 0f, 0f, 20f, 0.95f, 0.8f, ShowPaint.Green, ShowPaint.Red, ShowLight.Red, false);
        }

        private static void PoleStriped(LightShowKit k)
        {
            // Stripes that climb round it: eight strips, each a corner further round at every step up
            int sides = 8, steps = k.Light ? 10 : 14;
            const float high = PoleHigh - 1.4f, foot = 0.5f;
            for (int j = 0; j < steps; j++)
            {
                float y0 = foot + (high - foot) * j / steps, y1 = foot + (high - foot) * (j + 1) / steps;
                for (int i = 0; i < sides; i++)
                {
                    k.Paint(i % 4 < 2 ? ShowPaint.Red : ShowPaint.White);
                    Vec3 a = Round(i + j, y0), b = Round(i + 1 + j, y0), c = Round(i + 2 + j, y1), d = Round(i + 1 + j, y1);
                    Face(k, a, b, c, d, a + c - V(0f, y0 + y1, 0f));
                }
            }
            Vec3 Round(int i, float y)
            {
                float a = 2f * MathF.PI * i / sides;
                return V(PoleRadius * MathF.Cos(a), y, PoleRadius * MathF.Sin(a));
            }

            k.Blob(ShowPaint.Snow, 0f, 0.2f, 0f, 2.2f, 0.9f, 2.2f, 1, 0.08f, 95);
            k.Limb(ShowPaint.Gold, V(0f, high - 0.1f, 0f), V(0f, high + 0.25f, 0f), 0.95f, 0.75f, 10);
            k.Shine(ShowLight.Gold, LightShowPalette.Breathe);
            k.B.Push().Translate(0f, high + 0.95f, 0f).Ball(0.95f, 1);
            k.B.Pop();
            k.Lamp(V(0f, high + 0.95f, 0f), 5f, ShowLight.Gold, LightShowPalette.Breathe);
            k.WrapTube(V(0f, 1f, 0f), V(0f, high - 0.6f, 0f), PoleRadius + 0.03f, PoleRadius + 0.03f, 8f, 64, 0.15f, Candy, 3);
            // Two rings round its foot, one light chasing the other
            k.Hoop(V(0f, 0.75f, 0f), V(1f, 0f, 0f), V(0f, 0f, 1f), 2.3f, 2.3f, 0.10f, 16, ShowLight.Red, 0, true);
            k.Hoop(V(0f, 1.15f, 0f), V(1f, 0f, 0f), V(0f, 0f, -1f), 1.7f, 1.7f, 0.10f, 16, ShowLight.Green, 0, true);
            // The sign that says where one is
            k.B.Push().Translate(0f, 4.6f, -PoleRadius - 0.1f).RotateZ(-6f);
            k.Block(ShowPaint.Plank, 0f, 0f, 0f, 4.4f, 1.0f, 0.16f);
            k.Block(ShowPaint.Snow, 0f, 0.56f, 0f, 4.5f, 0.16f, 0.34f);
            k.B.Translate(0f, -0.02f, -0.12f);
            k.Letters("NORTH POLE", 0.07f, ShowLight.Ice, LightShowPalette.Steady);
            k.B.Pop();
            k.Pool(0f, 0f, 7f, ShowLight.Red, LightShowPalette.BlinkA);
            k.Pool(0f, 0f, 7f, ShowLight.Green, LightShowPalette.BlinkB);
        }

        private static void PoleTree(LightShowKit k)
        {
            k.Limb(ShowPaint.WoodDark, V(0f, -1.5f, 0f), V(0f, 5f, 0f), TreeTrunk, TreeTrunk * 0.8f, 9);
            const int tiers = 7;
            int sides = k.Light ? 10 : 15;
            float top = TreeHigh - 3.4f, from = 2.6f;
            for (int i = 0; i < tiers; i++)
            {
                float t = i / (float)tiers, y = from + (top - from) * t * 0.96f, r = TreeReach * (1f - t) * (1f - 0.12f * t) + 0.7f, high = (top - from) / tiers * 1.9f;
                float yEnd = MathF.Min(top, y + high);
                Tier(k, (i & 1) == 0 ? ShowPaint.Needle : ShowPaint.NeedleDark, y, yEnd, r, r * 0.18f, sides, i * 13f, 0.75f);
                // Snow along the ends of the branches
                Tier(k, ShowPaint.Snow, y + high * 0.24f, y + high * 0.62f, r * 0.80f, r * 0.42f, sides, i * 13f + 9f, 0.55f);

                // Garland: a string of bulbs round every tier, a second higher up, the light running round
                int bulbs = (int)(r * (k.Light ? 4.4f : 5.4f)) + 8;
                Ring(k, y + 0.1f, r * 1.0f, bulbs, 0.23f, Many, i);
                Ring(k, y + high * 0.44f, r * 0.68f, bulbs * 2 / 3, 0.19f, Golden, i + 3);

                // Baubles as large as beach balls, and the odd candle
                int balls = Math.Max(3, (int)(r * 1.1f));
                for (int b = 0; b < balls; b++)
                {
                    float a = 2f * MathF.PI * (b + 0.35f * i) / balls;
                    ShowLight light = Many[(b + i) % Many.Length];
                    k.Shine(light, LightShowPalette.Twinkle + (b + i) % LightShowPalette.Twinkles);
                    var at = V(r * 0.86f * MathF.Cos(a), y + high * 0.06f, r * 0.86f * MathF.Sin(a));
                    k.B.Push().Translate(at.X, at.Y - 0.25f, at.Z).Ball(0.42f - 0.02f * i, k.Light || i > 2 ? 0 : 1);
                    k.B.Pop();
                    k.Lamp(at, 2.2f, light, LightShowPalette.Twinkle + (b + i) % LightShowPalette.Twinkles);
                }
            }

            // The star one steers by
            k.Star(V(0f, StarAt, 0f), 2.3f, 0.55f, ShowLight.Gold, LightShowPalette.Steady);
            k.B.Push().Translate(0f, StarAt, 0f).RotateY(90f);
            k.Star(Vec3.Zero, 1.6f, 0.4f, ShowLight.Gold, LightShowPalette.Steady);
            k.B.Pop();
            k.Lamp(V(0f, StarAt, 0f), 9f, ShowLight.Gold, LightShowPalette.Breathe);
            foreach (ShowLight light in new[] { ShowLight.Red, ShowLight.Green, ShowLight.Blue }) k.Pool(0f, 0f, 13f, light, (int)light * 3 % LightShowPalette.Chase);
        }

        // One tier of branches: a cone whose rim goes in and out
        private static void Tier(LightShowKit k, ShowPaint paint, float y0, float y1, float r0, float r1, int sides, float turned, float jag)
        {
            k.Paint(paint);
            for (int i = 0; i < sides * 2; i++)
            {
                Vec3 a = Rim(i), b = Rim(i + 1), c = Up(i), d = Up(i + 1);
                Vec3 o = V(a.X + b.X, r0, a.Z + b.Z);
                k.B.Triangle(a, b, d, o);
                k.B.Triangle(a, d, c, o);
                if (paint != ShowPaint.Snow) k.B.Triangle(a, b, V(0f, y0 + 0.5f, 0f), V(0f, -1f, 0f));
            }
            Vec3 Rim(int i)
            {
                float a = (turned + 180f * i / sides) * MathF.PI / 180f, r = r0 * ((i & 1) == 0 ? 1f : 0.84f);
                return V(r * MathF.Cos(a), y0 + ((i & 1) == 0 ? 0f : 0.35f * jag), r * MathF.Sin(a));
            }
            Vec3 Up(int i)
            {
                float a = (turned + 180f * i / sides) * MathF.PI / 180f;
                return V(r1 * MathF.Cos(a), y1, r1 * MathF.Sin(a));
            }
        }

        private static void Ring(LightShowKit k, float y, float r, int count, float size, ShowLight[] colors, int first)
        {
            if (k.Light) count = count * 3 / 5;
            for (int i = 0; i < count; i++)
            {
                float a = 2f * MathF.PI * i / count;
                Vec3 n = V(MathF.Cos(a), 0.15f, MathF.Sin(a));
                ShowLight light = colors[(i + first) % colors.Length];
                k.Bulb(V(n.X * r, y, n.Z * r), n, size, light, (i + first) % LightShowPalette.Chase);
                if (i % 4 == 0) k.Lamp(V(n.X * (r + 0.2f), y, n.Z * (r + 0.2f)), 1.7f, light, (i + first) % LightShowPalette.Chase);
            }
        }

        private static void PoleSleigh(LightShowKit k)
        {
            // The sleigh round the origin, its team of four in pairs before it (+z)
            foreach (float s in new[] { -1f, 1f })
            {
                k.Paint(ShowPaint.Gold);
                Vec3[] runner = { V(s * 0.95f, 0.16f, -2.1f), V(s * 0.95f, 0.16f, 1.6f), V(s * 0.95f, 0.45f, 2.3f), V(s * 0.95f, 1.15f, 2.55f), V(s * 0.95f, 1.45f, 2.15f) };
                for (int i = 0; i + 1 < runner.Length; i++) k.B.Tube(runner[i], runner[i + 1], 0.09f, 0.09f, 5);
                foreach (float z in new[] { -1.5f, 0f, 1.3f }) k.B.Tube(V(s * 0.95f, 0.2f, z), V(s * 0.85f, 0.75f, z), 0.06f, 0.06f, 4);

                // Its sides, curled at both ends, outlined in light
                Vec3[] rim = { V(s * 1.05f, 2.75f, -2.35f), V(s * 1.05f, 2.35f, -1.7f), V(s * 1.05f, 1.75f, -0.6f), V(s * 1.05f, 1.6f, 0.6f), V(s * 1.05f, 1.95f, 1.6f), V(s * 1.05f, 2.4f, 2.0f) };
                k.Paint(ShowPaint.Red);
                Vec3 low0 = V(s * 0.9f, 0.7f, -1.7f), low1 = V(s * 0.9f, 0.7f, 1.5f);
                for (int i = 0; i + 1 < rim.Length; i++)
                {
                    Vec3 a = rim[i], b = rim[i + 1];
                    Vec3 c = Vec3.Lerp(low0, low1, i / 5f), d = Vec3.Lerp(low0, low1, (i + 1) / 5f);
                    Face(k, a, b, d, c, V(s, 0f, 0f));
                    Face(k, a - V(s * 0.12f, 0f, 0f), b - V(s * 0.12f, 0f, 0f), d - V(s * 0.12f, 0f, 0f), c - V(s * 0.12f, 0f, 0f), V(-s, 0f, 0f));
                }
                k.Rope(0.075f, ShowLight.Gold, 0, true, rim);
                k.Rope(0.06f, ShowLight.Gold, 0, true, V(s * 1.0f, 0.72f, -1.8f), V(s * 1.0f, 0.72f, -0.7f), V(s * 1.0f, 0.72f, 0.5f), V(s * 1.0f, 0.72f, 1.6f));
                k.Lamp(V(s * 1.1f, 1.7f, 0f), 1.8f, ShowLight.Gold, 3);

                // Lanterns before
                k.Limb(ShowPaint.Black, V(s * 0.95f, 2.0f, 1.7f), V(s * 0.95f, 2.7f, 1.85f), 0.05f, 0.05f, 4);
                k.Shine(ShowLight.Warm, LightShowPalette.Steady);
                k.B.Push().Translate(s * 0.95f, 2.9f, 1.9f).Ball(0.2f, 0);
                k.B.Pop();
                k.Lamp(V(s * 0.95f, 2.9f, 1.9f), 1.7f, ShowLight.Warm, LightShowPalette.Steady);
            }
            k.Block(ShowPaint.DarkRed, 0f, 0.78f, -0.1f, 1.85f, 0.18f, 3.2f);
            k.Block(ShowPaint.Red, 0f, 1.35f, 1.55f, 1.9f, 1.25f, 0.14f);
            // The bench, buttoned in green, and the sack behind it
            k.Block(ShowPaint.Green, 0f, 1.25f, 0.05f, 1.8f, 0.8f, 0.9f);
            k.Block(ShowPaint.Green, 0f, 2.0f, -0.45f, 1.85f, 1.5f, 0.28f);
            k.Blob(ShowPaint.Plank, 0f, 2.0f, -1.45f, 0.95f, 1.25f, 0.8f, 1, 0.06f, 97);
            GiftAt(k, -0.4f, 2.75f, -1.45f, 20f, 0.75f, 0.65f, ShowPaint.Blue, ShowPaint.White, ShowLight.Ice, true);
            GiftAt(k, 0.42f, 2.7f, -1.3f, -25f, 0.65f, 0.8f, ShowPaint.Purple, ShowPaint.Gold, ShowLight.Gold, true);

            for (int row = 0; row < 2; row++)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    k.B.Push().Translate(s * 0.85f, 0f, 4.6f + row * 2.9f);
                    TeamDeer(k, row == 1 && s > 0f, (row * 2 + (s > 0f ? 1 : 0)) * 2);
                    k.B.Pop();
                }
                // The trace between the pair, with bells
                k.Rope(0.05f, ShowLight.Red, 0, true, V(0f, 1.35f, 2.4f + row * 2.9f), V(0f, 1.3f, 3.4f + row * 2.9f), V(0f, 1.3f, 4.4f + row * 2.9f), V(0f, 1.35f, 5.4f + row * 2.9f));
            }
            k.Pool(0f, 0f, 5f, ShowLight.Gold, LightShowPalette.Steady);
            k.Pool(0f, 6f, 5f, ShowLight.Red, LightShowPalette.Breathe);
        }

        // A reindeer of flesh and fur, standing ready; red has the nose for foggy nights
        private static void TeamDeer(LightShowKit k, bool red, int turn)
        {
            k.Blob(ShowPaint.Fur, 0f, 1.35f, 0f, 0.42f, 0.44f, 0.88f, 1);
            k.Limb(ShowPaint.Fur, V(0f, 1.5f, 0.6f), V(0f, 2.15f, 1.0f), 0.26f, 0.17f, 6);
            k.Blob(ShowPaint.Fur, 0f, 2.25f, 1.2f, 0.18f, 0.19f, 0.34f, 0);
            k.Blob(ShowPaint.Cream, 0f, 1.62f, 0.72f, 0.28f, 0.34f, 0.26f, 0);
            k.Blob(ShowPaint.White, 0f, 1.55f, -0.9f, 0.14f, 0.2f, 0.14f, 0);
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float z in new[] { 0.55f, -0.6f })
                {
                    k.Limb(ShowPaint.FurDark, V(s * 0.24f, 1.15f, z), V(s * 0.24f, 0f, z + 0.05f), 0.10f, 0.07f, 4);
                }
                k.Limb(ShowPaint.Cream, V(s * 0.08f, 2.4f, 1.05f), V(s * 0.42f, 2.95f, 0.85f), 0.045f, 0.03f, 4);
                k.Limb(ShowPaint.Cream, V(s * 0.42f, 2.95f, 0.85f), V(s * 0.38f, 3.3f, 1.05f), 0.03f, 0.015f, 3);
                k.Limb(ShowPaint.Cream, V(s * 0.28f, 2.72f, 0.92f), V(s * 0.3f, 2.95f, 1.25f), 0.03f, 0.015f, 3);
                k.Blob(ShowPaint.Black, s * 0.14f, 2.32f, 1.34f, 0.04f, 0.05f, 0.05f, 0);
            }
            // The blanket and a collar of bells
            k.Limb(ShowPaint.Red, V(0f, 1.38f, -0.32f), V(0f, 1.38f, 0.3f), 0.47f, 0.47f, 8);
            for (int i = 0; i < 5; i++)
            {
                float a = MathF.PI * (0.1f + 0.2f * i);
                k.Bulb(V(0.27f * MathF.Cos(a), 1.72f - 0.14f * MathF.Sin(a), 0.8f + 0.14f * MathF.Sin(a)), V(MathF.Cos(a), 0f, MathF.Sin(a)), 0.07f, ShowLight.Gold, (turn + i) % LightShowPalette.Chase);
            }
            if (red)
            {
                k.Shine(ShowLight.Red, LightShowPalette.Breathe);
                k.B.Push().Translate(0f, 2.22f, 1.56f).Ball(0.12f, 1);
                k.B.Pop();
                k.Lamp(V(0f, 2.22f, 1.6f), 1.9f, ShowLight.Red, LightShowPalette.Breathe);
            }
            else k.Blob(ShowPaint.Black, 0f, 2.22f, 1.54f, 0.07f, 0.06f, 0.06f, 0);
        }

        private static void PoleStable(LightShowKit k)
        {
            // Three boxes open to the front (+z), two heads out to see who comes
            const float w = 9f, d = 4.4f, h = 2.9f;
            k.Block(ShowPaint.Stone, 0f, -0.8f, 0f, w + 0.3f, 1.8f, d + 0.3f);
            k.Block(ShowPaint.WoodDark, 0f, h * 0.5f + 0.1f, -0.5f, w, h, d - 1f);
            for (int i = 0; i <= 3; i++) k.Block(ShowPaint.Wood, -w * 0.5f + i * w / 3f, h * 0.5f + 0.1f, d * 0.5f - 0.5f, 0.32f, h, 1.1f);
            for (int i = 0; i < 3; i++)
            {
                float x = -w * 0.5f + (i + 0.5f) * w / 3f;
                k.Block(ShowPaint.Red, x, 0.75f, d * 0.5f - 0.05f, w / 3f - 0.36f, 1.2f, 0.14f);
                foreach (float s in new[] { -1f, 1f })
                {
                    k.Paint(ShowPaint.White);
                    k.B.Push().Translate(x, 0.75f, d * 0.5f + 0.04f).RotateZ(s * 25f).Box(2.5f, 0.13f, 0.06f);
                    k.B.Pop();
                }
                k.Shine(ShowLight.Warm, LightShowPalette.Breathe);
                k.B.Push().Translate(x, 2.55f, d * 0.5f - 0.35f).Ball(0.17f, 0);
                k.B.Pop();
                k.Lamp(V(x, 2.4f, d * 0.5f), 2.3f, ShowLight.Warm, LightShowPalette.Breathe);
                if (i == 1)
                {
                    k.Blob(ShowPaint.Straw, x, 1.35f, d * 0.5f - 0.4f, 1.0f, 0.55f, 0.5f, 1, 0.15f, 101);
                    continue;
                }
                k.Limb(ShowPaint.Fur, V(x, 1.2f, d * 0.5f - 0.5f), V(x, 1.95f, d * 0.5f + 0.15f), 0.28f, 0.19f, 6);
                k.Blob(ShowPaint.Fur, x, 2.05f, d * 0.5f + 0.38f, 0.2f, 0.21f, 0.38f, 1);
                k.Blob(ShowPaint.Black, x, 2.02f, d * 0.5f + 0.74f, 0.08f, 0.07f, 0.06f, 0);
                foreach (float s in new[] { -1f, 1f })
                {
                    k.Limb(ShowPaint.Cream, V(x + s * 0.09f, 2.2f, d * 0.5f + 0.22f), V(x + s * 0.5f, 2.62f, d * 0.5f + 0.3f), 0.05f, 0.03f, 4);
                    k.Limb(ShowPaint.Cream, V(x + s * 0.3f, 2.42f, d * 0.5f + 0.26f), V(x + s * 0.28f, 2.68f, d * 0.5f + 0.5f), 0.03f, 0.015f, 3);
                    k.Blob(ShowPaint.Black, x + s * 0.16f, 2.13f, d * 0.5f + 0.52f, 0.045f, 0.055f, 0.05f, 0);
                }
            }
            foreach (float s in new[] { -1f, 1f })
            {
                k.Paint(ShowPaint.WoodDark);
                k.B.Triangle(V(s * w * 0.5f, h, d * 0.5f - 1f), V(s * w * 0.5f, h, -d * 0.5f), V(s * w * 0.5f, h + 1.7f, -d * 0.5f), V(s, 0f, 0f));
            }
            // A roof that slopes to the front, a sign and a string along the eave
            k.Paint(ShowPaint.Snow);
            Slab(k, V(-w * 0.5f - 0.5f, h + 0.1f, d * 0.5f + 0.6f), V(-w * 0.5f - 0.5f, h + 1.7f, -d * 0.5f - 0.2f), V(w * 0.5f + 0.5f, h + 1.7f, -d * 0.5f - 0.2f), V(w * 0.5f + 0.5f, h + 0.1f, d * 0.5f + 0.6f), 0.4f, V(0f, 1f, 0.3f));
            k.Line(new[] { V(-w * 0.5f - 0.5f, h + 0.05f, d * 0.5f + 0.64f), V(w * 0.5f + 0.5f, h + 0.05f, d * 0.5f + 0.64f) }, V(0f, -0.6f, 1f), 0.42f, 0.14f, Many, 0f, 4);
            k.Block(ShowPaint.Green, 0f, h + 1.0f, d * 0.5f + 0.5f, 4.2f, 0.95f, 0.14f);
            k.B.Push().Translate(0f, h + 1.0f, d * 0.5f + 0.61f).RotateY(180f);
            k.Letters("REINDEER", 0.083f, ShowLight.Warm, LightShowPalette.Steady);
            k.B.Pop();
            k.Limb(ShowPaint.Straw, V(w * 0.5f + 0.2f, 0.55f, 1.2f), V(w * 0.5f + 1.5f, 0.55f, 1.2f), 0.55f, 0.55f, 9);
            k.Pool(0f, d * 0.5f + 1.5f, 5f, ShowLight.Warm, LightShowPalette.Breathe);
        }

        private static void PoleMailbox(LightShowKit k)
        {
            k.Stripes(V(0f, 0f, 0f), V(0f, 1.6f, 0f), 0.22f, 4, 7, ShowPaint.White, ShowPaint.Red);
            // The box, round on top, its mouth to the front
            k.Block(ShowPaint.Red, 0f, 2.25f, 0f, 1.7f, 1.4f, 2.1f);
            k.Limb(ShowPaint.Red, V(0f, 2.95f, -1.05f), V(0f, 2.95f, 1.05f), 0.85f, 0.85f, 12);
            k.Blob(ShowPaint.Snow, 0f, 3.75f, 0f, 0.7f, 0.22f, 1.05f, 1, 0.05f, 103);
            k.Block(ShowPaint.Black, 0f, 2.75f, 1.05f, 1.2f, 0.34f, 0.08f);
            // Letters nobody has had the time to take out
            float[] turns = { -12f, 7f, 24f, -30f };
            for (int i = 0; i < 4; i++)
            {
                k.B.Push().Translate(-0.42f + i * 0.28f, 2.82f + (i & 1) * 0.08f, 1.2f + 0.05f * i).RotateZ(turns[i]);
                k.Block(i % 2 == 0 ? ShowPaint.White : ShowPaint.Cream, 0f, 0f, 0f, 0.5f, 0.34f, 0.5f);
                k.B.Pop();
            }
            foreach (float x in new[] { -1.0f, 1.2f, 0.4f }) k.Block(ShowPaint.White, x, 0.06f, 1.5f + x * 0.3f, 0.5f, 0.05f, 0.34f);
            k.Shine(ShowLight.Green, LightShowPalette.BlinkA);
            k.B.Push().Translate(0.95f, 3.35f, 0.4f).Box(0.1f, 0.9f, 0.12f).Translate(0f, 0.35f, 0.28f).Box(0.1f, 0.34f, 0.5f);
            k.B.Pop();
            k.Lamp(V(0.95f, 3.7f, 0.6f), 1.3f, ShowLight.Green, LightShowPalette.BlinkA);
            k.Hoop(V(0f, 2.95f, 1.08f), V(1f, 0f, 0f), Vec3.Up, 0.87f, 0.87f, 0.06f, 10, ShowLight.Gold, 0, true, 0f, 180f);
            k.Block(ShowPaint.Plank, 0f, 4.55f, 0.1f, 3.4f, 0.85f, 0.12f);
            foreach (float s in new[] { -1f, 1f }) k.Limb(ShowPaint.WoodDark, V(s * 0.7f, 3.4f, 0f), V(s * 1.1f, 4.4f, 0f), 0.06f, 0.06f, 4);
            k.B.Push().Translate(0f, 4.55f, 0.2f).RotateY(180f);
            k.Letters("LETTERS", 0.078f, ShowLight.Red, LightShowPalette.Steady);
            k.B.Pop();
            k.Pool(0f, 1f, 3.8f, ShowLight.Gold, LightShowPalette.Breathe);
        }

        private static void PoleSoldier(LightShowKit k, int variant)
        {
            // A nutcracker at attention, all jaw
            ShowPaint coat = variant % 3 == 0 ? ShowPaint.Red : variant % 3 == 1 ? ShowPaint.Blue : ShowPaint.Green;
            k.Block(ShowPaint.Stone, 0f, 0.15f, 0f, 2.7f, 0.5f, 2.2f);
            foreach (float s in new[] { -1f, 1f })
            {
                k.Limb(ShowPaint.Black, V(s * 0.52f, 0.4f, 0f), V(s * 0.52f, 1.5f, 0f), 0.42f, 0.40f, 6);
                k.Blob(ShowPaint.Black, s * 0.52f, 0.58f, 0.32f, 0.42f, 0.26f, 0.55f, 0);
                k.Limb(ShowPaint.White, V(s * 0.5f, 1.5f, 0f), V(s * 0.45f, 2.9f, 0f), 0.37f, 0.45f, 6);
                k.Rope(0.06f, ShowLight.Gold, 0, true, V(s * 0.95f, 1.5f, 0f), V(s * 0.93f, 2.9f, 0f));
                // Arms with gold shoulders
                k.Limb(coat, V(s * 1.22f, 4.9f, 0f), V(s * 1.42f, 3.0f, 0.1f), 0.34f, 0.28f, 5);
                k.Blob(ShowPaint.White, s * 1.44f, 2.78f, 0.12f, 0.28f, 0.3f, 0.28f, 0);
                k.Limb(ShowPaint.Gold, V(s * 1.12f, 4.9f, 0f), V(s * 1.18f, 5.15f, 0f), 0.52f, 0.36f, 6);
            }
            k.Limb(coat, V(0f, 2.75f, 0f), V(0f, 5.05f, 0f), 0.98f, 1.12f, 8);
            k.Limb(ShowPaint.Black, V(0f, 3.05f, 0f), V(0f, 3.35f, 0f), 1.04f, 1.05f, 8);
            k.Block(ShowPaint.Gold, 0f, 3.2f, 1.02f, 0.5f, 0.42f, 0.14f);
            // Froggings in light, as a soldier of toys has them
            for (int i = 0; i < 3; i++)
            {
                float y = 3.75f + i * 0.42f, z = 1.10f + i * 0.02f;
                k.Rope(0.06f, ShowLight.Gold, i * 2, false, V(-0.55f, y + 0.1f, z - 0.16f), V(0f, y, z), V(0.55f, y + 0.1f, z - 0.16f));
            }
            // The head: jaw, teeth, a moustache, eyes that saw it coming, a tall hat
            k.Limb(ShowPaint.Skin, V(0f, 5.05f, 0f), V(0f, 6.6f, 0f), 0.78f, 0.80f, 8);
            k.Block(ShowPaint.DarkRed, 0f, 5.55f, 0.72f, 0.86f, 0.42f, 0.2f);
            k.Block(ShowPaint.White, 0f, 5.66f, 0.80f, 0.80f, 0.17f, 0.1f);
            k.Block(ShowPaint.White, 0f, 5.42f, 0.80f, 0.80f, 0.13f, 0.1f);
            k.Paint(ShowPaint.White);
            k.B.Tube(V(0f, 5.3f, 0.62f), V(0f, 4.5f, 1.12f), 0.52f, 0.08f, 6);
            foreach (float s in new[] { -1f, 1f })
            {
                k.Limb(ShowPaint.Black, V(0f, 5.88f, 0.86f), V(s * 0.62f, 6.02f, 0.62f), 0.13f, 0.03f, 5);
                k.Blob(ShowPaint.White, s * 0.3f, 6.28f, 0.72f, 0.17f, 0.2f, 0.1f, 0);
                k.Blob(ShowPaint.Black, s * 0.3f, 6.27f, 0.81f, 0.08f, 0.11f, 0.06f, 0);
                k.Blob(ShowPaint.Pink, s * 0.56f, 5.95f, 0.58f, 0.16f, 0.13f, 0.1f, 0);
                k.Blob(ShowPaint.White, s * 0.78f, 5.9f, 0f, 0.2f, 0.65f, 0.5f, 0);
            }
            k.Blob(ShowPaint.Skin, 0f, 6.02f, 0.88f, 0.15f, 0.2f, 0.17f, 0);
            k.Limb(ShowPaint.Black, V(0f, 6.6f, 0f), V(0f, 8.1f, 0f), 0.88f, 1.02f, 8);
            k.Limb(ShowPaint.Gold, V(0f, 6.55f, 0f), V(0f, 6.78f, 0f), 0.94f, 0.94f, 8);
            k.Limb(ShowPaint.Snow, V(0f, 8.1f, 0f), V(0f, 8.25f, 0f), 1.0f, 0.8f, 8);
            k.Star(V(0f, 7.45f, 1.02f), 0.42f, 0.12f, ShowLight.Gold, LightShowPalette.Breathe);
            k.Lamp(V(0f, 7.45f, 1.1f), 1.8f, ShowLight.Gold, LightShowPalette.Breathe);
            k.Limb(coat, V(0f, 8.1f, 0.5f), V(0f, 8.6f, 0.55f), 0.1f, 0.26f, 5);
            k.Hoop(V(0f, 8.12f, 0f), V(1f, 0f, 0f), V(0f, 0f, 1f), 1.04f, 1.04f, 0.07f, 9, ShowLight.Red, 0, true);
            // Its staff is a candy cane
            Cane(k, V(1.62f, 0.4f, 0.55f), 5.6f, 0.15f, 1);
            k.Lamp(V(0f, 4.2f, 1.3f), 1.5f, ShowLight.Gold, 2);
            k.Pool(0f, 1f, 4.5f, ShowLight.Gold, LightShowPalette.Breathe);
        }

        private static void PoleGifts(LightShowKit k, int variant)
        {
            ShowPaint[] papers = { ShowPaint.Red, ShowPaint.Blue, ShowPaint.Green, ShowPaint.Purple, ShowPaint.White, ShowPaint.Orange, ShowPaint.Pink };
            var random = new ArtRandom(variant * 77 + 5);
            random.Next();
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.5f + random.Next(), r = i == 0 ? 0f : 1.0f + 0.7f * random.Next(), wide = 0.75f + 0.6f * random.Next(), high = 0.6f + 0.7f * random.Next();
                ShowPaint paper = papers[(i + variant) % papers.Length];
                GiftAt(k, r * MathF.Cos(a), 0f, r * MathF.Sin(a), random.Range(0f, 90f), wide, i == 0 ? 1.4f : high, paper,
                    paper == ShowPaint.Red ? ShowPaint.White : ShowPaint.Gold, i % 3 == 0 ? ShowLight.Gold : ShowLight.Ice, i % 2 == 0);
            }
            GiftAt(k, 0.1f, 1.4f, 0f, 30f, 0.7f, 0.6f, papers[(variant + 3) % papers.Length], ShowPaint.White, ShowLight.Red, true);
            k.Lamp(V(0f, 1.4f, 0f), 2.2f, ShowLight.Gold, LightShowPalette.Breathe);
            k.Pool(0f, 0f, 3.2f, ShowLight.Gold, LightShowPalette.Breathe);
        }

        private static void PoleFence(LightShowKit k)
        {
            // Eight metres of it along z: canes, a rail and a string
            for (int i = 0; i < 4; i++)
            {
                float z = -3f + i * 2f;
                k.B.Push().Translate(0f, 0f, z).RotateY(90f);
                Cane(k, Vec3.Zero, 1.75f, 0.095f, 1);
                k.B.Pop();
            }
            k.Block(ShowPaint.White, 0f, 0.75f, 0f, 0.09f, 0.13f, 8f);
            k.Line(new[] { V(0f, 1.25f, -4f), V(0f, 1.25f, -1f), V(0f, 1.25f, 1f), V(0f, 1.25f, 4f) }, Vec3.Up, 0.65f, 0.13f, Many, 0.2f, 3);
            k.Pool(0f, 0f, 3.5f, ShowLight.Red, LightShowPalette.Breathe);
        }
    }
}
