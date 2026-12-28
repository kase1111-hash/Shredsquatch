using System;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The ice fishing: the hole in a round of swept, clear ice with a rack behind it for what comes out, a stool, a
    /// windbreak and a lantern; the mat on the way to it and its sign with a fish as long as a door; the hands on the
    /// rod, the fish and their shadows. Space: FishingGame's (the hole at the origin, z away from who fishes, y 0 the lake's ice).
    /// </summary>
    public static class FishingArt
    {
        private static readonly ArtColor Snow = new ArtColor(0.93f, 0.96f, 1.00f);
        private static readonly ArtColor IceLip = new ArtColor(0.74f, 0.90f, 0.98f);
        private static readonly ArtColor IceOut = new ArtColor(0.36f, 0.64f, 0.80f), IceMid = new ArtColor(0.25f, 0.53f, 0.72f), IceIn = new ArtColor(0.17f, 0.42f, 0.62f);
        private static readonly ArtColor Crack = new ArtColor(0.62f, 0.84f, 0.94f);
        private static readonly ArtColor Water = new ArtColor(0.02f, 0.08f, 0.15f);
        private static readonly ArtColor ShadowBlue = new ArtColor(0.03f, 0.12f, 0.24f);
        private static readonly ArtColor Wood = new ArtColor(0.52f, 0.33f, 0.18f);
        private static readonly ArtColor Pole = new ArtColor(0.40f, 0.25f, 0.14f);
        private static readonly ArtColor Red = new ArtColor(0.84f, 0.16f, 0.14f);
        private static readonly ArtColor Cream = new ArtColor(1.00f, 0.95f, 0.82f);
        private static readonly ArtColor Navy = new ArtColor(0.11f, 0.24f, 0.50f);
        private static readonly ArtColor Tin = new ArtColor(0.66f, 0.71f, 0.77f);
        private static readonly ArtColor Iron = new ArtColor(0.16f, 0.17f, 0.20f);
        private static readonly ArtColor Lamp = new ArtColor(1.00f, 0.84f, 0.48f);
        private static readonly ArtColor LampLight = new ArtColor(1.00f, 0.66f, 0.26f);
        private static readonly ArtColor Glove = new ArtColor(0.16f, 0.36f, 0.72f);
        private static readonly ArtColor Cork = new ArtColor(0.80f, 0.61f, 0.38f);
        private static readonly ArtColor Gold = CurlingArt.Gold;

        #region The place

        /// <summary>Everything round the hole that stands still.</summary>
        public static ArtModel Site()
        {
            var b = new ModelBuilder("FishingSite");
            ClearIce(b);
            Rack(b);
            Stool(b);
            Windbreak(b);
            Lantern(b, new Vec3(-1.62f, 0f, 1.02f));
            Bucket(b, new Vec3(1.22f, 0f, 0.42f));
            RodRest(b);
            return b.Build();
        }

        private const int Sides = 28;

        // Swept down to the clear: darker toward the hole, where the lake is deep, and a wall of snow round it
        private static void ClearIce(ModelBuilder b)
        {
            const float r = FishingLook.ClearRadius, y = FishingLook.ClearY;
            Annulus(b.Paint("IceOut", IceOut, IceOut.Scaled(0.22f), 0.8f), r + 0.05f, r * 0.78f, y);
            Annulus(b.Paint("IceMid", IceMid, IceMid.Scaled(0.22f), 0.8f), r * 0.78f, r * 0.50f, y);
            Annulus(b.Paint("IceIn", IceIn, IceIn.Scaled(0.22f), 0.8f), r * 0.50f, FishingLook.HoleRadius, y);

            b.Paint("Crack", Crack, Crack.Scaled(0.15f), 0.6f);
            Split(b, -0.32f, 0.18f, -1.02f, 0.58f, 11);
            Split(b, 0.28f, 0.22f, 0.72f, 0.90f, 12);
            Split(b, 0.34f, -0.12f, 1.10f, -0.36f, 13);
            Split(b, -0.24f, -0.28f, -0.52f, -1.02f, 14);

            b.Paint("Lip", IceLip, IceLip.Scaled(0.20f), 0.7f);
            LakeArtKit.Ring(b, FishingLook.HoleRadius * 0.96f, FishingLook.HoleRadius + 0.15f, 14, 0.075f, y, 3, 0.10f);
            b.Paint("Water", Water, 0.9f);
            Annulus(b, FishingLook.HoleRadius + 0.02f, 0f, FishingLook.WaterY);

            // What was swept away lies round it in a low bank
            b.Paint("Snow", Snow, 0.1f);
            const int sides = 26;
            for (int i = 0; i < sides; i++)
            {
                Vec3 a = Bank(i, sides, 0), c = Bank(i + 1, sides, 0), d = Bank(i, sides, 1), e = Bank(i + 1, sides, 1), f = Bank(i, sides, 2), g = Bank(i + 1, sides, 2);
                b.Triangle(a, d, e, Vec3.Up);
                b.Triangle(a, e, c, Vec3.Up);
                b.Triangle(d, f, g, Vec3.Up);
                b.Triangle(d, g, e, Vec3.Up);
            }
        }

        private static Vec3 Bank(int i, int sides, int row)
        {
            var random = new ArtRandom(i % sides * 53 + row * 17 + 5);
            random.Next();
            float a = 2f * MathF.PI * i / sides, wild = random.Next(), r = FishingLook.ClearRadius;
            if (row == 0) return new Vec3(MathF.Sin(a) * (r - 0.02f + 0.06f * wild), 0.012f, MathF.Cos(a) * (r - 0.02f + 0.06f * wild));
            if (row == 1) return new Vec3(MathF.Sin(a) * (r + 0.17f + 0.07f * wild), 0.07f + 0.075f * wild, MathF.Cos(a) * (r + 0.17f + 0.07f * wild));
            return new Vec3(MathF.Sin(a) * (r + 0.42f + 0.22f * wild), -0.02f, MathF.Cos(a) * (r + 0.42f + 0.22f * wild));
        }

        private static void Annulus(ModelBuilder b, float outer, float inner, float y)
        {
            for (int i = 0; i < Sides; i++)
            {
                float a = 2f * MathF.PI * i / Sides, c = 2f * MathF.PI * (i + 1) / Sides;
                Vec3 u = new Vec3(MathF.Sin(a), 0f, MathF.Cos(a)), v = new Vec3(MathF.Sin(c), 0f, MathF.Cos(c)), up = new Vec3(0f, y, 0f);
                b.Triangle(up + u * inner, up + u * outer, up + v * outer, Vec3.Up);
                if (inner > 0f) b.Triangle(up + u * inner, up + v * outer, up + v * inner, Vec3.Up);
            }
        }

        // A crack from here to there with a kink or two, thinning out
        private static void Split(ModelBuilder b, float x0, float z0, float x1, float z1, int seed)
        {
            var random = new ArtRandom(seed);
            const int steps = 4;
            const float y = FishingLook.ClearY + 0.004f;
            float dx = x1 - x0, dz = z1 - z0, length = MathF.Sqrt(dx * dx + dz * dz), sx = -dz / length, sz = dx / length;
            Vec3 before = new Vec3(x0, y, z0);
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, off = i == steps ? 0f : random.Range(-0.09f, 0.09f), wide = 0.013f * (1f - (i - 1f) / steps), wideTo = 0.013f * (1f - t);
                var to = new Vec3(x0 + dx * t + sx * off, y, z0 + dz * t + sz * off);
                var side = new Vec3(sx, 0f, sz);
                b.Triangle(before - side * wide, before + side * wide, to + side * wideTo, Vec3.Up);
                if (wideTo > 0f) b.Triangle(before - side * wide, to + side * wideTo, to - side * wideTo, Vec3.Up);
                before = to;
            }
        }

        // A pole between two forked sticks
        private static void Rack(ModelBuilder b)
        {
            const float half = 0.5f * FishingGame.MostShown * FishingLook.RackApart + 0.10f, y = FishingLook.RackY + 0.02f, z = FishingLook.RackZ;
            b.Paint("Pole", Pole, 0.15f);
            b.Tube(new Vec3(-half - 0.14f, y, z), new Vec3(half + 0.14f, y + 0.02f, z), 0.024f, 0.020f, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                Vec3 fork = new Vec3(s * half, y - 0.10f, z);
                b.Tube(new Vec3(s * (half + 0.04f), -0.05f, z + 0.02f), fork, 0.036f, 0.028f, 6);
                b.Tube(fork, fork + new Vec3(0.02f, 0.22f, -0.075f), 0.022f, 0.014f, 5);
                b.Tube(fork, fork + new Vec3(-0.02f, 0.20f, 0.080f), 0.022f, 0.014f, 5);
                // Kicked into a little heap of snow
                b.Paint("Snow", Snow, 0.1f);
                b.Push().Translate(s * (half + 0.04f), 0f, z).Scale(0.22f, 0.13f, 0.20f).Ball(1f, 0, 0.12f, 3 + s).Pop();
                b.Paint("Pole", Pole);
            }
            // Hooks to hang them from
            b.Paint("Iron", Iron, 0.4f);
            for (int i = 0; i < FishingGame.MostShown; i++)
            {
                Vec3 mouth = FishingLook.Hangs(i);
                b.Tube(new Vec3(mouth.X, y + 0.02f, mouth.Z), new Vec3(mouth.X, mouth.Y - 0.02f, mouth.Z), 0.006f, 0.006f, 3, false, false);
            }
        }

        private static void Stool(ModelBuilder b)
        {
            const float z = FishingLook.StoolZ;
            b.Paint("Wood", Wood, 0.2f);
            b.Push().Translate(0f, 0.44f, z).Box(0.52f, 0.05f, 0.34f).Pop();
            for (int x = -1; x <= 1; x += 2)
            {
                for (int s = -1; s <= 1; s += 2) b.Tube(new Vec3(x * 0.24f, -0.03f, z + s * 0.16f), new Vec3(x * 0.19f, 0.42f, z + s * 0.11f), 0.022f, 0.022f, 5, false, false);
            }
            // A cushion on it
            b.Paint("Red", Red, Red.Scaled(0.08f), 0.1f);
            b.Push().Translate(0f, 0.465f, z).TaperedBox(0.46f, 0.30f, 0.06f, 0.38f, 0.22f).Pop();
        }

        // The forked stick the rod lies on while nobody fishes
        private static void RodRest(ModelBuilder b)
        {
            Vec3 rod = FishingLook.Rod(null, 0.16f), fork = rod - new Vec3(0f, 0.055f, 0f);
            b.Paint("Pole", Pole, 0.15f);
            b.Tube(new Vec3(rod.X + 0.02f, -0.05f, rod.Z), fork, 0.020f, 0.015f, 5);
            b.Tube(fork, rod + new Vec3(0.045f, 0.045f, 0f), 0.013f, 0.009f, 4);
            b.Tube(fork, rod + new Vec3(-0.045f, 0.045f, 0f), 0.013f, 0.009f, 4);
        }

        // Striped canvas between four sticks, bellied a little by the wind
        private static void Windbreak(ModelBuilder b)
        {
            var at = new[] { new Vec3(1.70f, 0f, 2.25f), new Vec3(2.22f, 0f, 1.62f), new Vec3(2.46f, 0f, 0.80f), new Vec3(2.40f, 0f, -0.06f) };
            const float high = 1.16f;
            for (int i = 0; i + 1 < at.Length; i++)
            {
                Vec3 along = at[i + 1] - at[i], face = Vec3.Cross(along, Vec3.Up).Normalized();
                if (Vec3.Dot(face, at[i]) > 0f) face = face * -1f;
                const int stripes = 4;
                for (int k = 0; k < stripes; k++)
                {
                    b.Paint((k + i) % 2 == 0 ? "Red" : "Cream", (k + i) % 2 == 0 ? Red : Cream, (k + i) % 2 == 0 ? Red.Scaled(0.08f) : Cream.Scaled(0.08f), 0.1f);
                    float t0 = k / (float)stripes, t1 = (k + 1) / (float)stripes;
                    Vec3 p = at[i] + along * t0 + face * (-0.10f * 4f * t0 * (1f - t0)), q = at[i] + along * t1 + face * (-0.10f * 4f * t1 * (1f - t1));
                    Vec3 low = new Vec3(0f, 0.08f, 0f), top = new Vec3(0f, high, 0f), thick = face * 0.006f;
                    Sheet(b, p + low, q + low, q + top, p + top, thick, face);
                }
            }
            for (int i = 0; i < at.Length; i++)
            {
                b.Paint("Pole", Pole, 0.15f);
                b.Tube(at[i] - new Vec3(0f, 0.05f, 0f), at[i] + new Vec3(0f, high + 0.12f, 0f), 0.024f, 0.020f, 6);
                b.Paint("Gold", Gold, 0.4f);
                b.Push().Translate(at[i].X, high + 0.15f, at[i].Z).Ball(0.036f, 0).Pop();
            }
        }

        // Both faces of a cloth
        private static void Sheet(ModelBuilder b, Vec3 a, Vec3 c, Vec3 d, Vec3 e, Vec3 thick, Vec3 face)
        {
            b.Triangle(a + thick, c + thick, d + thick, face);
            b.Triangle(a + thick, d + thick, e + thick, face);
            b.Triangle(a - thick, c - thick, d - thick, face * -1f);
            b.Triangle(a - thick, d - thick, e - thick, face * -1f);
        }

        // A lantern hung from a bent stick
        private static void Lantern(ModelBuilder b, Vec3 foot)
        {
            Vec3 top = foot + new Vec3(0.02f, 1.42f, 0f), hook = top + new Vec3(0.26f, 0.05f, -0.10f);
            b.Paint("Pole", Pole, 0.15f);
            b.Tube(foot - new Vec3(0f, 0.05f, 0f), top, 0.032f, 0.024f, 6);
            b.Tube(top, hook, 0.022f, 0.016f, 5);
            b.Push().Translate(hook.X, hook.Y - 0.32f, hook.Z);
            b.Paint("Iron", Iron, 0.4f);
            b.Tube(new Vec3(0f, 0.20f, 0f), new Vec3(0f, 0.33f, 0f), 0.006f, 0.006f, 3, false, false);
            b.Tube(new Vec3(0f, 0.115f, 0f), new Vec3(0f, 0.205f, 0f), 0.095f, 0.018f, 6);
            b.Tube(new Vec3(0f, -0.135f, 0f), new Vec3(0f, -0.10f, 0f), 0.085f, 0.085f, 6);
            for (int i = 0; i < 3; i++)
            {
                float a = 2f * MathF.PI * (i + 0.5f) / 3f;
                b.Tube(new Vec3(MathF.Sin(a) * 0.078f, -0.11f, MathF.Cos(a) * 0.078f), new Vec3(MathF.Sin(a) * 0.078f, 0.12f, MathF.Cos(a) * 0.078f), 0.008f, 0.008f, 3, false, false);
            }
            b.Paint("Lamp", Lamp, LampLight, 0.3f);
            b.Tube(new Vec3(0f, -0.10f, 0f), new Vec3(0f, 0.115f, 0f), 0.066f, 0.066f, 8, false, false);
            b.Pop();
            b.Paint("Snow", Snow, 0.1f);
            b.Push().Translate(foot.X, 0f, foot.Z).Scale(0.20f, 0.12f, 0.20f).Ball(1f, 0, 0.12f, 8).Pop();
        }

        // The bucket: a small tail over its edge says what it is for
        private static void Bucket(ModelBuilder b, Vec3 at)
        {
            b.Push().Translate(at.X, at.Y, at.Z);
            b.Paint("Tin", Tin, 0.55f);
            b.Tube(new Vec3(0f, 0f, 0f), new Vec3(0f, 0.30f, 0f), 0.12f, 0.165f, 12, false, false);
            b.Paint("Navy", Navy, 0.3f);
            b.Tube(new Vec3(0f, 0.14f, 0f), new Vec3(0f, 0.21f, 0f), 0.143f, 0.153f, 12, false, false);
            b.Paint("Iron", Iron, 0.4f);
            b.Tube(new Vec3(0f, 0.285f, 0f), new Vec3(0f, 0.305f, 0f), 0.172f, 0.172f, 12, false, false);
            b.Paint("Water", Water, 0.9f);
            for (int i = 0; i < 12; i++)
            {
                float a = 2f * MathF.PI * i / 12f, c = 2f * MathF.PI * (i + 1) / 12f;
                b.Triangle(new Vec3(0f, 0.27f, 0f), new Vec3(MathF.Sin(a) * 0.164f, 0.27f, MathF.Cos(a) * 0.164f), new Vec3(MathF.Sin(c) * 0.164f, 0.27f, MathF.Cos(c) * 0.164f), Vec3.Up);
            }
            b.Paint("Tail", new ArtColor(0.90f, 0.47f, 0.26f), 0.35f);
            for (int s = -1; s <= 1; s += 2)
            {
                var root = new Vec3(0.02f, 0.33f, -0.02f);
                Vec3 tip = root + new Vec3(s * 0.085f, 0.13f, 0f), notch = root + new Vec3(0f, 0.075f, 0f);
                b.Triangle(root, notch, tip, new Vec3(0f, 0f, -1f));
                b.Triangle(root, notch, tip, new Vec3(0f, 0f, 1f));
            }
            b.Tube(new Vec3(0.02f, 0.24f, -0.02f), new Vec3(0.02f, 0.34f, -0.02f), 0.035f, 0.014f, 5, false, false);
            b.Pop();
        }

        /// <summary>
        /// The mat across the strip of snow, from z 0 down to length: ice blue with a big fish on it that swims to where
        /// the hole is (toX: +1 or -1).
        /// </summary>
        public static ArtModel Mat(float halfWidth, float length, int toX)
        {
            var b = new ModelBuilder("FishingMat");
            const float edge = 0.24f, y = 0.07f + PropArt.DecalLift;
            float mid = length * 0.5f, s = toX < 0 ? -1f : 1f;
            b.Paint("Cream", Cream, 0.1f);
            b.Push().Translate(0f, 0.015f, mid).Box(2f * halfWidth, 0.07f, length).Pop();
            b.Paint("Navy", Navy, 0.1f);
            b.Push().Translate(0f, 0.035f, mid).Box(2f * (halfWidth - edge), 0.07f, length - 2f * edge).Pop();

            // The fish: an almond, a tail and an eye, long enough to be read from a board coming down
            b.Paint("Gold", Gold, 0.15f);
            const int steps = 12;
            const float half = 1.75f, high = 1.05f;
            Vec3 P(float x, float z, float up = 0f) => new Vec3(s * x, y + up, mid + z);
            for (int i = 0; i < steps; i++)
            {
                float x0 = -half + 2f * half * i / steps, x1 = -half + 2f * half * (i + 1) / steps;
                float h0 = high * MathF.Sin(MathF.PI * i / steps), h1 = high * MathF.Sin(MathF.PI * (i + 1) / steps);
                b.Triangle(P(x0, -h0), P(x0, h0), P(x1, h1), Vec3.Up);
                b.Triangle(P(x0, -h0), P(x1, h1), P(x1, -h1), Vec3.Up);
            }
            b.Triangle(P(-half + 0.35f, 0f), P(-half - 0.95f, 0.95f), P(-half - 0.55f, 0f), Vec3.Up);
            b.Triangle(P(-half + 0.35f, 0f), P(-half - 0.55f, 0f), P(-half - 0.95f, -0.95f), Vec3.Up);
            b.Paint("Navy", Navy);
            for (int i = 0; i < 8; i++)
            {
                float a = 2f * MathF.PI * i / 8f, c = 2f * MathF.PI * (i + 1) / 8f;
                b.Triangle(P(1.05f, -0.22f, PropArt.DecalLift), P(1.05f + 0.15f * MathF.Sin(a), -0.22f + 0.15f * MathF.Cos(a), PropArt.DecalLift), P(1.05f + 0.15f * MathF.Sin(c), -0.22f + 0.15f * MathF.Cos(c), PropArt.DecalLift), Vec3.Up);
            }
            // The gill
            b.Triangle(P(0.62f, -0.52f, PropArt.DecalLift), P(0.74f, 0f, PropArt.DecalLift), P(0.52f, 0f, PropArt.DecalLift), Vec3.Up);
            b.Triangle(P(0.62f, 0.52f, PropArt.DecalLift), P(0.74f, 0f, PropArt.DecalLift), P(0.52f, 0f, PropArt.DecalLift), Vec3.Up);
            return b.Build();
        }

        /// <summary>
        /// The sign, its word on both faces, and over it a trout as long as a sledge, its nose to where the hole is
        /// (toX: +1 or -1). The word faces -z, up the lake.
        /// </summary>
        public static ArtModel Sign(string word, int toX)
        {
            var b = new ModelBuilder("FishingSign");
            const float cell = 0.13f, boardY = 2.25f, boardHeight = 1.05f, depth = 0.10f;
            float width = PropArt.TextWidth(word, cell) + 0.7f;
            b.Paint("Pole", Pole, 0.15f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * (width * 0.5f - 0.3f), 1.2f, 0.09f).Box(0.16f, 3.0f, 0.16f).Pop();
                b.Paint("Snow", Snow, 0.1f);
                b.Push().Translate(s * (width * 0.5f - 0.3f), 0f, 0.09f).Scale(0.42f, 0.26f, 0.42f).Ball(1f, 1, 0.12f, 5 + s).Pop();
                b.Paint("Pole", Pole);
            }
            b.Paint("Navy", Navy, Navy.Scaled(0.10f), 0.3f);
            b.Push().Translate(0f, boardY, 0f).Box(width, boardHeight, depth).Pop();
            b.Paint("Letters", Cream, Cream.Scaled(0.30f), 0.3f);
            b.Push().Translate(0f, boardY, 0f);
            PropArt.BlockText(b, word, cell, -depth * 0.5f - PropArt.DecalLift);
            b.RotateY(180f);
            PropArt.BlockText(b, word, cell, -depth * 0.5f - PropArt.DecalLift);
            b.Pop();
            b.Paint("Snow", Snow, 0.1f);
            b.Push().Translate(0f, boardY + boardHeight * 0.5f + 0.045f, 0f).TaperedBox(width + 0.10f, 0.28f, 0.13f, width - 0.16f, 0.10f).Pop();

            // Lying along the top, nose to the hole
            b.Push().RotateY(toX < 0 ? 180f : 0f).Translate(1.5f, boardY + boardHeight * 0.5f + 0.50f, 0f).RotateZ(-90f).Scale(3f);
            Fish(b, FishingCatch.Trout);
            b.Pop();
            return b.Build();
        }

        #endregion

        #region In the hands

        /// <summary>The rod's cork with the reel under it: its grip at the origin, z along the rod.</summary>
        public static ArtModel Handle()
        {
            var b = new ModelBuilder("FishingHandle");
            b.Paint("Cork", Cork, Cork.Scaled(0.10f), 0.2f);
            b.Tube(new Vec3(0f, 0f, -0.26f), new Vec3(0f, 0f, 0.13f), 0.021f, 0.018f, 8);
            b.Paint("Iron", Iron, 0.5f);
            b.Tube(new Vec3(0f, 0f, 0.13f), new Vec3(0f, 0f, 0.17f), 0.014f, 0.012f, 6);
            b.Tube(new Vec3(0f, -0.01f, 0.06f), new Vec3(0f, -0.055f, 0.06f), 0.009f, 0.009f, 4, false, false);
            // The reel: a red drum on its side
            b.Paint("Red", Red, Red.Scaled(0.12f), 0.5f);
            b.Tube(new Vec3(-0.030f, -0.095f, 0.06f), new Vec3(0.030f, -0.095f, 0.06f), 0.052f, 0.052f, 12);
            b.Paint("Gold", Gold, 0.5f);
            b.Tube(new Vec3(-0.036f, -0.095f, 0.06f), new Vec3(-0.028f, -0.095f, 0.06f), 0.030f, 0.030f, 8);

            return b.Build();
        }

        /// <summary>The right hand on that cork, in its space.</summary>
        public static ArtModel Hand()
        {
            var b = new ModelBuilder("FishingHand");
            b.Paint("Glove", Glove, Glove.Scaled(0.14f), 0.2f).Soft(50f);
            // The back of the hand, four fingers round the cork, the thumb along it
            b.Push().Translate(0.030f, 0.012f, -0.075f).Scale(0.040f, 0.052f, 0.062f).Ball(1f, 1).Pop();
            for (int i = 0; i < 4; i++)
            {
                float z = -0.030f - i * 0.030f;
                b.Tube(new Vec3(0.040f, 0.024f, z), new Vec3(-0.012f, 0.036f, z + 0.008f), 0.0165f, 0.0155f, 7);
                b.Tube(new Vec3(-0.012f, 0.036f, z + 0.008f), new Vec3(-0.034f, -0.006f, z + 0.010f), 0.0155f, 0.0135f, 7);
            }
            b.Tube(new Vec3(0.030f, 0.030f, -0.050f), new Vec3(0.008f, 0.036f, 0.028f), 0.018f, 0.014f, 7);
            b.Tube(new Vec3(0.034f, 0.000f, -0.115f), new Vec3(0.066f, -0.040f, -0.185f), 0.036f, 0.037f, 9, false, false);
            b.Paint("Gold", Gold, Gold.Scaled(0.14f), 0.2f);
            b.Tube(new Vec3(0.064f, -0.036f, -0.178f), new Vec3(0.078f, -0.055f, -0.208f), 0.047f, 0.048f, 10);
            b.Paint("Glove", Glove);
            b.Tube(new Vec3(0.076f, -0.052f, -0.204f), new Vec3(0.250f, -0.290f, -0.560f), 0.043f, 0.066f, 10, false, false);
            return b.Build();
        }

        /// <summary>How far the crank's knob goes round the reel's axle, and where that axle ends, in the hand's space.</summary>
        public const float CrankRadius = 0.062f;
        public static readonly Vec3 Axle = new Vec3(-0.052f, -0.095f, 0.06f);

        /// <summary>The crank: from the axle at the origin along +y to its knob.</summary>
        public static ArtModel Crank()
        {
            var b = new ModelBuilder("FishingCrank");
            b.Paint("Iron", Iron, 0.5f);
            b.Tube(new Vec3(0.018f, 0f, 0f), new Vec3(-0.004f, 0f, 0f), 0.008f, 0.008f, 5);
            b.Push().Translate(0f, 0.5f * CrankRadius, 0f).Box(0.007f, CrankRadius + 0.012f, 0.014f).Pop();
            b.Paint("Gold", Gold, 0.4f);
            b.Tube(new Vec3(0f, CrankRadius, 0f), new Vec3(-0.036f, CrankRadius, 0f), 0.011f, 0.013f, 7);
            return b.Build();
        }

        /// <summary>The left hand that turns it, closed round the knob at the origin.</summary>
        public static ArtModel CrankHand()
        {
            var b = new ModelBuilder("FishingCrankHand");
            b.Paint("Glove", Glove, Glove.Scaled(0.14f), 0.2f).Soft(50f);
            b.Push().Translate(-0.052f, -0.004f, -0.022f).Scale(0.042f, 0.040f, 0.050f).Ball(1f, 1).Pop();
            b.Tube(new Vec3(-0.044f, 0.024f, 0.004f), new Vec3(-0.012f, 0.016f, 0.012f), 0.0165f, 0.0135f, 7);
            b.Tube(new Vec3(-0.050f, -0.020f, 0.006f), new Vec3(-0.014f, -0.014f, 0.010f), 0.0165f, 0.0135f, 7);
            b.Tube(new Vec3(-0.066f, -0.010f, -0.055f), new Vec3(-0.090f, -0.040f, -0.105f), 0.034f, 0.036f, 9, false, false);
            b.Paint("Gold", Gold, Gold.Scaled(0.14f), 0.2f);
            b.Tube(new Vec3(-0.088f, -0.037f, -0.100f), new Vec3(-0.100f, -0.051f, -0.128f), 0.046f, 0.047f, 10);
            b.Paint("Glove", Glove);
            b.Tube(new Vec3(-0.099f, -0.049f, -0.124f), new Vec3(-0.270f, -0.260f, -0.480f), 0.043f, 0.064f, 10, false, false);
            return b.Build();
        }

        /// <summary>The colour of the rod and of the line, which are drawn as they bend (FishingSet).</summary>
        public static ArtModel RodDot() => Dot("Rod", new ArtColor(0.86f, 0.22f, 0.12f));
        public static ArtModel LineDot() => Dot("Line", new ArtColor(0.98f, 0.98f, 0.92f));

        private static ArtModel Dot(string name, ArtColor colour)
        {
            var b = new ModelBuilder("Fishing" + name);
            b.Paint(name, colour, colour.Scaled(0.15f), 0.4f);
            b.Triangle(new Vec3(-0.01f, 0f, 0f), new Vec3(0f, 0f, 0.01f), new Vec3(0.01f, 0f, 0f), Vec3.Up);
            return b.Build();
        }

        /// <summary>The float: red over white, a stick through it.</summary>
        public static ArtModel Float()
        {
            var b = new ModelBuilder("FishingFloat");
            b.Paint("Red", Red, Red.Scaled(0.35f), 0.5f);
            b.Tube(new Vec3(0f, 0.002f, 0f), new Vec3(0f, 0.034f, 0f), 0.046f, 0.036f, 10, false, false);
            b.Tube(new Vec3(0f, 0.034f, 0f), new Vec3(0f, 0.050f, 0f), 0.036f, 0.010f, 10);
            b.Paint("Cream", Cream, Cream.Scaled(0.25f), 0.5f);
            b.Tube(new Vec3(0f, -0.036f, 0f), new Vec3(0f, 0.002f, 0f), 0.026f, 0.046f, 10, true, false);
            b.Tube(new Vec3(0f, 0.045f, 0f), new Vec3(0f, 0.105f, 0f), 0.007f, 0.005f, 5);
            return b.Build();
        }

        /// <summary>A bite: the mark that jumps up over the hole, facing who fishes.</summary>
        public static ArtModel Bang()
        {
            var b = new ModelBuilder("FishingBang");
            for (int i = 0; i < 2; i++)
            {
                float grow = i == 0 ? 0.030f : 0f, z = i == 0 ? 0.012f : -0.012f;
                if (i == 0) b.Paint("Iron", Iron, 0.2f);
                else b.Paint("Gold", Gold, Gold.Scaled(0.7f), 0.2f);
                b.Push().Translate(0f, 0.17f - grow, z).TaperedBox(0.075f + 2f * grow, 0.02f, 0.30f + 2f * grow, 0.135f + 2f * grow, 0.02f).Pop();
                b.Push().Translate(0f, 0.065f, z).Box(0.095f + 2f * grow, 0.095f + 2f * grow, 0.02f).Pop();
            }
            return b.Build();
        }

        /// <summary>Drops thrown up out of the hole: scaled up and outward as they fly.</summary>
        public static ArtModel Splash()
        {
            var b = new ModelBuilder("FishingSplash");
            var random = new ArtRandom(77);
            b.Paint("Drop", new ArtColor(0.80f, 0.93f, 1f), new ArtColor(0.12f, 0.16f, 0.20f), 0.8f);
            for (int i = 0; i < 16; i++)
            {
                float a = 2f * MathF.PI * (i + 0.6f * random.Next()) / 16f, r = random.Range(0.35f, 1f), y = random.Range(0.4f, 1f) * (1.25f - 0.6f * r);
                b.Push().Translate(MathF.Sin(a) * r, y, MathF.Cos(a) * r).Ball(random.Range(0.035f, 0.075f), 0).Pop();
            }
            return b.Build();
        }

        #endregion

        #region Fish

        /// <summary>
        /// A fish a metre long that hangs by its mouth: the mouth at the origin, the tail at y -1, its back to +x and its side to
        /// -z. The set scales it to its weight.
        /// </summary>
        public static ArtModel Fish(FishingCatch kind)
        {
            var b = new ModelBuilder("Fish" + kind);
            Fish(b, kind);
            return b.Build();
        }

        private struct Shape
        {
            /// <summary>Its deepest (from back to belly) and widest, as a share of its length; where along it that is.</summary>
            public float Deep, Wide, Where;
            /// <summary>How thick it is just before the tail, and how blunt its snout.</summary>
            public float Thin, Blunt;
            public ArtColor Back, Side, Belly, Fin, Mark;
        }

        private static Shape ShapeOf(FishingCatch kind)
        {
            switch (kind)
            {
                case FishingCatch.Perch:
                    return new Shape
                    {
                        Deep = 0.33f, Wide = 0.16f, Where = 0.36f, Thin = 0.085f, Blunt = 0.55f, Back = new ArtColor(0.24f, 0.38f, 0.16f),
                        Side = new ArtColor(0.70f, 0.74f, 0.26f), Belly = new ArtColor(0.97f, 0.95f, 0.80f), Fin = new ArtColor(0.94f, 0.33f, 0.12f), Mark = new ArtColor(0.14f, 0.24f, 0.12f)
                    };
                case FishingCatch.Char:
                    return new Shape
                    {
                        Deep = 0.23f, Wide = 0.14f, Where = 0.40f, Thin = 0.075f, Blunt = 0.45f, Back = new ArtColor(0.13f, 0.30f, 0.34f),
                        Side = new ArtColor(0.26f, 0.56f, 0.56f), Belly = new ArtColor(0.98f, 0.45f, 0.22f), Fin = new ArtColor(0.96f, 0.36f, 0.20f), Mark = new ArtColor(1.00f, 0.84f, 0.62f)
                    };
                case FishingCatch.Trout:
                    return new Shape
                    {
                        Deep = 0.25f, Wide = 0.14f, Where = 0.40f, Thin = 0.085f, Blunt = 0.45f, Back = new ArtColor(0.34f, 0.40f, 0.24f),
                        Side = new ArtColor(0.80f, 0.76f, 0.62f), Belly = new ArtColor(1.00f, 0.95f, 0.86f), Fin = new ArtColor(0.70f, 0.52f, 0.30f), Mark = new ArtColor(0.90f, 0.32f, 0.42f)
                    };
                case FishingCatch.Burbot:
                    return new Shape
                    {
                        Deep = 0.18f, Wide = 0.17f, Where = 0.26f, Thin = 0.06f, Blunt = 0.70f, Back = new ArtColor(0.36f, 0.26f, 0.13f),
                        Side = new ArtColor(0.62f, 0.48f, 0.24f), Belly = new ArtColor(0.95f, 0.88f, 0.70f), Fin = new ArtColor(0.44f, 0.32f, 0.16f), Mark = new ArtColor(0.24f, 0.17f, 0.09f)
                    };
                case FishingCatch.Pike:
                    return new Shape
                    {
                        Deep = 0.17f, Wide = 0.115f, Where = 0.52f, Thin = 0.065f, Blunt = 0.30f, Back = new ArtColor(0.16f, 0.30f, 0.14f),
                        Side = new ArtColor(0.36f, 0.56f, 0.24f), Belly = new ArtColor(0.97f, 0.95f, 0.78f), Fin = new ArtColor(0.80f, 0.42f, 0.18f), Mark = new ArtColor(0.86f, 0.88f, 0.48f)
                    };
                default:
                    return new Shape
                    {
                        Deep = 0.18f, Wide = 0.16f, Where = 0.36f, Thin = 0.05f, Blunt = 0.22f, Back = new ArtColor(0.25f, 0.30f, 0.38f),
                        Side = new ArtColor(0.50f, 0.57f, 0.65f), Belly = new ArtColor(0.94f, 0.95f, 0.96f), Fin = new ArtColor(0.30f, 0.36f, 0.45f), Mark = new ArtColor(0.86f, 0.88f, 0.88f)
                    };
            }
        }

        private const int Rings = 11, Around = 10;
        private const float BodyTo = 0.86f;

        // Half its depth this far along it, 0 the snout to 1 the root of the tail, as a share of the deepest
        private static float Depth(in Shape s, float t)
        {
            if (t < s.Where)
            {
                float k = t / s.Where;
                return MathF.Pow(MathF.Sin(k * MathF.PI * 0.5f), 1f - 0.62f * s.Blunt);
            }
            float e = (t - s.Where) / (1f - s.Where), end = s.Thin / s.Deep;
            return end + (1f - end) * (0.5f + 0.5f * MathF.Cos(MathF.PI * MathF.Pow(e, 1.15f)));
        }

        // Its corner k of ring i. The back is a little rounder than the belly
        private static Vec3 Skin(in Shape s, int i, int k)
        {
            float t = i / (float)Rings, a = 2f * MathF.PI * k / Around, d = i == 0 ? 0.12f : Depth(s, t);
            return new Vec3(MathF.Cos(a) * d * s.Deep * 0.5f, -t * BodyTo, MathF.Sin(a) * d * s.Wide * 0.5f);
        }

        private static void Fish(ModelBuilder b, FishingCatch kind)
        {
            if (kind == FishingCatch.Boot)
            {
                Boot(b);
                return;
            }
            Shape s = ShapeOf(kind);
            for (int i = 0; i < Rings; i++)
            {
                for (int k = 0; k < Around; k++)
                {
                    // k 0 is the back, 5 the belly
                    int down = Math.Min((k + Around) % Around, Around - 1 - k);
                    bool bar = kind == FishingCatch.Perch && i >= 2 && i <= 9 && i % 2 == 0;
                    if (down <= 1) b.Paint("Back", s.Back, s.Back.Scaled(0.10f), 0.55f).Soft(60f);
                    else if (down >= 4) b.Paint("Belly", s.Belly, s.Belly.Scaled(0.10f), 0.55f).Soft(60f);
                    else b.Paint("Side", s.Side, s.Side.Scaled(0.10f), 0.55f).Soft(60f);
                    if (bar && down <= 2) b.Paint("Mark", s.Mark, 0.5f);
                    Vec3 p = Skin(s, i, k), q = Skin(s, i, k + 1), u = Skin(s, i + 1, k), v = Skin(s, i + 1, k + 1);
                    float mid = 2f * MathF.PI * (k + 0.5f) / Around;
                    var outward = new Vec3(MathF.Cos(mid), 0f, MathF.Sin(mid));
                    b.Triangle(p, u, v, outward);
                    b.Triangle(p, v, q, outward);
                }
            }

            float half = s.Deep * 0.5f, thin = s.Thin * 0.5f;
            b.Paint("Fin", s.Fin, s.Fin.Scaled(0.12f), 0.35f);
            // The tail, forked but for the burbot's round one and the old one's, whose upper half is the longer
            if (kind == FishingCatch.Burbot)
            {
                Fin(b, thin, -0.84f, 0.075f, -0.93f, 0.04f, -1f, -0.04f, -1f);
                Fin(b, thin, -0.84f, -0.04f, -1f, -0.075f, -0.93f, -thin, -0.84f);
                // Long low fins down its back and its belly
                Fin(b, half * 0.80f, -0.46f, half + 0.030f, -0.50f, half * 0.45f + 0.040f, -0.78f, thin * 0.8f, -0.82f);
                Fin(b, -half * 0.72f, -0.50f, -half - 0.020f, -0.54f, -half * 0.45f - 0.035f, -0.78f, -thin * 0.8f, -0.82f);
            }
            else
            {
                float up = kind == FishingCatch.Sturgeon ? 0.17f : 0.13f, low = kind == FishingCatch.Sturgeon ? 0.07f : 0.13f, notch = -0.925f;
                Fin(b, thin, -0.84f, up, -1f, up * 0.55f, -0.985f, 0f, notch);
                Fin(b, 0f, notch, -low * 0.55f, -0.985f, -low, kind == FishingCatch.Sturgeon ? -0.93f : -1f, -thin, -0.84f);
                Fin(b, thin, -0.84f, 0f, notch, -thin, -0.84f, 0f, -0.83f);
            }

            // The back's
            if (kind == FishingCatch.Perch)
            {
                b.Paint("Mark", s.Mark, 0.4f);
                Fin(b, half * 0.93f, -0.26f, half + 0.115f, -0.32f, half + 0.075f, -0.48f, half * 0.80f, -0.52f);
                b.Paint("Fin", s.Fin);
                Fin(b, half * 0.72f, -0.55f, half * 0.72f + 0.075f, -0.59f, half * 0.45f + 0.05f, -0.70f, half * 0.45f, -0.70f);
            }
            else if (kind == FishingCatch.Pike || kind == FishingCatch.Sturgeon)
            {
                Fin(b, half * 0.62f, -0.64f, half * 0.62f + 0.085f, -0.72f, half * 0.40f + 0.06f, -0.79f, half * 0.40f, -0.78f);
            }
            else if (kind != FishingCatch.Burbot)
            {
                Fin(b, half * 0.96f, -0.34f, half + 0.085f, -0.40f, half + 0.030f, -0.52f, half * 0.90f, -0.51f);
                // The little one of the trout's family
                Fin(b, half * 0.50f, -0.71f, half * 0.50f + 0.035f, -0.75f, half * 0.45f + 0.025f, -0.77f, half * 0.40f, -0.75f);
            }
            if (kind != FishingCatch.Burbot)
            {
                Fin(b, -half * 0.86f, -0.46f, -half * 0.86f - 0.070f, -0.53f, -half * 0.86f - 0.030f, -0.56f, -half * 0.76f, -0.54f);
                Fin(b, -half * 0.60f, -0.64f, -half * 0.60f - 0.070f, -0.72f, -half * 0.42f - 0.040f, -0.75f, -half * 0.45f, -0.73f);
            }

            float gill = kind == FishingCatch.Pike ? 0.27f : 0.22f, wide = s.Wide * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                var face = new Vec3(0f, 0f, side);
                // One by the gill, laid back along the side
                float z = side * (wide * 0.98f + 0.004f);
                b.Paint("Fin", s.Fin);
                Vec3 root = new Vec3(-half * 0.42f, -gill - 0.02f, z * 0.92f), tip = new Vec3(-half * 0.55f - 0.02f, -gill - 0.15f, z + side * 0.030f), broad = new Vec3(-half * 0.12f, -gill - 0.12f, z + side * 0.012f);
                b.Triangle(root, tip, broad, face);
                b.Triangle(root, tip, broad, face * -1f);

                // The gill's edge, the eye, and the mouth
                b.Paint("Dark", Iron, 0.3f);
                float eyeY = -0.085f * (kind == FishingCatch.Pike ? 1.6f : 1f), d = Depth(s, -eyeY / BodyTo);
                Vec3 eye = new Vec3(half * d * 0.34f, eyeY, side * (wide * d * 0.90f));
                b.Paint("White", new ArtColor(1f, 0.93f, 0.62f), new ArtColor(0.15f, 0.13f, 0.08f), 0.6f);
                b.Push().Translate(eye.X, eye.Y, eye.Z).Scale(0.022f, 0.022f, 0.010f).Ball(1f, 0).Pop();
                b.Paint("Dark", Iron);
                b.Push().Translate(eye.X, eye.Y, eye.Z + side * 0.008f).Scale(0.012f, 0.012f, 0.006f).Ball(1f, 0).Pop();
                float g = Depth(s, gill / BodyTo);
                for (int i = -2; i < 2; i++)
                {
                    float a0 = i * 0.42f, a1 = (i + 1) * 0.42f;
                    Vec3 p0 = new Vec3(MathF.Sin(a0) * half * g, -gill - 0.018f * MathF.Cos(a0 * 1.6f), side * MathF.Cos(a0) * wide * g * 1.015f + side * 0.002f);
                    Vec3 p1 = new Vec3(MathF.Sin(a1) * half * g, -gill - 0.018f * MathF.Cos(a1 * 1.6f), side * MathF.Cos(a1) * wide * g * 1.015f + side * 0.002f);
                    Vec3 thick = new Vec3(0f, 0.010f, 0f);
                    b.Triangle(p0, p1, p1 + thick, face);
                    b.Triangle(p0, p1 + thick, p0 + thick, face);
                }
                Marks(b, kind, s, side, half, wide);
            }

            // Whiskers: one under the burbot's chin, four under the old one's nose
            b.Paint("Fin", s.Fin);
            if (kind == FishingCatch.Burbot) b.Tube(new Vec3(-half * 0.55f, -0.045f, 0f), new Vec3(-half * 0.55f - 0.065f, -0.075f, 0f), 0.007f, 0.003f, 4);
            if (kind != FishingCatch.Sturgeon) return;
            for (int i = 0; i < 4; i++) b.Tube(new Vec3(-half * 0.30f, -0.055f, (i - 1.5f) * 0.014f), new Vec3(-half * 0.30f - 0.055f, -0.075f, (i - 1.5f) * 0.022f), 0.005f, 0.002f, 3);
            // Bony plates down its back and its sides
            b.Paint("Mark", s.Mark, 0.4f);
            for (int i = 0; i < 9; i++)
            {
                float t = 0.27f + i * 0.066f, d = Depth(s, t);
                Vec3 at = new Vec3(half * d, -t * BodyTo, 0f), up = new Vec3(0f, 0.024f, 0f), out1 = new Vec3(0.030f, -0.010f, 0f), z = new Vec3(0f, 0f, 0.020f);
                b.Triangle(at + up, at + z, at + out1, new Vec3(0.4f, 0.4f, 1f));
                b.Triangle(at + up, at - z, at + out1, new Vec3(0.4f, 0.4f, -1f));
                b.Triangle(at - up, at + z, at + out1, new Vec3(0.4f, -0.4f, 1f));
                b.Triangle(at - up, at - z, at + out1, new Vec3(0.4f, -0.4f, -1f));
            }
        }

        // Spots down a side: pale ones, red ones, dark blotches, a rosy band
        private static void Marks(ModelBuilder b, FishingCatch kind, in Shape s, int side, float half, float wide)
        {
            if (kind == FishingCatch.Perch) return;
            var random = new ArtRandom(31 * (int)kind + 5);
            int count = kind == FishingCatch.Sturgeon ? 8 : kind == FishingCatch.Pike ? 17 : kind == FishingCatch.Burbot ? 13 : 14;
            for (int i = 0; i < count; i++)
            {
                float t = 0.30f + 0.62f * (i + 0.8f * random.Next()) / count, angle = random.Range(-0.35f, 0.75f), size = random.Range(0.010f, 0.017f), across = 1f;
                if (kind == FishingCatch.Sturgeon)
                {
                    angle = 0f;
                    size = 0.016f;
                    t = 0.29f + i * 0.082f;
                }
                if (kind == FishingCatch.Pike) across = 1.9f;
                if (kind == FishingCatch.Burbot) size *= 1.7f;
                // The trout is freckled dark as well as red
                if (kind == FishingCatch.Trout && i % 3 != 0) b.Paint("Dark", Iron, 0.3f);
                else b.Paint("Mark", s.Mark, s.Mark.Scaled(0.12f), 0.4f);
                float d = Depth(s, t);
                Vec3 out1 = new Vec3(MathF.Sin(angle) * half, 0f, side * MathF.Cos(angle) * wide), at = out1 * (d * 1.0f) + new Vec3(0f, -t * BodyTo, 0f);
                Vec3 normal = new Vec3(MathF.Sin(angle) / half, 0f, side * MathF.Cos(angle) / wide).Normalized();
                Vec3 along = new Vec3(0f, 1f, 0f), over = Vec3.Cross(normal, along).Normalized();
                at += normal * 0.0035f;
                b.Triangle(at + along * (size * across), at + over * size, at - along * (size * across), normal);
                b.Triangle(at + along * (size * across), at - along * (size * across), at - over * size, normal);
            }
        }

        // A fin of four corners in the plane of the fish, seen from both sides
        private static void Fin(ModelBuilder b, float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 0.0025f;
                Vec3 p0 = new Vec3(x0, y0, z), p1 = new Vec3(x1, y1, z), p2 = new Vec3(x2, y2, z), p3 = new Vec3(x3, y3, z), face = new Vec3(0f, 0f, side);
                b.Triangle(p0, p1, p2, face);
                b.Triangle(p0, p2, p3, face);
            }
        }

        // Hung by its loop, the toe to the left, water weed over it
        private static void Boot(ModelBuilder b)
        {
            var leather = new ArtColor(0.44f, 0.27f, 0.15f);
            b.Paint("Leather", leather, leather.Scaled(0.10f), 0.35f).Soft(40f);
            b.Tube(new Vec3(0f, -0.06f, 0f), new Vec3(0.02f, -0.68f, 0f), 0.205f, 0.175f, 10, true, false);
            b.Tube(new Vec3(0.02f, -0.68f, 0f), new Vec3(-0.06f, -0.88f, 0f), 0.175f, 0.190f, 10, false, true);
            b.Push().Translate(-0.24f, -0.84f, 0f).Scale(0.32f, 0.155f, 0.19f).Ball(1f, 1).Pop();
            b.Paint("Dark", Iron, 0.2f);
            b.Push().Translate(-0.18f, -0.975f, 0f).Box(0.74f, 0.05f, 0.36f).Pop();
            b.Push().Translate(0.10f, -0.955f, 0f).Box(0.20f, 0.09f, 0.34f).Pop();
            b.Tube(new Vec3(0f, -0.055f, 0f), new Vec3(0f, -0.11f, 0f), 0.215f, 0.212f, 10, false, false);
            b.Tube(new Vec3(0.02f, 0f, 0f), new Vec3(0.09f, -0.09f, 0f), 0.02f, 0.02f, 4, false, false);
            b.Tube(new Vec3(0f, 0f, 0f), new Vec3(-0.07f, -0.09f, 0f), 0.02f, 0.02f, 4, false, false);
            // Laces, undone
            b.Paint("Lace", Cream, 0.1f);
            for (int i = 0; i < 4; i++)
            {
                float y = -0.30f - i * 0.115f;
                b.Tube(new Vec3(-0.150f, y, -0.115f), new Vec3(-0.150f, y - 0.055f, 0.115f), 0.014f, 0.014f, 4, false, false);
                b.Tube(new Vec3(-0.150f, y, -0.115f), new Vec3(-0.105f, y + 0.01f, -0.165f), 0.014f, 0.010f, 4, false, true);
            }
            var weed = new ArtColor(0.16f, 0.52f, 0.24f);
            b.Paint("Weed", weed, weed.Scaled(0.10f), 0.4f);
            b.Tube(new Vec3(0.16f, -0.10f, -0.14f), new Vec3(0.21f, -0.52f, -0.15f), 0.024f, 0.030f, 4);
            b.Tube(new Vec3(0.21f, -0.52f, -0.15f), new Vec3(0.15f, -0.80f, -0.20f), 0.030f, 0.010f, 4);
            b.Tube(new Vec3(0.04f, -0.10f, -0.19f), new Vec3(-0.02f, -0.44f, -0.21f), 0.022f, 0.008f, 4);
        }

        /// <summary>A fish under the ice from above: a metre long, its nose to +z, the middle at the origin.</summary>
        public static ArtModel Shadow()
        {
            var b = new ModelBuilder("FishingShadow");
            b.Paint("Shadow", ShadowBlue, 0.6f);
            const int steps = 9;
            for (int i = 0; i < steps; i++)
            {
                float t0 = i / (float)steps, t1 = (i + 1) / (float)steps;
                float w0 = Half(t0), w1 = Half(t1), z0 = 0.5f - 0.82f * t0, z1 = 0.5f - 0.82f * t1;
                if (i > 0) b.Triangle(new Vec3(-w0, 0f, z0), new Vec3(w0, 0f, z0), new Vec3(w1, 0f, z1), Vec3.Up);
                b.Triangle(new Vec3(-w0, 0f, z0), new Vec3(w1, 0f, z1), new Vec3(-w1, 0f, z1), Vec3.Up);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Triangle(new Vec3(0f, 0f, -0.30f), new Vec3(s * 0.10f, 0f, -0.50f), new Vec3(0f, 0f, -0.42f), Vec3.Up);
                b.Triangle(new Vec3(s * 0.07f, 0f, 0.24f), new Vec3(s * 0.19f, 0f, 0.09f), new Vec3(s * 0.085f, 0f, 0.13f), Vec3.Up);
            }
            return b.Build();
        }

        private static float Half(float t) => 0.095f * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(0.04f + 0.93f * t, 0.72f)), 0.8f) + 0.008f;

        #endregion
    }
}
