using System.Collections.Generic;
using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The ski rescue's models: the sled with its blanket, the crossed skis and the flare that mark an
    /// injured skier, the patrol's hut with its flag and the flags along the line to bring the sled over.
    /// Orange like the patrol's jackets, and plain: no emblem on anything. The sled, the skis and the flare stand
    /// on y 0; the hut's floor is y 0 with its foundation below, and its door faces -z, up the hill.
    /// </summary>
    public static class RescueArt
    {
        /// <summary>The sled's bed, where the patient lies, and how far it reaches fore and aft of its middle.</summary>
        public const float BedY = 0.15f, SledFront = 1.12f, SledBack = 1.02f, SledHalfWidth = 0.36f;

        /// <summary>The ring the rope is tied to, in front of the sled.</summary>
        public const float RingY = 0.34f, RingZ = 1.62f;

        /// <summary>The top of the flare, where its smoke begins.</summary>
        public const float FlareHeight = 0.62f;

        /// <summary>The hut: half its width (x) and depth (z), its walls' height, how far the roof reaches past them and how it is pitched.</summary>
        public const float HutHalfX = 2.6f, HutHalfZ = 2.0f, HutWall = 2.35f, HutEave = 0.55f, HutPitch = 32f;

        /// <summary>How far the hut's foundation goes down under its floor, for the slope it stands on.</summary>
        public const float HutFoundation = 3.2f;

        private const float SignY = HutWall + 0.6f;

        public const float RoofThickness = 0.26f;
        public const float MastHeight = 8.5f;

        /// <summary>Over the hut's door.</summary>
        public const string HutSign = "PATROL";
        public const string WindowPart = "windows";

        /// <summary>A flag of the line the sled is brought over.</summary>
        public const float FlagHeight = 2.4f;

        private static readonly ArtColor Orange = new ArtColor(0.95f, 0.42f, 0.10f);
        private static readonly ArtColor DeepOrange = new ArtColor(0.80f, 0.30f, 0.07f);
        private static readonly ArtColor Cream = new ArtColor(0.94f, 0.91f, 0.82f);
        private static readonly ArtColor Dark = new ArtColor(0.13f, 0.14f, 0.18f);
        private static readonly ArtColor Steel = new ArtColor(0.42f, 0.46f, 0.52f);
        private static readonly ArtColor Blanket = new ArtColor(0.18f, 0.46f, 0.52f);
        private static readonly ArtColor BlanketStripe = new ArtColor(0.95f, 0.80f, 0.34f);
        private static readonly ArtColor SkiBlue = new ArtColor(0.12f, 0.45f, 0.86f);
        private static readonly ArtColor Timber = new ArtColor(0.62f, 0.40f, 0.22f);
        private static readonly ArtColor Trim = new ArtColor(0.24f, 0.17f, 0.12f);
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);

        // Across the blanket, from one edge of the bed over the legs to the other: y as a share of how high it lies there
        private static readonly Vec2[] Fold =
        {
            new Vec2(-0.31f, 0.04f), new Vec2(-0.26f, 0.80f), new Vec2(-0.12f, 1f),
            new Vec2(0.12f, 1f), new Vec2(0.26f, 0.80f), new Vec2(0.31f, 0.04f)
        };

        // Along it: how high it lies over the bed at the hips, over the bent knees and at the shins
        private static readonly Vec2[] Lie = { new Vec2(0.02f, 0.27f), new Vec2(0.37f, 0.435f), new Vec2(0.74f, 0.255f) };

        #region Sled

        /// <summary>
        /// The rescue sled, nose toward +z: a shallow orange tub on two runners with rails to hold it by, a
        /// blanket strapped over the patient's legs (blanket: false leaves the bed bare, before anybody is on it).
        /// </summary>
        public static ArtModel Sled(bool blanket)
        {
            var b = new ModelBuilder(blanket ? "RescueSledTucked" : "RescueSled");

            b.Paint("tub", Orange, 0.35f);
            float bedLength = SledFront + SledBack - 0.3f;
            float bedZ = (SledFront - 0.3f - SledBack) * 0.5f;
            b.Push().Translate(0f, BedY - 0.03f, bedZ).Box(SledHalfWidth * 2f - 0.06f, 0.06f, bedLength).Pop();

            // The nose turns up; the tail has a low board
            var foot = SledFront - 0.3f;
            Strip(b, new Vec3(0f, BedY - 0.03f, foot), new Vec3(0f, BedY + 0.07f, foot + 0.2f), 0.33f, 0.30f);
            Strip(b, new Vec3(0f, BedY + 0.07f, foot + 0.2f), new Vec3(0f, BedY + 0.24f, SledFront), 0.30f, 0.24f);
            b.Push().Translate(0f, BedY + 0.08f, -SledBack + 0.02f).Box(SledHalfWidth * 2f - 0.06f, 0.2f, 0.04f).Pop();

            for (int side = -1; side <= 1; side += 2)
            {
                // The tub's sides lean out a little
                var low0 = new Vec3(side * (SledHalfWidth - 0.05f), BedY - 0.03f, -SledBack);
                var low1 = new Vec3(side * (SledHalfWidth - 0.05f), BedY - 0.03f, foot + 0.05f);
                var top0 = new Vec3(side * (SledHalfWidth + 0.02f), BedY + 0.15f, -SledBack);
                var top1 = new Vec3(side * (SledHalfWidth - 0.02f), BedY + 0.15f, foot + 0.12f);
                Sheet(b, low0, low1, top1, top0);
            }

            b.Paint("steel", Steel, 0.5f, 0.4f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.25f;
                b.Push().Translate(x, 0.05f, bedZ).Box(0.05f, 0.09f, bedLength - 0.1f).Pop();

                // A rail along the top of the side
                float rail = side * (SledHalfWidth + 0.02f);
                b.Tube(new Vec3(rail, BedY + 0.17f, -SledBack), new Vec3(side * (SledHalfWidth - 0.02f), BedY + 0.17f, foot + 0.12f), 0.022f, 0.022f, 5);

                // The bridle, from the nose to the rope's ring
                b.Tube(new Vec3(side * 0.24f, BedY + 0.2f, SledFront - 0.05f), new Vec3(0f, RingY, RingZ), 0.016f, 0.016f, 5);
            }
            b.Push().Translate(0f, RingY, RingZ).Ball(0.045f, 0).Pop();

            // Soft blocks either side of the head
            b.Paint("pads", Cream, 0.1f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.225f, BedY + 0.075f, -0.72f).Box(0.11f, 0.15f, 0.26f).Pop();
            }

            if (blanket)
            {
                b.Paint("blanket", Blanket, 0.05f);
                Cover(b, 0.02f, 0.74f, 0f);
                b.Paint("stripe", BlanketStripe, 0.05f);
                Cover(b, 0.10f, 0.17f, 0.008f);
                Cover(b, 0.59f, 0.66f, 0.008f);
                b.Paint("straps", Dark, 0.2f);
                Cover(b, 0.24f, 0.285f, 0.012f);
                Cover(b, 0.47f, 0.515f, 0.012f);
            }
            return b.Build();
        }

        // A length of blanket (or a strap over it, lifted a little) from z0 to z1, bent over the knees if they
        // are under it, closed at both ends
        private static void Cover(ModelBuilder b, float z0, float z1, float lift)
        {
            float knees = Lie[1].X;
            if (z0 < knees && z1 > knees)
            {
                Piece(b, z0, knees, lift);
                Piece(b, knees, z1, lift);
            }
            else
            {
                Piece(b, z0, z1, lift);
            }
            if (lift > 0f) return;

            // The ends: a fan from the first corner
            for (int i = 1; i + 1 < Fold.Length; i++)
            {
                b.Triangle(On(0, z0, 0f), On(i, z0, 0f), On(i + 1, z0, 0f), new Vec3(0f, 0f, -1f));
                b.Triangle(On(0, z1, 0f), On(i, z1, 0f), On(i + 1, z1, 0f), new Vec3(0f, 0f, 1f));
            }
        }

        private static void Piece(ModelBuilder b, float z0, float z1, float lift)
        {
            for (int i = 0; i + 1 < Fold.Length; i++)
            {
                var outward = new Vec3(Fold[i].X + Fold[i + 1].X, 0.3f, 0f);
                b.Triangle(On(i, z0, lift), On(i, z1, lift), On(i + 1, z1, lift), outward);
                b.Triangle(On(i, z0, lift), On(i + 1, z1, lift), On(i + 1, z0, lift), outward);
            }
        }

        // A corner of the fold on the blanket at z
        private static Vec3 On(int corner, float z, float lift)
        {
            Vec2 from = z <= Lie[1].X ? Lie[0] : Lie[1], to = z <= Lie[1].X ? Lie[1] : Lie[2];
            float high = from.Y + (to.Y - from.Y) * (z - from.X) / (to.X - from.X);
            return new Vec3(Fold[corner].X * (1f + lift * 3f), BedY + Fold[corner].Y * high + lift, z);
        }

        // A flat piece between two lines across, both faces drawn
        private static void Strip(ModelBuilder b, Vec3 from, Vec3 to, float halfFrom, float halfTo)
        {
            Sheet(b, new Vec3(-halfFrom, from.Y, from.Z), new Vec3(halfFrom, from.Y, from.Z),
                new Vec3(halfTo, to.Y, to.Z), new Vec3(-halfTo, to.Y, to.Z));
        }

        private static void Sheet(ModelBuilder b, Vec3 p, Vec3 q, Vec3 r, Vec3 s)
        {
            Vec3 face = Vec3.Cross(q - p, r - p).Normalized();
            b.Triangle(p, q, r, face);
            b.Triangle(p, r, s, face);
            b.Triangle(p, q, r, face * -1f);
            b.Triangle(p, r, s, face * -1f);
        }

        #endregion

        #region The mark in the snow

        /// <summary>Two skis stood crossed in the snow: somebody is hurt here. Seen from up the hill.</summary>
        public static ArtModel CrossedSkis()
        {
            var b = new ModelBuilder("RescueSkis");
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.38f, -0.1f, side * 0.035f).RotateZ(side * 24f);
                b.Paint("ski", SkiBlue, 0.45f);
                b.Push().Translate(0f, 0.72f, 0f).Box(0.115f, 1.84f, 0.026f).Pop();

                // The shovel bends back at the top
                b.Push().Translate(0f, 1.63f, 0f).RotateX(-26f).TaperedBox(0.115f, 0.026f, 0.24f, 0.03f, 0.02f).Pop();
                b.Paint("stripe", BlanketStripe, 0.45f);
                b.Push().Translate(0f, 1.25f, -0.006f).Box(0.117f, 0.22f, 0.026f).Pop();
                b.Paint("binding", Dark, 0.3f);
                b.Push().Translate(0f, 0.66f, -0.045f).Box(0.09f, 0.34f, 0.07f).Pop();
                b.Pop();
            }
            return b.Build();
        }

        /// <summary>A signal flare on a spike in the snow, burning. Its smoke is FlareSmoke's.</summary>
        public static ArtModel Flare()
        {
            var b = new ModelBuilder("RescueFlare");
            b.Paint("spike", Steel, 0.5f, 0.4f);
            b.Tube(new Vec3(0f, -0.2f, 0f), new Vec3(0f, 0.3f, 0f), 0.014f, 0.014f, 4);
            b.Paint("tube", DeepOrange, 0.3f);
            b.Tube(new Vec3(0f, 0.28f, 0f), new Vec3(0f, FlareHeight - 0.05f, 0f), 0.04f, 0.04f, 6);
            b.Paint("glow", new ArtColor(1f, 0.55f, 0.2f), new ArtColor(1f, 0.42f, 0.10f), 0.1f);
            b.Push().Translate(0f, FlareHeight, 0f).Ball(0.075f, 1).Pop();
            return b.Build();
        }

        #endregion

        #region The hut and the line

        /// <summary>The patrol's hut: plank walls, a snowed-in roof to ride over, a door, a lamp-lit window, the sign, and a tall mast with the flag.</summary>
        public static ArtModel Hut()
        {
            var b = new ModelBuilder("RescueHut");
            float front = -HutHalfZ;

            b.Paint("stone", LodgeArt.Stone).Texture(ArtTexture.Rock);
            b.Push().Translate(0f, -HutFoundation * 0.5f, 0f).Box(HutHalfX * 2f + 0.16f, HutFoundation, HutHalfZ * 2f + 0.16f).Pop();

            b.Paint("timber", Timber).Texture(ArtTexture.Wood);
            b.Push().Translate(0f, HutWall * 0.5f, 0f).Box(HutHalfX * 2f, HutWall, HutHalfZ * 2f).Pop();
            float ridge = HutWall + HutHalfZ * MathF.Tan(HutPitch * MathF.PI / 180f);
            for (int side = -1; side <= 1; side += 2)
            {
                var way = new Vec3(side, 0f, 0f);
                b.Triangle(new Vec3(side * HutHalfX, HutWall, front), new Vec3(side * HutHalfX, HutWall, HutHalfZ), new Vec3(side * HutHalfX, ridge, 0f), way);
            }

            b.Paint("trim", Trim).Texture(ArtTexture.Wood);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    b.Push().Translate(x * HutHalfX, HutWall * 0.5f, z * HutHalfZ).Box(0.2f, HutWall, 0.2f).Pop();
                }
            }

            // The door on the left, a window on the right, both in frames, a bench under the window
            b.Push().Translate(-1.15f, 1.02f, front - 0.03f).Box(1.14f, 2.08f, 0.08f).Pop();
            b.Push().Translate(1.05f, 1.35f, front - 0.03f).Box(1.44f, 1.04f, 0.08f).Pop();
            b.Push().Translate(1.05f, 0.42f, front - 0.42f).Box(1.7f, 0.08f, 0.42f).Pop();
            b.Push().Translate(0.4f, 0.19f, front - 0.42f).Box(0.09f, 0.38f, 0.36f).Pop();
            b.Push().Translate(1.7f, 0.19f, front - 0.42f).Box(0.09f, 0.38f, 0.36f).Pop();

            b.Paint("orange", Orange, 0.3f);
            b.Push().Translate(-1.15f, 0.99f, front - 0.06f).Box(0.94f, 1.94f, 0.08f).Pop();
            Flag(b, new Vec3(HutHalfX + 0.5f, MastHeight - 0.15f, front + 0.2f), 1.9f, 1.05f);

            // The sign stands on the front eave, where it is read from up the hill
            b.Push().Translate(0f, SignY, front - 0.3f).Box(3.3f, 0.78f, 0.1f).Pop();
            b.Paint("cream", Cream, 0.2f);
            b.Push().Translate(0f, SignY, front - 0.3f);
            PropArt.BlockText(b, HutSign, 0.105f, -0.05f - PropArt.DecalLift);
            b.Pop();

            b.Paint(WindowPart, new ArtColor(1f, 0.82f, 0.45f), new ArtColor(0.62f, 0.42f, 0.14f), 0.4f);
            b.Push().Translate(1.05f, 1.35f, front - 0.06f).Box(1.22f, 0.82f, 0.08f).Pop();
            b.Paint("trim", Trim).Texture(ArtTexture.Wood);
            b.Push().Translate(1.05f, 1.35f, front - 0.09f).Box(0.06f, 0.82f, 0.06f).Pop();
            b.Push().Translate(1.05f, 1.35f, front - 0.09f).Box(1.22f, 0.06f, 0.06f).Pop();

            b.Paint("steel", Steel, 0.5f, 0.4f);
            b.Tube(new Vec3(HutHalfX + 0.5f, -HutFoundation, front + 0.2f), new Vec3(HutHalfX + 0.5f, MastHeight, front + 0.2f), 0.07f, 0.045f, 6);
            b.Tube(new Vec3(-1.5f, ridge - 0.7f, 0.75f), new Vec3(-1.5f, ridge + 0.85f, 0.75f), 0.13f, 0.13f, 7);

            // Snow a hand deep over the whole roof, down past the walls
            b.Paint("snow", Snow, 0.15f);
            var roofs = new List<CliffArt.RockCollider>(2);
            HutRoofs(roofs);
            for (int i = 0; i < roofs.Count; i++)
            {
                CliffArt.RockCollider r = roofs[i];
                float tilt = MathF.Atan2(r.Up.Z, r.Up.Y) * 180f / MathF.PI;
                b.Push().Translate(r.Centre.X, r.Centre.Y, r.Centre.Z).RotateX(tilt)
                    .Box(r.HalfSize.X * 2f, r.HalfSize.Y * 2f, r.HalfSize.Z * 2f).Pop();
            }
            b.Push().Translate(0f, ridge + 0.16f, 0f).TaperedBox(HutHalfX * 2f + 0.8f, 0.3f, 0.15f, HutHalfX * 2f + 0.7f, 0.12f).Pop();
            return b.Build();
        }

        /// <summary>The two planes of the hut's roof, as the boxes that are ridden and drawn: they meet over the ridge.</summary>
        public static void HutRoofs(List<CliffArt.RockCollider> to)
        {
            float pitch = HutPitch * MathF.PI / 180f;
            float cos = MathF.Cos(pitch), sin = MathF.Sin(pitch);
            float length = (HutHalfZ + HutEave) / cos;
            for (int side = -1; side <= 1; side += 2)
            {
                var up = new Vec3(0f, cos, side * sin);
                var down = new Vec3(0f, -sin, side * cos);
                var ridge = new Vec3(0f, HutWall + HutHalfZ * sin / cos, 0f);
                to.Add(new CliffArt.RockCollider
                {
                    Centre = ridge + down * (length * 0.5f) + up * (RoofThickness * 0.5f),
                    HalfSize = new Vec3(HutHalfX + 0.4f, RoofThickness * 0.5f, length * 0.5f),
                    Up = up,
                    Forward = down * side
                });
            }
        }

        /// <summary>One flag of the line the sled is brought over.</summary>
        public static ArtModel LineFlag()
        {
            var b = new ModelBuilder("RescueFlag");
            b.Paint("flag", Orange, 0.3f);
            b.Tube(new Vec3(0f, -0.4f, 0f), new Vec3(0f, FlagHeight, 0f), 0.04f, 0.03f, 5, false, true);
            Flag(b, new Vec3(0f, FlagHeight - 0.05f, 0f), 0.85f, 0.5f);
            return b.Build();
        }

        // A flag flying toward +x from the top of its hoist, with one ripple in it, both faces drawn
        private static void Flag(ModelBuilder b, Vec3 top, float length, float height)
        {
            var drop = new Vec3(0f, -height, 0f);
            Vec3 a = top, m = top + new Vec3(length * 0.5f, -0.05f, length * 0.13f), e = top + new Vec3(length, -0.12f, -length * 0.05f);
            Sheet(b, a, m, m + drop, a + drop);
            Sheet(b, m, e, e + drop * 0.8f, m + drop);
        }

        #endregion
    }
}
