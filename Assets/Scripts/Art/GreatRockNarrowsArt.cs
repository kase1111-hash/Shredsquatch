using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The Narrows (GreatRockKind.Narrows): two walls of rose and violet stripes with fourteen metres of snow between them. High up they lean and bulge towards
    /// each other, as rock does that water has cut; one or two boulders have fallen in and stuck fast up there, and crystals glow
    /// in the foot of the walls to show the way at night.
    /// </summary>
    internal static class GreatRockNarrowsArt
    {
        public const int SaltGreatRockNarrows = 548;

        /// <summary>A stuck boulder's underside is at least this high over the snow (m).</summary>
        public const double Clear = 12.5;

        // The stripes, metres under the line the walls' tops follow
        private static readonly double[] Beds = { 0, 2.6, 4.0, 7.2, 9.0, 13, 15, 19.5, 21.5, 26, 40 }, BedsLight = { 0, 4, 9, 15, 21.5, 40 };

        private struct Stone
        {
            public double U, Y, Wide, Tall, Long;
        }

        // The stuck boulders: one, or two in a longer canyon
        private static List<Stone> Stones(CragFrame w)
        {
            var stones = new List<Stone>();
            Crag c = w.Crag;
            int count = U(w, 1, 0, SaltGreatRockNarrows) < 0.6 ? 2 : 1;
            for (int k = 0; k < count; k++)
            {
                double u = c.Length * (count == 1 ? 0.52 : k == 0 ? 0.38 : 0.66) + 6 * (U(w, 2, k, SaltGreatRockNarrows) - 0.5), tall = 5.6 + 1.6 * U(w, 3, k, SaltGreatRockNarrows);
                double ground = Math.Max(GroundAt(w, 0, u - 5), GroundAt(w, 0, u)), clear = Clear + 0.5 + 2.5 * U(w, 4, k, SaltGreatRockNarrows);
                stones.Add(new Stone { U = u, Y = ground + clear + 0.5 * tall, Wide = c.GapHalf + 1.7, Tall = tall, Long = 4.6 + 1.2 * U(w, 5, k, SaltGreatRockNarrows) });
            }
            return stones;
        }

        public static void AddSolids(CragFrame w, RockFaceArt.Built built)
        {
            for (int k = 0; k < 2; k++)
            {
                CragFrame leg = w.Leg(k);
                AddSolid(leg, k == 0 ? built.Solid : built.NewSolid(), u => 0.75 * leg.Crag.Height, 0);
            }

            // A boulder's own is a bar from wall to wall with its edges up and down the hill, so that its faces are a floor and a ceiling and never a wall
            foreach (Stone s in Stones(w))
            {
                List<Vec3> solid = built.NewSolid();
                double high = 0.5 * s.Tall, wide = s.Wide + 1.5;
                Vec3[] Ring(double x) => new[] { At(w, x, s.Y + high, s.U), At(w, x, s.Y, s.U + s.Long), At(w, x, s.Y - high, s.U), At(w, x, s.Y, s.U - s.Long) };
                Vec3[] right = Ring(wide), left = Ring(-wide);
                CragBowArt.Quad(solid, right[0], right[1], right[2], right[3]);
                for (int n = 0; n < 4; n++) CragBowArt.Quad(solid, right[n], left[n], left[(n + 1) % 4], right[(n + 1) % 4]);
                CragBowArt.Quad(solid, left[3], left[2], left[1], left[0]);
            }
        }

        public static void AddLook(CragFrame w)
        {
            for (int k = 0; k < 2; k++)
            {
                CragFrame leg = w.Leg(k);
                AddWall(leg, k == 0 ? 1 : -1);
                AddDrift(leg);
                if (!w.Light) AddCrystals(leg, k == 0 ? 1 : -1);
            }
            foreach (Stone s in Stones(w)) AddStone(w, s);
        }

        // How high the wall's top stands over the snow u metres down: up in steps from the point, along with a wave, and down again
        private static double Tall(CragFrame w, double u)
        {
            Crag c = w.Crag;
            double t = u / c.Length, wave = 0.86 + 0.10 * Math.Sin(u * 0.13 + 6.28 * U(w, 6, 0, SaltGreatRockNarrows)) + 0.04 * Math.Sin(u * 0.37 + 6.28 * U(w, 6, 1, SaltGreatRockNarrows));
            double up = Math.Min(1, Math.Max(0, (u - 3.5) / 24)), down = Math.Min(1, (c.Length - u) / 14);
            up = 0.75 * up + 0.25 * Math.Floor(4 * up) / 4;
            return c.Height * wave * up * Math.Min(1, 0.12 + 0.88 * down) * (1 - 0.18 * Math.Max(0, t - 0.6));
        }

        // One wall: a curtain down either side and a roof between them. inner: the side the canyon is on
        private static void AddWall(CragFrame w, int inner)
        {
            Crag c = w.Crag;
            double step = w.Light ? 13 : 6.6, from = CragArt.NoseSnow - 0.6, to = c.Length - 0.7;
            int rows = (int)Math.Ceiling((to - from) / step);
            double[] beds = w.Light ? BedsLight : Beds;
            var right = new List<CragDeckArt.Station>();
            var left = new List<CragDeckArt.Station>();
            Vec3 lastRight = default, lastLeft = default, lastMiddle = default;
            for (int r = 0; r <= rows; r++)
            {
                double u = from + (to - from) * (r + (r > 0 && r < rows ? 0.4 * (U(w, 7, r, SaltGreatRockNarrows) - 0.5) : 0)) / rows, tall = Math.Max(0.3, Tall(w, u));
                CragDeckArt.Station one = Stand(w, 1, inner, u, tall, r), two = Stand(w, -1, inner, u, tall, 300 + r);
                right.Add(one);
                left.Add(two);

                double half = c.HalfWidthAt(u);
                Vec3 a = At(w, half - InsetAt(w, 0, in one, beds), one.Top, u), b = At(w, -half + InsetAt(w, 0, in two, beds), two.Top, u);
                Vec3 m = At(w, 0, Math.Max(one.Top, two.Top) + Math.Min(1.6, 0.2 * half) + 0.2, u);
                if (r > 0)
                {
                    // Snow only where it can lie: the way up from the point and down to the foot is too steep
                    bool bare = u < 28 || u > c.Length - 15;
                    Lay(w, lastRight, lastMiddle, a, Rock, bare);
                    Lay(w, a, lastMiddle, m, Rock, bare);
                    Lay(w, lastMiddle, lastLeft, m, Rock, bare);
                    Lay(w, m, lastLeft, b, Rock, bare);
                }
                lastRight = a;
                lastLeft = b;
                lastMiddle = m;
            }
            left.Reverse();
            CragDeckArt.Curtain(w, right, beds, l => l % 2 == 1 ? Dark : Rock, (s, l) => InsetAt(w, l, in s, beds));
            CragDeckArt.Curtain(w, left, beds, l => l % 2 == 1 ? Dark : Rock, (s, l) => InsetAt(w, l, in s, beds));
        }

        private static CragDeckArt.Station Stand(CragFrame w, int side, int inner, double u, double tall, int key)
        {
            double a = side * w.Crag.HalfWidthAt(u), ground = GroundAt(w, a, u);
            return new CragDeckArt.Station { A = a, U = u, OutA = side, Top = ground + tall, Foot = ground - Sink, Base = Stripes(w, u), Key = key, Bulge = side == inner ? 1 : 0 };
        }

        // The stripes run on through both walls at one slant, a little less steep than the hill
        private static double Stripes(CragFrame w, double u)
        {
            double top = GroundAt(w, 0, 0.5 * w.Crag.Length) + w.Crag.Height;
            return top - 0.17 * (u - 0.5 * w.Crag.Length) + 0.7 * Math.Sin(u * 0.09);
        }

        private static double InsetAt(CragFrame w, int layer, in CragDeckArt.Station s, double[] beds)
        {
            double over = s.Base - 0.5 * (beds[layer] + beds[layer + 1]) - (s.Foot + Sink);
            return Math.Min(Math.Abs(s.A), Inset(w, layer, s.Key, s.Bulge, Math.Min(over, s.Top - s.Foot - Sink)));      // no further than the middle, by the point and the foot
        }

        // How far in from the outline the rock is, over metres above the snow: at a rider's height always inside; high in the canyon it leans out over the way by up to 2 m
        private static double Inset(CragFrame w, int layer, int key, double bulge, double over)
        {
            double rough = (layer % 2 == 1 ? 1.0 : 0.4) + 0.9 * U(w, 20 + layer, key, SaltGreatRockNarrows), high = Math.Max(0, Math.Min(1, (over - 9) / 8));
            return rough + high * (bulge > 0 ? -2.6 : 0.8);
        }

        private static void AddStone(CragFrame w, in Stone s)
        {
            double[] level = { -0.5, -0.36, 0, 0.32, 0.5 }, wide = { 0.45, 0.80, 1, 0.80, 0.42 };
            int sides = w.Light ? 7 : 11;
            Vec3[] last = null;
            for (int r = 0; r < level.Length; r++)
            {
                if (w.Light && (r == 1 || r == 3)) continue;
                var ring = new Vec3[sides];
                for (int k = 0; k < sides; k++)
                {
                    double turn = 2 * Math.PI * k / sides, rough = 0.90 + 0.14 * U(w, 40 + (int)s.U, 20 * r + k, SaltGreatRockNarrows);
                    ring[k] = At(w, s.Wide * wide[r] * rough * Math.Cos(turn), s.Y + level[r] * s.Tall, s.U + s.Long * wide[r] * rough * Math.Sin(turn));
                }
                if (last != null) Loft(w, last, ring, Dark);
                else for (int k = 1; k + 1 < sides; k++) Flat(w.Parts[Dark], ring[0], ring[k], ring[k + 1]);
                last = ring;
            }
            Close(w, last, 0.25, Snow);
        }

        // Clusters of three or four at the foot of the inner side, no further out than the solid
        private static void AddCrystals(CragFrame w, int inner)
        {
            Crag c = w.Crag;
            for (int n = 0; n < 5; n++)
            {
                double u = c.Length * (0.20 + 0.15 * n) + 5 * (U(w, 60, n, SaltGreatRockNarrows) - 0.5), half = c.HalfWidthAt(u);
                int count = 3 + (int)(1.99 * U(w, 61, n, SaltGreatRockNarrows));
                for (int k = 0; k < count; k++)
                {
                    double at = u + 0.85 * (k - 0.5 * (count - 1)), a = inner * (half - 1.05), ground = GroundAt(w, a, at), tall = 1.6 + 2.0 * U(w, 62 + n, k, SaltGreatRockNarrows) + (k == count / 2 ? 1.2 : 0);
                    double thick = 0.32 + 0.12 * U(w, 70 + n, k, SaltGreatRockNarrows), leanU = 0.30 * (k - 0.5 * (count - 1));
                    const int sides = 4;
                    var foot = new Vec3[sides];
                    var neck = new Vec3[sides];
                    for (int q = 0; q < sides; q++)
                    {
                        double turn = 2 * Math.PI * q / sides, x = thick * Math.Cos(turn), z = thick * Math.Sin(turn);
                        foot[q] = At(w, a + x, ground - 0.3, at + z);
                        neck[q] = At(w, a + x + inner * 0.12, ground + 0.78 * tall, at + z + leanU * tall);
                    }
                    Loft(w, foot, neck, GreatRockArt.Extra, true);
                    Vec3 tip = At(w, a + inner * 0.2, ground + tall, at + leanU * tall * 1.15);
                    for (int q = 0; q < sides; q++) Flat(w.Parts[GreatRockArt.Extra], neck[q], tip, neck[(q + 1) % sides]);
                }
            }
        }
    }
}
