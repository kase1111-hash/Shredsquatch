using System;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The seracs (CragStyle.Serac): square towers of blue ice that lean all ways like bad teeth, deep blue at the foot and in the bands
    /// between one winter and the next, each with a thick hat of snow. They glow a little, as the crevasses do, so they are seen at night.
    /// </summary>
    internal static class CragSeracArt
    {
        public const int SaltCragSerac = 399;

        // Down the crag, across it (of the room there), how high and how thick, of the largest
        private static readonly double[] Down = { 0.50, 0.30, 0.70, 0.40, 0.60, 0.84 }, Over = { -0.15, 0.35, 0.40, -0.85, 0.95, -0.30 };
        private static readonly double[] Tall = { 1, 0.62, 0.78, 0.48, 0.44, 0.40 }, Thick = { 1, 0.74, 0.86, 0.62, 0.58, 0.62 };
        private static readonly double[] Up = { 0, 0.30, 0.36, 0.66, 0.71, 1 }, Wide = { 1.12, 1.0, 0.93, 0.95, 0.88, 0.96 };

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            Plinth(w, SaltCragSerac, new[] { 1.0, 1.4 }, new[] { 0.95, 0.66 }, true);
            int side = U(w, 0, 0, SaltCragSerac) < 0.5 ? -1 : 1, count = w.Crag.Length > 40 ? 6 : 5;
            for (int k = 0; k < count; k++) Tower(w, k, side);
            AddDrift(w);
            AddSolid(w, built.Solid, u => 5, 0);
        }

        private static void Tower(CragFrame w, int key, int side)
        {
            double u = Down[key] * w.Crag.Length, thick = Math.Min(3.4, 0.52 * w.Crag.HalfWidth + 0.4) * Thick[key], across = side * Over[key] * Math.Max(0, Room(w, u) - thick);
            double ground = GroundAt(w, across, u), tall = Tall[key] * w.Crag.Height * (0.94 + 0.12 * U(w, 10 + key, 0, SaltCragSerac)) - 0.7;

            // Leaning, but never so far that its top is over a rider beside the crag
            double lean = 0.46 * (U(w, 10 + key, 1, SaltCragSerac) - 0.5), leanDown = 0.40 * (U(w, 10 + key, 2, SaltCragSerac) - 0.5), turn = 0.785 + 0.7 * (U(w, 10 + key, 3, SaltCragSerac) - 0.5);
            Vec3[] Level(double y, double wide, int dice) => Ring(w, 100 + 10 * key + dice, SaltCragSerac, across + lean * y, ground + y, u + leanDown * y, thick * wide, 1.25 * thick * wide, 4 + (key % 2), 0.10, turn);

            Vec3[] last = null;
            for (int r = 0; r < Up.Length; r++)
            {
                if (w.Light && (r == 2 || r == 4)) continue;
                Vec3[] ring = Level(r == 0 ? -Sink : Up[r] * tall, Wide[r], r / 2);
                if (last != null) Loft(w, last, ring, r == 1 || r == 2 || r == 4 ? Dark : Rock, true);
                last = ring;
            }

            // The hat hangs over the edge
            Vec3[] rim = Level(tall - 0.1, 1.10, 2), crown = Level(tall + 0.5, 0.92, 2);
            Loft(w, last, rim, Snow, true);
            Loft(w, rim, crown, Snow);
            Close(w, crown, 0.25, Snow);
        }
    }
}
