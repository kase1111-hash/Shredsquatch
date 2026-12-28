using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What is seen when the avalanche has gone over the rider: the mound of snow they stand in up to the waist, and
    /// the ski patrol's shovel. Engine-free.
    /// </summary>
    public static class BurialArt
    {
        /// <summary>The mound: how far it reaches (m), how high it is round the rider, and how far its edge goes down into the slope.</summary>
        public const float MoundRadius = 3.0f, MoundHeight = 0.96f, MoundFoot = 0.55f;

        /// <summary>Round the rider, who stands at its middle: the snow lies this close (m) and dips this deep to them.</summary>
        public const float RiderHole = 0.24f, HoleDip = 0.10f;

        /// <summary>The shovel from grip to tip, and the blade's length (m).</summary>
        public const float ShovelLength = 1.12f, BladeLength = 0.34f, BladeHalfWidth = 0.135f;

        private const int Around = 32, Rings = 11;

        private static readonly ArtColor Snow = SnowballArt.Snow;
        private static readonly ArtColor Blade = new ArtColor(0.98f, 0.78f, 0.16f);
        private static readonly ArtColor Shaft = new ArtColor(0.30f, 0.33f, 0.40f);
        private static readonly ArtColor Dark = new ArtColor(0.13f, 0.14f, 0.18f);

        /// <summary>The mound's surface over the slope at a place from its middle (m; 0 past its edge).</summary>
        public static float MoundAt(float x, float z)
        {
            float far = MathF.Sqrt(x * x + z * z);
            float around = MathF.Atan2(z, x);

            // Out of round, and steeper on one side than on another
            float edge = MoundRadius * (0.90f + 0.07f * MathF.Sin(around * 2f + 0.7f) + 0.05f * MathF.Sin(around * 3f + 2.1f));
            float t = far / edge;
            if (t >= 1f) return 0f;

            float body = 1f - t * t * (3f - 2f * t);
            float lumps = 0.07f * MathF.Sin(x * 3.1f + 0.4f) * MathF.Sin(z * 2.7f + 1.3f) + 0.045f * MathF.Sin(x * 6.3f + z * 4.9f)
                + 0.03f * MathF.Sin(x * 9.7f - z * 8.3f + 2f);
            float high = MoundHeight * MathF.Pow(body, 1.2f) + lumps * MathF.Min(1f, 3f * body) * MathF.Min(1f, far / 0.6f);

            // Pressed down a little where they stand
            float hole = 1f - MathF.Min(1f, far / 0.62f);
            return MathF.Max(0f, high - HoleDip * hole * hole * 4f * (far > RiderHole ? 1f : 0.7f));
        }

        /// <summary>The mound, its middle on the snow at the origin, with clods lying about on it.</summary>
        public static ArtModel Mound()
        {
            var b = new ModelBuilder("AvalancheMound", true);
            b.Paint(SnowballArt.Part, Snow, Snow.Scaled(SnowballArt.Glow), 0.1f).Soft(60f);

            var inner = new Vec3[Around + 1];
            var outer = new Vec3[Around + 1];
            for (int ring = 0; ring <= Rings; ring++)
            {
                for (int i = 0; i <= Around; i++)
                {
                    outer[i] = ring == Rings ? Foot(i % Around) : On(ring, i % Around);
                }
                if (ring > 0)
                {
                    for (int i = 0; i < Around; i++)
                    {
                        Vec3 way = ring == Rings ? new Vec3(outer[i].X, 0.6f, outer[i].Z) : Vec3.Up;
                        if (ring > 1) b.Triangle(inner[i], outer[i], outer[i + 1], way);
                        b.Triangle(inner[i], outer[i + 1], ring > 1 ? inner[i + 1] : outer[i], way);
                    }
                }
                (inner, outer) = (outer, inner);
            }

            // Clods: more of them low down, none against the rider
            var random = new ArtRandom(77);
            for (int i = 0; i < 20; i++)
            {
                float around = random.Range(0f, 2f * MathF.PI), far = random.Range(0.95f, MoundRadius * 1.15f);
                float size = random.Range(0.06f, 0.20f) * (0.6f + 0.2f * far);
                float x = far * MathF.Cos(around), z = far * MathF.Sin(around);
                b.Push().Translate(x, MoundAt(x, z) + size * 0.25f, z).RotateY(random.Range(0f, 360f)).Scale(1f, 0.8f, 1.1f);
                b.Ball(size, i % 4 == 0 ? 1 : 0, 0.16f, 11 + i);
                b.Pop();
            }
            return b.Build();
        }

        private static Vec3 On(int ring, int i)
        {
            float around = 2f * MathF.PI * i / Around;
            float far = MoundRadius * MathF.Pow(ring / (float)(Rings - 1), 1.15f);
            float x = far * MathF.Cos(around), z = far * MathF.Sin(around);

            // The edge goes under the snow it lies on
            float y = MoundAt(x, z);
            return new Vec3(x, y > 0f ? y : -0.06f, z);
        }

        private static Vec3 Foot(int i)
        {
            float around = 2f * MathF.PI * i / Around;
            return new Vec3(MoundRadius * 1.04f * MathF.Cos(around), -MoundFoot, MoundRadius * 1.04f * MathF.Sin(around));
        }

        /// <summary>
        /// The patrol's shovel, held as a pole is: the grip at the origin, +y from the blade to the grip, so the
        /// blade is down at -ShovelLength; the snow lies on its +z side.
        /// </summary>
        public static ArtModel Shovel()
        {
            var b = new ModelBuilder("PatrolShovel", true);
            float neck = -ShovelLength + BladeLength;
            b.Paint("ShovelShaft", Shaft, 0.4f).Soft(60f);
            b.Tube(new Vec3(0f, -0.05f, 0f), new Vec3(0f, neck - 0.04f, 0f), 0.017f, 0.017f, 8);

            // A grip to put the hand through
            b.Paint("ShovelGrip", Dark, 0.2f);
            b.Tube(new Vec3(-0.062f, 0.03f, 0f), new Vec3(0.062f, 0.03f, 0f), 0.019f, 0.019f, 8);
            b.Tube(new Vec3(-0.062f, 0.03f, 0f), new Vec3(0f, -0.09f, 0f), 0.014f, 0.018f, 6);
            b.Tube(new Vec3(0.062f, 0.03f, 0f), new Vec3(0f, -0.09f, 0f), 0.014f, 0.018f, 6);

            // The blade: hollow, its sides turned up, pointed a little
            b.Paint("ShovelBlade", Blade, Blade.Scaled(0.08f), 0.45f).Soft(35f);
            const int across = 6, along = 5;
            for (int j = 0; j < along; j++)
            {
                for (int i = 0; i < across; i++)
                {
                    Vec3 p00 = OnBlade(i, j, across, along), p10 = OnBlade(i + 1, j, across, along);
                    Vec3 p01 = OnBlade(i, j + 1, across, along), p11 = OnBlade(i + 1, j + 1, across, along);
                    var front = new Vec3(0f, 0f, 1f);
                    var off = new Vec3(0f, 0f, -0.008f);
                    b.Triangle(p00, p10, p11, front);
                    b.Triangle(p00, p11, p01, front);
                    b.Triangle(p00 + off, p10 + off, p11 + off, front * -1f);
                    b.Triangle(p00 + off, p11 + off, p01 + off, front * -1f);
                }
            }
            return b.Build();
        }

        private static Vec3 OnBlade(int i, int j, int across, int along)
        {
            float u = 2f * i / across - 1f, v = j / (float)along;
            float wide = BladeHalfWidth * (v < 0.15f ? 0.80f + 1.33f * v : v > 0.75f ? 1f - 0.9f * (v - 0.75f) : 1f);
            float y = -ShovelLength + BladeLength * (1f - v) + (v > 0.95f ? 0.05f * u * u : 0f);
            float z = 0.055f * u * u - 0.025f * MathF.Sin(v * MathF.PI) + (v < 0.05f ? 0.015f : 0f);
            return new Vec3(u * wide, y, z);
        }

        /// <summary>The snow that lies on the shovel's blade as it is lifted, in the shovel's own space.</summary>
        public static ArtModel Shovelful()
        {
            var b = new ModelBuilder("PatrolShovelful", true);
            b.Paint(SnowballArt.Part, Snow, Snow.Scaled(SnowballArt.Glow), 0.1f).Soft(50f);
            b.Push().Translate(0f, -ShovelLength + 0.17f, 0.05f).Scale(0.95f, 1.2f, 0.62f).Ball(0.125f, 1, 0.14f, 5).Pop();
            b.Push().Translate(0.05f, -ShovelLength + 0.25f, 0.07f).Ball(0.065f, 1, 0.16f, 8).Pop();
            return b.Build();
        }
    }
}
