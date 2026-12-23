using System;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The needles (CragStyle.Needles): three slim spires from one foot, one far taller than the others, each climbing in
    /// steps that turn as they rise, with snow on every step.
    /// </summary>
    internal static class CragNeedleArt
    {
        public const int SaltNeedle = 393;

        private static readonly double[] Down = { 0.52, 0.31, 0.72 }, Tall = { 1, 0.42, 0.60 }, Thick = { 1, 0.80, 0.86 }, Over = { 0, -0.45, 0.45 };

        // From the foot to the point: how high each step's top is, and how thick it is
        private static readonly double[] Steps = { 0.16, 0.36, 0.55, 0.72, 0.87 }, Width = { 1, 0.80, 0.62, 0.45, 0.28 };
        private static readonly double[] StepsLight = { 0.30, 0.62 }, WidthLight = { 1, 0.62 };

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            int side = U(w, 0, 0, SaltNeedle) < 0.5 ? -1 : 1;
            for (int k = 0; k < Tall.Length; k++) Spire(w, k, side);
            Plinth(w, SaltNeedle, new[] { 0.8, 2.2 }, new[] { 0.90, 0.55 }, true);
            AddDrift(w);
            AddSolid(w, built.Solid, u => 9, 0);
        }

        private static void Spire(CragFrame w, int key, int side)
        {
            double u = w.Crag.Length * Down[key] + U(w, key, 1, SaltNeedle) - 0.5, room = Room(w, u), thick = Math.Min(3.3, room) * Thick[key];
            double across = side * Over[key] * (room - thick * 0.6), ground = GroundAt(w, across, u), tall = w.Crag.Height * Tall[key] * (0.94 + 0.12 * U(w, key, 2, SaltNeedle));
            double leanA = 0.10 * (U(w, key, 3, SaltNeedle) - 0.5), leanU = 0.10 * (U(w, key, 4, SaltNeedle) - 0.5), turn = 6.28 * U(w, key, 5, SaltNeedle);
            double[] steps = w.Light ? StepsLight : Steps, width = w.Light ? WidthLight : Width;
            int sides = w.Light ? 5 : 6;

            Vec3[] At1(int ring, double y, double wide) =>
                Ring(w, key * 50 + ring, SaltNeedle, across + leanA * y, ground + y, u + leanU * y, wide, wide * 1.25, sides, 0.16, turn + 0.35 * ring);
            Vec3[] last = At1(0, -Sink - 0.8, thick * 1.1);
            for (int r = 0; r < steps.Length; r++)
            {
                // Up one side, nearly straight, then in over a ledge that slopes to the next
                Vec3[] head = At1(r, tall * steps[r], thick * width[r] * 0.92);
                Loft(w, last, head, !w.Light && r % 2 == 1 ? Dark : Rock);
                double next = r + 1 < steps.Length ? width[r + 1] : width[r] * 0.72;
                last = At1(r + 1, tall * steps[r] + 0.25 * thick * width[r], thick * next);
                Loft(w, head, last, Rock);
            }

            // The point, off its middle
            var point = CragParts.At(w, across + leanA * tall + 0.2 * thick * (U(w, key, 6, SaltNeedle) - 0.5), ground + tall, u + leanU * tall);
            for (int k = 0; k < sides; k++) Flat(w.Parts[Rock], last[k], point, last[(k + 1) % sides]);
        }
    }
}
