using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The moon's face: bright highlands, dark, smooth plains, a few craters with rays, and a wide, soft halo. Every night
    /// of the run has its own moon: full on the first, then less of it each night down to a half, and back to full. Its
    /// dark part shows faintly, by the light of the snow below. It comes up golden and pales as it climbs.
    ///
    /// Shapes and colours only, as plain data, like SkyDome. The light the moon gives is SkyModel's, the same on every night.
    /// </summary>
    public static class SkyMoon
    {
        /// <summary>Degrees from its middle to its edge, larger than life.</summary>
        public const float Radius = 2.4f;

        /// <summary>The halo's edge, in the moon's radii.</summary>
        public const float HaloRadius = 5f;

        public const int Around = 48;

        /// <summary>After this many nights the moon is full again.</summary>
        public const int Nights = 6;

        // The rings: over the face, close together near the edge, where the ball turns away; then its soft edge and the halo
        private static readonly float[] FaceRings = { 0.10f, 0.20f, 0.31f, 0.42f, 0.53f, 0.64f, 0.75f, 0.85f, 0.94f, 1f };
        private static readonly float[] HaloRings = { 1.035f, 1.3f, 1.75f, 2.4f, 3.4f, HaloRadius };
        private static readonly float[] HaloAlpha = { 0.40f, 0.26f, 0.15f, 0.07f, 0.02f, 0f };

        // The dark plains: across, up, half width, half height, turn (degrees), how dark
        private static readonly float[] Plains =
        {
            -0.30f, 0.42f, 0.34f, 0.27f, 20f, 1.0f,
            0.24f, 0.36f, 0.23f, 0.20f, 0f, 0.95f,
            0.42f, 0.08f, 0.25f, 0.22f, -30f, 0.9f,
            0.66f, 0.30f, 0.13f, 0.16f, 10f, 0.8f,
            -0.58f, 0.02f, 0.24f, 0.42f, 12f, 0.85f,
            -0.24f, -0.30f, 0.25f, 0.17f, -20f, 0.75f,
            0.62f, -0.20f, 0.13f, 0.19f, 25f, 0.65f
        };

        // The craters with their bright rays: across, up, half width, how bright
        private static readonly float[] Craters =
        {
            -0.10f, -0.70f, 0.20f, 0.9f,
            -0.30f, 0.12f, 0.11f, 0.7f,
            0.30f, -0.52f, 0.09f, 0.45f,
            0.78f, -0.02f, 0.08f, 0.45f
        };

        private static readonly SkyColor Highland = new SkyColor(1.00f, 0.99f, 0.95f);
        private static readonly SkyColor Plain = new SkyColor(0.62f, 0.66f, 0.76f);
        private static readonly SkyColor DarkSide = new SkyColor(0.105f, 0.125f, 0.205f);

        public static int VertexCount => 1 + (FaceRings.Length + HaloRings.Length) * (Around + 1);

        #region Phase

        /// <summary>How much of the face is lit on a night (1 = the first): 1 full, 0.5 half. Never less than half.</summary>
        public static float Lit(int night)
        {
            int n = ((night - 1) % Nights + Nights) % Nights;
            int from = Math.Min(n, Nights - n);
            return from == 0 ? 1f : from == 1 ? 0.88f : from == 2 ? 0.70f : 0.5f;
        }

        /// <summary>True while it grows from night to night: its right side is the lit one then, and its left while it shrinks.</summary>
        public static bool Grows(int night)
        {
            return ((night - 1) % Nights + Nights) % Nights > Nights / 2;
        }

        // Which way the sun is, for a face that looks at the rider (Z toward them): below the horizon, off to one side
        private static Vec3 SunOn(int night)
        {
            float cos = 2f * Lit(night) - 1f, sin = MathF.Sqrt(Math.Max(0f, 1f - cos * cos));
            float side = Grows(night) ? 0.92f : -0.92f;
            return new Vec3(sin * side, -sin * 0.39f, cos);
        }

        #endregion

        #region Colour

        /// <summary>The colour the whole of it takes from the air: golden low down, pale and clear higher up.</summary>
        public static SkyColor Tint(float elevation)
        {
            var low = new SkyColor(1.00f, 0.70f, 0.40f);
            var mid = new SkyColor(1.00f, 0.91f, 0.74f);
            var high = new SkyColor(0.95f, 0.97f, 1.00f);
            return elevation < 4f ? SkyColor.Lerp(low, mid, Smooth((elevation + 9f) / 13f)) : SkyColor.Lerp(mid, high, Smooth((elevation - 4f) / 13f));
        }

        /// <summary>What a point of the face is made of (x to the right, y up, the edge at 1), in full light.</summary>
        public static SkyColor Ground(float x, float y)
        {
            float dark = 0f;
            for (int i = 0; i < Plains.Length; i += 6)
            {
                float turn = Plains[i + 4] * MathF.PI / 180f, dx = x - Plains[i], dy = y - Plains[i + 1];
                float u = (dx * MathF.Cos(turn) + dy * MathF.Sin(turn)) / Plains[i + 2], v = (dy * MathF.Cos(turn) - dx * MathF.Sin(turn)) / Plains[i + 3];
                dark = Math.Max(dark, Plains[i + 5] * (1f - Smooth((MathF.Sqrt(u * u + v * v) - 0.62f) / 0.62f)));
            }

            float bright = 0f;
            for (int i = 0; i < Craters.Length; i += 4)
            {
                float dx = x - Craters[i], dy = y - Craters[i + 1];
                bright = Math.Max(bright, Craters[i + 3] * (1f - Smooth(MathF.Sqrt(dx * dx + dy * dy) / Craters[i + 2])));
            }

            SkyColor ground = SkyColor.Lerp(Highland, Plain, dark);
            return SkyColor.Lerp(ground, new SkyColor(1f, 1f, 1f), bright);
        }

        /// <summary>
        /// Every point's colour and alpha on a night, for the mesh Build gives. The halo is weaker the less of the moon is
        /// lit. Only the night changes them, so they are worked out once a night.
        /// </summary>
        public static void Paint(int night, SkyMesh moon, SkyColor[] colors, float[] alphas)
        {
            Vec3 sun = SunOn(night);

            // A full moon is as bright at its edge as in its middle, not a ball in the sun
            float full = 0.30f * MathF.Pow(Math.Max(0f, sun.Z), 6f);
            float halo = 0.35f + 0.65f * Lit(night);
            int count = Math.Min(moon.Vertices.Length, Math.Min(colors.Length, alphas.Length));
            int face = 1 + FaceRings.Length * (Around + 1);
            for (int i = 0; i < count; i++)
            {
                float x = moon.Vertices[i].X, y = moon.Vertices[i].Y;
                if (i >= face)
                {
                    // The soft edge goes with the lit side; the halo is round
                    int ring = (i - face) / (Around + 1);
                    colors[i] = new SkyColor(0.86f, 0.90f, 1f);
                    alphas[i] = HaloAlpha[ring] * halo;
                    continue;
                }

                float out2 = Math.Min(1f, x * x + y * y), toward = MathF.Sqrt(1f - out2);
                float light = Smooth((x * sun.X + y * sun.Y + toward * sun.Z + 0.06f + full) / 0.30f);
                float edge = 1f - 0.20f * out2 * out2;
                SkyColor ground = Ground(x, y);
                colors[i] = SkyColor.Lerp(DarkSide, new SkyColor(ground.R * edge, ground.G * edge, ground.B * edge), light);
                alphas[i] = 1f;
            }
        }

        #endregion

        /// <summary>
        /// The moon: a disc one unit in radius with its halo round it, one unit along +Z, facing back down it, X to the
        /// rider's right and Y up. Aim +Z at the moon and scale X and Y by the tangent of Radius. Painted for the first night.
        /// </summary>
        public static SkyMesh Build()
        {
            int rings = FaceRings.Length + HaloRings.Length, ring = Around + 1;
            var mesh = new SkyMesh
            {
                Vertices = new Vec3[VertexCount], Alpha = new float[VertexCount], Colors = new SkyColor[VertexCount],
                Triangles = new int[Around * 3 + (rings - 1) * Around * 6]
            };

            mesh.Vertices[0] = new Vec3(0f, 0f, 1f);
            for (int r = 0; r < rings; r++)
            {
                float radius = r < FaceRings.Length ? FaceRings[r] : HaloRings[r - FaceRings.Length];
                for (int s = 0; s < ring; s++)
                {
                    // Every other ring is turned half a step, so the plains' shores do not run in rays
                    float a = (s + (r % 2 == 0 && r < FaceRings.Length - 1 ? 0.5f : 0f)) * 2f * MathF.PI / Around;
                    mesh.Vertices[1 + r * ring + s] = new Vec3(MathF.Cos(a) * radius, MathF.Sin(a) * radius, 1f);
                }
            }

            int t = 0;
            for (int s = 0; s < Around; s++)
            {
                mesh.Triangles[t++] = 0;
                mesh.Triangles[t++] = 1 + s;
                mesh.Triangles[t++] = 2 + s;
            }
            SkyDome.FillGrid(mesh.Triangles, t, 1, rings, ring);

            Paint(1, mesh, mesh.Colors, mesh.Alpha);
            return mesh;
        }

        private static float Smooth(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return t * t * (3f - 2f * t);
        }
    }
}
