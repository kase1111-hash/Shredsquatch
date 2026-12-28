using System;
using Shredsquatch.Sleighs;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The dogsled itself (DogTeamRig's numbers): two long wooden runners with boards to stand on, a basket of slats with the load lashed
    /// under a bright cover, the bent handlebar at the back and the bow at the front with a lantern on it; and the wands that mark its
    /// way. Painted from the light show's squares, one draw each. No engine.
    /// </summary>
    public static class DogSledArt
    {
        private static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);

        private const float DeckY = 0.29f, RailX = 0.27f, BarX = 0.24f;

        /// <summary>The sled with its load and nobody on it, its lamps with it. colour: its cover's.</summary>
        public static LightShowModel Sled(ShowPaint colour, bool light)
        {
            var k = new LightShowKit("DogSled", light);
            int sides = light ? 3 : 5;
            for (int s = -1; s <= 1; s += 2) Side(k, s, colour, sides);

            // What holds the two sides together, and the slats along the basket
            foreach (float z in new[] { -0.5f, 0.12f, 0.74f }) k.Limb(ShowPaint.Wood, V(-RailX, DeckY - 0.03f, z), V(RailX, DeckY - 0.03f, z), 0.021f, 0.021f, 4);
            int slats = light ? 3 : 5;
            for (int i = 0; i < slats; i++) k.Block(ShowPaint.Plank, (i - (slats - 1) * 0.5f) * 0.44f / (slats - 1), DeckY, 0.16f, light ? 0.1f : 0.062f, 0.018f, 1.44f);

            Bow(k, colour, sides);
            Handlebar(k, sides);
            Load(k, colour);
            Brake(k);

            // Before the rider it is a dark shape on the snow at night: a red light at the back of it, and the lantern's
            for (int s = -1; s <= 1; s += 2)
            {
                k.Shine(ShowLight.Red, LightShowPalette.Steady);
                k.B.Push().Translate(s * (BarX + 0.03f), 0.76f, -0.6f).Ball(0.036f, 0);
                k.B.Pop();
            }
            k.Lamp(V(0f, 0.76f, -0.64f), 0.7f, ShowLight.Red, LightShowPalette.Steady);
            Lantern(k, 0f, 0.62f, 1.0f);
            k.Pool(0f, 1.9f, 2.4f, ShowLight.Warm, LightShowPalette.Steady);
            return k.Finish();
        }

        // A runner from its tail to the curve of its nose, its board, and the posts up to the rail
        private static void Side(LightShowKit k, int s, ShowPaint colour, int sides)
        {
            float x = s * DogTeamRig.RunnerHalf, r = DogTeamRig.RunnerWidth * 0.5f;
            Vec3[] line =
            {
                V(x, 0.075f, DogTeamRig.RunnerBack), V(x, 0.032f, DogTeamRig.RunnerBack + 0.16f), V(x, 0.03f, 0f), V(x, 0.034f, DogTeamRig.RunnerFront), V(x, 0.12f, 1.08f), V(x * 0.96f, 0.28f, 1.21f),
                V(x * 0.9f, 0.42f, 1.18f)
            };
            k.Paint(ShowPaint.Wood);
            for (int i = 0; i + 1 < line.Length; i++) k.B.Tube(line[i], line[i + 1], r, r, k.Light ? 3 : 4, i == 0, i + 2 == line.Length);

            // Where one stands, with a grip on it
            k.Block(ShowPaint.WoodDark, x, DogTeamRig.BoardY - 0.028f, DogTeamRig.BoardZ - 0.02f, 0.1f, 0.03f, 0.5f);
            k.Block(ShowPaint.Black, x, DogTeamRig.BoardY - 0.007f, DogTeamRig.BoardZ - 0.02f, 0.085f, 0.014f, 0.4f);

            k.Paint(ShowPaint.Wood);
            foreach (float z in new[] { -0.5f, 0.12f, 0.74f })
            {
                float top = Rail(z);
                k.B.Tube(V(x, 0.03f, z - 0.03f), V(s * RailX, top, z), 0.024f, 0.02f, 4, false, false);
                if (!k.Light) k.B.Tube(V(x, 0.05f, z + 0.17f), V(s * RailX, DeckY - 0.03f, z), 0.016f, 0.016f, 3, false, false);
                // Lashings, not screws
                k.Paint(colour);
                k.B.Tube(V(s * RailX, DeckY - 0.055f, z - 0.004f), V(s * RailX, DeckY - 0.005f, z), 0.036f, 0.036f, 4, false, false);
                k.Paint(ShowPaint.Wood);
            }
            // The rail comes down from the handlebar to the bow
            float[] at = { -0.5f, 0.12f, 0.74f, 1.18f };
            for (int i = 0; i + 1 < at.Length; i++) k.B.Tube(V(s * RailX, Rail(at[i]), at[i]), V(s * (i + 2 == at.Length ? RailX * 0.9f : RailX), Rail(at[i + 1]), at[i + 1]), 0.021f, 0.021f, sides, false, false);
        }

        private static float Rail(float z) => z < 0.12f ? 0.56f + (0.12f - z) * 0.16f : 0.56f - (z - 0.12f) * 0.132f;

        // The bent wood at the front that takes the knocks
        private static void Bow(LightShowKit k, ShowPaint colour, int sides)
        {
            k.Paint(ShowPaint.Wood);
            Vec3 last = default;
            const int pieces = 6;
            for (int i = 0; i <= pieces; i++)
            {
                float a = MathF.PI * i / pieces;
                Vec3 at = V(-MathF.Cos(a) * RailX * 0.92f, 0.42f - 0.03f * MathF.Sin(a), 1.13f + 0.19f * MathF.Sin(a));
                if (i > 0) k.B.Tube(last, at, 0.026f, 0.026f, sides, false, false);
                last = at;
            }
            // The loop the team pulls at
            k.Limb(colour, V(-0.12f, 0.16f, 1.1f), DogTeamRig.Hitch, 0.018f, 0.018f, 3);
            k.Limb(colour, V(0.12f, 0.16f, 1.1f), DogTeamRig.Hitch, 0.018f, 0.018f, 3);
            k.Limb(ShowPaint.Wood, V(-DogTeamRig.RunnerHalf, 0.16f, 1.1f), V(DogTeamRig.RunnerHalf, 0.16f, 1.1f), 0.02f, 0.02f, 4);
        }

        // Up from the back posts and over, the hands' part wound with cord
        private static void Handlebar(LightShowKit k, int sides)
        {
            const float z = DogTeamRig.GripZ, y = DogTeamRig.GripY;
            Vec3[] left = { V(-RailX, Rail(-0.5f), -0.5f), V(-BarX - 0.02f, 0.86f, -0.55f), V(-BarX + 0.01f, y - 0.03f, z - 0.01f), V(-DogTeamRig.GripX - 0.01f, y, z) };
            k.Paint(ShowPaint.Wood);
            for (int i = 0; i + 1 < left.Length; i++)
            {
                k.B.Tube(left[i], left[i + 1], 0.021f, 0.021f, sides, false, false);
                Vec3 a = V(-left[i].X, left[i].Y, left[i].Z), b = V(-left[i + 1].X, left[i + 1].Y, left[i + 1].Z);
                k.B.Tube(a, b, 0.021f, 0.021f, sides, false, false);
            }
            k.Limb(ShowPaint.Black, V(-DogTeamRig.GripX - 0.01f, y, z), V(DogTeamRig.GripX + 0.01f, y, z), 0.024f, 0.024f, sides);
            k.Limb(ShowPaint.Wood, V(-BarX - 0.02f, 0.76f, -0.535f), V(BarX + 0.02f, 0.76f, -0.535f), 0.018f, 0.018f, 4);
        }

        // Under a cover pulled tight over it, higher at the back, lashed down; a rolled blanket on top
        private static void Load(LightShowKit k, ShowPaint colour)
        {
            float[] z = { -0.44f, -0.36f, 0.05f, 0.5f, 0.84f, 0.92f }, top = { 0.5f, 0.6f, 0.61f, 0.54f, 0.47f, 0.38f }, wide = { 0.2f, 0.222f, 0.226f, 0.222f, 0.21f, 0.18f };
            float low = DeckY + 0.012f;
            k.Paint(colour);
            for (int i = 0; i + 1 < z.Length; i++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vec3 a = V(s * wide[i], low, z[i]), b = V(s * wide[i + 1], low, z[i + 1]), c = V(s * wide[i + 1], top[i + 1] - 0.05f, z[i + 1]), d = V(s * wide[i], top[i] - 0.05f, z[i]);
                    Quad(k, a, b, c, d, V(s, 0.1f, 0f));
                    Vec3 e = V(s * wide[i] * 0.72f, top[i], z[i]), f = V(s * wide[i + 1] * 0.72f, top[i + 1], z[i + 1]);
                    Quad(k, d, c, f, e, V(s, 1f, 0f));
                    if (s > 0) Quad(k, e, f, V(-f.X, f.Y, f.Z), V(-e.X, e.Y, e.Z), V(0f, 1f, 0f));
                }
            }
            foreach ((int i, float way) in new[] { (0, -1f), (z.Length - 1, 1f) })
            {
                Vec3 a = V(-wide[i], low, z[i]), b = V(wide[i], low, z[i]), c = V(wide[i], top[i] - 0.05f, z[i]), d = V(-wide[i], top[i] - 0.05f, z[i]);
                Quad(k, a, b, c, d, V(0f, 0f, way));
                Quad(k, d, c, V(wide[i] * 0.72f, top[i], z[i]), V(-wide[i] * 0.72f, top[i], z[i]), V(0f, 0.3f, way));
            }
            // The cord over it, there and back
            k.Paint(ShowPaint.Cream);
            float[] tie = { -0.2f, 0.12f, 0.42f, 0.72f };
            for (int i = 0; i < tie.Length; i++)
            {
                float h = Height(z, top, tie[i]) + 0.008f, w = Height(z, wide, tie[i]) + 0.006f;
                k.B.Tube(V(-w, h - 0.055f, tie[i]), V(-w * 0.72f, h, tie[i]), 0.011f, 0.011f, 3, false, false);
                k.B.Tube(V(-w * 0.72f, h, tie[i]), V(w * 0.72f, h, tie[i]), 0.011f, 0.011f, 3, false, false);
                k.B.Tube(V(w * 0.72f, h, tie[i]), V(w, h - 0.055f, tie[i]), 0.011f, 0.011f, 3, false, false);
                for (int s = -1; s <= 1; s += 2) k.B.Tube(V(s * w, h - 0.055f, tie[i]), V(s * (RailX - 0.02f), DeckY + 0.02f, tie[i] + 0.1f), 0.011f, 0.011f, 3, false, false);
            }
            // The blanket, and its two straps
            float back = -0.24f, on = Height(z, top, back) + 0.075f;
            k.Limb(ShowPaint.Red, V(-0.21f, on, back), V(0.21f, on, back), 0.08f, 0.08f, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Limb(ShowPaint.Cream, V(s * 0.19f, on, back), V(s * 0.165f, on, back), 0.083f, 0.083f, 8);
                k.Limb(ShowPaint.Leather, V(s * 0.1f, on, back), V(s * 0.075f, on, back), 0.085f, 0.085f, 8);
            }
            if (k.Light) return;
            // A tin cup swings from the back
            k.Limb(ShowPaint.Steel, V(0.13f, 0.66f, -0.56f), V(0.13f, 0.59f, -0.56f), 0.032f, 0.03f, 6);
        }

        private static float Height(float[] z, float[] of, float at)
        {
            for (int i = 0; i + 1 < z.Length; i++) if (at <= z[i + 1]) return of[i] + (of[i + 1] - of[i]) * (at - z[i]) / (z[i + 1] - z[i]);
            return of[of.Length - 1];
        }

        // A mat with claws between the runners, up while nobody stands on it
        private static void Brake(LightShowKit k)
        {
            k.Block(ShowPaint.Black, 0f, 0.13f, -0.86f, 0.22f, 0.02f, 0.3f);
            for (int s = -1; s <= 1; s += 2) k.Limb(ShowPaint.Steel, V(s * 0.09f, 0.13f, -0.99f), V(s * 0.09f, 0.075f, -1.04f), 0.012f, 0.004f, 3);
            k.Limb(ShowPaint.Leather, V(-0.08f, 0.14f, -0.72f), V(-0.1f, DeckY - 0.03f, -0.5f), 0.01f, 0.01f, 3);
            k.Limb(ShowPaint.Leather, V(0.08f, 0.14f, -0.72f), V(0.1f, DeckY - 0.03f, -0.5f), 0.01f, 0.01f, 3);
        }

        private static void Lantern(LightShowKit k, float x, float y, float z)
        {
            k.Limb(ShowPaint.Wood, V(x, 0.4f, z + 0.28f), V(x, y + 0.02f, z + 0.24f), 0.014f, 0.014f, 4);
            z += 0.24f;
            k.Block(ShowPaint.Black, x, y, z, 0.1f, 0.022f, 0.1f);
            k.Shine(ShowLight.Warm, LightShowPalette.Steady);
            k.B.Push().Translate(x, y + 0.07f, z).Box(0.072f, 0.115f, 0.072f);
            k.B.Pop();
            k.Paint(ShowPaint.Black);
            k.B.Push().Translate(x, y + 0.127f, z).Cone(0.075f, 0.012f, 0.055f, 4);
            k.B.Pop();
            k.Lamp(V(x, y + 0.07f, z), 0.95f, ShowLight.Warm, LightShowPalette.Steady);
        }

        private static void Quad(LightShowKit k, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            k.B.Triangle(a, b, c, outward);
            k.B.Triangle(a, c, d, outward);
        }

        #region The wands along the way

        /// <summary>How high a wand is, and how far its flag reaches.</summary>
        public const float WandHeight = 1.3f, FlagReach = 0.4f;

        /// <summary>
        /// One wand, its foot at the origin and +Z the way the sleds go: the left ones fly an orange flag and the right ones a blue one, out
        /// over the way's edge, and every pole wears both colours. Of rope, not of light: it is there to be read against snow.
        /// </summary>
        public static LightShowModel Wand(bool right, bool light)
        {
            var k = new LightShowKit("DogSledWand", light);
            ShowPaint own = right ? ShowPaint.Blue : ShowPaint.Orange, other = right ? ShowPaint.Orange : ShowPaint.Blue;
            int sides = light ? 3 : 4;
            float[] bands = { -0.35f, 0.42f, 0.56f, 0.7f, WandHeight };
            ShowPaint[] paints = { own, other, ShowPaint.White, own };
            for (int i = 0; i < paints.Length; i++)
            {
                k.Paint(paints[i]);
                k.B.Tube(V(0f, bands[i], 0f), V(0f, bands[i + 1], 0f), 0.024f, 0.024f, sides, false, i + 1 == paints.Length);
            }
            // The pennant points away from the way and hangs a little; seen from both sides
            float s = right ? 1f : -1f;
            Vec3 a = V(0f, WandHeight - 0.02f, 0f), b = V(0f, WandHeight - 0.3f, 0f), m0 = V(s * 0.2f, WandHeight - 0.075f, 0.05f), m1 = V(s * 0.2f, WandHeight - 0.27f, 0.05f), tip = V(s * FlagReach, WandHeight - 0.2f, -0.01f);
            foreach (float way in new[] { -1f, 1f })
            {
                k.Paint(own);
                Quad(k, a, m0, m1, b, V(0f, 0f, way));
                k.Paint(other);
                k.B.Triangle(m0, tip, m1, V(0f, 0f, way));
            }
            // Snow heaped round its foot
            if (!light) k.Blob(ShowPaint.Snow, 0f, -0.02f, 0f, 0.16f, 0.09f, 0.16f, 0);
            return k.Finish();
        }

        #endregion
    }
}
