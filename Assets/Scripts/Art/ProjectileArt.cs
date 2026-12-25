using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What the rider throws and what it leaves behind: a hand-packed snowball, a toy pellet in
    /// the soldier's own plastic, a banana (ProjectileArt.Banana.cs), the puff of powder or the
    /// plastic tick where a shot lands, and
    /// the ring of stars that circles a dazed Sasquatch's head. All in metres. Each is a single
    /// part (one draw call), with a faint glow so it still reads at night.
    /// </summary>
    public static partial class ProjectileArt
    {
        /// <summary>The snowball's size: a touch inside the 0.12 m its hits are measured with.</summary>
        public const float SnowballRadius = 0.1f;

        /// <summary>How far the dazed stars circle from the middle of their ring.</summary>
        public const float StarRingRadius = 0.42f;

        public const string SnowPart = "Snow";
        public const string PlasticPart = "Plastic";
        public const string StarsPart = "Stars";

        // Snow-world white is a little blue; the glow keeps it visible under the night sky
        private static readonly ArtColor Snow = new ArtColor(0.93f, 0.96f, 1.0f);
        private static readonly ArtColor SnowGlow = new ArtColor(0.10f, 0.11f, 0.13f);
        private static readonly ArtColor Gold = new ArtColor(1.0f, 0.82f, 0.22f);
        private static readonly ArtColor GoldGlow = new ArtColor(0.85f, 0.66f, 0.12f);

        /// <summary>A round snowball with two lumps where the mitts packed it, centred on the origin.</summary>
        public static ArtModel Snowball()
        {
            var b = new ModelBuilder("Snowball");
            b.Paint(SnowPart, Snow, SnowGlow, 0.25f);

            b.Ball(SnowballRadius, 1, 0.08f, 3);
            b.Push().Translate(0.055f, 0.045f, 0.03f).Ball(0.045f, 0, 0.15f, 5).Pop();
            b.Push().Translate(-0.05f, -0.035f, -0.05f).Ball(0.04f, 0, 0.15f, 7).Pop();

            return b.Build();
        }

        /// <summary>
        /// A toy pellet in the given plastic: a stubby round with a pointed nose along +Z (the
        /// way it flies) and a moulded rim at the back. It glows faintly in its own colour.
        /// </summary>
        public static ArtModel Pellet(ArtColor plastic)
        {
            var b = new ModelBuilder("ToyPellet");
            b.Paint(PlasticPart, plastic, plastic.Scaled(0.2f), 0.6f);

            b.Tube(new Vec3(0f, 0f, -0.07f), new Vec3(0f, 0f, 0.03f), 0.028f, 0.028f, 8, true, false);
            b.Tube(new Vec3(0f, 0f, 0.03f), new Vec3(0f, 0f, 0.085f), 0.028f, 0f, 8, false, false);
            b.Tube(new Vec3(0f, 0f, -0.078f), new Vec3(0f, 0f, -0.056f), 0.036f, 0.036f, 8);

            return b.Build();
        }

        /// <summary>
        /// The puff a snowball bursts into: a flattened heart of powder and chunks flung out
        /// round it, standing on y = 0 with +Y the way the struck surface faces.
        /// </summary>
        public static ArtModel SnowPuff()
        {
            var b = new ModelBuilder("SnowPuff");
            b.Paint(SnowPart, Snow, SnowGlow, 0.2f);

            b.Push().Translate(0f, 0.05f, 0f).Scale(1f, 0.6f, 1f).Ball(0.12f, 0, 0.25f, 11).Pop();
            for (int i = 0; i < 6; i++)
            {
                float size = i % 2 == 0 ? 0.065f : 0.05f;
                float reach = i % 2 == 0 ? 0.17f : 0.21f;
                b.Push().RotateY(i * 60f + 15f).Translate(0f, 0.06f + 0.03f * (i % 3), reach)
                    .Scale(1f, 0.75f, 1f).Ball(size, 0, 0.3f, 20 + i).Pop();
            }

            return b.Build();
        }

        /// <summary>
        /// The tick a pellet makes: five short spikes of plastic fanned out round +Y (the way the
        /// struck surface faces) from a little flattened bead, glowing in its colour.
        /// </summary>
        public static ArtModel PlasticTick(ArtColor plastic)
        {
            var b = new ModelBuilder("PlasticTick");
            b.Paint(PlasticPart, plastic, plastic.Scaled(0.5f), 0.6f);

            b.Push().Scale(1f, 0.4f, 1f).Ball(0.04f, 0, 0f, 0).Pop();
            for (int i = 0; i < 5; i++)
            {
                b.Push().RotateY(i * 72f).RotateX(55f)
                    .Tube(Vec3.Zero, new Vec3(0f, 0.14f, 0f), 0.022f, 0f, 4, true, false).Pop();
            }

            return b.Build();
        }

        /// <summary>
        /// Three gold stars on a ring round the origin, each facing out from it: they circle a
        /// dazed head. The ring lies flat at y = 0, radius StarRingRadius.
        /// </summary>
        public static ArtModel DizzyStars()
        {
            var b = new ModelBuilder("DizzyStars");
            b.Paint(StarsPart, Gold, GoldGlow, 0.55f);

            for (int i = 0; i < 3; i++)
            {
                b.Push().RotateY(i * 120f).Translate(0f, 0.04f * (i - 1), StarRingRadius).RotateZ(i * 17f);
                Star(b, 0.1f, 0.045f, 0.035f);
                b.Pop();
            }

            return b.Build();
        }

        /// <summary>A five-pointed star of some thickness, in the XY plane, facing +Z, point up.</summary>
        private static void Star(ModelBuilder b, float outerRadius, float innerRadius, float depth)
        {
            var rim = new Vec3[10];
            for (int k = 0; k < rim.Length; k++)
            {
                float angle = MathF.PI * 0.5f + k * MathF.PI / 5f;
                float radius = k % 2 == 0 ? outerRadius : innerRadius;
                rim[k] = new Vec3(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius, 0f);
            }

            var front = new Vec3(0f, 0f, depth * 0.5f);
            var back = new Vec3(0f, 0f, -depth * 0.5f);
            var forward = new Vec3(0f, 0f, 1f);
            var backward = new Vec3(0f, 0f, -1f);

            for (int k = 0; k < rim.Length; k++)
            {
                Vec3 a = rim[k];
                Vec3 c = rim[(k + 1) % rim.Length];
                Vec3 af = a + front, cf = c + front, ab = a + back, cb = c + back;

                b.Triangle(front, af, cf, forward);
                b.Triangle(back, cb, ab, backward);

                // The star is star-shaped about its middle, so out from the middle is out of every edge
                Vec3 outward = new Vec3(a.X + c.X, a.Y + c.Y, 0f);
                b.Triangle(af, cf, cb, outward);
                b.Triangle(af, cb, ab, outward);
            }
        }
    }
}
