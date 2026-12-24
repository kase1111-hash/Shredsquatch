using System;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The tors (CragStyle.Tors): round tan and rose boulders piled into three leaning stacks like buns, the biggest stone of all on
    /// top of the highest one, on a pebble that is far too small for it.
    /// </summary>
    internal static class CragTorArt
    {
        public const int SaltCragTor = 398;

        // Down the crag, across it and how high, of the three stacks; and how round a boulder is from its foot to its top
        private static readonly double[] Down = { 0.60, 0.36, 0.84 }, Over = { 0.0, 0.10, -0.25 }, Tall = { 1, 0.52, 0.50 };
        private static readonly double[] Level = { 0.0, 0.14, 0.50, 0.82, 1.0 }, Wide = { 0.26, 0.82, 1.0, 0.80, 0.40 };

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            Plinth(w, SaltCragTor, new[] { 0.7, 1.1 }, new[] { 0.94, 0.72 }, true);
            int side = U(w, 0, 0, SaltCragTor) < 0.5 ? -1 : 1;
            for (int k = 0; k < Down.Length; k++) Stack(w, k, side);
            AddDrift(w);
            AddSolid(w, built.Solid, u => 4.6, 0);
        }

        private static void Stack(CragFrame w, int key, int side)
        {
            double u = Down[key] * w.Crag.Length, across = side * Over[key] * w.Crag.HalfWidth, high = Tall[key] * w.Crag.Height, y = GroundAt(w, across, u) - 0.6, room = Math.Min(3.9, Room(w, u) - Math.Abs(across) + 0.2);

            // From the bottom: a broad one, a narrower one, and then either the pebble with the great stone, or a bun
            double[] share = key == 0 ? new[] { 0.36, 0.20, 0.08, 0.36 } : new[] { 0.44, 0.31, 0.25 };
            double[] wide = key == 0 ? new[] { 1.0, 0.72, 0.30, 0.98 } : new[] { 0.96, 0.78, 0.52 };
            double total = high + 0.6, lean = 0.7 * (U(w, 20 + key, 0, SaltCragTor) - 0.5);
            for (int n = 0; n < share.Length; n++)
            {
                double tall = total * share[n], shift = n == 0 ? 0 : lean + 0.5 * (U(w, 20 + key, n, SaltCragTor) - 0.5);
                Boulder(w, 10 * key + n, across + shift, y, u + 0.8 * (U(w, 30 + key, n, SaltCragTor) - 0.5), room * wide[n], tall, (n + key) % 2 == 0 ? Rock : Dark);
                y += tall * 0.94;
            }
        }

        private static void Boulder(CragFrame w, int key, double across, double y, double u, double wide, double tall, int of)
        {
            int sides = w.Light ? 6 : 9;
            double turn = 6.28 * U(w, 40, key, SaltCragTor), tip = 0.16 * (U(w, 41, key, SaltCragTor) - 0.5), along = wide * (1.0 + 0.25 * U(w, 42, key, SaltCragTor));
            Vec3[] last = null;
            for (int r = 0; r < Level.Length; r++)
            {
                if (w.Light && (r == 1 || r == 3)) continue;
                Vec3[] ring = Ring(w, 50 + key, SaltCragTor, across, y + Level[r] * tall, u, wide * Wide[r], along * Wide[r], sides, 0.10, turn);
                for (int k = 0; k < ring.Length; k++) ring[k] += new Vec3(0f, (float)(tip * (ring[k].X - (w.Crag.X - w.OriginX) - across)), 0f);
                if (last != null) Loft(w, last, ring, of, w.Light || r < Level.Length - 1);     // with so few rings the snow would come half way down
                last = ring;
            }
            Close(w, last, 0.06 * tall, Snow);
        }
    }
}
