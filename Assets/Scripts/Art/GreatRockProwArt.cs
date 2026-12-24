using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The Prow (GreatRockKind.Prow): a monolith of dark slate as high as a tower that the weather has made into a head. It scowls up the hill at whoever comes down:
    /// a nose like a ship's bow, small glowing eyes under heavy brows of snow, a drooping moustache of snow, a white cap, and a stripe of quartz for a collar.
    /// Past its cheek runs a ledge to ride on (GreatRock.DeckOn).
    ///
    /// Up to well over the ledge the rock keeps inside its outline; the head above that stands out over it.
    /// </summary>
    internal static class GreatRockProwArt
    {
        public const int SaltGreatRockProw = 549;

        // The head's parts, from the foot up: how high (0 at the snow, 1 at the crown), where the front and the back are down the rock (of its length), how wide (of its half width),
        // and how square the front is (0 a wedge, 1 a flat face)
        private static readonly double[] Up = { -1, 0.10, 0.12, 0.23, 0.25, 0.29, 0.31, 0.40, 0.43, 0.50, 0.60, 0.70, 0.79, 0.82, 0.90, 0.96, 1.0 };
        private static readonly double[] Front = { 0.044, 0.055, 0.075, 0.105, 0.125, 0.125, 0.145, 0.16, 0.115, 0.085, 0.095, 0.105, 0.105, 0.080, 0.085, 0.12, 0.20 };
        private static readonly double[] Back = { 0.985, 0.97, 0.94, 0.91, 0.88, 0.88, 0.85, 0.80, 0.80, 0.79, 0.78, 0.76, 0.74, 0.74, 0.72, 0.66, 0.56 };
        private static readonly double[] Wide = { 1, 0.97, 0.90, 0.87, 0.80, 0.80, 0.74, 0.70, 0.80, 0.88, 0.90, 0.88, 0.86, 0.92, 0.88, 0.72, 0.42 };
        private static readonly double[] Square = { 0, 0, 0, 0, 0.1, 0.1, 0.2, 0.4, 0.85, 1, 1, 0.95, 0.95, 1, 0.9, 0.8, 0.7 };

        // On light settings only these
        private static readonly int[] LightLevels = { 0, 3, 7, 8, 10, 12, 13, 15, 16 };

        // Round a level, from its front down one side to its back: how far down it, and how wide there for a wedge and for a flat face
        private static readonly double[] Along = { 0, 0.05, 0.18, 0.38, 0.62, 0.84, 1 }, Wedge = { 0.04, 0.22, 0.55, 0.92, 1, 0.84, 0.36 }, Flatter = { 0.60, 0.88, 1, 1, 0.98, 0.84, 0.44 };

        // Metres of rock kept clear over the ledge before the head may lean out over it
        private const double Headroom = 7;

        // The rock itself, without the ledge: how far across it reaches on the ledge's side and on the other, u metres down
        private static double LedgeSide(in Crag c, double u) => Math.Min(Math.Min(c.HalfWidth, c.Mouth + Crag.NoseSpread * u) - GreatRock.LedgeWide, Crag.TailSpread * (c.Length - u));
        private static double FarSide(in Crag c, double u) => c.HalfWidthAt(u);

        // The middle line of the rock without its ledge
        private static double Centre(in Crag c) => -0.5 * GreatRock.LedgeWide;

        #region The solids

        public static void AddSolids(CragFrame w, RockFaceArt.Built built, in GreatRock rock, CragDeck deck)
        {
            Crag c = w.Crag;
            int side = rock.Side;
            var rows = new List<double> { 0, c.Shoulder, c.Hip, c.Length };
            for (int r = rows.Count - 1; r > 0; r--)
            {
                double gap = rows[r] - rows[r - 1];
                int parts = (int)Math.Ceiling(gap / 6);
                for (int n = parts - 1; n > 0; n--) rows.Insert(r, rows[r - 1] + gap * n / parts);
            }

            Vec3[] last = null;
            foreach (double u in rows)
            {
                Vec3[] row = SolidRow(w, side, deck, u);
                if (last != null) CragDeckArt.Skin(built.Solid, last, row);
                last = row;
            }
            CragDeckArt.AddDeckSolid(w, deck, built.NewSolid());
        }

        // As CragParts.AddSolid: a keel at the point, whose back and sides climb no faster than a board can run up, and upright walls after that; on the ledge's side as high as a rider on the ledge needs
        private static Vec3[] SolidRow(CragFrame w, int side, CragDeck deck, double u)
        {
            Crag c = w.Crag;
            double inner = LedgeSide(in c, u), outer = FarSide(in c, u), near = Math.Min(u, 2 * (c.Length - u)), middle = 0.5 * (inner - outer);
            double keel = 0.5 * near, wall = Math.Min(CragArt.Upright + 2, 0.30 * near + 0.35 * Math.Max(0, near - 4));
            double ground = GroundAt(w, side * middle, u), high = Math.Min(keel, 0.62 * c.Height);
            double a = side * inner, b = -side * outer, under = GroundAt(w, a, u), other = GroundAt(w, b, u);
            double over = u < deck.End ? Math.Max(0, deck.At(0, a, u) - under) : 0;
            double insideTop = under + Math.Min(keel, wall + over), outsideTop = other + wall, top = Math.Max(ground + high, Math.Max(insideTop, outsideTop));
            Vec3 one = At(w, a, under - 2, u), two = At(w, a, insideTop, u), crest = At(w, side * middle, top, u), three = At(w, b, outsideTop, u), four = At(w, b, other - 2, u);
            return side > 0 ? new[] { one, two, crest, three, four } : new[] { four, three, crest, two, one };
        }

        #endregion

        #region The look

        public static void AddLook(CragFrame w, in GreatRock rock, CragDeck deck)
        {
            AddLedge(w, deck);
            AddHead(w, rock.Side, deck);
            AddFace(w, rock.Side);
        }

        private static void AddLedge(CragFrame w, CragDeck deck)
        {
            CragDeckArt.AddDeck(w, deck, null, Dark);
            CragDeckArt.Arrows(w, deck, 0, 20, 4.5, 2, 2, Dark);
            double[] beds = w.Light ? new[] { 0.42, 1.4, 4.5, 20.0 } : new[] { 0.42, 1.4, 3.2, 5.6, 9, 20 };
            CragDeckArt.Curtain(w, CragDeckArt.Round(w, deck, 0, SaltGreatRockProw, 6), beds, (l, key) => l == 0 ? 0.2 : 0.4 + 0.8 * U(w, 80 + l, key, SaltGreatRockProw), l => l == 0 ? Dark : Rock);
            AddDrift(w, (a, u) => deck.TryAt(a, Math.Min(u, deck.End), out double y) && Math.Abs(a - 0.5 * (deck.Left(Math.Min(u, deck.End)) + deck.Right(Math.Min(u, deck.End)))) < 4.5
                ? (u > deck.End ? 0.1 : 0.45 * (y - GroundAt(w, a, u)) - 0.2) : 2);
        }

        // The crown is level across and falls a little to the back; everything under it lies between that and the snow
        private static double HeightAt(CragFrame w, double a, double u, double up)
        {
            double ground = GroundAt(w, a, u);
            return up < 0 ? ground - Sink : Lerp(ground, GroundAt(w, 0, 0.1 * w.Crag.Length) + w.Crag.Height - 0.10 * u, up);
        }

        private static void AddHead(CragFrame w, int side, CragDeck deck)
        {
            Vec3[] last = null;
            int count = w.Light ? LightLevels.Length : Up.Length;
            for (int n = 0; n < count; n++)
            {
                int level = w.Light ? LightLevels[n] : n;
                Vec3[] ring = Level(w, side, deck, level);
                if (last != null) Loft(w, last, ring, level == 5 ? Dark : Rock);
                last = ring;
            }
            Close(w, last, 1.2, Snow);
        }

        private static Vec3[] Level(CragFrame w, int side, CragDeck deck, int level)
        {
            Crag c = w.Crag;
            int half = Along.Length;
            var ring = new Vec3[2 * half];
            double front = Front[level] * c.Length, back = Back[level] * c.Length, wide = Wide[level] * (c.HalfWidth - 0.5 * GreatRock.LedgeWide), up = Up[level];
            for (int k = 0; k < 2 * half; k++)
            {
                // Down the side at the larger x, then up the other: the way Loft goes round
                int way = k < half ? 1 : -1, at = k < half ? k : 2 * half - 1 - k;
                double u = Lerp(front, back, Along[at]), out1 = wide * Lerp(Wedge[at], Flatter[at], Square[level]) * (0.95 + 0.09 * U(w, 10 + level / 2, k, SaltGreatRockProw));
                double a = side * Centre(in c) + way * out1, y = HeightAt(w, a, u, up);

                // Below the head it keeps to the outline, and off the ledge
                double over = y - GroundAt(w, a, u), ledge = u < deck.End + 2 ? deck.At(0, side * (c.HalfWidthAt(u) - 0.5 * GreatRock.LedgeWide), Math.Min(u, deck.End)) - GroundAt(w, a, u) : 0;
                if (over < Math.Max(9, ledge + Headroom))
                {
                    double most = (way == side ? LedgeSide(in c, u) : FarSide(in c, u)) - CragArt.Inside, least = -((way == side ? FarSide(in c, u) : LedgeSide(in c, u)) - CragArt.Inside);
                    a = way * Math.Max(Math.Min(least + 0.2, most), Math.Min(most, way * a));
                    y = HeightAt(w, a, u, up);
                }
                ring[k] = At(w, a, y, u);
            }
            return ring;
        }

        private static void AddFace(CragFrame w, int side)
        {
            Crag c = w.Crag;
            double middle = side * Centre(in c), size = c.Height / 52, front = 0.085 * c.Length;
            double Y(double up) => HeightAt(w, middle, front, up);

            // The nose: a great wedge, a ship's bow, out of the face from between the brows down to the moustache
            double brow = Y(0.80), tip = Y(0.575), under = Y(0.545);
            Vec3 bridge = At(w, middle, brow, front - 0.6), point = At(w, middle, tip, front - 6.4 * size);
            Vec3 left = At(w, middle - 2.9 * size, under, front + 1.2), right = At(w, middle + 2.9 * size, under, front + 1.2);
            Vec3 upLeft = At(w, middle - 1.2 * size, brow, front + 1.8), upRight = At(w, middle + 1.2 * size, brow, front + 1.8), low = At(w, middle, under - 0.3, front + 0.4);
            Flat(w.Parts[Rock], bridge, right, point);
            Flat(w.Parts[Rock], bridge, upRight, right);
            Flat(w.Parts[Rock], bridge, point, left);
            Flat(w.Parts[Rock], bridge, left, upLeft);
            Flat(w.Parts[Rock], point, right, low);
            Flat(w.Parts[Rock], point, low, left);

            for (int s = -1; s <= 1; s += 2)
            {
                // The eyes: a pale lid, and under it half an eye that glows
                double x = middle + s * 5.6 * size, y = Y(0.715), at = front - 0.2;
                Fan(w, w.Light ? Snow : GreatRockArt.Extra, x, y, at, 1.9 * size, 1.5 * size, s);
                Fan(w, Rock, x + s * -0.25, y - 0.1, at - 0.12, 0.62 * size, 0.85 * size, s);

                // The brows: bars of snow, low at the nose and high at the temple, which is what makes the scowl
                Bank(w, middle + s * 1.0 * size, Y(0.745), middle + s * 10.4 * size, Y(0.825), front - 1.7 * size, 1.5 * size, 2.6 * size, s);

                // The moustache: from under the nose out and down
                Bank(w, middle + s * 0.2 * size, Y(0.535), middle + s * 9.2 * size, Y(0.455), front - 2.2 * size, 1.9 * size, 2.8 * size, s);
            }

            // The mouth: a short dark line that turns down, and a lip of quartz
            if (w.Light) return;
            for (int s = -1; s <= 1; s += 2)
            {
                Vec3 a = At(w, middle, Y(0.482), front - 0.9), b = At(w, middle + s * 4.0 * size, Y(0.462), front - 0.8);
                var down = new Vec3(0f, (float)(-0.8 * size), 0f);
                Facing(w.Parts[Dark], a, b, a + down);
                Facing(w.Parts[Dark], b, b + down, a + down);
            }
        }

        // Half an ellipse with its flat side up, looking up the hill; its lid is tipped down to the nose
        private static void Fan(CragFrame w, int of, double x, double y, double u, double wide, double high, int s)
        {
            Vec3 Rim(double turn) => At(w, x + wide * Math.Cos(turn), y - high * Math.Sin(turn) + 0.22 * s * wide * Math.Cos(turn), u);
            const int parts = 5;
            Vec3 middle = At(w, x, y, u);
            for (int k = 0; k < parts; k++) Facing(w.Parts[of], middle, Rim(Math.PI * k / parts), Rim(Math.PI * (k + 1) / parts));
        }

        // A bar of snow against the face, from (x0, y0) to (x1, y1), thickest in the middle, standing out by deep
        private static void Bank(CragFrame w, double x0, double y0, double x1, double y1, double u, double thick, double deep, int s)
        {
            int parts = w.Light ? 2 : 4;
            Vec3[] last = null;
            for (int k = 0; k <= parts; k++)
            {
                double t = k / (double)parts, fat = thick * (0.45 + 0.9 * Math.Sin(Math.PI * (0.12 + 0.80 * t))), x = Lerp(x0, x1, t), y = Lerp(y0, y1, t) - 0.25 * thick * Math.Sin(Math.PI * t);
                var ring = new[] { At(w, x, y + 0.5 * fat, u + deep), At(w, x, y + 0.42 * fat, u + 0.25 * deep), At(w, x, y - 0.12 * fat, u), At(w, x, y - 0.5 * fat, u + 0.35 * deep), At(w, x, y - 0.4 * fat, u + deep) };
                if (last != null)
                {
                    for (int n = 0; n < 4; n++)
                    {
                        Side(w.Parts[Snow], last[n], ring[n], last[n + 1], s);
                        Side(w.Parts[Snow], ring[n], ring[n + 1], last[n + 1], s);
                    }
                }
                if (k == 0 || k == parts) for (int n = 1; n < 4; n++) Side(w.Parts[Snow], ring[0], k == 0 ? ring[n] : ring[n + 1], k == 0 ? ring[n + 1] : ring[n], s);
                last = ring;
            }
        }

        private static void Side(ArtPart part, Vec3 a, Vec3 b, Vec3 c, int s) => Flat(part, a, s > 0 ? b : c, s > 0 ? c : b);

        // The face a, b, c, turned to look up the hill whichever way round it is given
        private static void Facing(ArtPart part, Vec3 a, Vec3 b, Vec3 c)
        {
            bool up = Vec3.Cross(b - a, c - a).Z < 0f;
            Flat(part, a, up ? b : c, up ? c : b);
        }

        #endregion
    }
}
