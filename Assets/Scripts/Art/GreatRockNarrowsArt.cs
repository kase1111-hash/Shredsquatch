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
    ///
    /// The wall on the rider's right has more to look at on its inner side (Cuts): a chimney, a corner like an open book and a thin crack, one below the other, and
    /// further down a moat, where the snow at the wall's foot stops short of it. All of it is cut inwards: the solid is the same smooth skin as ever.
    /// </summary>
    public static class GreatRockNarrowsArt
    {
        public const int SaltGreatRockNarrows = 548;

        /// <summary>A stuck boulder's underside is at least this high over the snow (m).</summary>
        public const double Clear = 12.5;

        // The stripes, metres under the line the walls' tops follow
        private static readonly double[] Beds = { 0, 2.6, 4.0, 7.2, 9.0, 13, 15, 19.5, 21.5, 26, 40 }, BedsLight = { 0, 4, 9, 15, 21.5, 40 };

        /// <summary>What is cut into the inner side of the wall on the rider's right, down the canyon.</summary>
        public enum CutKind { Chimney, Book, Crack }

        /// <summary>One cut: how far down the wall its middle is (a share of the rock's length), how wide it is to each side and how deep (m).</summary>
        public readonly struct Cut
        {
            public readonly CutKind Kind;
            public readonly double At, Half, Deep;

            public Cut(CutKind kind, double at, double half, double deep)
            {
                Kind = kind;
                At = at;
                Half = half;
                Deep = deep;
            }
        }

        public static readonly Cut[] Cuts =
        {
            new Cut(CutKind.Chimney, 0.275, 0.5, 2.0), new Cut(CutKind.Book, 0.425, 1.6, 1.6), new Cut(CutKind.Crack, 0.575, 0.13, 1.3)
        };

        /// <summary>The moat at the foot of the same wall: from here to there down it (shares of the rock's length).</summary>
        public const double MoatFrom = 0.66, MoatTo = 0.79;

        /// <summary>
        /// What is dark inside the cuts and the moat has a place of its own in the frame's parts, after the crystals. Without it, as on light settings,
        /// they are of the wall's own darker rock.
        /// </summary>
        public const int Gap = GreatRockArt.Extra + 1;

        // The leg with the cuts, the keys of its stations at them, and how close the wall's other stations may come to one of these (m)
        private const int CutLeg = 1, CutKey = 900, MoatKey = 940;
        private const double CutRoom = 1.6;

        // From this far over the snow to this the walls come to lean (m)
        private const double LeanFrom = 9, LeanTo = 17;

        // The rock's usual place behind the outline (m): the cuts' depths are measured from it
        private const double Face = 1.0;

        // The moat: the rock's foot stands this far in, the snow's rim is this high and has its crest this far in, and its floor lies this high over the snow, or the two would flicker (m)
        private const double MoatBack = 1.9, RimHigh = 0.55, RimIn = 0.40, RimFoot = 0.54, FloorUp = 0.16;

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

        internal static void AddSolids(CragFrame w, RockFaceArt.Built built)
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

        internal static void AddLook(CragFrame w)
        {
            for (int k = 0; k < 2; k++)
            {
                CragFrame leg = w.Leg(k);
                int inner = k == 0 ? 1 : -1;
                bool cut = k == CutLeg;
                AddWall(leg, inner, cut);
                if (cut) AddMoat(leg, inner);
                else AddDrift(leg);
                if (!w.Light) AddCrystals(leg, inner, cut);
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

        // One wall: a curtain down either side and a roof between them. inner: the side the canyon is on, which has the cuts if it has any
        private static void AddWall(CragFrame w, int inner, bool cut)
        {
            Crag c = w.Crag;
            double step = w.Light ? 13 : 6.6, from = CragArt.NoseSnow - 0.6, to = c.Length - 0.7;
            int rows = (int)Math.Ceiling((to - from) / step);
            double[] beds = w.Light ? BedsLight : Beds;
            var right = new List<CragDeckArt.Station>();
            var left = new List<CragDeckArt.Station>();
            var middle = new List<(double U, Vec3 At)>();
            for (int r = 0; r <= rows; r++)
            {
                double u = from + (to - from) * (r + (r > 0 && r < rows ? 0.4 * (U(w, 7, r, SaltGreatRockNarrows) - 0.5) : 0)) / rows, tall = Math.Max(0.3, Tall(w, u));
                CragDeckArt.Station one = Stand(w, 1, inner, u, tall, r), two = Stand(w, -1, inner, u, tall, 300 + r);
                right.Add(one);
                left.Add(two);
                middle.Add((u, At(w, 0, Math.Max(one.Top, two.Top) + Math.Min(1.6, 0.2 * c.HalfWidthAt(u)) + 0.2, u)));
            }
            if (cut) AddMarks(w, inner > 0 ? right : left, inner);
            AddRoof(w, right, middle, beds, 1);
            AddRoof(w, left, middle, beds, -1);

            left.Reverse();
            AddSide(w, right, beds, cut && inner > 0);
            AddSide(w, left, beds, cut && inner < 0);
        }

        // Half of a wall's roof: from the edge over one side up to the line along its middle, whichever of the two has its next station sooner
        private static void AddRoof(CragFrame w, List<CragDeckArt.Station> side, List<(double U, Vec3 At)> middle, double[] beds, int to)
        {
            Vec3 Edge(int n) => CragDeckArt.Out(w, side[n], InsetAt(w, 0, side[n], beds), side[n].Top);
            Vec3 edge = Edge(0);
            int i = 0, j = 0;
            while (i + 1 < side.Count || j + 1 < middle.Count)
            {
                bool along = j + 1 == middle.Count || i + 1 < side.Count && (to > 0 ? side[i + 1].U <= middle[j + 1].U : side[i + 1].U < middle[j + 1].U);

                // Snow only where it can lie: the way up from the point and down to the foot is too steep
                double u = Math.Max(side[along ? i + 1 : i].U, middle[along ? j : j + 1].U);
                bool bare = u < 28 || u > w.Crag.Length - 15;
                Vec3 top = middle[j].At, next = along ? Edge(i + 1) : middle[j + 1].At;
                if (to > 0) Lay(w, edge, top, next, Rock, bare);
                else Lay(w, top, edge, next, Rock, bare);
                if (along)
                {
                    edge = next;
                    i++;
                }
                else j++;
            }
        }

        // The inner side's stations with those for the cuts and the moat among them, down the wall
        private static void AddMarks(CragFrame w, List<CragDeckArt.Station> side, int inner)
        {
            double length = w.Crag.Length, moatFrom = MoatFrom * length + 1, moatTo = MoatTo * length - 1;
            side.RemoveAll(s =>
            {
                foreach (Cut cut in Cuts) if (Math.Abs(s.U - cut.At * length) < cut.Half + CutRoom) return true;
                return Math.Abs(s.U - moatFrom) < CutRoom || Math.Abs(s.U - moatTo) < CutRoom;
            });
            for (int n = 0; n < side.Count; n++)
            {
                CragDeckArt.Station s = side[n];
                if (s.U < moatFrom || s.U > moatTo) continue;
                s.Under = 1;
                side[n] = s;
            }
            for (int n = 0; n < Cuts.Length; n++)
            {
                // Both edges of a cut have the same layers
                for (int e = -1; e <= 1; e += 2) side.Add(Mark(Cuts[n].At * length + e * Cuts[n].Half, CutKey + n, 0));
            }
            side.Add(Mark(moatFrom, MoatKey, 1));
            side.Add(Mark(moatTo, MoatKey + 1, 1));
            side.Sort((a, b) => a.U.CompareTo(b.U));

            CragDeckArt.Station Mark(double u, int key, double under)
            {
                CragDeckArt.Station s = Stand(w, inner, inner, u, Math.Max(0.3, Tall(w, u)), key);
                s.Under = under;
                return s;
            }
        }

        // One side's curtain, in as many pieces as the cuts leave of it, with the cuts between them
        private static void AddSide(CragFrame w, List<CragDeckArt.Station> round, double[] beds, bool cut)
        {
            Func<int, int> of = l => l % 2 == 1 ? Dark : Rock;
            Func<CragDeckArt.Station, int, double> inset = (s, l) => InsetAt(w, l, in s, beds);
            if (!cut)
            {
                CragDeckArt.Curtain(w, round, beds, of, inset);
                return;
            }

            int from = 0;
            for (int n = 0; n + 1 < round.Count; n++)
            {
                if (round[n].Key != round[n + 1].Key) continue;
                CragDeckArt.Curtain(w, round.GetRange(from, n + 1 - from), beds, of, inset);
                AddCut(w, round[n], round[n + 1], beds, inset, Cuts[round[n].Key - CutKey]);
                from = n + 1;
            }
            CragDeckArt.Curtain(w, round.GetRange(from, round.Count - from), beds, of, inset);
        }

        // The inside of a cut, from one of its edges to the other: two sides and, but for the corner like a book, a back
        private static void AddCut(CragFrame w, CragDeckArt.Station a, CragDeckArt.Station b, double[] beds, Func<CragDeckArt.Station, int, double> inset, Cut cut)
        {
            int gap = w.Parts.Length > Gap ? Gap : Dark, way = b.U > a.U ? 1 : -1;
            bool book = cut.Kind == CutKind.Book;

            // Its sides are a little off square, so that none of their faces is edge on from above
            double square = book ? cut.Half : Math.Min(0.04, 0.4 * cut.Half);
            CragDeckArt.Station near = a, far = b;
            near.U += way * square;
            far.U -= way * square;

            // Of the two sides a rider sees into the lower one. The book's are two pages, one of each kind of rock; the others are dark all through
            double foot = a.Foot + Sink;
            int lower = book ? Dark : gap, upper = book ? Rock : gap;
            AddJamb(w, a, near, beds, inset, cut.Deep, foot, a.U > b.U ? lower : upper, true);
            AddJamb(w, b, far, beds, inset, cut.Deep, foot, a.U > b.U ? upper : lower, false);
            if (book) return;

            double[] over = { a.Top - foot, LeanTo, LeanFrom, 0, -Sink };
            Vec3 lastNear = default, lastFar = default;
            for (int n = 0; n < over.Length; n++)
            {
                double y = foot + Math.Min(over[n], a.Top - foot);
                Vec3 one = Inmost(w, near, y, cut.Deep, foot), two = Inmost(w, far, y, cut.Deep, foot);
                if (n > 0)
                {
                    Flat(w.Parts[gap], lastNear, lastFar, one);
                    Flat(w.Parts[gap], lastFar, two, one);
                }
                lastNear = one;
                lastFar = two;
            }
        }

        // A side of a cut: from the wall's own edge at one station in to the cut's inmost line at the other
        private static void AddJamb(CragFrame w, in CragDeckArt.Station edge, in CragDeckArt.Station inmost, double[] beds, Func<CragDeckArt.Station, int, double> inset, double deep, double foot, int of, bool first)
        {
            var profile = new Vec3[2 * beds.Length - 1];
            CragDeckArt.Profile(w, in edge, beds, inset, false, profile);

            // A point more on it wherever the inmost line bends, or the two sides would not meet there
            var points = new List<Vec3> { profile[0] };
            for (int n = 1; n < profile.Length; n++)
            {
                Vec3 from = profile[n - 1], to = profile[n];
                foreach (double bend in new[] { foot + LeanTo, foot + LeanFrom })
                {
                    if (from.Y - bend > 0.05 && bend - to.Y > 0.05) points.Add(Vec3.Lerp(from, to, (float)((from.Y - bend) / (from.Y - to.Y))));
                }
                points.Add(to);
            }
            for (int n = 0; n + 1 < points.Count; n++)
            {
                Vec3 a = points[n], b = points[n + 1];
                Vec3 c = Inmost(w, inmost, a.Y, deep, foot), d = Inmost(w, inmost, b.Y, deep, foot);
                Flat(w.Parts[of], a, first ? c : b, first ? b : c);
                Flat(w.Parts[of], c, first ? d : b, first ? b : d);
            }
        }

        // The inmost line of a cut at height y: it leans as the wall does, high in the canyon out over the way
        private static Vec3 Inmost(CragFrame w, in CragDeckArt.Station s, double y, double deep, double foot)
        {
            return CragDeckArt.Out(w, s, Face + deep + Lean(s.Bulge, y - foot), y);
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
            double over = Math.Min(s.Base - 0.5 * (beds[layer] + beds[layer + 1]) - (s.Foot + Sink), s.Top - s.Foot - Sink), inset = Inset(w, layer, s.Key, s.Bulge, over);

            // Behind the moat whatever rock comes down to the snow stands back from it
            if (s.Under > 0 && s.Base - beds[layer + 1] - (s.Foot + Sink) < 1.5) inset = Math.Max(inset, MoatBack);
            return Math.Min(Math.Abs(s.A), inset);      // no further than the middle, by the point and the foot
        }

        // How far in from the outline the rock is, over metres above the snow: at a rider's height always inside; high in the canyon it leans out over the way by up to 2 m
        private static double Inset(CragFrame w, int layer, int key, double bulge, double over)
        {
            return (layer % 2 == 1 ? 1.0 : 0.4) + 0.9 * U(w, 20 + layer, key, SaltGreatRockNarrows) + Lean(bulge, over);
        }

        private static double Lean(double bulge, double over) => Math.Max(0, Math.Min(1, (over - LeanFrom) / (LeanTo - LeanFrom))) * (bulge > 0 ? -2.6 : 0.8);

        /// <summary>
        /// The drift round the wall that has the moat, and the moat: the drift stops short of the rock there, with a rim of snow no higher than the drift,
        /// a steep inner side and a dark floor in under the rock's foot. The snow itself is not cut: whoever rides over it feels nothing.
        /// </summary>
        private static void AddMoat(CragFrame w, int inner)
        {
            double from = MoatFrom * w.Crag.Length, to = MoatTo * w.Crag.Length, open = w.Light ? 3 : 1.5;
            AddDrift(w, (a, u) => a * inner > 0 && u > from - open && u < to + open ? 0 : double.MaxValue);

            int gap = w.Parts.Length > Gap ? Gap : Dark, rows = Math.Max(3, (int)Math.Ceiling((to - from) / (w.Light ? 4 : 2)));
            var last = new Vec3[5];
            var next = new Vec3[5];
            for (int r = 0; r <= rows; r++)
            {
                double u = Lerp(from, to, r / (double)rows), half = w.Crag.HalfWidthAt(u), t = Math.Max(0, Math.Min(1, Math.Min(u - from, to - u) / 2));
                double high = RimHigh * (0.8 + 0.2 * U(w, 80, r, SaltGreatRockNarrows)) * (0.55 + 0.45 * t);
                Vec3 Point(double inset, double up)
                {
                    double a = inner * (half - inset);
                    return At(w, a, GroundAt(w, a, u) + up, u);
                }
                next[0] = Point(0, -0.04);
                next[1] = Point(Lerp(MoatBack, RimIn, t), high);
                next[2] = Point(Lerp(MoatBack + 0.05, RimFoot, t), Lerp(high, FloorUp, t));
                next[3] = Point(MoatBack + 0.1, FloorUp);
                next[4] = Point(MoatBack - 0.12, FloorUp + 0.55);
                if (r > 0)
                {
                    for (int k = 0; k < (w.Light ? 3 : 4); k++)
                    {
                        int of = k < 2 ? Snow : gap;
                        Flat(w.Parts[of], last[k], inner > 0 ? last[k + 1] : next[k], inner > 0 ? next[k] : last[k + 1]);
                        Flat(w.Parts[of], last[k + 1], inner > 0 ? next[k + 1] : next[k], inner > 0 ? next[k] : next[k + 1]);
                    }
                }
                Vec3[] swap = last;
                last = next;
                next = swap;
            }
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
        private static void AddCrystals(CragFrame w, int inner, bool cut)
        {
            Crag c = w.Crag;
            for (int n = 0; n < 5; n++)
            {
                double u = c.Length * (0.20 + 0.15 * n) + 5 * (U(w, 60, n, SaltGreatRockNarrows) - 0.5);

                // None in the moat
                if (cut && u > (MoatFrom - 0.03) * c.Length && u < (MoatTo + 0.03) * c.Length) u = (n < 4 ? MoatFrom - 0.03 : MoatTo + 0.03) * c.Length;
                double half = c.HalfWidthAt(u);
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
