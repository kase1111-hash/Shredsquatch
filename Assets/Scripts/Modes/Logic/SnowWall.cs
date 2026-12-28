using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Modes
{
    /// <summary>Where the wall of snow stands this frame, and in what light.</summary>
    public struct SnowWallScene
    {
        /// <summary>The foot of it (world z, m) and the snow's height there straight up the hill from the eye.</summary>
        public float FootZ, GroundY;

        /// <summary>Seconds, for the rolling.</summary>
        public float Seconds;

        /// <summary>Snow in the sun and in the shade (linear light), and how far one sees (m: fog hides half there).</summary>
        public ArtColor Lit, Shade;
        public float Visibility;

        /// <summary>0 to 1 of itself: less as it comes to rest.</summary>
        public float Strength;

        /// <summary>For a phone: about half as much of it.</summary>
        public bool Light;
    }

    /// <summary>
    /// The avalanche as it is seen looking back up the hill: a cloud of snow right across the slope, billows rolling up
    /// and over all along it, a bank of broken snow ploughed up at its foot and powder bursting out ahead. From far off
    /// it stands higher than it is and is drawn nearer the eye and smaller, in the same place in the picture, so that
    /// fog does not hide what the rider runs from. Written into one SoftMesh, back to front; nothing is allocated.
    /// Engine-free.
    /// </summary>
    public sealed class SnowWall
    {
        /// <summary>Billows across at the most, in each of the rows one above the other, and puffs bursting out at the foot.</summary>
        public const int Across = 34, LightAcross = 18, Rows = 3, Bursts = 40, LightBursts = 18;

        /// <summary>Places across the wall where the ground under it is known (Ground), and the points along a strip.</summary>
        public const int Columns = 17;
        private const int Points = 45, LightPoints = 25;

        private const int CurtainRows = 4, BankRows = 5;
        public const int Vertices = (Across * Rows + Bursts) * 4 + Points * (CurtainRows + BankRows);
        public const int Indices = (Across * Rows + Bursts) * 6 + (Points - 1) * 6 * (CurtainRows + BankRows - 2);

        /// <summary>Metres high: with the rider at its foot, at the most, and how much more for each metre it is off.</summary>
        public const float LeastHigh = 30f, MostHigh = 74f, HighPerMetre = 0.13f;

        /// <summary>It is drawn no further off than this share of the distance the fog lets half through, and no nearer than this (m) for the fog's sake.</summary>
        public const float NearShare = 0.42f, LeastNear = 22f;

        /// <summary>Behind the eye by more than this share of a full turn away, none of it can be in the picture.</summary>
        private const float FacingAway = 0.93f;

        // It is at its full height over this share of its width, and lower toward both ends; and the sharpest angle (radians) it is
        // followed along to a side
        private const float FullShare = 0.8f, Steepest = 1.45f;

        private readonly float[] _ground = new float[Columns];
        private float _x;               // the middle of what is drawn this frame
        private float _middle;          // world x the billows are counted from: it moves on by whole billows
        private int _first;             // the number of the one there
        private bool _placed;

        /// <summary>How high the wall stands (m) when it is far m off.</summary>
        public static float HighAt(float far) => MathF.Min(MostHigh, LeastHigh + HighPerMetre * MathF.Max(0f, far));

        /// <summary>How far it is drawn to either side of its middle (m) when it is far m off: past the picture's edges.</summary>
        public static float WideAt(float far) => 75f + 2.1f * MathF.Max(0f, far);

        /// <summary>
        /// World x of the middle of what is drawn: straight up the hill from the eye, or as far to a side as it takes
        /// to fill the picture on that side without leaving a gap on the other.
        /// </summary>
        public static float MiddleX(in SoftEye eye, float footZ)
        {
            float far = MathF.Abs(eye.Position.Z - footZ), wide = WideAt(far);
            float turned = MathF.Atan2(eye.Forward.X, eye.Position.Z > footZ ? -eye.Forward.Z : eye.Forward.Z);
            float half = MathF.Atan(eye.TanHalfFov * eye.Aspect);
            float left = far * MathF.Tan(MathF.Max(-Steepest, MathF.Min(Steepest, turned - half)));
            float right = far * MathF.Tan(MathF.Max(-Steepest, MathF.Min(Steepest, turned + half)));
            return eye.Position.X + Aside(right, -left, wide) - Aside(-left, right, wide);
        }

        // How far to move over to a side that is seen for so many metres, when the other is seen for that many
        private static float Aside(float seen, float other, float wide)
        {
            float full = FullShare * wide;
            return MathF.Max(0f, MathF.Min(seen - full, 0.95f * wide - other) - MathF.Max(0f, other - full));
        }

        /// <summary>World x of a place where the ground under it is asked for (Ground).</summary>
        public static float ColumnX(int column, in SoftEye eye, float footZ)
        {
            return MiddleX(eye, footZ) + WideAt(MathF.Abs(eye.Position.Z - footZ)) * (2f * column / (Columns - 1) - 1f);
        }

        /// <summary>The snow at a column, metres over SnowWallScene.GroundY.</summary>
        public void Ground(int column, float over) => _ground[column] = over;

        /// <summary>A new wall.</summary>
        public void Reset()
        {
            _placed = false;
            Array.Clear(_ground, 0, _ground.Length);
        }

        /// <summary>The world moved sideways or anyhow by dx: the billows with it.</summary>
        public void Shift(float dx) => _middle += dx;

        /// <summary>Whether any of it can be in the picture.</summary>
        public static bool InSight(in SoftEye eye, float footZ)
        {
            float back = eye.Position.Z > footZ ? -1f : 1f;
            return eye.Forward.Z * back > -FacingAway;
        }

        /// <summary>Write it.</summary>
        public void Draw(SoftMesh mesh, in SoftEye eye, in SnowWallScene scene)
        {
            float strength = Clamp01(scene.Strength);
            if (strength <= 0f || !InSight(eye, scene.FootZ)) return;

            float far = MathF.Abs(eye.Position.Z - scene.FootZ);
            float high = HighAt(far), wide = WideAt(far);
            _x = MiddleX(eye, scene.FootZ);
            float near = MathF.Max(LeastNear, scene.Visibility * NearShare);
            Curtain(mesh, eye, scene, high, wide, near, strength);
            Billows(mesh, eye, scene, high, wide, near, strength);
            Bank(mesh, eye, scene, far, wide, near, strength);
            Burst(mesh, eye, scene, far, wide, near, strength);
        }

        // What is behind the billows: a sheet of snow in the air, thinning out at the top in a ragged line
        private void Curtain(SoftMesh mesh, in SoftEye eye, in SnowWallScene s, float high, float wide, float near, float strength)
        {
            int points = s.Light ? LightPoints : Points;
            if (!mesh.HasRoom(points * CurtainRows, (points - 1) * 6 * (CurtainRows - 1))) return;
            int before = -1;
            for (int row = 0; row < CurtainRows; row++)
            {
                int start = -1;
                for (int i = 0; i < points; i++)
                {
                    float x = _x + wide * (2f * i / (points - 1) - 1f);
                    float ragged = 0.80f + 0.34f * Noise(x * 0.035f + s.Seconds * 0.05f, 3) + 0.12f * Noise(x * 0.13f - s.Seconds * 0.2f, 5);
                    ragged *= Ends(x, wide);
                    float up = row == 0 ? -2f : high * ragged * (row == 1 ? 0.50f : row == 2 ? 0.80f : 1.04f);
                    ArtColor colour = Mix(s.Shade, s.Lit, row == 0 ? 0.10f : row == 1 ? 0.36f : row == 2 ? 0.62f : 0.85f);
                    var at = new Vec3(x, s.GroundY + GroundAt(x - _x, wide) + up, s.FootZ - 5f - 0.35f * MathF.Max(0f, up));
                    int point = mesh.Add(Nearer(eye, at, near, out _), colour, row == CurtainRows - 1 ? 0f : strength, SoftAtlas.SolidU, SoftAtlas.SolidV, 0f);
                    if (i == 0) start = point;
                }
                if (row > 0) mesh.Join(before, start, points);
                before = start;
            }
        }

        private void Billows(SoftMesh mesh, in SoftEye eye, in SnowWallScene s, float high, float wide, float near, float strength)
        {
            int across = s.Light ? LightAcross : Across;
            float apart = MathF.Max(s.Light ? 9f : 6f, 2f * wide / (across - 1));
            Follow(_x, apart);
            int half = across / 2;

            for (int row = 0; row < Rows; row++)
            {
                // The top row is the furthest back
                float level = row == 0 ? 0.77f : row == 1 ? 0.50f : 0.22f;
                float back = high * (row == 0 ? 0.34f : row == 1 ? 0.20f : 0.07f);
                float period = 3.1f - 0.45f * row;
                for (int i = 0; i < across; i++)
                {
                    int id = (_first + i - half) * 7 + row * 1013;
                    float turn = s.Seconds / period + Hash(id, 1);
                    int cycle = (int)MathF.Floor(turn);
                    float t = turn - cycle;

                    // Up the front of the wall and back over its top, swelling as it goes
                    float x = _middle + (i - half + 0.5f * (row & 1) + 0.55f * (Hash(id + cycle, 2) - 0.5f)) * apart;
                    if (MathF.Abs(x - _x) > wide) continue;
                    float ragged = (0.84f + 0.32f * Noise(x * 0.035f + s.Seconds * 0.05f, 3)) * Ends(x, wide);
                    float up = high * ragged * (level + 0.24f * (t - 0.5f)) + high * 0.05f * (Hash(id, 3) - 0.5f);
                    float bulge = high * 0.11f * MathF.Sin(t * MathF.PI);
                    var at = new Vec3(x, s.GroundY + GroundAt(x - _x, wide) + up, s.FootZ - back + bulge);
                    float size = MathF.Max(apart * 0.92f, high * (row == 0 ? 0.29f : 0.21f)) * (0.78f + 0.40f * t + 0.22f * Hash(id, 4));
                    float alpha = strength * MathF.Min(1f, 5f * MathF.Min(t, 1f - t)) * (row == 0 ? 0.92f : 1f);

                    // Lit from above: white on top, blue snow-shade below, and each a little different from the next
                    float light = 0.30f + 0.62f * Clamp01(up / high) + 0.18f * (Hash(id, 5) - 0.5f);
                    Vec3 drawn = Nearer(eye, at, near, out float k);
                    Puff(mesh, eye, drawn, size * k, Hash(id + cycle, 6), (SoftCell)(int)(Hash(id + cycle, 7) * 3.999f),
                        Mix(s.Shade, s.Lit, light - 0.34f), Mix(s.Shade, s.Lit, light + 0.26f), alpha);
                }
            }
        }

        // The bank it ploughs up: solid, lumpy, standing on the snow, its crest gone in the cloud
        private void Bank(SoftMesh mesh, in SoftEye eye, in SnowWallScene s, float far, float wide, float near, float strength)
        {
            int points = s.Light ? LightPoints : Points;
            if (!mesh.HasRoom(points * BankRows, (points - 1) * 6 * (BankRows - 1))) return;
            float tall = 3.4f + 0.022f * MathF.Min(400f, far);
            int before = -1;
            for (int row = 0; row < BankRows; row++)
            {
                float along = row / (float)(BankRows - 1);
                int start = -1;
                for (int i = 0; i < points; i++)
                {
                    // Closer together before the eye, where the lumps are seen
                    float side = 2f * i / (points - 1) - 1f;
                    float x = _x + wide * side * (0.35f + 0.65f * side * side);
                    float lump = (0.45f + 0.55f * Noise(x * 0.31f, 11) + 0.55f * Noise(x * 0.075f, 13)) * Ends(x, wide);
                    float heave = 1f + 0.10f * MathF.Sin(s.Seconds * 3.1f + x * 0.4f);
                    float up = row == 0 ? -0.5f : tall * lump * heave * MathF.Sin(along * MathF.PI * 0.5f);
                    float ahead = 2.6f * Noise(x * 0.19f + 40f, 17) - 6f * along * along * lump + 0.8f * (Noise(x * 0.6f + 9f * row, 18) - 0.5f);
                    var at = new Vec3(x, s.GroundY + GroundAt(x - _x, wide) + up, s.FootZ + ahead);
                    float light = 0.10f + 0.90f * along + 0.55f * (Noise(x * 0.6f + 7f * row, 19) - 0.5f);
                    int point = mesh.Add(Nearer(eye, at, near, out _), Mix(s.Shade, s.Lit, light), row == BankRows - 1 ? 0f : strength,
                        SoftAtlas.SolidU, SoftAtlas.SolidV, 0f);
                    if (i == 0) start = point;
                }
                if (row > 0) mesh.Join(before, start, points);
                before = start;
            }
        }

        // Powder thrown out ahead of the bank, low and quick
        private void Burst(SoftMesh mesh, in SoftEye eye, in SnowWallScene s, float far, float wide, float near, float strength)
        {
            int count = s.Light ? LightBursts : Bursts;
            float reach = MathF.Min(wide, 26f + 0.9f * far), grow = 1f + 0.008f * MathF.Min(400f, far);
            for (int i = 0; i < count; i++)
            {
                float turn = s.Seconds / 1.3f + Hash(i, 21);
                int cycle = (int)MathF.Floor(turn);
                float t = turn - cycle;
                float x = _x + reach * ((i + Hash(i * 31 + cycle, 22)) / count * 2f - 1f);
                float up = grow * (0.5f + 5.2f * t * (1.4f - t)) + (i % 3 == 0 ? 2.2f * grow : 0f);
                var at = new Vec3(x, s.GroundY + GroundAt(x - _x, wide) + up, s.FootZ + 1f + 6f * t * grow);
                Vec3 drawn = Nearer(eye, at, near, out float k);
                float size = grow * (1.3f + 3.4f * t) * k, alpha = strength * 0.9f * (1f - t) * MathF.Min(1f, 8f * t);
                Puff(mesh, eye, drawn, size, Hash(i + cycle, 23), (SoftCell)(int)(Hash(i + cycle, 24) * 3.999f),
                    Mix(s.Shade, s.Lit, 0.45f), Mix(s.Shade, s.Lit, 0.95f), alpha);
            }
        }

        // The billows are fixed to the mountain, not to the rider: only as far as they are apart may they jump
        private void Follow(float x, float apart)
        {
            if (!_placed || MathF.Abs(x - _middle) > 40f * apart)
            {
                _middle = x;
                _first = 0;
                _placed = true;
                return;
            }
            int on = (int)MathF.Round((x - _middle) / apart);
            _middle += on * apart;
            _first += on;
        }

        // Lower toward both ends, so that it runs out and is not cut off
        private float Ends(float x, float wide)
        {
            float from = MathF.Abs(x - _x) / wide;
            return from < FullShare ? 1f : 1f - 0.8f * Clamp01((from - FullShare) / (1f - FullShare));
        }

        private float GroundAt(float fromMiddle, float wide)
        {
            float at = (fromMiddle / wide + 1f) * 0.5f * (Columns - 1);
            at = MathF.Max(0f, MathF.Min(Columns - 1.001f, at));
            int i = (int)at;
            return _ground[i] + (_ground[i + 1] - _ground[i]) * (at - i);
        }

        // Where a point is drawn: no further from the eye than near, along the same line
        private static Vec3 Nearer(in SoftEye eye, Vec3 at, float near, out float k)
        {
            Vec3 way = at - eye.Position;
            float far = way.Length;
            k = far > near ? near / far : 1f;
            return eye.Position + way * k;
        }

        private static void Puff(SoftMesh mesh, in SoftEye eye, Vec3 at, float half, float turned, SoftCell cell,
            ArtColor low, ArtColor top, float alpha)
        {
            if (alpha <= 0.01f || eye.Depth(at) < -half || !mesh.HasRoom(4, 6)) return;

            // A little either way, for its lumps are lit from above, and every other one the other way round
            float angle = (turned - 0.5f) * 0.9f;
            float c = MathF.Cos(angle) * half, s = MathF.Sin(angle) * half;
            Vec3 right = eye.Right * c + eye.Up * s, up = eye.Up * c - eye.Right * s;
            SoftAtlas.Cell(cell, out float u0, out float v0, out float u1, out float v1);
            if (turned * 8f % 1f > 0.5f) (u0, u1) = (u1, u0);
            int a = mesh.Add(at - right - up, low, alpha, u0, v0, 0f);
            int b = mesh.Add(at - right + up, top, alpha, u0, v1, 0f);
            int d = mesh.Add(at + right + up, top, alpha, u1, v1, 0f);
            int e = mesh.Add(at + right - up, low, alpha, u1, v0, 0f);
            mesh.Quad(a, b, d, e);
        }

        private static ArtColor Mix(ArtColor a, ArtColor b, float t)
        {
            t = Clamp01(t);
            return new ArtColor(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }

        // Smooth, 0 to 1
        private static float Noise(float x, int seed)
        {
            float floor = MathF.Floor(x), t = x - floor;
            int i = (int)floor;
            float a = Hash(i, seed), b = Hash(i + 1, seed);
            return a + (b - a) * t * t * (3f - 2f * t);
        }

        private static float Hash(int id, int seed)
        {
            uint h = unchecked((uint)id * 2654435761u + (uint)seed * 2246822519u);
            h ^= h >> 15;
            h = unchecked(h * 3266489917u);
            h ^= h >> 13;
            return (h & 0xFFFFFF) / 16777216f;
        }

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;
    }
}
