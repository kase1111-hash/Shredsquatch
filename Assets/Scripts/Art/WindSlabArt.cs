using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The slab of packed snow in the lee of the mountain over a mine (MineMountain): dull and blue-white where the snow round it is bright,
    /// in low ripples, its edges sunk into the snow, with a crack in a zigzag across the upper part of it. It stands a hand's breadth
    /// proud of the snow and is ridden just where it is drawn. It lies on the mine's own strip, so it takes no ground of its
    /// own and nothing asks where it is. Engine-free.
    /// </summary>
    public static class WindSlabArt
    {
        /// <summary>Its middle down the strip and how far it reaches either way, its middle to the ride's side and how far it reaches either way, and how far it stands out of the snow (m).</summary>
        public const double V = 312, HalfLong = 16, U = 36, HalfWide = 14, Proud = 0.25;

        /// <summary>The name of its snow. The crack is drawn in the mountain's dark rock (MineMountainArt.DarkPart).</summary>
        public const string Part = "WindSlab";

        /// <summary>The most triangles it adds, and on light settings.</summary>
        public const int Most = 400, MostLight = 180;

        // The edge goes this far under the snow, over this much of its width (m)
        private const double Sunk = 0.1, Edge = 2;

        // Columns and rows on the snow's own grid but for the edges'. The crack is the row between Upper and Upper + 1
        private const double CrackAt = 306, CrackWide = 0.8, CrackFloor = 0.08;
        private static readonly double[] Columns = { -HalfWide, -HalfWide + Edge, -8, -4, 0, 4, 8, HalfWide - Edge, HalfWide };
        private static readonly double[] Rows = { V - HalfLong, V - HalfLong + Edge, 300, 302, 304, CrackAt, CrackAt, 308, 310, 312, 314, 316, 318, 320, 322, 324, V + HalfLong - Edge, V + HalfLong };
        private const int Upper = 5;

        /// <summary>Adds its top to cap, three points a triangle, seen from above. There is no hole in it at the crack, which is narrower than a board is long.</summary>
        public static void AddSurface(MineShaft shaft, in BigRide ride, List<Vec3> cap)
        {
            for (int r = 0; r + 1 < Rows.Length; r++)
            {
                for (int c = 0; c + 1 < Columns.Length; c++)
                {
                    Vec3 a = At(shaft, in ride, r, c), b = At(shaft, in ride, r, c + 1), d = At(shaft, in ride, r + 1, c), e = At(shaft, in ride, r + 1, c + 1);
                    AddUp(cap, a, d, e);
                    AddUp(cap, a, e, b);
                }
            }
        }

        /// <summary>Adds it to the mountain's model: its snow, and the crack in the mountain's dark rock. light: under half its rows.</summary>
        public static void Add(ArtModel model, MineShaft shaft, in BigRide ride, bool light)
        {
            ArtPart dark = null;
            foreach (ArtPart part in model.Parts) if (part.Name == MineMountainArt.DarkPart) dark = part;
            ArtPart snow = new ArtPart { Name = Part, Color = new ArtColor(0.76f, 0.84f, 0.93f), Smoothness = 0.25f }.Borrow();
            model.Parts.Add(snow);

            for (int r = 0, next, ripple = 1; r + 1 < Rows.Length; r = next, ripple = -ripple)
            {
                next = r + 1;
                if (r == Upper) continue;
                while (light && IsSpare(next)) next++;
                Vec3 na = Normal(shaft, in ride, r, ripple), nd = Normal(shaft, in ride, next, -ripple);
                for (int c = 0; c + 1 < Columns.Length; c++)
                {
                    Vec3 a = At(shaft, in ride, r, c), b = At(shaft, in ride, r, c + 1), d = At(shaft, in ride, next, c), e = At(shaft, in ride, next, c + 1);
                    Smooth(snow, a, d, e, na, nd, nd);
                    Smooth(snow, a, e, b, na, nd, na);
                }
            }
            if (dark != null) AddCrack(dark, shaft, in ride);
        }

        // The rows that light settings do without
        private static bool IsSpare(int row) => row > 1 && row < Rows.Length - 2 && Rows[row] != CrackAt && Rows[row] % 8 != 4;

        // Down between its two lips
        private static void AddCrack(ArtPart dark, MineShaft shaft, in BigRide ride)
        {
            for (int c = 1; c + 2 < Columns.Length; c++)
            {
                Vec3 a = At(shaft, in ride, Upper, c), b = At(shaft, in ride, Upper, c + 1), d = At(shaft, in ride, Upper + 1, c), e = At(shaft, in ride, Upper + 1, c + 1);
                Vec3 a0 = Floor(shaft, a), b0 = Floor(shaft, b), d0 = Floor(shaft, d), e0 = Floor(shaft, e);
                Facing(dark, a0, d0, e0, Vec3.Up);
                Facing(dark, a0, e0, b0, Vec3.Up);
                Facing(dark, a, b, b0, new Vec3(0f, 0f, 1f));
                Facing(dark, a, b0, a0, new Vec3(0f, 0f, 1f));
                Facing(dark, d, e, e0, new Vec3(0f, 0f, -1f));
                Facing(dark, d, e0, d0, new Vec3(0f, 0f, -1f));
            }
        }

        private static Vec3 Floor(MineShaft shaft, Vec3 lip)
        {
            Vec3 middle = shaft.At(0, 0, 0);
            return new Vec3(lip.X, (float)(shaft.Snow(lip.X - middle.X, lip.Z - middle.Z) + CrackFloor), lip.Z);
        }

        // A corner of its top
        private static Vec3 At(MineShaft shaft, in BigRide ride, int row, int column)
        {
            double u = Columns[column], v = Rows[row];
            bool side = column <= 1 || column >= Columns.Length - 2, end = row <= 1 || row >= Rows.Length - 2;

            // Its edge wanders in and out, and further in at its corners
            if (side)
            {
                double far = Math.Abs(v - V) / HalfLong;
                u -= Math.Sign(u) * (1.0 + 0.9 * Math.Sin(0.55 * v + Math.Sign(u)) + 1.5 * far * far * far * far);
            }
            if (end)
            {
                double far = Math.Abs(Columns[column]) / HalfWide;
                v -= Math.Sign(v - V) * (0.4 + 0.35 * Math.Sin(0.8 * Columns[column] + 1.3 * Math.Sign(v - V)) + 0.75 * far * far * far * far);
            }

            // The crack: shut at both its ends, where the edges begin
            if (row == Upper || row == Upper + 1)
            {
                double along = Columns[column] / (HalfWide - Edge), half = 0.5 * CrackWide * Math.Max(0, 1 - along * along) + (Math.Abs(along) < 0.9 ? 0.05 : 0);
                v += ((column & 1) == 0 ? 1.1 : -1.0) + 0.3 * along + (row == Upper ? -half : half);
            }

            bool rim = column == 0 || column == Columns.Length - 1 || row == 0 || row == Rows.Length - 1;
            u = ride.Side * (U + u);
            return shaft.At(u, shaft.Snow(u, v) + (rim ? -Sunk : Proud), v);
        }

        // Which way the snow looks at a row: tilted down the hill (1) and up it (-1) in turn, which is seen as ripples and not felt
        private static Vec3 Normal(MineShaft shaft, in BigRide ride, int row, int ripple)
        {
            double u = ride.Side * U, v = Rows[row], fall = (shaft.Snow(u, v + 4) - shaft.Snow(u, v - 4)) / 8;
            return new Vec3(0f, 1f, (float)(-fall + 0.11 * ripple)).Normalized();
        }

        private static void AddUp(List<Vec3> cap, Vec3 a, Vec3 b, Vec3 c)
        {
            Vec3 n = Vec3.Cross(b - a, c - a);
            if (n.Length < 1e-4f) return;
            cap.Add(a);
            cap.Add(n.Y < 0f ? c : b);
            cap.Add(n.Y < 0f ? b : c);
        }

        private static void Smooth(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 na, Vec3 nb, Vec3 nc)
        {
            Vec3 n = Vec3.Cross(b - a, c - a);
            if (n.Length < 1e-3f) return;
            bool flip = n.Y < 0f;
            part.Vertices.Add(a);
            part.Vertices.Add(flip ? c : b);
            part.Vertices.Add(flip ? b : c);
            part.Normals.Add(na);
            part.Normals.Add(flip ? nc : nb);
            part.Normals.Add(flip ? nb : nc);
        }

        private static void Facing(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 toward)
        {
            if (Vec3.Dot(Vec3.Cross(b - a, c - a), toward) < 0f) CragParts.Flat(part, a, c, b);
            else CragParts.Flat(part, a, b, c);
        }
    }
}
