using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The column of orange smoke over an injured skier: puffs that rise off the flare, grow, drift on the
    /// wind and thin out. It has to be seen over trees and through fog that hides half of what stands 150 m
    /// away, so a far one is drawn nearer the eye and smaller, in the same place in the picture.
    /// Where each puff is follows from the time alone, so nothing is kept from frame to frame. Engine-free.
    /// </summary>
    public static class FlareSmoke
    {
        public const int Puffs = 22, LightPuffs = 14;
        public const int Vertices = (Puffs + 1) * 4, Indices = (Puffs + 1) * 6;

        /// <summary>How high the column stands (m) and how long a puff takes to its top (s).</summary>
        public const float Height = 46f, Seconds = 13f;

        /// <summary>It is drawn no further off than this share of the distance the fog lets half through.</summary>
        public const float NearShare = 0.42f;

        /// <summary>A far one is drawn up to this much bigger than it is.</summary>
        public const float FarGrowth = 1.7f;

        private static readonly ArtColor Smoke = SoftMesh.Linear(1f, 0.44f, 0.13f);
        private static readonly ArtColor Glow = SoftMesh.Linear(1f, 0.62f, 0.25f);

        /// <summary>
        /// Write it: from the flare's tip, age seconds after it was lit, in wind windX (m/s, + to the right),
        /// lit by light (0 to 1 of full day), strength 0 to 1 of itself, with fog that hides half at visibility m.
        /// </summary>
        public static void Draw(SoftMesh mesh, in SoftEye eye, Vec3 tip, float age, float windX, float light,
            float strength, float visibility, int puffs)
        {
            if (strength <= 0f || puffs < 1) return;

            float far = (tip - eye.Position).Length;
            float near = MathF.Max(30f, visibility * NearShare);
            float k = far > near ? near / far : 1f;
            float grow = 1f + (FarGrowth - 1f) * Clamp01((far - near) / 300f);
            float drift = MathF.Max(-3f, MathF.Min(3f, windX));
            float shade = 0.38f + 0.62f * Clamp01(light);
            var colour = Smoke.Scaled(shade);

            // The oldest first: the smoke near the flare lies over the rest
            float every = Seconds / puffs;
            float since = age % every;
            int newest = (int)MathF.Floor(age / every);
            for (int i = puffs - 1; i >= 0; i--)
            {
                float old = since + i * every;
                if (old >= age && age < Seconds) continue;      // not lit long enough for this one yet
                float t = old / Seconds;
                if (t >= 1f) continue;

                int id = newest - i;
                float turn = Hash(id) * 6.2832f;
                float rise = Height * MathF.Pow(t, 1.25f);
                float wander = 0.25f + 2.6f * t;
                var at = new Vec3(
                    tip.X + drift * old * 0.55f + MathF.Sin(old * 0.7f + turn) * wander,
                    tip.Y + rise * grow,
                    tip.Z + MathF.Cos(old * 0.6f + turn) * wander);
                float size = (0.7f + 5f * MathF.Pow(t, 0.8f)) * grow;
                float alpha = 0.88f * strength * MathF.Min(1f, 0.35f + t * 14f) * (1f - t * t);
                Puff(mesh, eye, eye.Position + (at - eye.Position) * k, size * k, turn, (SoftCell)(((id % 4) + 4) % 4), colour, alpha, 0f);
            }

            // The flare itself, flickering
            float flicker = 0.8f + 0.2f * MathF.Sin(age * 23f) * MathF.Sin(age * 7.3f);
            Puff(mesh, eye, eye.Position + (tip - eye.Position) * k, 0.5f * grow * grow * k * flicker, 0f, SoftCell.Dot, Glow, 0.55f * strength, 1f);
        }

        // A square facing the eye, turned on itself
        private static void Puff(SoftMesh mesh, in SoftEye eye, Vec3 at, float half, float turn, SoftCell cell,
            ArtColor colour, float alpha, float add)
        {
            if (alpha <= 0.004f || eye.Depth(at) < 0.7f || !mesh.HasRoom(4, 6)) return;

            float c = MathF.Cos(turn * 0.12f) * half, s = MathF.Sin(turn * 0.12f) * half;     // a little: its lumps are lit from above
            Vec3 right = eye.Right * c + eye.Up * s, up = eye.Up * c - eye.Right * s;
            SoftAtlas.Cell(cell, out float u0, out float v0, out float u1, out float v1);
            int a = mesh.Add(at - right - up, colour, alpha, u0, v0, add);
            int b = mesh.Add(at - right + up, colour, alpha, u0, v1, add);
            int d = mesh.Add(at + right + up, colour, alpha, u1, v1, add);
            int e = mesh.Add(at + right - up, colour, alpha, u1, v0, add);
            mesh.Quad(a, b, d, e);
        }

        private static float Hash(int id)
        {
            uint h = unchecked((uint)id * 2654435761u);
            h ^= h >> 15;
            h = unchecked(h * 2246822519u);
            h ^= h >> 13;
            return (h & 0xFFFFFF) / 16777216f;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
