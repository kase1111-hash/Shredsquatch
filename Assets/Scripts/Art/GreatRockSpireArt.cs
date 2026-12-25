using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;
using static Shredsquatch.Art.GreatRockParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The Spire (GreatRockKind.Spire): a needle of black and orange rock as high as a skyscraper of forty floors, the highest thing on the mountain. It stands among lesser needles,
    /// climbs in steps that turn as they rise, and leans a little up the hill. A path of snow winds round it from the foot to the top, and a party of
    /// snowmen is on its way up: the first of them has planted the flag.
    /// </summary>
    internal static class GreatRockSpireArt
    {
        public const int SaltGreatRockSpire = 550;

        // The needle from the foot up: how high (of its height), and how wide across and long down the hill to each side (m, for a rock 15 m wide). In pairs: up a step, then in over its ledge
        private static readonly double[] Up = { 0, 0.075, 0.10, 0.185, 0.205, 0.32, 0.34, 0.43, 0.455, 0.56, 0.575, 0.665, 0.68, 0.78, 0.79, 0.875, 0.885, 0.965 };
        private static readonly double[] Wide = { 14.7, 14.0, 11.6, 10.8, 8.9, 8.6, 9.4, 8.0, 6.3, 6.1, 6.9, 5.5, 4.3, 4.1, 4.7, 3.5, 2.6, 2.0 };
        private static readonly double[] Long = { 27, 23, 18.5, 16.5, 13.4, 12, 12.2, 10.6, 8.6, 7.9, 8.3, 6.8, 5.3, 4.9, 5.3, 3.9, 2.9, 2.2 };
        private static readonly int[] LightLevels = { 0, 2, 4, 6, 8, 10, 12, 14, 17 };

        // Its sides are cut into ribs: every other corner stands this much further in
        private const double Rib = 0.20;

        // The levels that a stretch of orange rock ends at
        private static bool Orange(int level) => level == 2 || level == 6 || level == 7 || level == 11 || level == 15;

        // The horns that stand on its shoulders: from here to there up it, how far round (radians from the +x side), and how thick (m)
        private static readonly double[] HornFrom = { 0.17, 0.30, 0.50 }, HornTo = { 0.47, 0.60, 0.72 }, HornRound = { 2.75, 5.95, 3.75 }, HornThick = { 4.3, 3.6, 2.5 };

        // The lesser needles round its foot: where (of the length, and of the room to the side), how high (of the great one) and how thick (m)
        private static readonly double[] NeedleDown = { 0.165, 0.245, 0.325, 0.735, 0.83, 0.905 }, NeedleOver = { 0.0, 0.35, -0.72, 0.62, -0.42, 0.25 };
        private static readonly double[] NeedleTall = { 0.085, 0.165, 0.29, 0.36, 0.20, 0.10 }, NeedleThick = { 3.6, 4.6, 5.2, 5.6, 5.0, 3.8 };

        /// <summary>The path winds round so often, and from here to there (of the height).</summary>
        private const double Turns = 3.5, PathFrom = 0.05, PathTo = 0.955;

        public static void AddSolids(CragFrame w, RockFaceArt.Built built) => AddSolid(w, built.Solid, u => 0.2 * w.Crag.Height, 0);

        public static void AddLook(CragFrame w)
        {
            AddNeedle(w);
            for (int k = 0; k < NeedleDown.Length; k++) if (!w.Light || k % 5 != 0) AddLesser(w, k);
            for (int k = 0; k < HornFrom.Length; k++) AddHorn(w, k);
            AddPath(w);
            AddDrift(w);
            if (!w.Light) AddParty(w);
        }

        // Which way round the path climbs
        private static int Hand(CragFrame w) => U(w, 3, 0, SaltGreatRockSpire) < 0.5 ? -1 : 1;

        private static double Middle(CragFrame w) => 0.55 * w.Crag.Length;
        private static double Foot(CragFrame w) => GroundAt(w, 0, Middle(w));

        // It does not stand quite straight: the middle line, up of its height
        private static double LeanA(double up) => 1.7 * Math.Sin(5.2 * up) * up;
        private static double LeanU(double up) => -6.5 * up * up;

        // Its half width and half length at that height, between the steps
        private static void Size(double up, out double wide, out double along)
        {
            int k = 0;
            while (k + 2 < Up.Length && up > Up[k + 1]) k++;
            double t = Math.Max(0, Math.Min(1, (up - Up[k]) / (Up[k + 1] - Up[k])));
            wide = Lerp(Wide[k], Wide[k + 1], t);
            along = Lerp(Long[k], Long[k + 1], t);
        }

        private static void AddNeedle(CragFrame w)
        {
            double foot = Foot(w), middle = Middle(w), size = w.Crag.HalfWidth / 15;
            int sides = w.Light ? 8 : 16, count = w.Light ? LightLevels.Length : Up.Length;
            Vec3[] last = null;
            for (int n = -1; n < count; n++)
            {
                int level = n < 0 ? 0 : w.Light ? LightLevels[n] : n;
                double up = Up[level], turn = 0.07 * level;
                var ring = new Vec3[sides];
                for (int k = 0; k < sides; k++)
                {
                    double angle = turn + 2 * Math.PI * (k + 0.35 * (U(w, 20 + level / 2, k + 40, SaltGreatRockSpire) - 0.5)) / sides;
                    double out1 = (k % 2 == 0 ? 1 : 1 - Rib) * (0.93 + 0.13 * U(w, 20 + level / 2, k, SaltGreatRockSpire));
                    double a = LeanA(up) + size * Wide[level] * out1 * Math.Cos(angle), u = middle + LeanU(up) + size * Long[level] * out1 * Math.Sin(angle), ground = GroundAt(w, a, u);

                    // At the foot it follows the snow; from there up its steps come level, but for the ribs, that end at heights of their own
                    double y = n < 0 ? ground - Sink : Math.Max(ground + 2.5, Lerp(ground, foot, Math.Min(1, 6 * up)) + up * w.Crag.Height + 2.4 * (1 - 0.6 * up) * (U(w, 60 + level / 2, k, SaltGreatRockSpire) - 0.5));
                    ring[k] = Corner(w, a, y, u);
                }
                if (last != null) Loft(w, last, ring, n > 0 && Orange(level) ? Dark : Rock, n <= 1);
                last = ring;
            }
            Close(w, last, 0.4, Snow);
        }

        // A horn: a smaller needle that has split from the great one and stands on its shoulder
        private static void AddHorn(CragFrame w, int key)
        {
            double from = HornFrom[key], to = HornTo[key], thick = HornThick[key], angle = Hand(w) > 0 ? HornRound[key] : Math.PI - HornRound[key], size = w.Crag.HalfWidth / 15;
            int sides = w.Light ? 5 : 7;
            double[] share = { -0.25, 0, 0.30, 0.34, 0.66, 0.70, 0.90 }, wide = { 0.25, 1.0, 0.95, 0.76, 0.62, 0.44, 0.26 };
            Vec3[] last = null;
            Vec3 middle = default;
            for (int r = 0; r < share.Length; r++)
            {
                if (w.Light && (r == 0 || r == 2 || r == 5)) continue;
                double up = Lerp(from, to, share[r]);
                Size(from + 0.4 * Math.Max(0, up - from), out double half, out double along);
                double off = r == 0 ? -0.8 * thick : 0.25 * thick, a = LeanA(up) + (size * half + off) * Math.Cos(angle), u = Middle(w) + LeanU(up) + (size * along + off) * Math.Sin(angle), y = Foot(w) + up * w.Crag.Height;
                var ring = new Vec3[sides];
                for (int k = 0; k < sides; k++)
                {
                    double turn = 0.2 * r + 2 * Math.PI * k / sides, out1 = thick * wide[r] * (0.86 + 0.24 * U(w, 160 + key, 10 * (r / 2) + k, SaltGreatRockSpire));
                    ring[k] = Corner(w, a + out1 * Math.Cos(turn), y + 0.8 * (U(w, 170 + key, 10 * r + k, SaltGreatRockSpire) - 0.5), u + out1 * Math.Sin(turn));
                }
                if (last != null) Loft(w, last, ring, r == 3 || r == 4 && key == 1 ? Dark : Rock);
                last = ring;
                middle = At(w, a, y, u);
            }
            Vec3 tip = middle + new Vec3(0f, (float)(0.10 * (to - from) * w.Crag.Height), 0f);
            for (int k = 0; k < sides; k++) Flat(w.Parts[Rock], last[k], tip, last[(k + 1) % sides]);
        }

        private static void AddLesser(CragFrame w, int key)
        {
            double u = w.Crag.Length * NeedleDown[key], room = Room(w, u), thick = Math.Min(NeedleThick[key], 0.98 * room), flip = U(w, 0, 0, SaltGreatRockSpire) < 0.5 ? -1 : 1;
            double across = flip * NeedleOver[key] * Math.Max(0, room - 0.7 * thick), ground = GroundAt(w, across, u), tall = w.Crag.Height * NeedleTall[key] * (0.92 + 0.16 * U(w, 1, key, SaltGreatRockSpire));
            double turn = 6.28 * U(w, 2, key, SaltGreatRockSpire);
            int sides = w.Light ? 5 : 7;
            double[] up = { -1, 0.30, 0.34, 0.62, 0.66, 0.88 }, wide = { 1.05, 0.90, 0.72, 0.60, 0.42, 0.26 };
            Vec3[] last = null;
            for (int r = 0; r < up.Length; r++)
            {
                if (w.Light && (r == 2 || r == 4)) continue;
                var ring = new Vec3[sides];
                for (int k = 0; k < sides; k++)
                {
                    double angle = turn + 0.16 * r + 2 * Math.PI * k / sides, out1 = thick * wide[r] * (0.88 + 0.2 * U(w, 100 + key, 10 * (r / 2) + k, SaltGreatRockSpire));
                    double a = across + out1 * Math.Cos(angle), at = u + 1.3 * out1 * Math.Sin(angle);
                    ring[k] = Corner(w, a, r == 0 ? GroundAt(w, a, at) - Sink : Math.Max(GroundAt(w, a, at) + 0.4, ground + tall * up[r]), at);
                }
                if (last != null) Loft(w, last, ring, r == 2 || r == 3 && key % 3 == 1 ? Dark : Rock);
                last = ring;
            }
            Close(w, last, 0.10 * tall, Rock);
        }

        // Round the needle from its foot, turn radians on from its uphill side: the path's middle
        private static void PathAt(CragFrame w, double t, double off, out double a, out double y, out double u, out double wide)
        {
            double up = Lerp(PathFrom, PathTo, t), angle = -0.5 * Math.PI + Hand(w) * 2 * Math.PI * Turns * (t - 0.985), size = w.Crag.HalfWidth / 15;
            Size(up, out double half, out double along);
            wide = Lerp(4.4, 2.6, t);
            a = LeanA(up) + (size * half + off * wide) * Math.Cos(angle);
            u = Middle(w) + LeanU(up) + (size * along + off * wide) * Math.Sin(angle);
            y = Foot(w) + up * w.Crag.Height;
        }

        private static void AddPath(CragFrame w)
        {
            int parts = w.Light ? 40 : 78;
            Vec3[] last = null;
            for (int k = 0; k <= parts; k++)
            {
                double t = k / (double)parts, end = Math.Min(1, Math.Min(k, parts - k) / 2.0);
                PathAt(w, t, -1.1, out double inA, out double y, out double inU, out double wide);
                PathAt(w, t, 0.75 * end - 0.25, out double outA, out _, out double outU, out _);
                PathAt(w, t, 0.55 * end - 0.25, out double edgeA, out _, out double edgeU, out _);
                PathAt(w, t, -0.45, out double lowA, out _, out double lowU, out _);
                double bank = 0.62 * wide * end;
                var ring = new[] { Corner(w, inA, y + 1.6, inU), Corner(w, edgeA, y + 0.5, edgeU), Corner(w, outA, y - bank, outU), Corner(w, lowA, y - 1.9 * bank - 0.3, lowU) };
                if (last != null)
                {
                    for (int n = 0; n < 3; n++)
                    {
                        // The top, the snow's edge, and the black rock that carries it
                        int of = n == 2 ? Rock : Snow;
                        Vec3 a = last[n], b = ring[n], c = last[n + 1], d = ring[n + 1];
                        if (Hand(w) > 0)
                        {
                            Flat(w.Parts[of], a, b, c);
                            Flat(w.Parts[of], c, b, d);
                        }
                        else
                        {
                            Flat(w.Parts[of], a, c, b);
                            Flat(w.Parts[of], c, d, b);
                        }
                    }
                }
                last = ring;
            }
        }

        // The climbers: on the uphill side at each turn of the path, and the first on the top with the flag
        private static void AddParty(CragFrame w)
        {
            for (int k = 1; k <= 3; k++)
            {
                double t = 0.985 - (k - 0.09) / Turns;
                if (t < 0.05) break;
                PathAt(w, t, 0.12, out double a, out double y, out double u, out _);
                Snowman(w, a, y + 0.5, u, 1.25, 0.3 * Hand(w), Dark, GreatRockArt.Extra);

                // His staff
                GreatRockArt.Bar(w, At(w, a + 1.9, y + 0.2, u - 0.9), At(w, a + 1.5, y + 6.0, u - 0.7), 0.16, Dark);
                GreatRockArt.Bar(w, At(w, a + 0.5, y + 3.0, u - 0.3), At(w, a + 1.7, y + 4.0, u - 0.8), 0.18, Rock);
            }

            double top = Foot(w) + 0.965 * w.Crag.Height, x = LeanA(0.965), at = Middle(w) + LeanU(0.965);
            Snowman(w, x - 0.5, top + 0.2, at, 1.4, 0, Dark, GreatRockArt.Extra);
            double pole = x + 1.7, high = top + 15.5;
            GreatRockArt.Bar(w, At(w, pole, top - 1, at - 0.4), At(w, pole, high, at - 0.4), 0.24, Rock);
            GreatRockArt.Bar(w, At(w, x + 0.3, top + 3.2, at - 0.2), At(w, pole, top + 4.6, at - 0.4), 0.2, Rock);

            // The flag blows in folds, and is seen from both sides
            const int folds = 5;
            Vec3 lastHigh = default, lastLow = default;
            for (int k = 0; k <= folds; k++)
            {
                double t = k / (double)folds, out1 = pole + 0.2 + 9.5 * t, wave = 1.0 * Math.Sin(4.6 * t) * Math.Min(1, 2 * t);
                Vec3 one = At(w, out1, high - 0.3 - 0.9 * t + 0.4 * wave, at - 0.4 + wave), two = At(w, out1, high - 5.6 + 1.2 * t + 0.4 * wave, at - 0.4 + wave);
                if (k > 0)
                {
                    foreach (float way in new[] { -1f, 1f })
                    {
                        var facing = new Vec3(0f, 0f, way);
                        Toward(w.Parts[GreatRockArt.Extra], lastHigh, one, lastLow, facing);
                        Toward(w.Parts[GreatRockArt.Extra], lastLow, one, two, facing);
                    }
                }
                lastHigh = one;
                lastLow = two;
            }
        }
    }
}
