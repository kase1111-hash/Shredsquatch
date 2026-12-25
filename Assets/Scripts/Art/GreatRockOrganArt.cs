using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;
using static Shredsquatch.Art.GreatRockParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The Organ (GreatRockKind.Organ): six-sided pipes of blue-black basalt, packed like a honeycomb, that climb rank behind rank from the snow to two great towers with a lower one
    /// between them. Under that one the way leads through: a hall between walls of pipes, and over it more pipes that hang from the roof like an organ's own. The tall ones have
    /// mouths, as an organ's have, and a glow comes out of them.
    /// </summary>
    internal static class GreatRockOrganArt
    {
        public const int SaltGreatRockOrgan = 552;

        /// <summary>The hanging pipes end at least this high over the snow (m).</summary>
        public const double Clear = 15;

        /// <summary>From the middle of a pipe to a corner, on light settings too, and the snow on its top (m).</summary>
        private const double Radius = 3.05, RadiusLight = 4.4, Cap = 0.8;

        // The hall's roof: from here to there, as shares of the length
        private const double RoofFrom = 0.38, RoofTo = 0.80;

        // A pipe: what it is over, and from where to where it is stone
        private struct Pipe
        {
            public double A, U, Top, Under;
            public bool Hangs;
        }

        public static void AddSolids(CragFrame w, RockFaceArt.Built built)
        {
            for (int k = 0; k < 2; k++) AddSolid(w.Leg(k), k == 0 ? built.Solid : built.NewSolid(), u => 0.5 * w.Crag.Height, 0);

            // The hanging pipes, for one who flies: a slab with a pointed front and back, whose faces are a floor and a ceiling and never a wall
            Crag c = w.Crag;
            List<Vec3> solid = built.NewSolid();
            double from = RoofFrom * c.Length - 3, to = RoofTo * c.Length + 3, wide = c.LegOffset;
            const int parts = 5;
            Vec3[] last = null;
            for (int n = 0; n <= parts; n++)
            {
                double u = Lerp(from, to, n / (double)parts), thick = n == 0 || n == parts ? 0 : 6, low = GroundAt(w, 0, u) + Clear + 1.5 + (thick > 0 ? 0 : 3);
                var ring = new[] { At(w, wide, low + thick, u), At(w, wide, low, u), At(w, -wide, low, u), At(w, -wide, low + thick, u) };
                if (last != null) for (int k = 0; k < 4; k++) Quad(solid, last[k], ring[k], ring[(k + 1) % 4], last[(k + 1) % 4]);
                last = ring;
            }
        }

        private static void Quad(List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c, Vec3 d)
        {
            CragDeckArt.Tri(solid, a, b, c);
            CragDeckArt.Tri(solid, a, c, d);
        }

        public static void AddLook(CragFrame w)
        {
            double radius = w.Light ? RadiusLight : Radius, along = Math.Sqrt(3) * radius;
            int columns = (int)Math.Ceiling(w.Crag.Reach / (1.5 * radius)), rows = (int)Math.Ceiling(w.Crag.Length / along);
            var pipes = new Dictionary<(int, int), Pipe>();
            for (int i = -columns; i <= columns; i++)
            {
                for (int j = 0; j <= rows; j++)
                {
                    double a = 1.5 * radius * i, u = CragArt.NoseSnow + along * (j + ((i & 1) != 0 ? 0.5 : 0)), ground = GroundAt(w, a, u);
                    var pipe = new Pipe { A = a, U = u, Under = double.MinValue };
                    if (Stands(w, a, u, radius)) pipe.Top = ground + Tall(w, i, j, a, u, radius);
                    else
                    {
                        // Over the hall, and in the gaps that the walls leave beside it
                        if (Math.Abs(a) > w.Crag.LegOffset || u < RoofFrom * w.Crag.Length || u > RoofTo * w.Crag.Length) continue;
                        pipe.Hangs = true;
                        pipe.Under = ground + Vault(w, i, j, a, u);
                        pipe.Top = Math.Max(pipe.Under + 5, ground + Tall(w, i, j, a, u, radius));
                    }
                    pipes[(i, j)] = pipe;
                }
            }
            foreach (KeyValuePair<(int, int), Pipe> pipe in pipes) Add(w, pipes, pipe.Key.Item1, pipe.Key.Item2, pipe.Value, radius);
            AddDrift(w.Leg(0));
            AddDrift(w.Leg(1));
        }

        // Only where all of it is inside one leg's outline
        private static bool Stands(CragFrame w, double a, double u, double radius)
        {
            for (int k = 0; k < 6; k++)
            {
                double at = u + radius * Math.Sin(k * Math.PI / 3), across = Math.Abs(a + radius * Math.Cos(k * Math.PI / 3)) - w.Crag.LegOffset;
                if (at < CragArt.NoseSnow || at > w.Crag.Length - 0.6 || Math.Abs(across) > Room(w, at)) return false;
            }
            return true;
        }

        // How high a pipe stands, both sides alike but for a little: in the front the low ranks, behind them the case with its two towers and the lower one between
        private static double Tall(CragFrame w, int i, int j, double a, double u, double radius)
        {
            Crag c = w.Crag;
            double t = Math.Max(0, u - (j % 2) * Math.Sqrt(3) * radius) / c.Length, far = Math.Abs(a), tower = 1 - Math.Abs(far - (c.LegOffset + 0.5)) / 9.5, middle = 1 - far / 8.5;
            double front = Math.Max(0.46 + 0.54 * Math.Max(0, tower), 0.50 + 0.22 * Math.Max(0, middle));
            double rise = t < 0.44 ? 0.07 + 0.93 * Math.Pow(t / 0.44, 1.7) : t < 0.62 ? 1 : 1 - 0.80 * Math.Pow((t - 0.62) / 0.38, 0.8);
            double broken = 0.95 + 0.08 * U(w, 100 + Math.Abs(i), j, SaltGreatRockOrgan) + 0.03 * U(w, 150 + i, j, SaltGreatRockOrgan);

            // The ranks stand in steps, two rows of pipes to each
            return Math.Max(2.2, c.Height * front * rise * broken);
        }

        // Where a hanging pipe ends over the snow: a vault, high in the middle and low by the walls
        private static double Vault(CragFrame w, int i, int j, double a, double u)
        {
            double across = Math.Min(1, Math.Abs(a) / (w.Crag.GapHalf + 1)), t = (u / w.Crag.Length - RoofFrom) / (RoofTo - RoofFrom);
            return Clear + 9 * (1 - across * across) + 2.5 * Math.Sin(Math.PI * Math.Max(0, Math.Min(1, t))) + 2.6 * U(w, 300 + Math.Abs(i), j, SaltGreatRockOrgan);
        }

        private static Vec3 PipeCorner(CragFrame w, in Pipe p, double radius, int k, double y)
        {
            return At(w, p.A + radius * Math.Cos(k * Math.PI / 3), y, p.U + radius * Math.Sin(k * Math.PI / 3));
        }

        private static void Add(CragFrame w, Dictionary<(int, int), Pipe> pipes, int i, int j, in Pipe p, double radius)
        {
            int kind = U(w, 200 + Math.Abs(i), j, SaltGreatRockOrgan) < 0.42 ? Dark : Rock, lip = kind == Dark ? Rock : Dark;
            ArtPart stone = w.Parts[kind], snow = w.Parts[Snow];
            for (int k = 0; k < 6; k++)
            {
                Vec3 one = PipeCorner(w, in p, radius, k, p.Top), two = PipeCorner(w, in p, radius, k + 1, p.Top);
                if (k > 0 && k < 5) Flat(snow, PipeCorner(w, in p, radius, 0, p.Top), two, one);
                if (p.Hangs) Flat(stone, At(w, p.A, p.Under - 0.7, p.U), PipeCorner(w, in p, radius, k, p.Under), PipeCorner(w, in p, radius, k + 1, p.Under));

                // The neighbour behind this side, by the honeycomb's rows, which lie half a pipe further down in every other column
                int down = (i & 1) != 0 ? 1 : 0;
                (int, int) next = k == 0 ? (i + 1, j + down) : k == 1 ? (i, j + 1) : k == 2 ? (i - 1, j + down)
                    : k == 3 ? (i - 1, j + down - 1) : k == 4 ? (i, j - 1) : (i + 1, j + down - 1);
                double turn = (k + 0.5) * Math.PI / 3, foot = p.Hangs ? p.Under : GroundAt(w, p.A + radius * Math.Cos(turn), p.U + radius * Math.Sin(turn)) - Sink;

                // What of this side shows: over the neighbour, and under one that hangs
                double shown = foot;
                bool there = pipes.TryGetValue(next, out Pipe other);
                if (there)
                {
                    shown = Math.Max(foot, Math.Min(p.Top, other.Top - 0.05));
                    if (other.Under > foot) Side(stone, one, two, Math.Min(other.Under + 0.3, p.Top), foot);
                }
                double under = w.Light || k == 1 || p.Top - shown < 1.5 * Cap ? p.Top : p.Top - Cap;
                Side(snow, one, two, p.Top, under);
                Side(stone, one, two, under, shown);
                if (w.Light) continue;

                // Mouths up the hill, over the pipe before it; and along the hall in the sides that a rider coming down it sees
                double floor = Math.Max(shown, p.Hangs ? double.MinValue : GroundAt(w, p.A, p.U) + 6);
                if (k == 4) AddMouth(w, one, two, floor + 1.4, 0.62 * (under - floor), lip);
                else if (!p.Hangs && j % 3 == 1 && k == (p.A > 0 ? 3 : 5) && Math.Abs(p.A) < w.Crag.LegOffset && (!there || other.Hangs) && under > floor + 8) AddMouth(w, one, two, floor, 5.5, lip);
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

        // The mouth of a pipe, in the side between the corners one and two, as an organ's is: a low slot that glows, under a pointed lip pressed into the other stone. foot: the height it begins at
        private static void AddMouth(CragFrame w, Vec3 one, Vec3 two, double foot, double most, int lip)
        {
            double tall = Math.Min(6.5, most);
            if (tall < 2.6) return;

            Vec3 along = two - one, way = Vec3.Cross(along, Vec3.Up).Normalized(), middle = (one + two) * 0.5f, side = along * 0.36f;
            if (way.Z > 0f) way = way * -1f;
            Vec3 At1(double a, double y, double out1) => new Vec3(middle.X, (float)(foot + y), middle.Z) + side * (float)a + way * (float)out1;
            void Both(int of, Vec3 a, Vec3 b, Vec3 c, Vec3 d)
            {
                Toward(w.Parts[of], a, b, c, way);
                Toward(w.Parts[of], b, d, c, way);
            }
            const double slot = 1.25;
            Both(GreatRockArt.Extra, At1(-1, 0, 0.07), At1(1, 0, 0.07), At1(-1, slot, 0.07), At1(1, slot, 0.07));
            Both(lip, At1(-1, slot, 0.45), At1(1, slot, 0.45), At1(-0.80, 0.62 * tall, 0.07), At1(0.80, 0.62 * tall, 0.07));
            Toward(w.Parts[lip], At1(-0.80, 0.62 * tall, 0.07), At1(0.80, 0.62 * tall, 0.07), At1(0, tall, 0.07), way);
        }
    }
}
