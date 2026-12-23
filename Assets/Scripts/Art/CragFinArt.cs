using System;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The fins (CragStyle.Fins): tall thin plates of rock in a row, all turned a little out of the fall line, all
    /// leaning to one side and each drawn up to a point, the middle one the highest, like the plates on a dinosaur's back.
    /// Snow lies along their upper edges
    /// and has filled the gaps between them, up to a rider's shoulders.
    /// </summary>
    internal static class CragFinArt
    {
        public const int SaltFin = 389;

        // How high the edge stands at places along a plate, as a share: a long rise to the point and a short fall behind it
        private static readonly double[] Along = { -1, -0.72, -0.40, -0.05, 0.28, 0.52, 0.80, 1 };
        private static readonly double[] Edge = { 0.10, 0.36, 0.60, 0.84, 1, 0.70, 0.34, 0.08 };
        private static readonly double[] EdgeLight = { 0.10, 0.60, 1, 0.70, 0.08 };
        private static readonly double[] AlongLight = { -1, -0.40, 0.28, 0.52, 1 };

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            Crag c = w.Crag;
            int count = c.Length > 45 ? 5 : 4, lean = U(w, 0, 0, SaltFin) < 0.5 ? -1 : 1, turn = U(w, 0, 1, SaltFin) < 0.5 ? -1 : 1;
            double first = CragArt.NoseSnow + 4, last = c.Length - 5.5, half = 0.5 * (last - first) / (count - 1) + 1.6;
            int tallest = U(w, 0, 2, SaltFin) < 0.5 ? count / 2 : (count - 1) / 2;
            for (int k = 0; k < count; k++)
            {
                double u = first + (last - first) * k / (count - 1);
                double tall = c.Height * (k == tallest ? 1 : Math.Pow(0.76, Math.Abs(k - tallest)) + 0.08 * (U(w, k, 3, SaltFin) - 0.5));
                double yaw = turn * (26 + 6 * U(w, k, 4, SaltFin)) * Math.PI / 180;
                Plate(w, k, u, half * (k == tallest ? 1.12 : 1), tall, yaw, lean * (0.13 + 0.05 * U(w, k, 5, SaltFin)));
            }
            Plinth(w, SaltFin, new[] { 0.9, 2.6 }, new[] { 0.90, 0.55 }, true);
            AddDrift(w);
            AddSolid(w, built.Solid, u => 0.55 * c.Height, lean * 0.2);
        }

        // One plate round (0, u): half long, tall at its point, its line turned by yaw and its top leaning by lean metres a metre
        private static void Plate(CragFrame w, int key, double u, double half, double tall, double yaw, double lean)
        {
            double[] along = w.Light ? AlongLight : Along, edge = w.Light ? EdgeLight : Edge;
            int n = along.Length;
            double sin = Math.Sin(yaw), cos = Math.Cos(yaw), middle = GroundAt(w, 0, u), foot = Math.Min(GroundAt(w, 0, u + half), middle) - Sink;

            // Each flank in bands from the foot to the edge: thick at the foot, in by a step at every bed
            int bands = w.Light ? 2 : 4;
            var side = new Vec3[2, bands + 1, n];
            for (int i = 0; i < n; i++)
            {
                double s = along[i] * half, full = 1 - 0.75 * along[i] * along[i];
                double top = tall * edge[i] * (1 + 0.10 * (U(w, key, 10 + i, SaltFin) - 0.5));
                for (int b = 0; b <= bands; b++)
                {
                    double t = (double)b / bands, h = t * top;
                    double thick = 0.30 + (1.75 - 1.05 * t) * full * (b == bands ? 0.55 : 1 + 0.35 * (U(w, key, 40 + i * 8 + b, SaltFin) - 0.5));
                    for (int e = 0; e < 2; e++)
                    {
                        // Its middle line swings out by the lean as it climbs, so the plate curves over
                        double off = (e == 0 ? -thick : thick) + 0.4 * (U(w, key, 100 + b, SaltFin) - 0.5), out1 = lean * h * (0.6 + 0.5 * t);
                        side[e, b, i] = Inside(w, s * sin + off * cos + out1, (b == 0 ? foot : middle + h), u + s * cos - off * sin);
                    }
                }
            }

            int beds = (int)(U(w, key, 7, SaltFin) * 3);
            for (int b = 0; b < bands; b++)
            {
                int of = !w.Light && (b + beds) % 3 == 1 ? Dark : Rock;
                for (int i = 0; i + 1 < n; i++)
                {
                    Quad(w, side[1, b, i], side[1, b + 1, i], side[1, b, i + 1], side[1, b + 1, i + 1], of);
                    Quad(w, side[0, b, i + 1], side[0, b + 1, i + 1], side[0, b, i], side[0, b + 1, i], of);
                }

                // The two ends
                Quad(w, side[0, b, 0], side[0, b + 1, 0], side[1, b, 0], side[1, b + 1, 0], of);
                Quad(w, side[1, b, n - 1], side[1, b + 1, n - 1], side[0, b, n - 1], side[0, b + 1, n - 1], of);
            }
            for (int i = 0; i + 1 < n; i++) Quad(w, side[1, bands, i], side[0, bands, i], side[1, bands, i + 1], side[0, bands, i + 1], Snow);
        }

        // Four corners seen from outside: lower and upper at the near end, lower and upper further on
        private static void Quad(CragFrame w, Vec3 low, Vec3 high, Vec3 nextLow, Vec3 nextHigh, int of)
        {
            Flat(w.Parts[of], low, high, nextLow);
            Flat(w.Parts[of], nextLow, high, nextHigh);
        }
    }
}
