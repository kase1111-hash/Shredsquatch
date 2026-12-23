using System;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The hoodoos (CragStyle.Hoodoos): on a low table of rock, a family of columns in warm bands, waisted like chess
    /// pieces, each under a flat grey cap stone with a hat of snow. One in four has instead one huge boulder balanced on a stem.
    /// </summary>
    internal static class CragHoodooArt
    {
        public const int SaltHoodoo = 390;

        /// <summary>The share that is one balanced boulder.</summary>
        public const double BalancedShare = 0.25;

        // Down the crag, across it (of the room there), how high and how thick, of the largest
        private static readonly double[] Down = { 0.53, 0.33, 0.75, 0.43, 0.64 }, Over = { -0.10, -0.55, 0.30, 0.95, -0.95 };
        private static readonly double[] Tall = { 1, 0.72, 0.62, 0.52, 0.44 }, Thick = { 1, 0.84, 0.84, 0.62, 0.62 };

        // The waist of a column from its foot to under the cap
        private static readonly double[] Waist = { 1.12, 0.86, 1.02, 0.72, 0.84, 0.56 };

        public static bool Balanced(in Crag crag) => TerrainFeatures.U01(crag.Id, 0, 0, SaltHoodoo) < BalancedShare;

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            Plinth(w, SaltHoodoo, new[] { 1.0, 1.15, 1.9 }, new[] { 0.96, 0.78, 0.60 }, false);
            if (Balanced(in w.Crag)) Boulder(w);
            else
            {
                int side = U(w, 0, 1, SaltHoodoo) < 0.5 ? -1 : 1, count = w.Crag.Length > 33 ? 5 : 4;
                for (int k = 0; k < count; k++) Column(w, k, side);
            }
            AddDrift(w);
            AddSolid(w, built.Solid, u => 4.4, 0);
        }

        private static void Column(CragFrame w, int key, int side)
        {
            double u = w.Crag.Length * Down[key], across = side * Over[key] * (Room(w, u) - 1.9), ground = GroundAt(w, across, u) + 1.2;
            double tall = w.Crag.Height * Tall[key] * (0.94 + 0.12 * U(w, 10 + key, 0, SaltHoodoo)) - 1.2, thick = (1.35 + 0.07 * w.Crag.Height) * Thick[key];
            double lean = 0.05 * (U(w, 10 + key, 1, SaltHoodoo) - 0.5), turn = 6.28 * U(w, 10 + key, 2, SaltHoodoo);
            int sides = w.Light ? 5 : 7;

            double neck = tall * 0.80;
            Vec3[] last = null;
            for (int r = 0; r < Waist.Length; r++)
            {
                if (w.Light && (r == 1 || r == 4)) continue;
                double y = neck * r / (Waist.Length - 1), wide = thick * Waist[r];
                Vec3[] ring = Ring(w, 100 + key, SaltHoodoo, across + lean * y, ground + y, u, wide, wide, sides, 0.12, turn);
                if (last != null) Loft(w, last, ring, r % 2 == 1 ? Dark : r == 4 ? Rock : Dark, true);
                last = ring;
            }

            // The cap: out over the neck, thick, flat on top, a little askew; and the hat
            double capWide = thick * 1.30, askew = 0.10 * (U(w, 10 + key, 3, SaltHoodoo) - 0.5), at = across + lean * neck;
            Vec3[] Cap(double y, double share, double rough) => Tilted(Ring(w, 200 + key, SaltHoodoo, at, ground + y, u, capWide * share, capWide * share, sides, rough, turn + 0.4), askew);
            Vec3[] under = Cap(neck + 0.12 * tall * 0.4, 0.94, 0.14), over = Cap(tall - 0.35, 1.0, 0.14);
            Loft(w, last, under, Rock, true);
            Loft(w, under, over, Rock, true);
            Hat(w, over, Cap(tall - 0.12, 1.04, 0.14), Cap(tall + 0.28, 0.72, 0.10));
        }

        private static void Boulder(CragFrame w)
        {
            double u = w.Crag.Length * 0.54, ground = GroundAt(w, 0, u) + 1.4, tall = w.Crag.Height - 1.4, room = Room(w, u);
            int sides = w.Light ? 7 : 11;
            double turn = 6.28 * U(w, 5, 1, SaltHoodoo), stem = 0.27 * tall;

            // The stem: a pinched neck, pale and warm
            Vec3[] last = Ring(w, 300, SaltHoodoo, 0, ground - 0.8, u, 2.3, 2.6, sides, 0.10, turn);
            Vec3[] neck = Ring(w, 301, SaltHoodoo, 0, ground + stem * 0.6, u, 1.05, 1.2, sides, 0.10, turn);
            Loft(w, last, neck, Dark, true);
            last = Ring(w, 302, SaltHoodoo, 0, ground + stem, u, 1.5, 1.7, sides, 0.10, turn);
            Loft(w, neck, last, Dark, true);

            // The boulder: a rough grey block lying down the hill and tipped a little
            double[] at = { 0.05, 0.27, 0.55, 0.79, 0.94 }, wide = { 0.70, 1, 0.97, 0.76, 0.42 };
            double body = tall - stem, askew = 0.30 * (U(w, 5, 2, SaltHoodoo) - 0.5), across = Math.Min(room - 0.1, 4.2), along = across * 1.35, over = 0.5 * (U(w, 5, 3, SaltHoodoo) - 0.5);
            for (int r = 0; r < at.Length; r++)
            {
                if (w.Light && r == 1) continue;
                Vec3[] ring = Tilted(Ring(w, 310 + (w.Light ? 0 : r / 2), SaltHoodoo, over, ground + stem + at[r] * body, u, across * wide[r], along * wide[r], sides, 0.16, turn), askew);
                Loft(w, last, ring, Rock, r < 2);
                last = ring;
            }
            Close(w, last, 0.07 * body, Snow);
        }

        // Snow on a flat top: out over its edge, then in to a soft crown
        private static void Hat(CragFrame w, Vec3[] edge, Vec3[] rim, Vec3[] crown)
        {
            Loft(w, edge, rim, Snow);
            Loft(w, rim, crown, Snow);
            Close(w, crown, 0.15, Snow);
        }

        // A ring tipped sideways: higher on one side by slope metres a metre
        private static Vec3[] Tilted(Vec3[] ring, double slope)
        {
            float middle = 0;
            for (int k = 0; k < ring.Length; k++) middle += ring[k].X / ring.Length;
            for (int k = 0; k < ring.Length; k++) ring[k] += new Vec3(0f, (float)slope * (ring[k].X - middle), 0f);
            return ring;
        }
    }
}
