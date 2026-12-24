using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Two legs that climb out of the snow, draw together and close in one bow of rock over the way through: the arch, the
    /// tunnel and the great Bridge, each with a Form of its own. The legs are ridden along (AddSolid); the bow has a solid of its own,
    /// high above any rider on the snow, that turns a flying one over it or under it.
    /// </summary>
    internal static class CragBowArt
    {
        // Rock less high than this over the snow stands where a rider is (m)
        private const double Reached = 5.5;

        /// <summary>What one is like. The arrays go up a leg, and round the bow from the leg at the larger x.</summary>
        public sealed class Form
        {
            public int Salt;

            /// <summary>Up a leg, of its upright part (-1 under the snow), how thick it is and how long, of the outline's. Where two stand at almost one height, the rock steps in, and snow lies on the step.</summary>
            public double[] LegUp, LegThick, LegLong;

            /// <summary>Degrees round the bow, and how long it is there, as LegLong.</summary>
            public double[] BowTurn, BowLong;

            /// <summary>Where the legs stop being upright (of the height), half the crown's thickness (m) and the bow's by the legs (of their half width), and how square the bow is (1 for round).</summary>
            public double Spring, Crown, Haunch = 0.80, Square = 0.78;

            public int Sides = 12, LightSides = 7;

            /// <summary>All that faces the way through is of the other rock.</summary>
            public bool Lined;

            /// <summary>The solid bow: half its length (of the way down to its middle), and how high the legs' roofs stand (m).</summary>
            public double SolidLong = 0.36, SolidTall = 7;
        }

        // One ring of rock across the way it runs: where its middle is, the way out of the bow there, and its size
        private struct Station
        {
            public double Up;                   // on a leg: its height as a share of the upright part, below 0 under the snow
            public double Turn;                 // on the bow: how far round it, in degrees from the leg at the larger x
            public bool OnLeg;
            public double Thick, Long;          // of the leg's half width, and of the leg's half length
            public int Dice, Of;
        }

        public static void Add(CragFrame w, RockFaceArt.Built built, Form form)
        {
            AddLook(w, form);
            AddSolids(w, built, form);
        }

        /// <summary>The rock and the snow to look at.</summary>
        public static void AddLook(CragFrame w, Form form)
        {
            var line = new List<Station>();
            for (int k = 0; k < form.LegUp.Length; k++) if (!w.Light || k % 2 == 0) line.Add(OnLeg(form, k));
            int legs = line.Count;
            for (int k = 0; k < form.BowTurn.Length; k++)
            {
                if (!w.Light || k % 2 == 1) line.Add(new Station { Turn = form.BowTurn[k], Long = form.BowLong[k], Dice = 20 + k, Of = k % 3 == 1 ? Dark : Rock });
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
                Vec3[] ring = RingAt(w, form, line[r]);
                if (last != null) Wrap(w, form, last, ring, line[r].Turn > 90 && line[r].OnLeg ? line[r - 1].Of : line[r].Of);
                last = ring;
            }

            for (int k = 0; k < 2; k++) AddDrift(w.Leg(k));
        }

        /// <summary>What is ridden against: a solid to each leg, and the bow.</summary>
        public static void AddSolids(CragFrame w, RockFaceArt.Built built, Form form)
        {
            for (int k = 0; k < 2; k++) AddSolid(w.Leg(k), k == 0 ? built.Solid : built.NewSolid(), u => form.SolidTall, 0);
            AddBow(w, form, built.NewSolid());
        }

        private static Station OnLeg(Form form, int k)
        {
            return new Station { OnLeg = true, Up = form.LegUp[k], Thick = form.LegThick[k], Long = form.LegLong[k], Dice = (k + 1) / 2, Of = k % 4 == 3 && !form.Lined ? Dark : Rock };
        }

        // Loft, but with what looks at the way through of the other rock. A ring's corners go round from the outer side by way of downhill, so its middle ones are the inner side
        private static void Wrap(CragFrame w, Form form, Vec3[] lower, Vec3[] upper, int of)
        {
            int n = lower.Length;
            for (int k = 0; k < n; k++)
            {
                int next = (k + 1) % n, kind = form.Lined && k + 0.5 > 0.26 * n && k + 0.5 < 0.74 * n ? Dark : of;
                Lay(w, lower[k], upper[k], lower[next], kind, false);
                Lay(w, lower[next], upper[k], upper[next], kind, false);
            }
        }

        // How high the line of the bow's middle climbs above where the legs stop being upright
        private static double Rise(Form form, in Crag c) => c.Height - form.Crown - form.Spring * c.Height;

        // Down the crag, where the legs' and the bow's middle is
        public static double Middle(in Crag c) => 0.55 * c.Length;

        /// <summary>The height that the bow's is counted from.</summary>
        public static double Foot(CragFrame w) => GroundAt(w, 0, Middle(in w.Crag));

        // The line the bow's rock follows, a stretched half circle: its place and its half thickness
        private static void Bow(Form form, in Crag c, double turn, out double x, out double y, out double thick)
        {
            double sin = Math.Sin(turn), cos = Math.Cos(turn);
            x = c.LegOffset * Math.Sign(cos) * Math.Pow(Math.Abs(cos), form.Square);
            y = form.Spring * c.Height + Rise(form, in c) * Math.Pow(Math.Abs(sin), form.Square);
            thick = Lerp(form.Haunch * c.HalfWidth, form.Crown, sin * sin);
        }

        private static Vec3[] RingAt(CragFrame w, Form form, in Station s)
        {
            Crag c = w.Crag;
            int sides = w.Light ? form.LightSides : form.Sides;
            double turn = s.Turn * Math.PI / 180, side = s.Turn > 90 ? -1 : 1, foot = Foot(w), half = s.Long * (Middle(in c) - CragArt.NoseSnow + 0.3);
            Bow(form, in c, turn, out double x, out double y, out double thick);
            var ring = new Vec3[sides];
            for (int n = 0; n < sides; n++)
            {
                double angle = 2 * Math.PI * n / sides, cos = Math.Cos(angle), sin = Math.Sin(angle);
                double across = Math.Sign(Math.Round(cos, 6)) * Math.Pow(Math.Abs(cos), 0.6), shake = 0.88 + 0.12 * U(w, s.Dice, n, form.Salt);
                double u = Middle(in c) + half * Math.Sign(Math.Round(sin, 6)) * Math.Pow(Math.Abs(sin), 0.85) * (0.94 + 0.06 * U(w, s.Dice, n + 20, form.Salt));
                if (!s.OnLeg)
                {
                    double r = thick * across * shake;
                    double a = x + Math.Cos(turn) * r, high = foot + y + Math.Sin(turn) * r;

                    // The snow is higher up the hill: where a rider beside the leg could reach it, it keeps inside the leg's outline too
                    if (high - GroundAt(w, a, u) < Reached)
                    {
                        double most = Math.Max(0, c.HalfWidthAt(u) - CragArt.Inside);
                        a = side * c.LegOffset + Math.Max(-most, Math.Min(most, a - side * c.LegOffset));
                    }
                    ring[n] = At(w, a, high, u);
                    continue;
                }

                // A leg keeps inside its outline, and follows the snow at its foot
                u = Math.Max(CragArt.NoseSnow, Math.Min(c.Length - 0.6, u));
                double room = Math.Min(c.HalfWidthAt(u), s.Thick * c.HalfWidth) - CragArt.Inside, at = side * (c.LegOffset + room * across * shake), ground = GroundAt(w, at, u);
                double up = s.Up < 0 ? ground - Sink : Lerp(ground, foot, s.Up) + s.Up * form.Spring * c.Height + 0.35 * s.Up * (U(w, s.Dice, n + 40, form.Salt) - 0.5);
                ring[n] = At(w, at, up, u);
            }
            return ring;
        }

        // The bow to fly into: sharp edges up and down the hill, and between them a floor and a ceiling flat enough to be neither of them a wall (WallRules.FaceUp)
        private static void AddBow(CragFrame w, Form form, List<Vec3> solid)
        {
            Crag c = w.Crag;
            const int steps = 6;
            double foot = Foot(w), half = form.SolidLong * Middle(in c);
            var last = new Vec3[4];
            for (int k = 0; k <= steps; k++)
            {
                double turn = (42 + 96.0 * k / steps) * Math.PI / 180;
                Bow(form, in c, turn, out double x, out double y, out double thick);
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

        public static void Quad(List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c, Vec3 d)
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
