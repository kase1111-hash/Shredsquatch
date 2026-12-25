using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The ice that hangs in the ice river's tunnel (IcicleLayout), in a chunk's own space: ribs across the ceiling with
    /// curtains of icicles, icicles between them and round the holes, and falls of ice down the walls. And the icicles that
    /// come down (Falling), one metre long, with the ring on the bed that shows where (Mark). Opaque and glowing a little, so that they show in the
    /// dim and in the haze. Two shades: pale tips, deep roots. Engine-free.
    /// </summary>
    public static class IcicleArt
    {
        /// <summary>Part names: tips, rims and frost; roots, ribs and what is deep inside.</summary>
        public const string PalePart = "IciclePale", DeepPart = "IcicleDeep";

        public static readonly ArtColor Pale = new ArtColor(0.80f, 0.95f, 1.00f), PaleGlow = new ArtColor(0.13f, 0.30f, 0.40f);
        public static readonly ArtColor Deep = new ArtColor(0.10f, 0.52f, 0.92f), DeepGlow = new ArtColor(0.02f, 0.18f, 0.36f);

        public const float Smoothness = 0.75f;

        /// <summary>Different icicles that fall, and the triangles of one at most.</summary>
        public const int Variants = 4, FallingTriangles = 60;

        /// <summary>The ring round where one comes down.</summary>
        public const string MarkPart = "IcicleMark";

        // An icicle longer than this has a waist and a deep root (m)
        private const float Long = 2.1f;

        public static ArtPart NewPale() => new ArtPart { Name = PalePart, Color = Pale, Emission = PaleGlow, Smoothness = Smoothness };
        public static ArtPart NewDeep() => new ArtPart { Name = DeepPart, Color = Deep, Emission = DeepGlow, Smoothness = Smoothness };

        #region The tunnel's own

        /// <summary>
        /// Everything that hangs from vFrom up to vTo of one lane's tunnel, added to the pale and the deep part. originX, originZ: the chunk's middle on the
        /// course; snow: the bed's height at a course place, in the chunk's heights. light: fewer and simpler.
        /// </summary>
        public static void AddTunnel(ArtPart pale, ArtPart deep, int seed, int cycle, int lane, float vFrom, float vTo, double originX, double originZ,
            Func<double, double, double> snow, bool light)
        {
            double start = IceRiverLayout.Start(cycle);
            Vec3 At(float u, float v, float under)
            {
                // The underside of the ice is level across: measured from the bed in the river's middle
                double x = IceRiverLayout.CentreX(seed, cycle, lane, v), z = start + v;
                return new Vec3((float)(x + u - originX), (float)snow(x, z) + IcicleLayout.RoomAt(v) - under, (float)(z - originZ));
            }

            var ribs = new List<IcicleRib>();
            IcicleLayout.Ribs(seed, cycle, lane, vFrom, vTo, ribs);
            for (int i = 0; i < ribs.Count; i++) Rib(deep, seed, cycle, lane, ribs[i], At, light);

            var hanging = new List<IcicleHang>();
            IcicleLayout.Hanging(seed, cycle, lane, vFrom, vTo, light, hanging);
            for (int i = 0; i < hanging.Count; i++)
            {
                IcicleHang h = hanging[i];
                Hang(pale, deep, At(h.U, h.V, -0.12f), h.Length + 0.12f, h.Radius, h.Id, light);
            }

            Falls(pale, deep, seed, cycle, lane, vFrom, vTo, At, light);
        }

        // A keel of ice under the ceiling, broken off at the holes
        private static void Rib(ArtPart deep, int seed, int cycle, int lane, IcicleRib rib, Func<float, float, float, Vec3> at, bool light)
        {
            float step = light ? 6f : 5f;
            for (float u = -IcicleLayout.CeilingHalf; u < IcicleLayout.CeilingHalf - 0.1f; u += step)
            {
                float to = u + step, v0 = rib.At(u), v1 = rib.At(to);
                if (!IceRiverLayout.OnSheet(seed, cycle, lane, u, v0 - 0.8f) || !IceRiverLayout.OnSheet(seed, cycle, lane, to, v1 - 0.8f)
                    || !IceRiverLayout.OnSheet(seed, cycle, lane, u, v0 + 0.8f) || !IceRiverLayout.OnSheet(seed, cycle, lane, to, v1 + 0.8f)) continue;
                float d0 = Keel(rib.Index, u), d1 = Keel(rib.Index, to);
                Vec3 a = at(u, v0, d0), b = at(to, v1, d1);
                Vec3 upA = at(u, v0 - 0.55f, -0.05f), upB = at(to, v1 - 0.55f, -0.05f), downA = at(u, v0 + 0.55f, -0.05f), downB = at(to, v1 + 0.55f, -0.05f);
                Quad(deep, upA, upB, b, a, new Vec3(0f, -0.5f, -1f));
                Quad(deep, downA, downB, b, a, new Vec3(0f, -0.5f, 1f));
            }
        }

        private static float Keel(int index, float u)
        {
            float edge = Math.Abs(u) / IcicleLayout.CeilingHalf;
            return 0.32f + 0.55f * edge * edge + 0.14f * MathF.Sin(u * 0.9f + index * 1.7f);
        }

        // Frozen falls: flutes of ice down the wall, from the ceiling to a swollen foot on the bed
        private static void Falls(ArtPart pale, ArtPart deep, int seed, int cycle, int lane, float vFrom, float vTo, Func<float, float, float, Vec3> at, bool light)
        {
            const float pitch = 22f;
            int key = unchecked(cycle * 65536 + lane);
            for (int j = (int)Math.Floor((vFrom - pitch) / pitch); j * pitch < vTo; j++)
            {
                for (int s = 0; s < 2; s++)
                {
                    double U(int k) => TerrainFeatures.U01(seed, key ^ 0x3C3C, j * 32 + s * 16 + k, IcicleLayout.SaltIcicleHang);
                    if (U(0) < 0.3) continue;
                    float from = j * pitch + 8f * (float)U(1), length = 4f + 8f * (float)U(2), side = s == 0 ? -1f : 1f, step = light ? 1.8f : 1.3f;
                    int n = 0;
                    for (float v = from; v < from + length; v += step, n++)
                    {
                        if (v < vFrom || v >= vTo || v < IceRiverLayout.SheetFrom + 4f || v > IcicleLayout.HangTo - 6f) continue;
                        IceRiverLayout.Sides(v, out double foot, out double bank);
                        if (bank - foot > IceRiverLayout.Cell + 0.5) continue;
                        float room = IcicleLayout.RoomAt(v), deepness = (float)IceRiverLayout.DepthAt(v), middle = 1f - Math.Abs(2f * (v - from) / length - 1f);
                        double roll = TerrainFeatures.U01(seed, key ^ 0x3C3C, 0x100000 + j * 64 + s * 32 + n, IcicleLayout.SaltIcicleHang);

                        // The outer ones do not reach the bed
                        float reach = room * Math.Min(1f, 0.35f + 1.1f * middle + 0.25f * (float)roll), thick = 0.52f + 0.36f * (float)roll;
                        float Out(float under) => side * ((float)(foot + (bank - foot) * ((room - under) / deepness)) + 0.15f);
                        bool whole = reach >= room - 0.3f;
                        Vec3 top = at(Out(0f), v, -0.1f), knee = at(Out(reach * 0.45f), v, reach * 0.45f), low = at(Out(reach), v + 0.1f, whole ? room + 0.4f : reach);
                        Flute(n % 3 == 1 ? deep : pale, top, knee, thick, thick * 0.8f, side);
                        Flute(n % 3 == 1 ? deep : pale, knee, low, thick * 0.8f, whole ? thick * 1.7f : 0.05f, side);
                    }
                }
            }
        }

        // The three faces of a flute that look into the tunnel
        private static void Flute(ArtPart part, Vec3 a, Vec3 b, float ra, float rb, float side)
        {
            Vec3 inward = new Vec3(-side, 0f, 0f), along = new Vec3(0f, 0f, 1f);
            Vec3 a0 = a - along * ra, a1 = a + inward * (0.8f * ra) - along * (0.4f * ra), a2 = a + inward * (0.8f * ra) + along * (0.4f * ra), a3 = a + along * ra;
            Vec3 b0 = b - along * rb, b1 = b + inward * (0.8f * rb) - along * (0.4f * rb), b2 = b + inward * (0.8f * rb) + along * (0.4f * rb), b3 = b + along * rb;
            Quad(part, a0, b0, b1, a1, inward - along);
            Quad(part, a1, b1, b2, a2, inward);
            Quad(part, a2, b2, b3, a3, inward + along);
        }

        // One icicle, root upward
        internal static void Hang(ArtPart pale, ArtPart deep, Vec3 root, float length, float radius, int id, bool light)
        {
            var dice = new ArtRandom(id * 7 + 3);
            float turn = dice.Range(0f, 6.28f);
            Vec3 tip = root - Vec3.Up * length + new Vec3(dice.Range(-0.05f, 0.05f), 0f, dice.Range(-0.05f, 0.05f)) * length;
            if (length < Long || light)
            {
                Spike(length < Long ? pale : deep, root, tip, radius, length < 0.6f * Long ? 3 : 4, turn);
                return;
            }

            // A deep root, and the long pale spike
            Vec3 waist = Vec3.Lerp(root, tip, dice.Range(0.14f, 0.28f));
            Ring(deep, root, waist, radius * 1.1f, radius * 0.66f, 4, turn);
            Spike(pale, waist, tip, radius * 0.66f, 4, turn);
        }

        #endregion

        #region Those that fall

        /// <summary>
        /// An icicle that comes down: its root at the origin, its tip one metre under it, its root's radius a sixth. Whoever draws it scales it. Its
        /// root is broken off rough.
        /// </summary>
        public static ArtModel Falling(int variant)
        {
            var model = new ArtModel { Name = "Icicle" };
            ArtPart pale = NewPale(), deep = NewDeep();
            model.Parts.Add(deep);
            model.Parts.Add(pale);
            var dice = new ArtRandom(91 + 17 * (((variant % Variants) + Variants) % Variants));
            const int sides = 6;
            float turn = dice.Range(0f, 6f), most = 1f / 6f;

            float[] down = { 0f, 0.10f, 0.30f, 0.55f, 0.80f }, wide = { 0.8f, 1f, 0.74f, 0.58f, 0.32f };
            var rings = new Vec3[down.Length][];
            for (int r = 0; r < rings.Length; r++)
            {
                rings[r] = new Vec3[sides];
                float radius = most * wide[r] * dice.Range(0.92f, 1f), drop = r == 0 ? 0f : down[r] + dice.Range(-0.03f, 0.03f);
                for (int k = 0; k < sides; k++)
                {
                    float angle = turn + 6.2832f * k / sides, reach = radius * dice.Range(0.84f, 1f);
                    rings[r][k] = new Vec3(reach * MathF.Cos(angle), -drop - (r == 0 ? dice.Range(0f, 0.06f) : 0f), reach * MathF.Sin(angle));
                }
            }
            for (int k = 0; k < sides; k++)
            {
                int next = (k + 1) % sides;
                Vec3 outward = rings[1][k] + rings[1][next];
                outward.Y = 0f;
                Face(pale, new Vec3(0f, 0.02f, 0f), rings[0][k], rings[0][next], Vec3.Up);
                for (int r = 0; r + 1 < rings.Length; r++) Quad(r == 1 || (r > 1 && k % 2 == 0) ? deep : pale, rings[r][k], rings[r][next], rings[r + 1][next], rings[r + 1][k], outward);
                Face(k % 2 == 0 ? deep : pale, rings[rings.Length - 1][k], rings[rings.Length - 1][next], new Vec3(0f, -1f, 0f), outward);       // light and dark flutes: seen against snow and roof alike
            }
            return model;
        }

        /// <summary>The ring on the bed under an icicle that is coming down, one metre in radius, flat about the origin and looking up.</summary>
        public static ArtModel Mark()
        {
            var model = new ArtModel { Name = "IcicleMark" };
            var part = new ArtPart { Name = MarkPart, Color = new ArtColor(0.02f, 0.10f, 0.24f), Smoothness = 0.2f };
            model.Parts.Add(part);
            const int sides = 20;
            for (int k = 0; k < sides; k++)
            {
                float one = 6.2832f * k / sides, two = 6.2832f * (k + 1) / sides;
                Vec3 a = new Vec3(MathF.Cos(one), 0f, MathF.Sin(one)), b = new Vec3(MathF.Cos(two), 0f, MathF.Sin(two));
                Quad(part, a, b, b * 0.72f, a * 0.72f, Vec3.Up);
                Face(part, a * 0.42f, b * 0.42f, Vec3.Zero, Vec3.Up);
            }
            return model;
        }

        #endregion

        #region Faces

        private static void Ring(ArtPart part, Vec3 from, Vec3 to, float a, float b, int sides, float turn)
        {
            for (int k = 0; k < sides; k++)
            {
                Vec3 one = Out(turn, k, sides), two = Out(turn, k + 1, sides);
                Quad(part, from + one * a, from + two * a, to + two * b, to + one * b, one + two);
            }
        }

        private static void Spike(ArtPart part, Vec3 from, Vec3 tip, float radius, int sides, float turn)
        {
            for (int k = 0; k < sides; k++)
            {
                Vec3 one = Out(turn, k, sides), two = Out(turn, k + 1, sides);
                Face(part, from + one * radius, from + two * radius, tip, one + two);
            }
        }

        private static Vec3 Out(float turn, int k, int sides)
        {
            float angle = turn + 6.2832f * (k % sides) / sides;
            return new Vec3(MathF.Cos(angle), 0f, MathF.Sin(angle));
        }

        internal static void Quad(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            Face(part, a, b, c, outward);
            Face(part, a, c, d, outward);
        }

        /// <summary>A flat triangle that looks the way outward points; one that is no more than a line is left out.</summary>
        internal static void Face(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 outward)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 1e-5f) return;
            if (Vec3.Dot(normal, outward) < 0f)
            {
                (b, c) = (c, b);
                normal = normal * -1f;
            }
            normal = normal.Normalized();
            part.Vertices.Add(a);
            part.Vertices.Add(b);
            part.Vertices.Add(c);
            part.Normals.Add(normal);
            part.Normals.Add(normal);
            part.Normals.Add(normal);
        }

        #endregion
    }
}
