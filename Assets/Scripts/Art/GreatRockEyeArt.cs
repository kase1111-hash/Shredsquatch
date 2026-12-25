using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;
using static Shredsquatch.Art.GreatRockParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The Eye (GreatRockKind.Eye): two towers of green rock that lean together over a gate as high as a church, and part again above it round an opening like an almond. In the
    /// opening a great white stone has stuck fast, with a blue disc in it that glows, and it watches whoever comes down the hill. Over it hang a heavy lid,
    /// lashes of ice and a brow of snow.
    /// </summary>
    internal static class GreatRockEyeArt
    {
        public const int SaltGreatRockEye = 551;

        // Up either tower: how high (of the height), how far out it reaches (of the whole half width), and how long it is to each side of its middle (of half the length)
        private static readonly double[] Up = { -1, 0.075, 0.09, 0.20, 0.215, 0.33, 0.39, 0.435, 0.46, 0.475, 0.53, 0.555, 0.565, 0.60, 0.645, 0.69, 0.725, 0.735, 0.755, 0.80, 0.815, 0.90, 0.96, 1.0 };
        private static readonly double[] Outer = { 1, 0.985, 0.93, 0.87, 0.80, 0.735, 0.71, 0.70, 0.70, 0.70, 0.73, 0.76, 0.77, 0.81, 0.83, 0.81, 0.78, 0.86, 0.87, 0.82, 0.73, 0.62, 0.44, 0.24 };
        private static readonly double[] Deep = { 1, 0.95, 0.84, 0.70, 0.60, 0.50, 0.46, 0.44, 0.44, 0.44, 0.43, 0.44, 0.44, 0.44, 0.44, 0.44, 0.44, 0.56, 0.57, 0.50, 0.42, 0.37, 0.27, 0.15 };
        private static readonly bool[] OnLight = { true, true, false, false, true, false, true, false, false, true, false, false, true, false, true, false, false, true, false, true, false, true, false, true };

        /// <summary>Where the gate's roof begins to close and where it is shut, and the middle and half the height of the eye's opening (of the height).</summary>
        private const double GateFrom = 0.26, GateShut = 0.475, EyeAt = 0.645, EyeHalf = 0.08;

        /// <summary>Half the opening's width (m).</summary>
        private const double EyeWide = 13.2;

        // Round a tower from its outer side by way of its lower end: how far out (0 the inner side, 1 the outer), and how far down the hill of its length
        private static readonly double[] RoundOut = { 1, 0.95, 0.68, 0.28, 0.04, 0, 0.04, 0.28, 0.68, 0.95 }, RoundDown = { 0, 0.60, 1, 1, 0.62, 0, -0.62, -1, -1, -0.60 };

        private static double Middle(CragFrame w) => 0.54 * w.Crag.Length;
        private static double Foot(CragFrame w) => GroundAt(w, 0, Middle(w));

        public static void AddSolids(CragFrame w, RockFaceArt.Built built)
        {
            for (int k = 0; k < 2; k++) AddSolid(w.Leg(k), k == 0 ? built.Solid : built.NewSolid(), u => 0.2 * w.Crag.Height, 0);

            // The gate's roof, for one who flies: a bar from tower to tower with its edges up and down the hill, so that its faces are a floor and a ceiling and never a wall
            Crag c = w.Crag;
            List<Vec3> solid = built.NewSolid();
            double low = Foot(w) + 0.43 * c.Height, high = 0.06 * c.Height, along = 0.36 * c.Length, wide = c.LegOffset;
            Vec3[] Ring(double x) => new[] { At(w, x, low + 2 * high, Middle(w)), At(w, x, low + high, Middle(w) + along), At(w, x, low, Middle(w)), At(w, x, low + high, Middle(w) - along) };
            Vec3[] right = Ring(wide), left = Ring(-wide);
            CragBowArt.Quad(solid, right[0], right[1], right[2], right[3]);
            for (int n = 0; n < 4; n++) CragBowArt.Quad(solid, right[n], left[n], left[(n + 1) % 4], right[(n + 1) % 4]);
            CragBowArt.Quad(solid, left[3], left[2], left[1], left[0]);
        }

        public static void AddLook(CragFrame w)
        {
            for (int side = -1; side <= 1; side += 2) AddTower(w, side);
            AddDrift(w.Leg(0));
            AddDrift(w.Leg(1));
            AddStone(w);
            if (!w.Light) AddLashes(w);
        }

        // From the middle line to the rock, up of its height: the gate, the bridge over it, the eye's opening and the brow
        private static double Inner(CragFrame w, double up)
        {
            double gate = w.Crag.GapHalf + CragArt.Inside;
            if (up < GateFrom) return gate;
            if (up < GateShut) return gate * Math.Pow(Math.Max(0, 1 - Math.Pow((up - GateFrom) / (GateShut - GateFrom), 2)), 0.62);
            double off = Math.Abs(up - EyeAt) / EyeHalf;
            return off < 1 ? EyeWide * Math.Sqrt(1 - off) : 0;
        }

        private static void AddTower(CragFrame w, int side)
        {
            CragFrame leg = w.Leg(side < 0 ? 0 : 1);
            Vec3[] last = null;
            bool wasShut = false;
            for (int level = 0; level < Up.Length; level++)
            {
                if (w.Light && !OnLight[level]) continue;
                double inner = Inner(w, Up[level]);
                bool shut = inner <= 0;
                Vec3[] ring = Level(w, leg, side, level, inner);
                if (last != null)
                {
                    int of = level == 2 || level == 4 || level == 9 || level == 10 || level == 17 || level == 18 ? Dark : Rock, n = ring.Length;
                    for (int k = 0; k < n; k++)
                    {
                        // Where both towers are shut they meet: what lies between them is never seen
                        int next = (k + 1) % n, one = side > 0 ? k : (n / 2 - k + n) % n, two = side > 0 ? next : (n / 2 - next + n) % n;
                        if (shut && wasShut && one >= 3 && one <= 7 && two >= 3 && two <= 7) continue;
                        Lay(w, last[k], ring[k], last[next], of, false);
                        Lay(w, last[next], ring[k], ring[next], of, false);
                    }
                }
                last = ring;
                wasShut = shut;
            }

            // The crown, the two halves of it one
            Vec3 top = At(w, 0, Foot(w) + 1.02 * w.Crag.Height, Middle(w));
            for (int k = 0; k < last.Length; k++) Lay(w, last[k], top, last[(k + 1) % last.Length], Snow, false);
        }

        private static Vec3[] Level(CragFrame w, CragFrame leg, int side, int level, double inner)
        {
            Crag c = w.Crag;
            double up = Up[level], outer = Outer[level] * c.Reach, middle = Middle(w), foot = Foot(w), deep = Deep[level] * 0.5 * c.Length;
            int n = RoundOut.Length;
            var ring = new Vec3[n];
            for (int k = 0; k < n; k++)
            {
                // The other tower is this one in a mirror, and its corners go round the same way
                int at = side > 0 ? k : (n / 2 - k + n) % n;
                double out1 = inner <= 0 && at >= 3 && at <= 7 ? 0 : RoundOut[at], shake = out1 <= 0 ? 0 : U(w, 10 + level / 2, side > 0 ? at : at + 20, SaltGreatRockEye) - 0.5;
                double a = side * (Lerp(inner, outer, out1) - 1.3 * out1 * (0.5 + shake)), u = middle + deep * RoundDown[at] * (1 - 0.07 * (0.5 + shake)) - 1.5 * up;
                double ground = GroundAt(w, a, u), y = up < 0 ? ground - Sink : Lerp(ground, foot, Math.Min(1, 4 * up)) + up * c.Height + (out1 <= 0 ? 0 : 0.8 * shake);

                // Low down it is the tower's own outline that it keeps to
                ring[k] = up < 0 || y - ground < Reached ? Inside(leg, a - side * c.LegOffset, y, u) : At(w, a, y, u);
            }
            return ring;
        }

        // The white stone, what it looks with, and the light in it
        private static void AddStone(CragFrame w)
        {
            Crag c = w.Crag;
            double radius = EyeHalf * c.Height * 1.28, deep = Deep[14] * 0.5 * c.Length, u = Middle(w) - 1.5 * EyeAt - deep + 0.62 * radius, y = Foot(w) + EyeAt * c.Height;
            Globe(w, 0, y, u, radius, Snow, w.Light ? 9 : 14, w.Light ? 5 : 8);

            // It looks up the hill, a little down at the snow there
            Vec3 middle = At(w, 0, y, u), way = new Vec3(0f, -0.16f, -1f);
            int sides = w.Light ? 8 : 14, blue = w.Light ? Rock : GreatRockArt.Extra;
            Patch(w, middle, radius, way, 0.27, w.Light ? 0.74 : 0.64, 0.30, blue, sides);
            if (w.Light) return;
            Patch(w, middle, radius, way, 0.61, 0.76, 0.38, Dark, sides);
            Patch(w, middle, radius, way, 0, 0.30, 0.44, Dark, sides);
            Patch(w, middle, radius, way + new Vec3(0.26f, 0.30f, 0f), 0, 0.11, 0.62, Snow, 6);
        }

        // Icicles along the lid
        private static void AddLashes(CragFrame w)
        {
            Crag c = w.Crag;
            double foot = Foot(w), front = Middle(w) - 1.5 * 0.735 - 0.56 * 0.5 * c.Length;
            for (int k = 0; k < 11; k++)
            {
                double t = (k - 5) / 5.0, x = 13.5 * t + 0.6 * (U(w, 40, k, SaltGreatRockEye) - 0.5), tall = 2.4 + 1.5 * Math.Abs(t) + 1.0 * U(w, 41, k, SaltGreatRockEye), thick = 0.42;
                double y = foot + 0.740 * c.Height, u = front + 1.3 + 2.6 * t * t;
                Vec3 tip = At(w, x + 1.6 * t, y - tall, u - 0.8);
                for (int n = 0; n < 4; n++)
                {
                    double one = Math.PI * n / 2, two = Math.PI * (n + 1) / 2;
                    Flat(w.Parts[GreatRockArt.Extra], At(w, x + thick * Math.Cos(one), y, u + thick * Math.Sin(one)), At(w, x + thick * Math.Cos(two), y, u + thick * Math.Sin(two)), tip);
                }
            }
        }
    }
}
