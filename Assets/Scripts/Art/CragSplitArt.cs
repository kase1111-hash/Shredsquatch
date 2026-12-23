using System;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The split boulder (CragStyle.Split): one huge round boulder that has cracked down the middle and come apart, so that
    /// a rider goes between two flat dark walls. Each half is a leg of its own (Crag.Leg); together they round off under one cap of snow.
    /// </summary>
    internal static class CragSplitArt
    {
        public const int SaltSplit = 392;

        // From the snow to the top: how high, as a share
        private static readonly double[] High = { 0.22, 0.46, 0.68, 0.86, 0.97 }, HighLight = { 0.40, 0.80 };

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            for (int k = 0; k < 2; k++)
            {
                CragFrame half = w.Leg(k);
                Half(half, k == 0 ? -1 : 1);
                AddDrift(half);
                AddSolid(half, k == 0 ? built.Solid : built.NewSolid(), u => 0.8 * w.Crag.Height, k == 0 ? 0.35 : -0.35);
            }
        }

        // out: the side of the crack it lies on. Its flat face looks the other way
        private static void Half(CragFrame w, int out1)
        {
            int inner = w.Light ? 3 : 5, outer = w.Light ? 5 : 9, n = inner + outer;
            double middle = 0.5 * w.Crag.Length + 1.2, half = 0.5 * w.Crag.Length - 2.2, foot = GroundAt(w, 0, middle);
            double tall = w.Crag.Height * (out1 > 0 == U(w, 0, 0, SaltSplit) < 0.5 ? 0.90 : 1);
            double[] high = w.Light ? HighLight : High;

            Vec3[] last = RingAt(w, out1, inner, outer, middle, half, 0, foot, tall, -1);
            for (int r = 0; r < high.Length; r++)
            {
                Vec3[] ring = RingAt(w, out1, inner, outer, middle, half, high[r], foot, tall, r);
                for (int k = 0; k < n; k++)
                {
                    int next = (k + 1) % n;
                    bool crack = k < inner - 1;
                    Side(w, last[k], ring[k], last[next], ring[next], crack || !w.Light && r == 1 && k % 3 != 0 ? Dark : Rock, crack, out1);
                }
                last = ring;
            }
            Vec3 top = Vec3.Zero;
            for (int k = 0; k < n; k++) top += last[k] * (1f / n);
            top += new Vec3(0f, (float)(0.05 * tall), 0f);
            for (int k = 0; k < n; k++) Turn(w.Parts[Snow], last[k], top, last[(k + 1) % n], out1);
        }

        // One ring at a share of the height: along the crack first, then round the outside. Drawn for the side of the larger x, where
        // that goes round the way Loft wants; the other half is the mirror of it
        private static Vec3[] RingAt(CragFrame w, int out1, int inner, int outer, double middle, double half, double high, double foot, double tall, int row)
        {
            var ring = new Vec3[inner + outer];
            double left = Math.Sqrt(Math.Max(0, 1 - Math.Pow(high, 2.3)));
            for (int k = 0; k < ring.Length; k++)
            {
                double across, u;
                if (k < inner)
                {
                    // Down the hill's end first: the flat face, a touch out of true, leaning back
                    u = middle + half * left * (1 - 2.0 * k / (inner - 1)) * 0.97;
                    across = -w.Crag.HalfWidth + CragArt.Inside + 0.5 * high * high + 0.35 * U(w, 40 + k, row, SaltSplit);
                }
                else
                {
                    double angle = Math.PI * (k - inner + 1) / (outer + 1);
                    u = middle - half * left * Math.Cos(angle);
                    across = -w.Crag.HalfWidth + (2 * w.Crag.HalfWidth - 0.5) * left * Math.Pow(Math.Sin(angle), 0.62) * (0.95 + 0.09 * U(w, k, row + 1, SaltSplit)) + 0.4;
                }
                double y = row < 0 ? GroundAt(w, 0, u) - Sink : foot + tall * high + 0.05 * tall * (U(w, 80 + k, row, SaltSplit) - 0.5) + 0.35 * (1 - high) * (GroundAt(w, 0, u) - foot);
                ring[k] = Inside(w, out1 * across, y, u);
            }
            return ring;
        }

        private static void Side(CragFrame w, Vec3 low, Vec3 high, Vec3 nextLow, Vec3 nextHigh, int of, bool bare, int out1)
        {
            Half1(w, low, high, nextLow, of, bare, out1);
            Half1(w, nextLow, high, nextHigh, of, bare, out1);
        }

        private static void Half1(CragFrame w, Vec3 a, Vec3 b, Vec3 c, int of, bool bare, int out1)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a) * out1;
            Turn(w.Parts[!bare && normal.Y > 0.66f * normal.Length ? Snow : of], a, b, c, out1);
        }

        private static void Turn(ArtPart part, Vec3 a, Vec3 b, Vec3 c, int out1)
        {
            if (out1 > 0) Flat(part, a, b, c);
            else Flat(part, a, c, b);
        }
    }
}
