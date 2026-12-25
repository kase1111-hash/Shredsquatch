using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The smoke over an A-frame's stovepipe: a few pale puffs that rise a cabin's height, grow, lean with the wind and
    /// thin out. Where each puff is follows from the time alone, so nothing is kept from frame to frame. Engine-free.
    /// </summary>
    public static class ChimneySmokeRules
    {
        /// <summary>The puffs over one stovepipe, and how many of them smoke at once; fewer on light settings.</summary>
        public const int Puffs = 6, Most = 5, MostLight = 2;

        public const int Vertices = Most * Puffs * 4, Indices = Most * Puffs * 6;

        /// <summary>How high the smoke goes (m) and how long a puff takes to get there (s).</summary>
        public const float Height = 5.5f, Seconds = 7f;

        /// <summary>It is all there nearer than Near and gone past Far (m).</summary>
        public const float Near = 110f, Far = 160f;

        /// <summary>How thick a puff is at its thickest, 0 to 1.</summary>
        public const float Strength = 0.42f;

        private static readonly ArtColor Smoke = SoftMesh.Linear(0.80f, 0.82f, 0.86f);

        /// <summary>How much of the smoke is drawn over a stovepipe this far off (m): 1 to 0.</summary>
        public static float Share(float distance) => Clamp01((Far - distance) / (Far - Near));

        /// <summary>
        /// Writes one stovepipe's smoke: its top at tip, time seconds into the run, id its own number (no two puff together), in wind windX
        /// (m/s, + to the right), lit by light (0 to 1 of full day), share 0 to 1 of it.
        /// </summary>
        public static void Draw(SoftMesh mesh, in SoftEye eye, Vec3 tip, float time, int id, float windX, float light, float share)
        {
            if (mesh == null || share <= 0f) return;

            float drift = MathF.Max(-3f, MathF.Min(3f, windX)) * 0.45f + 0.15f;
            ArtColor colour = Smoke.Scaled(0.30f + 0.70f * Clamp01(light));
            const float every = Seconds / Puffs;
            float at = time + (id & 63) * 0.37f, since = at % every;
            int newest = (int)MathF.Floor(at / every);
            for (int i = Puffs - 1; i >= 0; i--)
            {
                float old = since + i * every, t = old / Seconds, turn = ((newest - i) * 2.4f + id % 7) % 6.2832f;
                float sway = 0.35f * t * MathF.Sin(old * 0.9f + turn);
                var middle = new Vec3(tip.X + drift * old * t + sway, tip.Y + 0.1f + Height * MathF.Pow(t, 0.85f), tip.Z + 0.25f * t * MathF.Cos(old * 0.8f + turn));
                float alpha = Strength * share * MathF.Min(1f, t * 9f) * (1f - t) * (1f - 0.3f * t);
                Puff(mesh, in eye, middle, 0.22f + 1.05f * t, turn, (SoftCell)((newest - i) & 3), colour, alpha);
            }
        }

        // A square facing the eye, turned a little on itself
        internal static void Puff(SoftMesh mesh, in SoftEye eye, Vec3 at, float half, float turn, SoftCell cell, ArtColor colour, float alpha)
        {
            if (alpha <= 0.004f || eye.Depth(at) < 0.7f || !mesh.HasRoom(4, 6)) return;

            float c = MathF.Cos(turn * 0.12f) * half, s = MathF.Sin(turn * 0.12f) * half;
            Vec3 right = eye.Right * c + eye.Up * s, up = eye.Up * c - eye.Right * s;
            SoftAtlas.Cell(cell, out float u0, out float v0, out float u1, out float v1);
            int a = mesh.Add(at - right - up, colour, alpha, u0, v0, 0f);
            int b = mesh.Add(at - right + up, colour, alpha, u0, v1, 0f);
            int d = mesh.Add(at + right + up, colour, alpha, u1, v1, 0f);
            int e = mesh.Add(at + right - up, colour, alpha, u1, v0, 0f);
            mesh.Quad(a, b, d, e);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
