using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// What marks the take-off of a jump gap: a few small stars that come and go low over the last two metres of it, white with ice blue
    /// round them, slow and quiet. Everything about them follows from the time and the gap's own number. No engine:
    /// JumpGapDirector says where, and draws it all as one mesh.
    /// </summary>
    public static class JumpGapSparkle
    {
        /// <summary>The stars of one take-off, and on a phone.</summary>
        public const int Flecks = 7, LightFlecks = 5;

        /// <summary>The most one star takes: the blue round it, and itself.</summary>
        public const int Vertices = 8, Indices = 12;

        /// <summary>The most take-offs that are marked at once.</summary>
        public const int MostGaps = 6;

        /// <summary>They fade in between the first two, and go out right before the rider is there (m).</summary>
        public const float SeenFrom = 96f, FullFrom = 74f, OutFrom = 7f, OutBy = 2.5f;

        /// <summary>One star is lit for this share of its round, which takes about so long (s), and stays under this height (m).</summary>
        public const float LitShare = 0.5f, Round = 2.4f, Low = 0.12f, High = 0.85f;

        /// <summary>A star is this large close by (half of it, m), and so much larger for every metre it is away: to the eye it stays the same small dot.</summary>
        public const float Size = 0.13f, SizePerMetre = 0.0068f;

        /// <summary>The fog between leaves this much of them, as far as it can be made up for.</summary>
        public const float FogShare = 0.75f;

        // Linear light. The blue is what is seen of them on white snow by day
        private static readonly ArtColor White = new ArtColor(1f, 1f, 1f), Ice = new ArtColor(0.08f, 0.34f, 1f), PlainIce = new ArtColor(0.55f, 0.75f, 1f);

        /// <summary>The take-off's snow under the stars: its corners far and near (before the line and at it), left and right.</summary>
        public struct Patch
        {
            public Vec3 FarLeft, FarRight, NearLeft, NearRight;

            /// <summary>The gap's own number.</summary>
            public int Id;

            /// <summary>Everything round it is full of coloured lamps (the light show): white only.</summary>
            public bool Plain;

            public Vec3 Middle => (FarLeft + FarRight + NearLeft + NearRight) * 0.25f;

            // across and along from 0 to 1
            public Vec3 At(float across, float along)
            {
                Vec3 far = FarLeft + (FarRight - FarLeft) * across, near = NearLeft + (NearRight - NearLeft) * across;
                return far + (near - far) * along;
            }
        }

        /// <summary>How much of them is shown to an eye away metres off.</summary>
        public static float Fade(float away)
        {
            return Clamp01((SeenFrom - away) / (SeenFrom - FullFrom)) * Clamp01((away - OutBy) / (OutFrom - OutBy));
        }

        /// <summary>
        /// Writes one take-off's stars. time in seconds; dark 0 by day to 1 at night; density the scene's fog as RenderSettings has it; share is how much
        /// of them is wanted (1, or less while they go out).
        /// </summary>
        public static void Draw(SoftMesh mesh, in SoftEye eye, in Patch patch, double time, float dark, float density, float share, bool light)
        {
            Vec3 middle = patch.Middle;
            float away = (middle - eye.Position).Length, shown = Fade(away) * Clamp01(share), depth = eye.Depth(middle);
            if (!(shown > 0.01f) || depth < 1f) return;

            // What only adds light gets through the fog when it is made brighter; by day the blue has to cover the snow to be seen
            float through = LightShowGlow.ThroughFog(density, depth, FogShare), add = 0.75f * Clamp01(dark), size = Size + SizePerMetre * away;
            int flecks = light ? LightFlecks : Flecks;
            for (int i = 0; i < flecks; i++)
            {
                uint own = Hash(patch.Id, i, 0);
                double turn = time / (Round * (0.8 + 0.45 * Unit(own))) + Unit(own >> 9);
                int round = (int)Math.Floor(turn) & 0xffff;
                float t = (float)(turn - Math.Floor(turn)) / LitShare;
                if (t >= 1f || !mesh.HasRoom(Vertices, Indices)) continue;

                // Another place every time, going up a hand's breadth while it is lit
                uint dice = Hash(patch.Id, i, round);
                float across = (i + Unit(dice)) / flecks, along = Unit(dice >> 8), high = Low + (High - Low) * Unit(dice >> 16) * Unit(dice >> 16);
                Vec3 at = patch.At(across, along) + new Vec3(0f, high + 0.14f * t, 0f);

                float glow = MathF.Sin(MathF.PI * t);
                glow *= glow * shown;
                float half = size * (0.7f + 0.5f * Unit(dice >> 21));
                if (!light) Sprite(mesh, in eye, at, half * 1.7f, 0f, SoftCell.Dot, patch.Plain ? PlainIce : Ice, (patch.Plain ? 0.35f : 0.8f) * glow, add, through);
                Sprite(mesh, in eye, at, half * (light ? 1.4f : 1.55f) * (0.6f + 0.4f * glow), 0.5f * Unit(dice >> 4) - 0.25f, SoftCell.Glint, light && !patch.Plain ? PlainIce : White, glow, add, through);
            }
        }

        private static void Sprite(SoftMesh mesh, in SoftEye eye, Vec3 at, float half, float turn, SoftCell cell, ArtColor color, float alpha, float add, float through)
        {
            if (alpha < 0.004f) return;
            // The fog turns what covers into its own colour: through it, more of the star is light
            if (through > 1f)
            {
                add = MathF.Max(add, 1f - 1f / through);
                color = color.Scaled(1f + (through - 1f) * add);
            }
            float sin = MathF.Sin(turn), cos = MathF.Cos(turn);
            Vec3 right = (eye.Right * cos + eye.Up * sin) * half, up = (eye.Up * cos - eye.Right * sin) * half;
            SoftAtlas.Cell(cell, out float u0, out float v0, out float u1, out float v1);
            int a = mesh.Add(at - right - up, color, alpha, u0, v0, add);
            int b = mesh.Add(at + right - up, color, alpha, u1, v0, add);
            int c = mesh.Add(at + right + up, color, alpha, u1, v1, add);
            int d = mesh.Add(at - right + up, color, alpha, u0, v1, add);
            mesh.Quad(a, b, c, d);
        }

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;

        private static float Unit(uint dice) => (dice & 0xff) / 256f;

        private static uint Hash(int id, int fleck, int round)
        {
            unchecked
            {
                uint h = (uint)id * 2654435761u ^ (uint)(fleck + 1) * 374761393u ^ (uint)(round + 1) * 668265263u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                h *= 3266489917u;
                return h ^ h >> 16;
            }
        }
    }
}
