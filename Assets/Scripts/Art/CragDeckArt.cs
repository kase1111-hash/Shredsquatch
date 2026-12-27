using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What all rock that is ridden has in common (CragDeck): the snow on its top, out over the edge of the rock and drawn
    /// just as it is ridden, with a rim of bare stone along its edges, so that it is seen from uphill, white on white as it is; the curtain of layered rock that hangs from it down into the snow;
    /// and the solid under it, whose roof stays well below the deck so that a board never touches it.
    /// </summary>
    internal static class CragDeckArt
    {
        /// <summary>The snow on a deck is this thick at its edge (m): the skirt of the ridden surface.</summary>
        public const double Skirt = 0.66;

        /// <summary>
        /// The solid's roof lies this far under the deck, out of the ball RiderRelocation.Reach round a rider who gets up on it, and its walls this far
        /// inside the outline (m).
        /// </summary>
        public const double SolidUnder = 0.62, SolidIn = 0.15;

        /// <summary>The rim of bare stone along the end of a deck, and along its sides (m).</summary>
        public const double Strip = 1.1, Rim = 0.75;

        // The rim begins this far down, where the deck has come out of the snow (m)
        private const double RimFrom = 5;

        // The rock's top edge is up inside the snow's skirt
        private const double Tucked = 0.42;

        /// <summary>A place on a curtain: where it stands, which way out is, and from where to where it hangs. The layers are counted down from Base.</summary>
        public struct Station
        {
            public double A, U, OutA, OutU, Top, Foot, Base;
            public int Key;

            /// <summary>For the caller's own use: 1 on a side that bulges; and 1 where the rock's foot is eaten away behind a gap in the snow.</summary>
            public double Bulge, Under;
        }

        #region The deck

        // Where along a stretch of deck its rows stand: at its ends, wherever its edges bend, close together where it still leans with the snow or curves
        private static List<double> Rows(CragFrame w, CragDeck deck, int k)
        {
            CragDeck.Flight f = deck.Flights[k];
            double step = f.Bend > 0 ? 2.6 : w.Light ? 11 : 6;
            var rows = new List<double> { f.From, f.To };
            foreach (double at in new[] { w.Crag.Shoulder, w.Crag.Hip, f.To - Strip }) if (at > f.From + 0.3 && at < f.To - 0.3) rows.Add(at);
            if (k == 0) for (double u = w.Light ? 3 : 1.8; u <= CragDeck.Blend + 0.01; u += w.Light ? 3 : 1.8) rows.Add(u);
            rows.Sort();
            for (int r = rows.Count - 1; r > 0; r--)
            {
                double gap = rows[r] - rows[r - 1];
                int parts = (int)Math.Ceiling(gap / step);
                for (int n = parts - 1; n > 0; n--) rows.Insert(r, rows[r - 1] + gap * n / parts);
            }
            return rows;
        }

        /// <summary>
        /// Adds the deck: to be ridden to cap, and to be seen to the frame's parts, of snow but for its rim, which is of stone. Either is left out where
        /// cap or the parts are null. From iceFrom to iceTo metres down its first stretch, between the rims, it is ridden to ice instead, and has no snow on it:
        /// the stone shows there, for whoever asks to lay ice over (icePart in its place, if it is not null).
        /// </summary>
        public static void AddDeck(CragFrame w, CragDeck deck, List<Vec3> cap, int stone, List<Vec3> ice = null, double iceFrom = 0, double iceTo = 0, ArtPart icePart = null)
        {
            ArtPart bare = w.Parts?[stone], white = w.Parts?[Snow];
            for (int k = 0; k < deck.Flights.Count; k++)
            {
                List<double> rows = Rows(w, deck, k);
                bool icy = k == 0 && ice != null && iceTo > iceFrom;
                if (icy) CutRows(rows, iceFrom, iceTo);
                double strip = deck.Flights[k].To - Strip - 0.01;
                for (int r = 0; r + 1 < rows.Count; r++)
                {
                    double u0 = rows[r], u1 = rows[r + 1];
                    ArtPart part = u0 > strip ? bare : white;
                    bool rim = k > 0 || u0 > RimFrom;
                    for (int c = 0; c < 4; c++)
                    {
                        Vec3 a = Top(w, deck, k, c, u0), b = Top(w, deck, k, c + 1, u0), d = Top(w, deck, k, c, u1), e = Top(w, deck, k, c + 1, u1);
                        ArtPart of = rim && (c == 0 || c == 3) ? bare : part;
                        List<Vec3> ridden = cap;
                        if (icy && (c == 1 || c == 2) && u0 > iceFrom - 0.01 && u1 < iceTo + 0.01)
                        {
                            of = icePart ?? bare;
                            ridden = ice;
                        }
                        Both(of, ridden, a, d, b);
                        Both(of, ridden, b, d, e);
                    }

                    // The skirt: down both sides
                    Hang(part, cap, Top(w, deck, k, 4, u0), Top(w, deck, k, 4, u1));
                    Hang(part, cap, Top(w, deck, k, 0, u1), Top(w, deck, k, 0, u0));
                }
                double from = deck.Flights[k].From, to = deck.Flights[k].To;
                for (int c = 0; c < 2; c++) Hang(bare, cap, Top(w, deck, k, 4 - 2 * c, to), Top(w, deck, k, 2 - 2 * c, to));
                if (k > 0) for (int c = 0; c < 2; c++) Hang(white, cap, Top(w, deck, k, 2 * c, from), Top(w, deck, k, 2 * c + 2, from));
            }
        }

        // A row at each end of the ice, in place of any that all but stands there
        private static void CutRows(List<double> rows, double from, double to)
        {
            rows.RemoveAll(u => Math.Abs(u - from) < 0.4 || Math.Abs(u - to) < 0.4);
            rows.Add(from);
            rows.Add(to);
            rows.Sort();
        }

        // Column c of 0 to 4: an edge, the inside of its rim, the middle, and so to the other edge
        private static Vec3 Top(CragFrame w, CragDeck deck, int k, int c, double u)
        {
            double left = deck.Left(u), right = deck.Right(u), a = c == 0 ? left : c == 1 ? left + Rim : c == 2 ? 0.5 * (left + right) : c == 3 ? right - Rim : right;
            return At(w, a, deck.At(k, a, u), u);
        }

        private static void Both(ArtPart part, List<Vec3> cap, Vec3 a, Vec3 b, Vec3 c)
        {
            if (Vec3.Cross(b - a, c - a).Length < 0.02f) return;
            if (part != null) Flat(part, a, b, c);
            if (cap == null) return;
            cap.Add(a);
            cap.Add(b);
            cap.Add(c);
        }

        /// <summary>
        /// Bars of bare stone across a stretch of deck, bent like arrows down the hill: this top is for riding. From from metres down, spacing apart, wide metres to each side of the deck's middle.
        /// </summary>
        public static void Arrows(CragFrame w, CragDeck deck, int k, double from, double spacing, int count, double wide, int stone)
        {
            const double thick = 2.2, over = 0.06;
            for (int n = 0; n < count; n++)
            {
                double u = from + n * spacing, tip = u + 1.2 * wide, middle = 0.5 * (deck.Left(u) + deck.Right(u));
                Vec3 Point(double a, double down) => At(w, middle + a, deck.At(k, middle + a, down) + over, down);
                Vec3 inner = Point(0, tip), outer = Point(0, tip + thick);
                foreach (int side in new[] { -1, 1 })
                {
                    Vec3 end = Point(side * wide, u), below = Point(side * wide, u + thick);
                    Flat(w.Parts[stone], side > 0 ? inner : end, side > 0 ? outer : below, side > 0 ? end : inner);
                    Flat(w.Parts[stone], side > 0 ? end : inner, side > 0 ? outer : below, side > 0 ? below : outer);
                }
            }
        }

        // The upright edge below a to b, seen from the side that is on the right of one who goes from a to b looking the other way: out of the rock, as AddDeck goes round it
        private static void Hang(ArtPart part, List<Vec3> cap, Vec3 a, Vec3 b)
        {
            var down = new Vec3(0f, (float)-Skirt, 0f);
            Both(part, cap, a, b, a + down);
            Both(part, cap, b, b + down, a + down);
        }

        #endregion

        #region The rock under it

        /// <summary>
        /// The stations round stretch k of a deck that is as wide as its rock: down the side at the larger x, across the end and up the other side. Its top
        /// is the deck's own edge; its foot is under the snow, or under the next stretch.
        /// </summary>
        public static List<Station> Round(CragFrame w, CragDeck deck, int k, int salt, double step)
        {
            var round = new List<Station>();
            CragDeck.Flight f = deck.Flights[k];

            // The next stretch begins a little inside this one's end, so that no gap shows at the step
            double from = k == 0 ? 0 : f.From - 0.9;
            int count = Math.Max(3, (int)Math.Ceiling((f.To - from) / (w.Light ? 2 * step : step)));
            var at = new double[count + 1];
            for (int n = 0; n <= count; n++) at[n] = from + (f.To - from) * (n + (n > 0 && n < count ? 0.5 * (U(w, 40 + k, n, salt) - 0.5) : 0)) / count;
            for (int n = 0; n <= count; n++) round.Add(Side(w, deck, k, 1, at[n], n == count, 1000 * k + n));

            int across = w.Light ? 2 : Math.Max(3, (int)Math.Round((deck.Right(f.To) - deck.Left(f.To)) / step));
            for (int n = 1; n < across; n++)
            {
                double a = Lerp(deck.Right(f.To), deck.Left(f.To), (n + 0.4 * (U(w, 50 + k, n, salt) - 0.5)) / across), y = deck.At(k, a, f.To);
                double foot = k + 1 < deck.Flights.Count ? deck.At(k + 1, a, f.To) - 0.5 : GroundAt(w, a, f.To) - Sink;
                round.Add(new Station { A = a, U = f.To, OutU = 1, Top = y - Tucked, Foot = Math.Min(foot, y - Tucked), Base = Beds(deck, f.To), Key = 1000 * k + 400 + n });
            }
            for (int n = count; n >= 0; n--) round.Add(Side(w, deck, k, -1, at[n], n == count, 1000 * k + 700 + n));
            return round;
        }

        // The beds of the rock lie as the uppermost stretch of the deck does, through all the steps below it
        private static double Beds(CragDeck deck, double u)
        {
            CragDeck.Flight f = deck.Flights[0];
            return f.Y - f.Fall * u;
        }

        private static Station Side(CragFrame w, CragDeck deck, int k, int side, double u, bool corner, int key)
        {
            double a = side > 0 ? deck.Right(u) : deck.Left(u), y = deck.At(k, a, Math.Max(u, deck.Flights[k].From)) - Tucked, ground = GroundAt(w, a, u);
            return new Station { A = a, U = u, OutA = side, OutU = corner ? 1 : 0, Top = y, Foot = Math.Min(y, ground - Sink), Base = deck.Flights.Count > 1 ? Beds(deck, u) : y, Key = key };
        }

        /// <summary>
        /// Rock in layers between the stations, which go round it so that what is outside lies to the right of one who looks back: layer l hangs from depths[l] to depths[l + 1]
        /// under the stations' Base, and stands inset(l, key) metres in from the outline. of(l) is the kind of rock. Snow lies where a layer stands out under another.
        /// </summary>
        public static void Curtain(CragFrame w, List<Station> round, double[] depths, Func<int, int, double> inset, Func<int, int> of)
        {
            Curtain(w, round, depths, of, (s, l) => inset(l, s.Key), true);
        }

        /// <summary>The same with an inset by station and layer. tuck: the top edge is brought out to the outline, under a deck's skirt.</summary>
        public static void Curtain(CragFrame w, List<Station> round, double[] depths, Func<int, int> of, Func<Station, int, double> inset, bool tuck = false)
        {
            int layers = depths.Length - 1;
            var last = new Vec3[2 * layers + 1];
            var next = new Vec3[2 * layers + 1];
            for (int n = 0; n < round.Count; n++)
            {
                Profile(w, round[n], depths, inset, tuck, next);
                if (n > 0)
                {
                    for (int l = 0; l < 2 * layers; l++)
                    {
                        int kind = of(l / 2);
                        Lay(w, last[l], next[l], last[l + 1], kind, false);
                        Lay(w, next[l], next[l + 1], last[l + 1], kind, false);
                    }
                }
                Vec3[] swap = last;
                last = next;
                next = swap;
            }
        }

        /// <summary>The curtain's edge at one station, from its top down: two points to every layer, 2 * layers + 1 in all, into points.</summary>
        public static void Profile(CragFrame w, in Station s, double[] depths, Func<Station, int, double> inset, bool tuck, Vec3[] points)
        {
            double wave = 0.5 * (U(w, 90, s.Key, CragArt.SaltCragBed) - 0.5);
            points[0] = Out(w, s, tuck ? 0.03 : inset(s, 0), s.Top);
            for (int l = 0; l + 1 < depths.Length; l++)
            {
                double deep = inset(s, l);
                points[2 * l + 1] = Out(w, s, deep, l == 0 ? s.Top : Clamp(s, s.Base - depths[l] + wave));
                points[2 * l + 2] = Out(w, s, deep, Clamp(s, s.Base - depths[l + 1] + wave));
            }
        }

        private static double Clamp(in Station s, double y) => Math.Max(s.Foot, Math.Min(s.Top, y));

        public static Vec3 Out(CragFrame w, in Station s, double inset, double y) => At(w, s.A - s.OutA * inset, y, s.U - s.OutU * inset);

        #endregion

        /// <summary>
        /// Adds the body under a deck to solid: a skin that begins under the snow at the upper end, so that no edge of it looks up the hill, and
        /// is closed all round but underneath, 2 m down.
        /// </summary>
        public static void AddDeckSolid(CragFrame w, CragDeck deck, List<Vec3> solid)
        {
            Vec3[] last = null;
            for (int k = 0; k < deck.Flights.Count; k++)
            {
                CragDeck.Flight f = deck.Flights[k];
                double from = k == 0 ? 0 : f.From - SolidIn, to = f.To - SolidIn;
                var rows = new List<double> { from, to };
                if (k == 0) rows.Add(2.5);

                // Not close under a step, where the walls stand a little further in and would come out again too fast
                foreach (double at in new[] { w.Crag.Shoulder, w.Crag.Hip }) if (at > from + (k > 0 ? 3 : 0.5) && at < to - 0.5) rows.Add(at);
                rows.Sort();
                for (int r = rows.Count - 1; r > 0; r--)
                {
                    double gap = rows[r] - rows[r - 1];
                    int parts = (int)Math.Ceiling(gap / 6);
                    for (int n = parts - 1; n > 0; n--) rows.Insert(r, rows[r - 1] + gap * n / parts);
                }
                for (int r = 0; r < rows.Count; r++)
                {
                    Vec3[] row = SolidRow(w, deck, k, rows[r], r == 0 && k == 0, r == 0 && k > 0 ? 0.02 : 0);
                    if (last != null) Skin(solid, last, row);
                    last = row;
                }
            }

            // The end
            Shut(solid, last);
        }

        // Down one side and up over the roof to the other: foot, edge, middle, edge, foot, from the larger x. inward: the edges stand this much further in, so that
        // where a stretch begins under the end of the one before, the step between the two has sides and the skin is whole
        private static Vec3[] SolidRow(CragFrame w, CragDeck deck, int k, double u, bool first, double inward)
        {
            double at = Math.Max(u, deck.Flights[k].From), right = deck.Right(u) - SolidIn, left = deck.Left(u) + SolidIn, middle = 0.5 * (left + right);
            double Foot(double a) => GroundAt(w, a, u) - 2;
            double Roof(double a) => first ? Foot(a) : Math.Max(Foot(a) + 0.3, deck.At(k, a, at) - SolidUnder);
            return new[] { At(w, right, Foot(right), u), At(w, right - inward, Roof(right), u), At(w, middle, Roof(middle), u), At(w, left + inward, Roof(left), u), At(w, left, Foot(left), u) };
        }

        /// <summary>The faces between two rows of points, each from the larger x to the smaller, the second further down the hill.</summary>
        public static void Skin(List<Vec3> solid, Vec3[] upper, Vec3[] lower)
        {
            for (int n = 0; n + 1 < upper.Length; n++)
            {
                Tri(solid, upper[n], upper[n + 1], lower[n]);
                Tri(solid, lower[n], upper[n + 1], lower[n + 1]);
            }
        }

        /// <summary>Closes the lower end of what Skin made: a fan that faces down the hill.</summary>
        public static void Shut(List<Vec3> solid, Vec3[] row)
        {
            for (int n = 1; n + 1 < row.Length; n++) Tri(solid, row[0], row[n], row[n + 1]);
        }

        public static void Tri(List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c)
        {
            if (Vec3.Cross(b - a, c - a).Length < 1e-4f) return;
            solid.Add(a);
            solid.Add(b);
            solid.Add(c);
        }
    }
}
