using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The arch (CragStyle.Arch): two long legs that climb out of the snow, draw together and close in one bow of rock over the way
    /// through, thinnest at its crown. The legs are ridden along (AddSolid); the bow has a solid of its own,
    /// high above any rider on the snow, that turns a flying one over it or under it.
    /// </summary>
    internal static class CragArchArt
    {
        public const int SaltArch = 391;

        /// <summary>The bow's underside is at least this high over the snow in the middle, and Under within Clear of it to either side (m).</summary>
        public const double UnderMiddle = 10.5, Under = 7.5, Clear = 4;

        // One ring of rock across the way it runs: where its middle is, the way out of the bow there, and its size
        private struct Station
        {
            public double Up;                   // on a leg: its height as a share of the upright part, below 0 under the snow
            public double Turn;                 // on the bow: how far round it, in degrees from the leg at the larger x
            public bool OnLeg;
            public double Thick, Long;          // of the leg's half width, and of the leg's half length
            public int Dice, Of;
        }

        // Up a leg. Where two stand at almost one height, the rock steps in, and snow lies on the step
        private static readonly double[] LegUp = { -1, 0.30, 0.33, 0.66, 0.69, 1.0 }, LegThick = { 1, 1, 0.94, 0.94, 0.86, 0.84 }, LegLong = { 1, 0.95, 0.84, 0.74, 0.62, 0.56 };
        private static readonly double[] BowTurn = { 24, 44, 66, 90, 114, 136, 156 }, BowLong = { 0.50, 0.42, 0.35, 0.33, 0.35, 0.42, 0.50 };

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            var line = new List<Station>();
            for (int k = 0; k < LegUp.Length; k++) if (!w.Light || k % 2 == 0) line.Add(OnLeg(k));
            int legs = line.Count;
            for (int k = 0; k < BowTurn.Length; k++)
            {
                if (!w.Light || k % 2 == 1) line.Add(new Station { Turn = BowTurn[k], Long = BowLong[k], Dice = 20 + k, Of = k % 3 == 1 ? Dark : Rock });
            }
            for (int k = legs - 1; k >= 0; k--)
            {
                Station down = line[k];
                down.Turn = 180;
                down.Dice += 50;
                line.Add(down);
            }

            Vec3[] last = null;
            for (int r = 0; r < line.Count; r++)
            {
                Vec3[] ring = RingAt(w, line[r]);
                if (last != null) Loft(w, last, ring, line[r].Turn > 90 && line[r].OnLeg ? line[r - 1].Of : line[r].Of);
                last = ring;
            }

            for (int k = 0; k < 2; k++)
            {
                CragFrame leg = w.Leg(k);
                AddDrift(leg);
                AddSolid(leg, k == 0 ? built.Solid : built.NewSolid(), u => 7, 0);
            }
            AddBow(w, built.NewSolid());
        }

        private static Station OnLeg(int k) => new Station { OnLeg = true, Up = LegUp[k], Thick = LegThick[k], Long = LegLong[k], Dice = (k + 1) / 2, Of = k == 3 ? Dark : Rock };

        // Where the legs stop being upright, how high the line of the bow's middle climbs above that, and the bow's half thickness at the crown
        private static double Spring(in Crag c) => 0.44 * c.Height;
        private static double Crown(in Crag c) => 1.9 + 0.08 * (c.Height - 15);
        private static double Rise(in Crag c) => c.Height - Crown(in c) - Spring(in c);

        // Down the crag, where the legs' and the bow's middle is
        private static double Middle(in Crag c) => 0.55 * c.Length;

        private static double Foot(CragFrame w) => GroundAt(w, 0, Middle(in w.Crag));

        // The line the bow's rock follows, a stretched half circle: its place and its half thickness
        private static void Bow(in Crag c, double turn, out double x, out double y, out double thick)
        {
            double sin = Math.Sin(turn), cos = Math.Cos(turn);
            x = c.LegOffset * Math.Sign(cos) * Math.Pow(Math.Abs(cos), 0.78);
            y = Spring(in c) + Rise(in c) * Math.Pow(Math.Abs(sin), 0.78);
            thick = Lerp(0.80 * c.HalfWidth, Crown(in c), sin * sin);
        }

        private static Vec3[] RingAt(CragFrame w, in Station s)
        {
            Crag c = w.Crag;
            int sides = w.Light ? 7 : 12;
            double turn = s.Turn * Math.PI / 180, side = s.Turn > 90 ? -1 : 1, foot = Foot(w), half = s.Long * (Middle(in c) - CragArt.NoseSnow + 0.3);
            Bow(in c, turn, out double x, out double y, out double thick);
            var ring = new Vec3[sides];
            for (int n = 0; n < sides; n++)
            {
                double angle = 2 * Math.PI * n / sides, cos = Math.Cos(angle), sin = Math.Sin(angle);
                double across = Math.Sign(Math.Round(cos, 6)) * Math.Pow(Math.Abs(cos), 0.6), shake = 0.88 + 0.12 * U(w, s.Dice, n, SaltArch);
                double u = Middle(in c) + half * Math.Sign(Math.Round(sin, 6)) * Math.Pow(Math.Abs(sin), 0.85) * (0.94 + 0.06 * U(w, s.Dice, n + 20, SaltArch));
                if (!s.OnLeg)
                {
                    double r = thick * across * shake;
                    ring[n] = At(w, x + Math.Cos(turn) * r, foot + y + Math.Sin(turn) * r, u);
                    continue;
                }

                // A leg keeps inside its outline, and follows the snow at its foot
                u = Math.Max(CragArt.NoseSnow, Math.Min(c.Length - 0.6, u));
                double room = Math.Min(c.HalfWidthAt(u), s.Thick * c.HalfWidth) - CragArt.Inside, at = side * (c.LegOffset + room * across * shake), ground = GroundAt(w, at, u);
                double up = s.Up < 0 ? ground - Sink : Lerp(ground, foot, s.Up) + s.Up * Spring(in c) + 0.35 * s.Up * (U(w, s.Dice, n + 40, SaltArch) - 0.5);
                ring[n] = At(w, at, up, u);
            }
            return ring;
        }

        // The bow to fly into: sharp edges up and down the hill, and between them a floor and a ceiling flat enough to be neither of them a wall (WallRules.FaceUp)
        private static void AddBow(CragFrame w, List<Vec3> solid)
        {
            Crag c = w.Crag;
            const int steps = 6;
            double foot = Foot(w), half = 0.36 * Middle(in c);
            var last = new Vec3[4];
            for (int k = 0; k <= steps; k++)
            {
                double turn = (42 + 96.0 * k / steps) * Math.PI / 180;
                Bow(in c, turn, out double x, out double y, out double thick);
                thick *= 0.92;
                var ring = new[]
                {
                    At(w, x + Math.Cos(turn) * thick, foot + y + Math.Sin(turn) * thick, Middle(in c)), At(w, x, foot + y, Middle(in c) + half),
                    At(w, x - Math.Cos(turn) * thick, foot + y - Math.Sin(turn) * thick, Middle(in c)), At(w, x, foot + y, Middle(in c) - half)
                };
                if (k == 0) Quad(solid, ring[0], ring[1], ring[2], ring[3]);
                else for (int n = 0; n < 4; n++) Quad(solid, last[n], ring[n], ring[(n + 1) % 4], last[(n + 1) % 4]);
                if (k == steps) Quad(solid, ring[3], ring[2], ring[1], ring[0]);
                last = ring;
            }
        }

        private static void Quad(List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c, Vec3 d)
        {
            solid.Add(a);
            solid.Add(b);
            solid.Add(c);
            solid.Add(a);
            solid.Add(c);
            solid.Add(d);
        }
    }
}
