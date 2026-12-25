using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What the Spire, the Eye, the Organ and the Toadstool share besides the crags' parts (CragParts): corners kept inside the outline where a rider could reach
    /// them, balls, discs that lie on a ball, and snowmen.
    /// </summary>
    internal static class GreatRockParts
    {
        /// <summary>Rock lower than this over the snow stands where a rider is, and keeps inside the solid (m).</summary>
        public const double Reached = 5.5;

        /// <summary>
        /// The corner at (a, u) and height y, a counted from the rock's middle line; w is the rock, or the leg it belongs to. Low down it is drawn in to where the
        /// outline is, higher up it stands wherever it is put.
        /// </summary>
        public static Vec3 Corner(CragFrame w, double a, double y, double u) => y - GroundAt(w, a, u) < Reached ? Inside(w, a, y, u) : At(w, a, y, u);

        /// <summary>The face a, b, c turned to look the way that way points, whichever way round it is given.</summary>
        public static void Toward(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 way)
        {
            bool right = Vec3.Dot(Vec3.Cross(b - a, c - a), way) > 0f;
            Flat(part, a, right ? b : c, right ? c : b);
        }

        /// <summary>A ball round (x, y, u): sides corners round, rows of them from pole to pole.</summary>
        public static void Globe(CragFrame w, double x, double y, double u, double radius, int of, int sides, int rows)
        {
            Vec3 foot = At(w, x, y - radius, u), top = At(w, x, y + radius, u);
            Vec3[] last = null;
            for (int r = 1; r < rows; r++)
            {
                double turn = Math.PI * r / rows - 0.5 * Math.PI, wide = radius * Math.Cos(turn);
                var ring = new Vec3[sides];
                for (int k = 0; k < sides; k++)
                {
                    double round = 2 * Math.PI * k / sides;
                    ring[k] = At(w, x + wide * Math.Cos(round), y + radius * Math.Sin(turn), u + wide * Math.Sin(round));
                }
                for (int k = 0; last == null && k < sides; k++) Flat(w.Parts[of], foot, ring[k], ring[(k + 1) % sides]);
                if (last != null) Loft(w, last, ring, of, true);
                last = ring;
            }
            for (int k = 0; k < sides; k++) Flat(w.Parts[of], last[k], top, last[(k + 1) % sides]);
        }

        /// <summary>
        /// A round patch on a ball of radius round middle, over the place that way points to, from from to to radians off that place: a disc where from is 0, else a band round
        /// it. lift: how far it stands out of the ball (m).
        /// </summary>
        public static void Patch(CragFrame w, Vec3 middle, double radius, Vec3 way, double from, double to, double lift, int of, int sides)
        {
            way = way.Normalized();
            Vec3 side = Vec3.Cross(Math.Abs(way.Y) > 0.9f ? new Vec3(1f, 0f, 0f) : Vec3.Up, way).Normalized(), up = Vec3.Cross(way, side);
            for (int k = 0; k < sides; k++)
            {
                Toward(w.Parts[of], On(from, k), On(to, k), On(to, k + 1), way);
                if (from > 0) Toward(w.Parts[of], On(from, k), On(to, k + 1), On(from, k + 1), way);
            }

            Vec3 On(double open, int k)
            {
                double turn = 2 * Math.PI * k / sides, high = (radius + lift) * Math.Cos(open), wide = (radius + lift) * Math.Sin(open);
                return middle + way * (float)high + side * (float)(wide * Math.Cos(turn)) + up * (float)(wide * Math.Sin(turn));
            }
        }

        /// <summary>
        /// A snowman with a hat, size metres from the middle of his body to its skin, who stands at (x, y, u) and looks up the hill, a little to the side by look.
        /// </summary>
        public static void Snowman(CragFrame w, double x, double y, double u, double size, double look, int hat, int nose)
        {
            GreatRockArt.Ball(w, x, y + 0.85 * size, u, size, Snow);
            GreatRockArt.Ball(w, x, y + 2.15 * size, u, 0.74 * size, Snow);
            double head = y + 3.2 * size, brim = head + 0.40 * size;
            GreatRockArt.Ball(w, x, head, u, 0.56 * size, Snow);

            // A tall hat: its brim and its crown
            Vec3[] Round(double high, double wide)
            {
                var ring = new Vec3[6];
                for (int k = 0; k < 6; k++) ring[k] = At(w, x + wide * size * Math.Cos(k * Math.PI / 3), high, u + wide * size * Math.Sin(k * Math.PI / 3));
                return ring;
            }
            Vec3[] low = Round(brim, 0.72), crown = Round(brim + 0.62 * size, 0.42);
            Loft(w, low, Round(brim + 0.10 * size, 0.40), hat, true);
            Loft(w, Round(brim, 0.44), crown, hat, true);
            for (int k = 1; k < 5; k++)
            {
                Flat(w.Parts[hat], crown[0], crown[k + 1], crown[k]);
                Flat(w.Parts[hat], low[0], low[k], low[k + 1]);
            }

            // The carrot
            double lx = Math.Sin(look), lz = -Math.Cos(look);
            Vec3 tip = At(w, x + 1.5 * size * lx, head - 0.05 * size, u + 1.5 * size * lz);
            var root = new[]
            {
                At(w, x + size * (0.45 * lx + 0.15 * lz), head, u + size * (0.45 * lz - 0.15 * lx)), At(w, x + 0.45 * size * lx, head - 0.17 * size, u + 0.45 * size * lz),
                At(w, x + size * (0.45 * lx - 0.15 * lz), head, u + size * (0.45 * lz + 0.15 * lx)), At(w, x + 0.45 * size * lx, head + 0.17 * size, u + 0.45 * size * lz)
            };
            Vec3 heart = At(w, x + 0.5 * size * lx, head, u + 0.5 * size * lz);
            for (int k = 0; k < 4; k++)
            {
                Vec3 a = root[k], b = root[(k + 1) % 4];
                Toward(w.Parts[nose], a, b, tip, (a + b) * 0.5f - heart);
            }
        }
    }
}
