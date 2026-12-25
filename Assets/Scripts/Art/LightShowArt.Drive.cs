using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What stands over the light show's drive and along it. An arch has its middle on the drive's middle line and its lettering
    /// faces up the hill (-z): the layout does not turn it round, only along the drive.
    /// </summary>
    public static partial class LightShowArt
    {
        /// <summary>A hoop of the tunnels: half its width and how high it is (m).</summary>
        public const float HoopHalf = 8.2f, HoopHigh = 7.4f;

        /// <summary>The gate: how far from the drive's middle its booths stand, how wide and how long they are, and how high the arch is.</summary>
        public const float BoothAt = 11.8f, BoothWide = 3.4f, BoothLong = 3.0f, GateHigh = 9f;

        /// <summary>A candy cane from foot to crook, its stem radius that thick; way is the side its crook hangs to.</summary>
        private static void Cane(LightShowKit k, Vec3 foot, float high, float radius, int way)
        {
            float bend = radius * 4.6f, stem = high - bend;
            // A thin one is a stick of a few pieces
            bool thin = radius < 0.17f;
            int bands = k.Light ? 5 : thin ? 6 : radius < 0.3f ? 7 : 9, sides = thin ? 4 : radius < 0.3f ? 5 : 6, pieces = thin || k.Light ? 4 : 6;
            k.Stripes(foot, foot + V(0f, stem, 0f), radius, bands, sides, ShowPaint.Red, ShowPaint.White);
            Vec3 middle = foot + V(way * bend, stem, 0f), last = foot + V(0f, stem, 0f);
            for (int i = 1; i <= pieces; i++)
            {
                float a = MathF.PI * (1f - i * 1.15f / pieces);
                Vec3 next = middle + V(way * bend * MathF.Cos(a), bend * MathF.Sin(a), 0f);
                k.Paint(((bands + i - 1) & 1) == 0 ? ShowPaint.Red : ShowPaint.White);
                k.B.Tube(last, next, radius, radius, sides, false, i == pieces);
                last = next;
            }
        }

        private static void DriveGate(LightShowKit k)
        {
            const float pillar = 9f;
            foreach (float s in new[] { -1f, 1f })
            {
                // Pillars like sticks of rock, each on a tub of snow
                k.Stripes(V(s * pillar, 0f, 0f), V(s * pillar, GateHigh - 1.2f, 0f), 0.42f, 9, 8, ShowPaint.Red, ShowPaint.White, s > 0f ? 1 : 0);
                k.Blob(ShowPaint.Snow, s * pillar, 0.1f, 0f, 1.1f, 0.6f, 1.1f, 1, 0.08f, 81);
                k.Shine(ShowLight.Gold, LightShowPalette.Breathe);
                k.B.Push().Translate(s * pillar, GateHigh + 0.25f, 0f).Ball(0.62f, 1);
                k.B.Pop();
                k.Lamp(V(s * pillar, GateHigh + 0.25f, 0f), 2.6f, ShowLight.Gold, LightShowPalette.Breathe);
                Booth(k, s);
            }

            // The sign between them: a dark board with the name in bulbs and light running round it
            const float half = pillar - 0.2f, low = GateHigh - 2.4f, high = GateHigh + 0.6f, crown = 1.7f;
            k.Paint(ShowPaint.DarkBlue);
            const int steps = 10;
            for (int i = 0; i < steps; i++)
            {
                float x0 = -half + 2f * half * i / steps, x1 = -half + 2f * half * (i + 1) / steps;
                Vec3 a = V(x0, low, 0f), b = V(x1, low, 0f), c = V(x1, Top(x1), 0f), d = V(x0, Top(x0), 0f);
                foreach (float f in new[] { -1f, 1f })
                {
                    var o = V(0f, 0f, f * 0.12f);
                    k.B.Triangle(a + o, b + o, c + o, V(0f, 0f, f));
                    k.B.Triangle(a + o, c + o, d + o, V(0f, 0f, f));
                }
            }
            float Top(float x) => high + crown * (1f - x * x / (half * half));

            var round = new Vec3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float x = -half + 2f * half * i / steps;
                round[i] = V(x, Top(x) + 0.05f, -0.14f);
            }
            k.Rope(0.11f, ShowLight.Gold, LightShowPalette.Steady, false, round);
            k.Line(round, V(0f, 0.8f, -0.6f), 0.55f, 0.17f, Many, 0f, 4);
            k.Line(new[] { V(-half, low, -0.14f), V(half, low, -0.14f) }, V(0f, -0.4f, -0.9f), 0.55f, 0.17f, Many, 0f, 4);
            k.B.Push().Translate(0f, GateHigh - 0.75f, -0.2f);
            k.Letters("LIGHT SHOW", 0.275f, ShowLight.Warm, LightShowPalette.Steady);
            k.B.Pop();
            k.B.Push().Translate(0f, GateHigh + 1.05f, -0.2f);
            k.Star(Vec3.Zero, 0.72f, 0.16f, ShowLight.Red, LightShowPalette.Steady);
            foreach (float s in new[] { -1f, 1f }) k.Star(V(s * 2.1f, -0.16f, 0f), 0.45f, 0.12f, ShowLight.Green, s > 0f ? LightShowPalette.BlinkA : LightShowPalette.BlinkB);
            k.B.Pop();
            k.Lamp(V(0f, GateHigh + 1.05f, -0.4f), 2.4f, ShowLight.Red, LightShowPalette.Steady);

            // Icicles under the sign
            for (int i = 0; i < 13; i++) Icicle(k, V(-7.2f + i * 1.2f, low - 0.15f, 0f), 0.6f + 0.4f * (i * 7 % 3), i * 3);

            k.Pool(0f, -3f, 8f, ShowLight.Gold, LightShowPalette.Steady);
            k.Pool(-BoothAt, -3.5f, 4.5f, ShowLight.Warm, LightShowPalette.Steady);
            k.Pool(BoothAt, -3.5f, 4.5f, ShowLight.Warm, LightShowPalette.Steady);
        }

        // Where one buys the ticket: a striped hut with a lit window up the hill, its barrier standing open
        private static void Booth(LightShowKit k, float s)
        {
            k.B.Push().Translate(s * BoothAt, 0f, 0f);
            k.Block(ShowPaint.Stone, 0f, -0.1f, 0f, BoothWide + 0.3f, 0.9f, BoothLong + 0.3f);
            for (int i = 0; i < 6; i++) k.Block((i & 1) == 0 ? ShowPaint.Red : ShowPaint.White, -BoothWide * 0.5f + (i + 0.5f) * BoothWide / 6f, 1.7f, 0f, BoothWide / 6f, 2.9f, BoothLong);
            k.Shine(ShowLight.Warm, LightShowPalette.Steady);
            k.B.Push().Translate(0f, 2.0f, -BoothLong * 0.5f - 0.02f).Box(2.2f, 1.3f, 0.08f);
            k.B.Pop();
            foreach (float x in new[] { -1.15f, 0f, 1.15f }) k.Block(ShowPaint.White, x, 2.0f, -BoothLong * 0.5f - 0.08f, 0.12f, 1.4f, 0.08f);
            k.Block(ShowPaint.Plank, 0f, 1.28f, -BoothLong * 0.5f - 0.25f, 2.5f, 0.12f, 0.6f);
            k.Lamp(V(0f, 2f, -BoothLong * 0.5f - 0.3f), 2.6f, ShowLight.Warm, LightShowPalette.Steady);

            // Roof with snow on it
            k.Paint(ShowPaint.Green);
            k.B.Push().Translate(0f, 3.1f, 0f).TaperedBox(BoothWide + 1.1f, BoothLong + 1.1f, 1.2f, 0.8f, 0.6f);
            k.B.Pop();
            k.Paint(ShowPaint.Snow);
            k.B.Push().Translate(0f, 3.62f, 0f).TaperedBox(BoothWide * 0.72f, BoothLong * 0.74f, 0.95f, 0.5f, 0.4f);
            k.B.Pop();
            k.Shine(ShowLight.Red, LightShowPalette.BlinkA);
            k.B.Push().Translate(0f, 4.75f, 0f).Ball(0.28f, 0);
            k.B.Pop();
            k.Lamp(V(0f, 4.75f, 0f), 1.6f, ShowLight.Red, LightShowPalette.BlinkA);
            float w = BoothWide * 0.5f + 0.55f, d = BoothLong * 0.5f + 0.55f;
            k.Line(new[] { V(-w, 3.1f, d), V(-w, 3.1f, -d), V(w, 3.1f, -d), V(w, 3.1f, d) }, V(0f, -0.7f, -0.7f), 0.5f, 0.13f, Many, 0f, 4);

            // TICKETS on a board over the window
            k.Block(ShowPaint.DarkBlue, 0f, 3.08f, -d - 0.05f, 3.6f, 0.72f, 0.1f);
            k.B.Push().Translate(0f, 3.08f, -d - 0.13f);
            k.Letters("TICKETS", 0.083f, ShowLight.Gold, LightShowPalette.Steady);
            k.B.Pop();
            k.B.Pop();

            // The barrier, up
            float hinge = s * (BoothAt - BoothWide * 0.5f - 0.35f);
            k.Limb(ShowPaint.Steel, V(hinge, 0f, -0.6f), V(hinge, 1.3f, -0.6f), 0.14f, 0.12f, 6);
            k.Stripes(V(hinge, 1.2f, -0.6f), V(hinge - s * 0.5f, 5.4f, -0.6f), 0.10f, 6, 5, ShowPaint.White, ShowPaint.Red);
            k.Bulb(V(hinge - s * 0.5f, 5.4f, -0.6f), Vec3.Up, 0.16f, ShowLight.Green, LightShowPalette.BlinkB);
            k.Lamp(V(hinge - s * 0.5f, 5.5f, -0.6f), 1.2f, ShowLight.Green, LightShowPalette.BlinkB);
        }

        // A stick of light that drips: every bulb's turn comes after the one above it
        private static void Icicle(LightShowKit k, Vec3 top, float length, int turn)
        {
            int beads = Math.Max(2, (int)(length / 0.3f));
            for (int i = 0; i < beads; i++)
            {
                k.Shine(i == 0 ? ShowLight.Blue : ShowLight.Ice, (turn + i) % LightShowPalette.Chase);
                float y = i * length / beads, r = 0.055f * (1f - 0.7f * i / beads);
                k.B.Tube(top - V(0f, y, 0f), top - V(0f, y + length / beads * 0.82f, 0f), r, r * 0.7f, 3, false, false);
            }
        }

        private static void TunnelHoop(LightShowKit k, int variant)
        {
            // Rainbow, ice and candy: the first two colours of a hoop are its rope's and its bulbs'
            ShowLight rope, bulb;
            switch (variant)
            {
                case 0: rope = ShowLight.Red; bulb = ShowLight.Gold; break;
                case 1: rope = ShowLight.Orange; bulb = ShowLight.Pink; break;
                case 2: rope = ShowLight.Gold; bulb = ShowLight.Green; break;
                case 3: rope = ShowLight.Green; bulb = ShowLight.Ice; break;
                case 4: rope = ShowLight.Blue; bulb = ShowLight.Pink; break;
                case 5: rope = ShowLight.Pink; bulb = ShowLight.Blue; break;
                default: rope = ShowLight.Ice; bulb = ShowLight.Blue; break;
            }

            // All of a hoop has one turn, so the light runs from hoop to hoop, down the hill
            int pieces = k.Light ? 10 : 14;
            Vec3 across = V(1f, 0f, 0f);
            k.Hoop(Vec3.Zero, across, Vec3.Up, HoopHalf, HoopHigh, 0.15f, pieces, rope, 0, false, 0f, 180f);
            int bulbs = k.Light ? 16 : 26;
            for (int i = 0; i < bulbs; i++)
            {
                float a = MathF.PI * (i + 0.5f) / bulbs;
                Vec3 at = V(HoopHalf * MathF.Cos(a), HoopHigh * MathF.Sin(a), 0f);
                k.Bulb(at, V(-MathF.Cos(a), -MathF.Sin(a), -0.5f), 0.2f, bulb, 0);
                if (i % 3 == 1) k.Lamp(at, 1.5f, (i / 3 & 1) == 0 ? rope : bulb, 0);
            }
            foreach (float s in new[] { -1f, 1f }) k.Blob(ShowPaint.Snow, s * HoopHalf, 0.05f, 0f, 0.55f, 0.35f, 0.55f, 0);
            if (variant == 6 && !k.Light)
            {
                for (int i = 1; i < 6; i++)
                {
                    float a = MathF.PI * i / 6f;
                    Icicle(k, V(HoopHalf * MathF.Cos(a), HoopHigh * MathF.Sin(a) - 0.1f, 0f), 0.7f + 0.35f * (i % 3), i * 3);
                }
            }
            k.Pool(-4.5f, 0f, 4.2f, rope, 0);
            k.Pool(4.5f, 0f, 4.2f, rope, 0);
        }

        private static void DriveSnowflakeArch(LightShowKit k)
        {
            // A snowflake as high as the trees with its lowest arm missing: that is where one rides through
            var middle = V(0f, 8.4f, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                k.Stripes(V(s * 8.6f, 0f, 0f), V(s * 6.4f, 4.7f, 0f), 0.26f, 6, 7, ShowPaint.Blue, ShowPaint.White);
                k.Blob(ShowPaint.Snow, s * 8.6f, 0.1f, 0f, 1.0f, 0.6f, 1.0f, 1, 0.08f, 83);
                k.WrapTube(V(s * 8.6f, 0.4f, 0f), V(s * 6.4f, 4.7f, 0f), 0.3f, 0.3f, 4f, 20, 0.12f, Icy, 5);
            }
            k.B.Push().Translate(middle.X, middle.Y, middle.Z);
            k.Snowflake(Vec3.Zero, 7.4f, 0.17f, ShowLight.Ice, ShowLight.Blue, 3);
            // Its heart: two turning rings
            k.Hoop(Vec3.Zero, V(1f, 0f, 0f), Vec3.Up, 2.3f, 2.3f, 0.13f, 16, ShowLight.Pink, 0, true);
            k.Hoop(Vec3.Zero, V(1f, 0f, 0f), V(0f, -1f, 0f), 1.4f, 1.4f, 0.11f, 16, ShowLight.Ice, 0, true);
            for (int i = 0; i < 12; i++)
            {
                float a = MathF.PI * (i * 30f + 15f) / 180f;
                if (i >= 7 && i <= 10) continue;
                Vec3 at = V(MathF.Cos(a) * 5.0f, MathF.Sin(a) * 5.0f, 0f);
                k.Bulb(at, V(0f, 0f, -1f), 0.22f, ShowLight.Ice, LightShowPalette.Twinkle + i % 4);
                k.Bulb(at, V(0f, 0f, 1f), 0.22f, ShowLight.Ice, LightShowPalette.Twinkle + i % 4);
                k.Lamp(at, 1.3f, ShowLight.Ice, LightShowPalette.Twinkle + i % 4);
            }
            k.B.Pop();
            k.Pool(-4f, 0f, 6f, ShowLight.Blue, LightShowPalette.Breathe);
            k.Pool(4f, 0f, 6f, ShowLight.Blue, LightShowPalette.Breathe);
        }

        // Two candy canes as high as a house with a board of letters hung from their crooks
        private static void SignArch(LightShowKit k, string text, float pitch, ShowLight letters, ShowLight[] colors)
        {
            const float at = 9.4f, high = 11f;
            foreach (float s in new[] { -1f, 1f })
            {
                k.B.Push();
                Cane(k, V(s * at, 0f, 0f), high, 0.45f, s > 0f ? -1 : 1);
                k.B.Pop();
                k.Blob(ShowPaint.Snow, s * at, 0.1f, 0f, 1.2f, 0.65f, 1.2f, 1, 0.08f, 84);
                k.WrapTube(V(s * at, 0.6f, 0f), V(s * at, high - 2.3f, 0f), 0.5f, 0.5f, 5f, 30, 0.13f, colors, 5);
            }
            float width = (text.Length * 6 - 1) * pitch + 1.0f, tall = 7f * pitch + 0.9f, y = high - 3.5f - tall * 0.5f;
            k.Block(ShowPaint.DarkRed, 0f, y, 0f, width, tall, 0.2f);
            foreach (float s in new[] { -1f, 1f }) k.Limb(ShowPaint.Steel, V(s * (at - 4.0f), high - 2.9f, 0f), V(s * (at - 4.0f), y + tall * 0.4f, 0f), 0.08f, 0.08f, 4);
            float w = width * 0.5f, h = tall * 0.5f;
            k.Line(new[] { V(-w, y - h, -0.12f), V(-w, y + h, -0.12f), V(w, y + h, -0.12f), V(w, y - h, -0.12f), V(-w, y - h, -0.12f) }, V(0f, 0f, -1f), 0.42f, 0.14f, colors, 0f, 5);
            k.Block(ShowPaint.Snow, 0f, y + h + 0.12f, 0f, width + 0.2f, 0.28f, 0.55f);
            k.B.Push().Translate(0f, y, -0.14f);
            k.Letters(text, pitch, letters, LightShowPalette.Steady);
            k.B.Pop();
            k.Pool(0f, -1f, 7.5f, colors[0], LightShowPalette.Breathe);
        }

        private static void DriveEdgeBulb(LightShowKit k, int variant)
        {
            // A Christmas bulb as big as a bucket, on its peg in the snow
            ShowLight light = Many[variant % Many.Length];
            k.Paint(ShowPaint.Green);
            k.B.Tube(V(0f, -0.1f, 0f), V(0f, 0.34f, 0f), 0.13f, 0.15f, 3, false, false);
            k.Shine(light, 0);
            Vec3 foot = V(0f, 0.34f, 0f), belly = V(0f, 0.60f, 0f), tip = V(0f, 1.05f, 0f);
            k.B.Tube(foot, belly, 0.13f, 0.24f, 5, false, false);
            k.B.Tube(belly, tip, 0.24f, 0f, 5, false, false);
            k.Lamp(V(0f, 0.66f, 0f), 1.25f, light, 0);
            k.Pool(0f, 0f, 2.6f, light, 0);
        }

        private static void DriveCane(LightShowKit k, int way)
        {
            Cane(k, Vec3.Zero, 4.6f, 0.24f, way);
            k.WrapTube(V(0f, 0.3f, 0f), V(0f, 3.4f, 0f), 0.27f, 0.27f, 4f, 20, 0.10f, Candy, 5);
            k.Blob(ShowPaint.Snow, 0f, 0.02f, 0f, 0.6f, 0.35f, 0.6f, 0);
            // A bow under the crook, and a lantern on it
            foreach (float s in new[] { -1f, 1f }) k.Limb(ShowPaint.Green, V(0f, 3.35f, -0.26f), V(s * 0.55f, 3.55f, -0.34f), 0.05f, 0.2f, 4);
            float x = way * 0.24f * 9.2f;
            k.Shine(ShowLight.Gold, LightShowPalette.Breathe);
            k.B.Push().Translate(x, 2.95f, 0f).Ball(0.26f, 0);
            k.B.Pop();
            k.Lamp(V(x, 2.95f, 0f), 1.9f, ShowLight.Gold, LightShowPalette.Breathe);
            k.Pool(way * 1.2f, 0f, 4f, ShowLight.Red, LightShowPalette.Breathe);
        }

        private static void DriveIcicles(LightShowKit k)
        {
            // Two poles along z with a curtain of dripping light between them
            foreach (float z in new[] { -5f, 5f }) k.Limb(ShowPaint.WoodDark, V(0f, 0f, z), V(0f, 5.4f, z), 0.13f, 0.09f, 5);
            int strings = k.Light ? 7 : 9;
            for (int i = 0; i < strings; i++)
            {
                float t = (i + 0.5f) / strings, z = -5f + 10f * t, y = 5.2f - 0.55f * 4f * t * (1f - t);
                Icicle(k, V(0f, y, z), 1.2f + 0.7f * (i * 5 % 4) * 0.5f, i * 3);
                if (i % 2 == 0) k.Lamp(V(0f, y - 0.9f, z), 1.3f, ShowLight.Ice, i * 3 % 8);
            }
            k.Rope(0.035f, ShowLight.Ice, LightShowPalette.Steady, false, V(0f, 5.2f, -5f), V(0f, 4.75f, -2f), V(0f, 4.65f, 0f), V(0f, 4.75f, 2f), V(0f, 5.2f, 5f));
            k.Pool(0f, 0f, 4.5f, ShowLight.Ice, 2);
        }

        private static void DriveArrow(LightShowKit k)
        {
            // Three chevrons on a post that point along +x, the light running through them
            foreach (float x in new[] { -1.1f, 1.1f }) k.Limb(ShowPaint.WoodDark, V(x, 0f, 0f), V(x, 2.6f, 0f), 0.11f, 0.10f, 5);
            k.Block(ShowPaint.DarkBlue, 0f, 2.55f, 0f, 3.7f, 1.6f, 0.16f);
            k.Block(ShowPaint.Snow, 0f, 3.42f, 0f, 3.8f, 0.2f, 0.4f);
            for (int i = 0; i < 3; i++)
            {
                float x = -1.1f + i * 1.0f;
                k.Rope(0.10f, ShowLight.Gold, i * 2, false, V(x - 0.3f, 3.1f, -0.16f), V(x + 0.35f, 2.55f, -0.16f), V(x - 0.3f, 2.0f, -0.16f));
                k.Lamp(V(x + 0.2f, 2.55f, -0.2f), 1.5f, ShowLight.Gold, i * 2);
            }
            k.Pool(0f, -1f, 3.5f, ShowLight.Gold, 2);
        }

        private static void DriveWoundTree(LightShowKit k, int variant)
        {
            // A fir about 7 m high, a string of bulbs wound round it to a star at its top
            ShowLight[][] sets = { Many, Golden, Icy, Berry, Sea, Candy };
            ShowLight[] colors = sets[variant % sets.Length];
            k.Limb(ShowPaint.WoodDark, V(0f, -0.4f, 0f), V(0f, 1.2f, 0f), 0.26f, 0.22f, 5);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.8f + i * 1.9f, r = 2.05f - i * 0.55f;
                k.Paint(i == 1 ? ShowPaint.Needle : ShowPaint.NeedleDark);
                k.B.Push().Translate(0f, y, 0f).RotateY(i * 23f + variant * 31f);
                k.B.Cone(r, 0f, 2.9f, 7, true, false);
                k.Paint(ShowPaint.Snow);
                k.B.Translate(0f, 1.36f, 0f).Cone(r * 0.55f, r * 0.12f, 0.95f, 7, false, false);
                k.B.Pop();
                k.WrapTube(V(0f, y + 0.12f, 0f), V(0f, y + 1.75f, 0f), r + 0.04f, r * 0.42f, 1.9f, 17 - i * 5, 0.13f, colors, 5);
            }
            k.Star(V(0f, 7.85f, 0f), 0.5f, 0.15f, ShowLight.Gold, LightShowPalette.Breathe);
            k.Lamp(V(0f, 7.85f, 0f), 2.0f, ShowLight.Gold, LightShowPalette.Breathe);
            k.Pool(0f, 0f, 4.2f, colors[0], LightShowPalette.Breathe);
        }
    }
}
