using System;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The marshmallow toasting at the lodge's hearth: a little table with a plate of biscuits and a bowl of fresh ones,
    /// the stick and the hand that holds it, the marshmallow itself, and flames that move before the hearth's own. Space of
    /// what stands still: ToastGame's (the middle of the hearth's edge on the floor, z into the fire).
    /// </summary>
    public static class ToastArt
    {
        private static readonly ArtColor Wood = new ArtColor(0.47f, 0.29f, 0.16f), WoodDark = new ArtColor(0.33f, 0.19f, 0.10f);
        private static readonly ArtColor Cream = new ArtColor(1.00f, 0.95f, 0.84f);
        private static readonly ArtColor Red = new ArtColor(0.80f, 0.15f, 0.13f);
        private static readonly ArtColor Teal = new ArtColor(0.10f, 0.50f, 0.52f);
        private static readonly ArtColor Biscuit = new ArtColor(0.86f, 0.60f, 0.30f);
        private static readonly ArtColor Chocolate = new ArtColor(0.29f, 0.15f, 0.08f);
        private static readonly ArtColor White = new ArtColor(1.00f, 0.97f, 0.94f);
        private static readonly ArtColor Pink = new ArtColor(1.00f, 0.72f, 0.76f);
        private static readonly ArtColor Stick1 = new ArtColor(0.55f, 0.38f, 0.22f);
        private static readonly ArtColor Glove = new ArtColor(0.16f, 0.36f, 0.72f);
        private static readonly ArtColor Orange = new ArtColor(1.00f, 0.46f, 0.10f), OrangeLight = new ArtColor(1.00f, 0.36f, 0.06f);
        private static readonly ArtColor Yellow = new ArtColor(1.00f, 0.86f, 0.40f), YellowLight = new ArtColor(1.00f, 0.72f, 0.26f);

        /// <summary>The table, the plate with its three biscuits, and the bowl.</summary>
        public static ArtModel Table()
        {
            var b = new ModelBuilder("ToastTable");
            Vec3 at = ToastLook.Table;
            const float top = ToastLook.PlateY - 0.045f;
            b.Push().Translate(at.X, 0f, at.Z);
            // A slice of a tree on three legs
            b.Paint("Wood", Wood, Wood.Scaled(0.10f), 0.25f);
            for (int i = 0; i < 3; i++)
            {
                float a = 2f * MathF.PI * (i + 0.25f) / 3f;
                b.Tube(new Vec3(MathF.Sin(a) * 0.25f, -0.06f, MathF.Cos(a) * 0.22f), new Vec3(MathF.Sin(a) * 0.14f, top - 0.05f, MathF.Cos(a) * 0.13f), 0.026f, 0.030f, 6, false, false);
            }
            b.Push().Scale(1.18f, 1f, 1f);
            b.Paint("Bark", WoodDark, WoodDark.Scaled(0.10f), 0.15f);
            b.Tube(new Vec3(0f, top - 0.06f, 0f), new Vec3(0f, top - 0.002f, 0f), 0.285f, 0.292f, 14);
            b.Paint("Wood", Wood);
            b.Tube(new Vec3(0f, top - 0.03f, 0f), new Vec3(0f, top, 0f), 0.265f, 0.265f, 14, false, true);
            b.Pop();

            // The plate, white with a red rim
            b.Paint("Red", Red, Red.Scaled(0.12f), 0.5f);
            b.Tube(new Vec3(0f, top, 0f), new Vec3(0f, top + 0.030f, 0f), 0.13f, 0.245f, 18, false, false);
            Round(b, 0.245f, 0.222f, top + 0.030f, 18);
            b.Paint("Cream", Cream, Cream.Scaled(0.12f), 0.5f);
            Round(b, 0.222f, 0f, top + 0.024f, 18);
            b.Pop();

            for (int i = 0; i < ToastGame.Each; i++)
            {
                Vec3 on = ToastLook.OnBiscuit(i);
                b.Push().Translate(on.X, on.Y, on.Z).RotateY(i * 24f - 16f);
                b.Paint("Biscuit", Biscuit, Biscuit.Scaled(0.10f), 0.15f);
                b.Push().Translate(0f, -0.024f, 0f).Box(0.142f, 0.018f, 0.142f).Pop();
                b.Paint("Chocolate", Chocolate, Chocolate.Scaled(0.12f), 0.55f);
                for (int x = -1; x <= 1; x += 2)
                {
                    for (int z = -1; z <= 1; z += 2) b.Push().Translate(x * 0.029f, -0.015f, z * 0.029f).TaperedBox(0.055f, 0.055f, 0.013f, 0.044f, 0.044f).Pop();
                }
                b.Pop();
            }

            Logs(b);

            // Fresh ones beside it, on the hearth's edge
            b.Push().Translate(1.02f, 0f, -0.24f);
            b.Paint("Teal", Teal, Teal.Scaled(0.12f), 0.5f);
            b.Tube(new Vec3(0f, 0f, 0f), new Vec3(0f, 0.12f, 0f), 0.09f, 0.175f, 14, false, false);
            b.Paint("Cream", Cream);
            b.Tube(new Vec3(0f, 0.115f, 0f), new Vec3(0f, 0.135f, 0f), 0.181f, 0.183f, 14, false, false);
            Round(b, 0.183f, 0.158f, 0.135f, 14);
            b.Paint("Chocolate", Chocolate);
            Round(b, 0.160f, 0f, 0.100f, 14);
            var random = new ArtRandom(41);
            for (int i = 0; i < 9; i++)
            {
                float a = 2f * MathF.PI * i / 6f, r = i < 6 ? 0.092f : 0.036f;
                if (i % 3 == 1) b.Paint("Pink", Pink, Pink.Scaled(0.12f), 0.15f);
                else b.Paint("White", White, White.Scaled(0.12f), 0.15f);
                b.Push().Translate(MathF.Sin(a) * r, i < 6 ? 0.125f : 0.185f, MathF.Cos(a) * r).RotateY(random.Range(0f, 180f)).RotateX(random.Range(-60f, 60f));
                b.Tube(new Vec3(0f, -0.042f, 0f), new Vec3(0f, 0.042f, 0f), 0.044f, 0.044f, 8);
                b.Pop();
            }
            b.Pop();
            return b.Build();
        }

        // Before the hearth's own: two logs crossed over a bed of embers, glowing where they burn
        private static void Logs(ModelBuilder b)
        {
            var ember = new ArtColor(1.00f, 0.34f, 0.08f);
            b.Paint("Ember", ember, new ArtColor(0.85f, 0.20f, 0.03f), 0f);
            for (int i = 0; i < 9; i++)
            {
                float x = -1.0f + 0.25f * i;
                b.Push().Translate(x, 0.10f, 0.10f + 0.05f * MathF.Sin(i * 2.1f)).Scale(0.17f, 0.075f, 0.13f).Ball(1f, 0, 0.2f, 20 + i).Pop();
            }
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Vec3 from = new Vec3(-0.95f * s, 0.14f, 0.02f + 0.10f * i), to = new Vec3(0.88f * s, 0.25f + 0.05f * i, 0.16f);
                b.Paint("Bark", WoodDark, WoodDark.Scaled(0.10f), 0.1f);
                b.Tube(from, to, 0.078f, 0.066f, 7);
                b.Paint("Ember", ember);
                Vec3 on = Vec3.Lerp(from, to, 0.36f), end = Vec3.Lerp(from, to, 0.66f);
                b.Tube(on, end, 0.080f, 0.074f, 7, false, false);
            }
        }

        // A flat ring facing up
        private static void Round(ModelBuilder b, float outer, float inner, float y, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * MathF.PI * i / sides, c = 2f * MathF.PI * (i + 1) / sides;
                Vec3 u = new Vec3(MathF.Sin(a), 0f, MathF.Cos(a)), v = new Vec3(MathF.Sin(c), 0f, MathF.Cos(c)), up = new Vec3(0f, y, 0f);
                b.Triangle(up + u * inner, up + u * outer, up + v * outer, Vec3.Up);
                if (inner > 0f) b.Triangle(up + u * inner, up + v * outer, up + v * inner, Vec3.Up);
            }
        }

        /// <summary>The stick: the marshmallow's middle at the origin, z to the tip, bare at that end.</summary>
        public static ArtModel Stick()
        {
            var b = new ModelBuilder("ToastStick");
            b.Paint("Twig", Stick1, Stick1.Scaled(0.12f), 0.1f);
            Vec3 far = new Vec3(0f, 0f, -ToastLook.StickLength - 0.20f), knot = new Vec3(0.012f, -0.008f, -0.52f), bare = new Vec3(0f, 0f, -0.20f);
            b.Tube(far, knot, 0.0165f, 0.0140f, 7, true, false);
            b.Tube(knot, bare, 0.0140f, 0.0110f, 7, false, false);
            b.Tube(knot + new Vec3(0f, 0.008f, 0f), knot + new Vec3(-0.030f, 0.040f, 0.030f), 0.0065f, 0.0040f, 5);
            var pale = new ArtColor(0.90f, 0.76f, 0.54f);
            b.Paint("Bare", pale, pale.Scaled(0.12f), 0.15f);
            b.Tube(bare, new Vec3(0f, 0f, 0.115f), 0.0105f, 0.0075f, 7, false, false);
            b.Tube(new Vec3(0f, 0f, 0.115f), new Vec3(0f, 0f, 0.150f), 0.0075f, 0f, 7, false, false);
            return b.Build();
        }

        /// <summary>The hand at the other end of it, in the stick's space; the sleeve goes back and down out of the picture.</summary>
        public static ArtModel Hand()
        {
            var b = new ModelBuilder("ToastHand");
            b.Push().Translate(0f, 0f, -ToastLook.StickLength);
            b.Paint("Glove", Glove, Glove.Scaled(0.16f), 0.2f).Soft(50f);
            b.Push().Translate(0.030f, -0.006f, 0f).Scale(0.040f, 0.050f, 0.062f).Ball(1f, 1).Pop();
            for (int i = 0; i < 4; i++)
            {
                float z = 0.044f - i * 0.030f;
                b.Tube(new Vec3(0.036f, 0.018f, z), new Vec3(-0.010f, 0.030f, z + 0.004f), 0.0165f, 0.0155f, 7);
                b.Tube(new Vec3(-0.010f, 0.030f, z + 0.004f), new Vec3(-0.030f, -0.006f, z + 0.006f), 0.0155f, 0.0135f, 7);
            }
            b.Tube(new Vec3(0.028f, 0.020f, 0.040f), new Vec3(0.004f, 0.030f, 0.100f), 0.0175f, 0.0135f, 7);
            b.Tube(new Vec3(0.034f, -0.014f, -0.040f), new Vec3(0.052f, -0.050f, -0.110f), 0.036f, 0.037f, 9, false, false);
            b.Paint("Gold", CurlingArt.Gold, CurlingArt.Gold.Scaled(0.16f), 0.2f);
            b.Tube(new Vec3(0.050f, -0.046f, -0.102f), new Vec3(0.058f, -0.064f, -0.134f), 0.047f, 0.048f, 10);
            b.Paint("Glove", Glove);
            b.Tube(new Vec3(0.057f, -0.062f, -0.130f), new Vec3(0.130f, -0.250f, -0.480f), 0.043f, 0.064f, 10, false, false);
            b.Pop();
            return b.Build();
        }

        /// <summary>
        /// The marshmallow: its middle at the origin, the stick along z, and side 0 looking to +y, the next ones on toward -x. Its picture
        /// goes round it once (u) and from its near end to its far one (v).
        /// </summary>
        public static ArtPart Marshmallow()
        {
            const int around = 24;
            // Rounded at both ends, and a little fuller in the middle: how far along, and how thick there
            float[] z = { -0.5f, -0.5f, -0.44f, -0.34f, 0f, 0.34f, 0.44f, 0.5f, 0.5f }, r = { 0f, 0.70f, 0.90f, 0.985f, 1f, 0.985f, 0.90f, 0.70f, 0f };
            var part = new ArtPart { Name = "Marshmallow", Color = White, Smoothness = 0.15f };
            for (int row = 0; row + 1 < z.Length; row++)
            {
                for (int i = 0; i < around; i++)
                {
                    float u0 = i / (float)around, u1 = (i + 1) / (float)around;
                    Vec3 a = On(u0, z[row], r[row]), c = On(u1, z[row], r[row]), d = On(u0, z[row + 1], r[row + 1]), e = On(u1, z[row + 1], r[row + 1]);
                    if (r[row] > 0f) Corner3(part, a, d, c, u0, u0, u1, z, r, row, row + 1, row);
                    if (r[row + 1] > 0f) Corner3(part, c, d, e, u1, u0, u1, z, r, row, row + 1, row + 1);
                }
            }
            return part;
        }

        private static Vec3 On(float u, float z, float r)
        {
            float a = 2f * MathF.PI * u;
            return new Vec3(-MathF.Sin(a) * r * ToastLook.Radius, MathF.Cos(a) * r * ToastLook.Radius, z * ToastLook.Length);
        }

        private static void Corner3(ArtPart part, Vec3 a, Vec3 b, Vec3 c, float ua, float ub, float uc, float[] z, float[] r, int ra, int rb, int rc)
        {
            if (Vec3.Dot(Vec3.Cross(b - a, c - a), Normal(0.5f * (Math.Min(ua, Math.Min(ub, uc)) + Math.Max(ua, Math.Max(ub, uc))), z, r, ra == rb ? rc : ra, ra != rb ? rb : rc)) < 0f)
            {
                (b, c) = (c, b);
                (ub, uc) = (uc, ub);
                (rb, rc) = (rc, rb);
            }
            Corner(part, a, ua, z, r, ra);
            Corner(part, b, ub, z, r, rb);
            Corner(part, c, uc, z, r, rc);
        }

        private static void Corner(ArtPart part, Vec3 at, float u, float[] z, float[] r, int row)
        {
            part.Vertices.Add(at);
            part.Normals.Add(Normal(u, z, r, Math.Max(0, row - 1), Math.Min(z.Length - 1, row + 1)));
            part.Uvs.Add(new Vec2(u, 0.5f + 0.98f * z[row]));
        }

        // Square to the skin between two rows, u round
        private static Vec3 Normal(float u, float[] z, float[] r, int from, int to)
        {
            if (from > to) (from, to) = (to, from);
            float a = 2f * MathF.PI * u, dz = (z[to] - z[from]) * ToastLook.Length, dr = (r[to] - r[from]) * ToastLook.Radius;
            return new Vec3(-MathF.Sin(a) * dz, MathF.Cos(a) * dz, -dr).Normalized();
        }

        /// <summary>One flame, a metre high from the origin: orange with yellow in it.</summary>
        public static ArtModel Flame()
        {
            var b = new ModelBuilder("ToastFlame");
            b.Paint("Orange", Orange, OrangeLight, 0f);
            Tongue(b, 0.17f, 1f, 6, 0.05f);
            b.Push().Translate(0.11f, 0f, 0.02f);
            Tongue(b, 0.09f, 0.56f, 5, 0.05f);
            b.Pop();
            b.Push().Translate(-0.10f, 0f, 0.03f);
            Tongue(b, 0.10f, 0.68f, 5, -0.05f);
            b.Pop();
            b.Paint("Yellow", Yellow, YellowLight, 0f);
            b.Push().Translate(0f, 0f, -0.075f);
            Tongue(b, 0.105f, 0.58f, 6, 0.02f);
            b.Pop();
            return b.Build();
        }

        // Thickest a little over its foot, and bent at the tip
        private static void Tongue(ModelBuilder b, float r, float high, int sides, float bend)
        {
            Vec3 foot = Vec3.Zero, belly = new Vec3(0f, high * 0.22f, 0f), neck = new Vec3(bend, high * 0.62f, 0f), tip = new Vec3(-bend * 0.4f, high, 0f);
            b.Tube(foot, belly, r * 0.70f, r, sides, false, false);
            b.Tube(belly, neck, r, r * 0.48f, sides, false, false);
            b.Tube(neck, tip, r * 0.48f, 0f, sides, false, false);
        }

        /// <summary>Sparks, going up as they are moved: a metre of them.</summary>
        public static ArtModel Sparks()
        {
            var b = new ModelBuilder("ToastSparks");
            b.Paint("Yellow", Yellow, YellowLight, 0f);
            var random = new ArtRandom(63);
            for (int i = 0; i < 14; i++) b.Push().Translate(random.Range(-0.75f, 0.75f), (i + random.Next()) / 14f, random.Range(-0.14f, 0.10f)).Ball(random.Range(0.006f, 0.013f), 0).Pop();
            return b.Build();
        }

        /// <summary>A puff of smoke, a metre across.</summary>
        public static ArtModel Smoke()
        {
            var b = new ModelBuilder("ToastSmoke");
            var grey = new ArtColor(0.62f, 0.60f, 0.62f);
            b.Paint("Smoke", grey, grey.Scaled(0.10f), 0f);
            b.Ball(0.30f, 1, 0.10f, 5);
            b.Push().Translate(0.24f, 0.18f, 0.02f).Ball(0.22f, 1, 0.10f, 6).Pop();
            b.Push().Translate(-0.20f, 0.24f, -0.02f).Ball(0.20f, 1, 0.10f, 7).Pop();
            b.Push().Translate(0.02f, 0.42f, 0f).Ball(0.17f, 0, 0.10f, 8).Pop();
            return b.Build();
        }
    }
}
