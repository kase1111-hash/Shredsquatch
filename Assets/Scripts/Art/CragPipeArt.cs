using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The pipes (CragStyle.Pipes): six-sided columns of blue-black basalt, packed like a honeycomb and broken off at all heights, so that they
    /// climb in steps to two or three groups of tall ones: an organ with snow on its pipes. Only the faces that show are drawn.
    /// </summary>
    internal static class CragPipeArt
    {
        public const int SaltCragPipe = 397;

        /// <summary>From the middle of a column to a corner (m), and the snow on its top.</summary>
        private const double Radius = 1.55, Cap = 0.45;

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            Plinth(w, SaltCragPipe, new[] { 0.7, 1.0 }, new[] { 0.95, 0.7 }, true);

            // By column and row of the honeycomb: how high its pipe stands over the crag's own snow
            var tops = new Dictionary<(int, int), double>();
            double radius = w.Light ? 1.3 * Radius : Radius, along = Math.Sqrt(3) * radius;
            int rows = (int)Math.Ceiling(w.Crag.Length / along);
            for (int i = -4; i <= 4; i++)
            {
                for (int j = 0; j <= rows; j++)
                {
                    Middle(i, j, radius, along, out double a, out double u);
                    if (Stands(w, a, u, radius)) tops[(i, j)] = GroundAt(w, a, u) + Tall(w, i, j, a, u);
                }
            }
            foreach (KeyValuePair<(int, int), double> pipe in tops) Pipe(w, tops, pipe.Key.Item1, pipe.Key.Item2, pipe.Value, radius, along);

            AddDrift(w);
            AddSolid(w, built.Solid, u => 0.8 * w.Crag.Height * Rise(w, u), 0);
        }

        private static void Middle(int i, int j, double radius, double along, out double a, out double u)
        {
            a = 1.5 * radius * i;
            u = CragArt.NoseSnow + along * (j + ((i & 1) != 0 ? 0.5 : 0));
        }

        private static Vec3 Corner(CragFrame w, double a, double u, double radius, int k, double y)
        {
            double turn = k * Math.PI / 3;
            return At(w, a + radius * Math.Cos(turn), y, u + radius * Math.Sin(turn));
        }

        // Only where all of it is inside the outline
        private static bool Stands(CragFrame w, double a, double u, double radius)
        {
            for (int k = 0; k < 6; k++)
            {
                double at = u + radius * Math.Sin(k * Math.PI / 3);
                if (at < CragArt.NoseSnow || at > w.Crag.Length - 0.6 || Math.Abs(a + radius * Math.Cos(k * Math.PI / 3)) > Room(w, at)) return false;
            }
            return true;
        }

        // Three groups of tall pipes, the highest in the middle or above it
        private static double Rise(CragFrame w, double u)
        {
            double t = u / w.Crag.Length, peak = 0.46 + 0.14 * U(w, 0, 0, SaltCragPipe), high = 0.16;
            high = Math.Max(high, Math.Min(1, 1.1 - 2.6 * Math.Abs(t - peak)));
            high = Math.Max(high, 0.62 - 2.6 * Math.Abs(t - peak - 0.26));
            return Math.Max(high, 0.55 - 2.6 * Math.Abs(t - peak + 0.27));
        }

        private static double Tall(CragFrame w, int i, int j, double a, double u)
        {
            // Lower to the sides, in steps, and no two neighbours quite alike
            double side = 1 - 0.42 * Math.Pow(Math.Abs(a) / w.Crag.HalfWidth, 1.5), high = w.Crag.Height * Rise(w, u) * side;
            double broken = 0.90 + 0.18 * U(w, 100 + i, j, SaltCragPipe);
            return Math.Max(1.6, Math.Round(high * broken / 0.9) * 0.9);
        }

        private static void Pipe(CragFrame w, Dictionary<(int, int), double> tops, int i, int j, double top, double radius, double along)
        {
            Middle(i, j, radius, along, out double a, out double u);
            ArtPart stone = w.Parts[U(w, 200 + i, j, SaltCragPipe) < 0.40 ? Dark : Rock], snow = w.Parts[Snow];
            double under = top - (w.Light ? 0 : Cap);
            Vec3 middle = At(w, a, top, u);
            for (int k = 0; k < 6; k++)
            {
                Vec3 one = Corner(w, a, u, radius, k, top), two = Corner(w, a, u, radius, k + 1, top);
                Flat(snow, middle, two, one);

                // The neighbour behind this side, by the honeycomb's rows, which lie half a pipe further down in every other column
                int down = (i & 1) != 0 ? 1 : 0;
                (int, int) next = k == 0 ? (i + 1, j + down) : k == 1 ? (i, j + 1) : k == 2 ? (i - 1, j + down)
                    : k == 3 ? (i - 1, j + down - 1) : k == 4 ? (i, j - 1) : (i + 1, j + down - 1);
                double turn = (k + 0.5) * Math.PI / 3, across = a + radius * Math.Cos(turn), on = u + radius * Math.Sin(turn);
                double foot = tops.TryGetValue(next, out double other) ? other - 0.05 : GroundAt(w, across, on) - Sink;
                if (foot >= top) continue;
                Side(snow, one, two, top, Math.Max(foot, under));
                Side(stone, one, two, Math.Max(foot, under), foot);
            }
        }

        private static void Side(ArtPart part, Vec3 one, Vec3 two, double from, double to)
        {
            if (from - to < 0.02) return;
            var a = new Vec3(one.X, (float)from, one.Z);
            var b = new Vec3(two.X, (float)from, two.Z);
            var c = new Vec3(one.X, (float)to, one.Z);
            var d = new Vec3(two.X, (float)to, two.Z);
            Flat(part, a, b, c);
            Flat(part, b, d, c);
        }
    }
}
