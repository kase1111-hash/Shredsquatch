using System;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Town
{
    /// <summary>
    /// The moving part of a barrel's fire in Hollypine's alleys, over the flames TownArt draws: a warm glow
    /// on the snow and round the barrel, tongues that lick up, embers and a little smoke. All of it is
    /// worked out from the clock and the barrel's own number, so it remembers nothing and allocates
    /// nothing. TownFires draws the nearest few in one mesh.
    /// </summary>
    public static class BarrelFire
    {
        /// <summary>Fires that move at once, and on a phone.</summary>
        public const int Fires = 6, LightFires = 4;
        /// <summary>A fire moves within Reach metres of the camera, and is all there within Near.</summary>
        public const float Reach = 90f, Near = 60f;

        public const int Tongues = 3, Embers = 5, Smokes = 3;
        public const int LightTongues = 2, LightEmbers = 2, LightSmokes = 1;

        /// <summary>The most points and corners one fire takes: its two glows and all the rest, four points each.</summary>
        public const int Vertices = 4 * (2 + Tongues + Embers + Smokes);
        public const int Indices = 6 * (2 + Tongues + Embers + Smokes);

        /// <summary>How far the light on the snow reaches (m), and how far off the snow it is drawn.</summary>
        public const float GlowRadius = 3.2f, GlowLift = 0.07f;

        private const float SmokeSeconds = 3.6f, SmokeRise = 3.4f;

        private static readonly ArtColor Warm = SoftMesh.Linear(1f, 0.50f, 0.14f);
        private static readonly ArtColor Smoke = SoftMesh.Linear(0.36f, 0.36f, 0.40f);

        /// <summary>One barrel: where it stands on the snow, how the snow falls there (metres up a metre along x and z), and its number.</summary>
        public struct Place
        {
            public Vec3 At;
            public float SlopeX, SlopeZ;
            public int Seed;
        }

        /// <summary>How much of a fire is drawn at a distance from the camera: all of it within Near, none past Reach.</summary>
        public static float Shown(float distance) => TrailLooks.Smooth((Reach - distance) / (Reach - Near));

        /// <summary>How strongly a fire burns now, about 1 and never far from it: quick and uneven, but no flashing.</summary>
        public static float Flicker(float time, int seed)
        {
            float turn = seed % 97;
            return 1f + 0.09f * MathF.Sin(time * 9.1f + turn) + 0.07f * MathF.Sin(time * 14.3f + turn * 1.7f) + 0.04f * MathF.Sin(time * 23.7f + turn * 2.3f);
        }

        /// <summary>Writes one fire. shown is Shown's; night is the town's glow (0.25 by day to 1 at night), which its light goes by.</summary>
        public static void Draw(SoftMesh mesh, in SoftEye eye, in Place fire, float time, float shown, float night, bool light)
        {
            if (!(shown > 0f) || !mesh.HasRoom(Vertices, Indices)) return;
            float strength = Flicker(time, fire.Seed);
            var rim = new Vec3(fire.At.X, fire.At.Y + TownAlley.BarrelHeight, fire.At.Z);

            OnSnow(mesh, fire, GlowRadius * (0.92f + 0.08f * strength), 0.5f * night * strength * shown);

            int smokes = light ? LightSmokes : Smokes;
            for (int i = 0; i < smokes; i++)
            {
                float life = Life(time / SmokeSeconds + (float)i / smokes, fire.Seed, i, out int turn);
                float lean = TrailLooks.Hash(fire.Seed + turn, i, 31) - 0.5f;
                Vec3 at = rim + new Vec3(lean * 1.2f * life, 0.9f + SmokeRise * life, 0.35f * life);
                float size = 0.28f + 0.75f * life;
                Sprite(mesh, eye, at, size, size, lean * 5f + life, (SoftCell)(i % 4), Smoke, Smoke,
                    0.2f * shown * TrailLooks.Smooth(life * 5f) * (1f - life), 0f);
            }

            Sprite(mesh, eye, rim + new Vec3(0f, 0.4f, 0f), 1.35f, 1.35f, 0f, SoftCell.Dot, Warm, Warm, 0.3f * (0.35f + 0.65f * night) * strength * shown, 1f);

            int tongues = light ? LightTongues : Tongues;
            for (int i = 0; i < tongues; i++)
            {
                float own = Flicker(time * 1.35f + i * 7.3f, fire.Seed + i * 13), sway = MathF.Sin(time * (3.1f + i) + fire.Seed % 31 + i * 2f);
                float high = (0.52f - 0.07f * i) * own * (0.8f + 0.35f * TrailLooks.Hash(fire.Seed, i, 47));
                float aside = tongues == 1 ? 0f : ((float)i / (tongues - 1) - 0.5f) * 0.36f;
                Vec3 at = rim + eye.Right * (aside + 0.03f * sway) + new Vec3(0f, high - 0.12f, 0f) - eye.Forward * 0.08f;
                Sprite(mesh, eye, at, 0.27f, high, -0.1f * sway, SoftCell.Tongue, TrailLooks.FlameTip, TrailLooks.FlameFoot, 0.8f * shown, 0.75f);
            }

            int embers = light ? LightEmbers : Embers;
            for (int i = 0; i < embers; i++)
            {
                float seconds = 1.1f + 0.9f * TrailLooks.Hash(fire.Seed, i, 53);
                float life = Life(time / seconds, fire.Seed, i + 8, out int turn);
                float a = TrailLooks.Hash(fire.Seed + turn, i, 59) * 6.2831853f, wide = 0.12f + 0.5f * life;
                Vec3 at = rim + new Vec3(MathF.Cos(a) * wide + 0.08f * MathF.Sin(time * 5f + i), 0.3f + 2.1f * life, MathF.Sin(a) * wide);
                ArtColor color = Mix(TrailLooks.EmberNew, TrailLooks.EmberOld, life);
                Sprite(mesh, eye, at, 0.045f, 0.045f, 0f, SoftCell.Dot, color, color, 0.95f * shown * (1f - life * life), 1f);
            }
        }

        // Where in its life the i-th of a kind is (0 to 1), and how many it has had before
        private static float Life(float lives, int seed, int i, out int turn)
        {
            float at = lives + TrailLooks.Hash(seed, i, 61);
            float whole = MathF.Floor(at);
            turn = (int)whole;
            return at - whole;
        }

        private static ArtColor Mix(ArtColor a, ArtColor b, float t) => new ArtColor(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);

        // The light on the snow, lying on its slope
        private static void OnSnow(SoftMesh mesh, in Place fire, float radius, float alpha)
        {
            if (alpha < 0.004f) return;
            SoftAtlas.Cell(SoftCell.Dot, out float u0, out float v0, out float u1, out float v1);
            int a = Corner(mesh, fire, -radius, -radius, alpha, u0, v0), b = Corner(mesh, fire, radius, -radius, alpha, u1, v0);
            int c = Corner(mesh, fire, radius, radius, alpha, u1, v1), d = Corner(mesh, fire, -radius, radius, alpha, u0, v1);
            mesh.Quad(a, b, c, d);
        }

        private static int Corner(SoftMesh mesh, in Place fire, float x, float z, float alpha, float u, float v)
        {
            return mesh.Add(fire.At + new Vec3(x, GlowLift + x * fire.SlopeX + z * fire.SlopeZ, z), Warm, alpha, u, v, 1f);
        }

        private static void Sprite(SoftMesh mesh, in SoftEye eye, Vec3 at, float halfWide, float halfHigh, float turn, SoftCell cell,
            ArtColor top, ArtColor foot, float alpha, float add)
        {
            if (alpha < 0.004f) return;
            float sin = MathF.Sin(turn), cos = MathF.Cos(turn);
            Vec3 right = (eye.Right * cos + eye.Up * sin) * halfWide;
            Vec3 up = (eye.Up * cos - eye.Right * sin) * halfHigh;
            SoftAtlas.Cell(cell, out float u0, out float v0, out float u1, out float v1);
            int a = mesh.Add(at - right - up, foot, alpha, u0, v0, add);
            int b = mesh.Add(at + right - up, foot, alpha, u1, v0, add);
            int c = mesh.Add(at + right + up, top, alpha, u1, v1, add);
            int d = mesh.Add(at - right + up, top, alpha, u0, v1, add);
            mesh.Quad(a, b, c, d);
        }
    }
}
