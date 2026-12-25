using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;
using static Shredsquatch.Art.GreatRockParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The Toadstool (GreatRockKind.Toadstool): the weather has eaten a pale stalk out from under a cap of red rock, forty-seven metres across, and left it balanced there a
    /// little askew. Round cushions of snow lie on it like spots. Somebody lives in the stalk: there are lights in the windows, and a chimney stands on the cap.
    /// Its brim is high enough over the snow to ride under at any speed, all the way round.
    /// </summary>
    internal static class GreatRockToadstoolArt
    {
        public const int SaltGreatRockToadstool = 553;

        /// <summary>The brim's underside is this high over the snow (m).</summary>
        public const double Clear = 14;

        // The stalk from the foot up: over the snow (m), its front and back (of the length), how wide (of the half width), and how square its front is (0 a wedge, 1 a flat face)
        private static readonly double[] Up = { -1, 2.8, 3.3, 6.2, 6.8, 10.5, 14.5, 19 };
        private static readonly double[] Front = { 0.062, 0.075, 0.105, 0.135, 0.175, 0.205, 0.215, 0.17 };
        private static readonly double[] Back = { 0.985, 0.97, 0.93, 0.90, 0.85, 0.80, 0.78, 0.82 };
        private static readonly double[] Wide = { 1, 0.98, 0.90, 0.86, 0.76, 0.68, 0.70, 0.86 };
        private static readonly double[] Square = { 0, 0, 0.1, 0.4, 0.8, 1, 1, 1 };

        // Round a level, from its front down one side to its back, as the Prow's: how far down it, and how wide there for a wedge and for a flat face
        private static readonly double[] Along = { 0, 0.05, 0.18, 0.40, 0.66, 0.88, 1 }, Wedge = { 0.04, 0.22, 0.55, 0.94, 1, 0.80, 0.36 }, Flatter = { 0.58, 0.84, 1, 1, 0.98, 0.82, 0.46 };

        // The cap from the rim's lower edge to its crown: how far out, and how high (0 at the brim's underside, 1 at the top)
        private static readonly double[] CapOut = { 0.965, 1.0, 0.985, 0.90, 0.75, 0.54, 0.29 }, CapUp = { 0.02, 0.09, 0.22, 0.47, 0.70, 0.87, 0.97 };

        private const double GillsIn = 0.30;

        private static double Middle(CragFrame w) => 0.5 * w.Crag.Length;

        // Half the cap's width and half its length (m)
        private static double Across(CragFrame w) => w.Crag.HalfWidth + 13;
        private static double Down(CragFrame w) => 0.43 * w.Crag.Length;

        public static void AddSolids(CragFrame w, RockFaceArt.Built built)
        {
            AddSolid(w, built.Solid, u => 11, 0);

            // The cap, for one who flies: a lens, all floor and ceiling and nowhere a wall
            List<Vec3> solid = built.NewSolid();
            const int sides = 12;
            Vec3[] rim = CapRing(w, sides, 0.985, 0.12, false), low = CapRing(w, sides, 0.5, 0.02, false), high = CapRing(w, sides, 0.5, 0.80, false);
            Vec3 under = CapAt(w, 0, 0, 0.0, false), over = CapAt(w, 0, 0, 0.95, false);
            for (int k = 0; k < sides; k++)
            {
                int next = (k + 1) % sides;
                CragDeckArt.Tri(solid, under, low[k], low[next]);
                CragDeckArt.Tri(solid, low[k], rim[k], low[next]);
                CragDeckArt.Tri(solid, low[next], rim[k], rim[next]);
                CragDeckArt.Tri(solid, rim[k], high[k], rim[next]);
                CragDeckArt.Tri(solid, rim[next], high[k], high[next]);
                CragDeckArt.Tri(solid, high[k], over, high[next]);
            }
        }

        public static void AddLook(CragFrame w)
        {
            // On light settings there is one colour of rock, and it is the cap's: the stalk is of snow then
            int pale = w.Light ? Snow : Dark;
            AddStalk(w, pale);
            AddCap(w, pale);
            AddSpots(w);
            AddDrift(w);
            if (w.Light) return;

            AddWindows(w);
            AddChimney(w);
        }

        #region The stalk

        private static void AddStalk(CragFrame w, int pale)
        {
            Vec3[] last = null;
            for (int level = 0; level < Up.Length; level++)
            {
                if (w.Light && (level == 1 || level == 3 || level == 6)) continue;
                Vec3[] ring = StalkRing(w, level);
                if (last != null) Loft(w, last, ring, level == 2 || level == 4 ? (w.Light ? pale : Rock) : pale, level == 3 || level == 5);
                last = ring;
            }
        }

        private static Vec3[] StalkRing(CragFrame w, int level)
        {
            Crag c = w.Crag;
            int half = Along.Length;
            double front = Front[level] * c.Length, back = Back[level] * c.Length, wide = Wide[level] * c.HalfWidth;
            var ring = new Vec3[2 * half];
            for (int k = 0; k < 2 * half; k++)
            {
                // Down the side at the larger x, then up the other: the way Loft goes round
                int way = k < half ? 1 : -1, at = k < half ? k : 2 * half - 1 - k;
                double u = Lerp(front, back, Along[at]), a = way * wide * Lerp(Wedge[at], Flatter[at], Square[level]) * (0.95 + 0.08 * U(w, 10 + level / 2, k, SaltGreatRockToadstool));
                ring[k] = Corner(w, a, StalkUp(w, a, u, Up[level]), u);
            }
            return ring;
        }

        // Metres over the snow, but the higher the more as the cap lies
        private static double StalkUp(CragFrame w, double a, double u, double up)
        {
            if (up < 0) return GroundAt(w, a, u) - Sink;
            return Lerp(GroundAt(w, a, u), Rest(w) - Tilt(w) * (u - Middle(w)), Math.Min(1, up / 19)) + up;
        }

        #endregion

        #region The cap

        // The snow under the cap's middle, and how much it falls a metre: nearly with the hill, so that there is as much room at its upper end as at its lower
        private static double Rest(CragFrame w)
        {
            double sum = 0;
            for (int k = 0; k < 5; k++) sum += GroundAt(w, 0, w.Crag.Length * (0.1 + 0.2 * k)) / 5;
            return sum;
        }

        private static double Tilt(CragFrame w) => 0.86 * (GroundAt(w, 0, 0.1 * w.Crag.Length) - GroundAt(w, 0, 0.9 * w.Crag.Length)) / (0.8 * w.Crag.Length);

        // It lies a little askew, the higher side where the coins are not
        private static double Askew(CragFrame w) => 0.045 * (U(w, 1, 0, SaltGreatRockToadstool) < 0.5 ? -1 : 1);

        // A place on the cap, as shares of its half width and half length, and up from its underside to its top
        private static Vec3 CapAt(CragFrame w, double across, double along, double up, bool look)
        {
            double a = across * Across(w), u = Middle(w) + along * Down(w), thick = w.Crag.Height - Clear - 1.2;
            double y = Rest(w) - Tilt(w) * (u - Middle(w)) + Clear + 1.2 + up * thick + Askew(w) * a;
            if (look && up < 0.5)
            {
                // The brim waves
                double turn = Math.Atan2(along, across);
                y += (0.9 * Math.Sin(3 * turn + 6.28 * U(w, 2, 0, SaltGreatRockToadstool)) + 0.5 * Math.Sin(5 * turn)) * Math.Min(1, across * across + along * along);
            }
            return At(w, a, y, u);
        }

        private static Vec3[] CapRing(CragFrame w, int sides, double out1, double up, bool look)
        {
            var ring = new Vec3[sides];
            for (int k = 0; k < sides; k++)
            {
                double turn = 2 * Math.PI * k / sides, rough = look ? 0.965 + 0.05 * U(w, 30, k, SaltGreatRockToadstool) : 1;
                ring[k] = CapAt(w, out1 * rough * Math.Cos(turn), out1 * rough * Math.Sin(turn), up, look);
            }
            return ring;
        }

        private static void AddCap(CragFrame w, int pale)
        {
            int sides = w.Light ? 14 : 24;

            // The gills: folds from the stalk out to the rim
            Vec3[] inner = CapRing(w, sides, GillsIn, 0.10, true), rim = CapRing(w, sides, CapOut[0], CapUp[0], true);
            for (int k = 0; k < sides; k++)
            {
                int next = (k + 1) % sides;
                if (w.Light)
                {
                    Flat(w.Parts[pale], inner[k], rim[k], inner[next]);
                    Flat(w.Parts[pale], inner[next], rim[k], rim[next]);
                    continue;
                }
                Vec3 fold = new Vec3(0f, 1.7f, 0f), foldIn = (inner[k] + inner[next]) * 0.5f + fold, foldOut = (rim[k] + rim[next]) * 0.5f + fold * 0.55f;
                Flat(w.Parts[pale], inner[k], rim[k], foldIn);
                Flat(w.Parts[pale], foldIn, rim[k], foldOut);
                Flat(w.Parts[pale], foldIn, foldOut, inner[next]);
                Flat(w.Parts[pale], inner[next], foldOut, rim[next]);
            }

            Vec3[] last = rim;
            for (int r = 1; r < CapOut.Length; r++)
            {
                if (w.Light && (r == 2 || r == 4)) continue;
                Vec3[] ring = CapRing(w, sides, CapOut[r], CapUp[r], true);
                Loft(w, last, ring, Rock, true);
                last = ring;
            }
            Vec3 top = CapAt(w, 0, 0, 1, true);
            for (int k = 0; k < sides; k++) Flat(w.Parts[Rock], last[k], top, last[(k + 1) % sides]);
        }

        // How high the cap's top is so far out
        private static double Dome(double out1)
        {
            if (out1 <= CapOut[CapOut.Length - 1]) return Lerp(1, CapUp[CapOut.Length - 1], out1 / CapOut[CapOut.Length - 1]);
            for (int r = CapOut.Length - 1; r > 2; r--) if (out1 <= CapOut[r - 1]) return Lerp(CapUp[r], CapUp[r - 1], (out1 - CapOut[r]) / (CapOut[r - 1] - CapOut[r]));
            return CapUp[2];
        }

        // The spots: one on the crown, a ring of six round it and a ring of nine by the rim, none quite in its place
        private static void AddSpots(CragFrame w)
        {
            Spot(w, 0, 0.06, 0.4, 5.2);
            for (int k = 0; k < 6; k++) Spot(w, 1 + k, 0.55 + 0.06 * U(w, 40, k, SaltGreatRockToadstool), (k + 0.35 * U(w, 41, k, SaltGreatRockToadstool)) / 6, 3.4 + 1.6 * U(w, 42, k, SaltGreatRockToadstool));
            for (int k = 0; k < 9; k++) if (!w.Light || k % 2 == 0) Spot(w, 7 + k, 0.87 + 0.04 * U(w, 43, k, SaltGreatRockToadstool), (k + 0.75 + 0.3 * (U(w, 44, k, SaltGreatRockToadstool) - 0.5)) / 9, 2.4 + 1.3 * U(w, 45, k, SaltGreatRockToadstool));
        }

        // A cushion of snow against the dome, size metres from its middle to its edge, so far out and so far round
        private static void Spot(CragFrame w, int key, double out1, double round, double size)
        {
            int sides = w.Light ? 6 : 10;
            double turn = 2 * Math.PI * round;
            Vec3 On(double far, double angle) => CapAt(w, far * Math.Cos(angle), far * Math.Sin(angle), Dome(far), true);
            Vec3 middle = On(out1, turn), across = (On(out1, turn + 0.1) - On(out1, turn - 0.1)).Normalized(), over = (On(Math.Max(0, out1 - 0.08), turn) - On(out1 + 0.05, turn)).Normalized();
            Vec3 way = Vec3.Cross(over, across).Normalized();
            if (way.Y < 0f) way = way * -1f;
            over = Vec3.Cross(way, across).Normalized();
            Vec3 Place(double share, double angle, double lift) => middle + across * (float)(share * size * Math.Cos(angle)) + over * (float)(share * size * Math.Sin(angle)) + way * (float)lift;

            // Its edge is sunk into the dome, which bends away from it
            double sunk = -0.45 - 0.022 * size * size, high = 0.35 + 0.10 * size;
            var edge = new Vec3[sides];
            var shoulder = new Vec3[sides];
            for (int k = 0; k < sides; k++)
            {
                double angle = 2 * Math.PI * k / sides, rough = 0.92 + 0.14 * U(w, 60 + key, k, SaltGreatRockToadstool);
                edge[k] = Place(rough, angle, sunk);
                shoulder[k] = Place(0.74 * rough, angle, high * 0.7);
            }
            Vec3 top = Place(0, 0, high);
            for (int k = 0; k < sides; k++)
            {
                int next = (k + 1) % sides;
                Vec3 off = (edge[k] + edge[next]) * 0.5f - middle + way;
                Toward(w.Parts[Snow], edge[k], shoulder[k], edge[next], off);
                Toward(w.Parts[Snow], edge[next], shoulder[k], shoulder[next], off);
                Toward(w.Parts[Snow], shoulder[k], top, shoulder[next], way);
            }
        }

        #endregion

        #region Whoever lives there

        // Two round windows in the face up the hill, one over the other, and two in either flank
        private static void AddWindows(CragFrame w)
        {
            Crag c = w.Crag;
            double front = 0.19 * c.Length, flank = 0.665 * c.HalfWidth;
            Window(w, -2.0, 9.6, front, new Vec3(0f, 0f, -1f), 1.7);
            Window(w, 2.6, 12.4, front, new Vec3(0f, 0f, -1f), 1.2);
            for (int side = -1; side <= 1; side += 2)
            {
                Window(w, side * flank, 9.4, 0.36 * c.Length, new Vec3(side, 0f, 0f), 1.5);
                Window(w, side * flank, 11.6, 0.56 * c.Length, new Vec3(side, 0f, 0f), 1.2);
            }
        }

        // A round window that looks the way that way points: a frame, the light in it and a cross of wood
        private static void Window(CragFrame w, double a, double up, double u, Vec3 way, double radius)
        {
            double y = StalkUp(w, a, u, up);
            Vec3 middle = At(w, a, y, u) + way * 0.35f, side = Vec3.Cross(Vec3.Up, way).Normalized();
            const int sides = 10;
            Vec3 Rim(int k, double far, float out1)
            {
                double turn = 2 * Math.PI * k / sides;
                return middle + side * (float)(far * Math.Cos(turn)) + new Vec3(0f, (float)(far * Math.Sin(turn)), 0f) + way * out1;
            }
            for (int k = 0; k < sides; k++)
            {
                Toward(w.Parts[GreatRockArt.Extra], middle + way * 0.35f, Rim(k, 1.12 * radius, 0.35f), Rim(k + 1, 1.12 * radius, 0.35f), way);

                // The frame goes back into the rock behind it
                Vec3 a0 = Rim(k, radius, 0.6f), a1 = Rim(k + 1, radius, 0.6f), b0 = Rim(k, 1.32 * radius, 0.5f), b1 = Rim(k + 1, 1.32 * radius, 0.5f), c0 = Rim(k, 1.38 * radius, -1.6f), c1 = Rim(k + 1, 1.38 * radius, -1.6f);
                Toward(w.Parts[Rock], a0, b0, a1, way);
                Toward(w.Parts[Rock], b0, b1, a1, way);
                Vec3 off = (b0 + b1) * 0.5f - middle;
                Toward(w.Parts[Rock], b0, c0, b1, off);
                Toward(w.Parts[Rock], c0, c1, b1, off);
            }
            GreatRockArt.Bar(w, middle + side * (float)-radius + way * 0.45f, middle + side * (float)radius + way * 0.45f, 0.17, Rock);
            GreatRockArt.Bar(w, middle + new Vec3(0f, (float)-radius, 0f) + way * 0.45f, middle + new Vec3(0f, (float)radius, 0f) + way * 0.45f, 0.17, Rock);
        }

        // A chimney of the stalk's rock, that has settled crooked, with snow on its lid
        private static void AddChimney(CragFrame w)
        {
            double side = Askew(w) > 0 ? 1 : -1;
            Vec3 foot = CapAt(w, side * 0.40, -0.30, Dome(0.5) - 0.06, true);
            Vec3[] Round(double x, double up, double wide)
            {
                var ring = new Vec3[7];
                for (int k = 0; k < 7; k++) ring[k] = foot + new Vec3((float)(side * x + wide * Math.Cos(k * 2 * Math.PI / 7)), (float)up, (float)(wide * Math.Sin(k * 2 * Math.PI / 7)));
                return ring;
            }
            Vec3[] a = Round(0, -1, 1.35), b = Round(0.2, 4.2, 1.15), c = Round(1.1, 7.6, 1.05), d = Round(1.1, 7.7, 1.6), e = Round(1.2, 8.7, 1.6), f = Round(1.2, 9.6, 1.1);
            Loft(w, a, b, Dark, true);
            Loft(w, b, c, Dark, true);
            Loft(w, c, d, Rock, true);
            Loft(w, d, e, Rock, true);
            Loft(w, e, f, Snow, true);
            Close(w, f, 0.4, Snow);
        }

        #endregion
    }
}
