using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The mountain over a mine shaft (MineMountain), as sections across it from top to notch to top down the hill, laced together. Each
    /// climbs from the snow to the ridge in cliffs with ledges between them, a buttress under every top and a gully under every
    /// notch, and the lesser peaks stand out of its flanks. What looks up holds snow, the more the higher it is. In two halves, so that
    /// they can be spread over frames: what is ridden against first (Body), then what is seen (Look). Engine-free.
    /// </summary>
    public static class MineMountainArt
    {
        /// <summary>The names of its two kinds of rock; its snow is the terrain's (GroundScatter.SnowPart).</summary>
        public const string RockPart = "MinePeak", DarkPart = "MinePeakDark";

        /// <summary>The most triangles it has with the snow slab below it (WindSlabArt), on light settings, and to ride against.</summary>
        public const int Most = 3000, MostLight = 1100, MostSolid = 1300;

        // A section from the ridge (0) out to its foot (1): how far out, and how high (of the ridge). In pairs: a cliff, then the ledge on top of it
        private static readonly double[] Out = { 0, 0.13, 0.30, 0.37, 0.55, 0.62, 0.80, 0.955, 1 };
        private static readonly double[] Up = { 1, 0.84, 0.70, 0.45, 0.39, 0.25, 0.20, 0.07, 0 };
        private static readonly int[] Full = { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, Fewer = { 0, 2, 3, 5, 6, 8 };

        // The tops of the lesser peaks are corners of this level, on light settings too
        private const int Peaks = 5;

        // Sections no further apart than this (m)
        private const double Step = 5.6, LightStep = 14;

        // The foot of the cliffs is this steep at most over the snow, for each metre in from the edge, from this high up (m)
        private const double FootSteep = 4.0, FootCliff = 3.2;

        private static readonly Finish Stone = new Finish(RockPart, 0.50f, 0.45f, 0.44f), DarkStone = new Finish(DarkPart, 0.33f, 0.28f, 0.31f);

        /// <summary>The first half: what is ridden against, and the snow slab's top to ride on (WindSlabArt). The model is still empty.</summary>
        public static RockFaceArt.Built Body(string name, in BigRide ride, MineShaft shaft)
        {
            var built = new RockFaceArt.Built { Model = new ArtModel { Name = name } };
            built.Solid.Capacity = 3 * MostSolid;
            AddSolid(Frame(in ride, shaft, false), shaft, built.Solid);
            WindSlabArt.AddSurface(shaft, in ride, built.Cap);
            return built;
        }

        /// <summary>The second half: fills the model of what Body gave, in borrowed lists (ArtModel.Release).</summary>
        public static void Look(RockFaceArt.Built built, in BigRide ride, MineShaft shaft, bool light)
        {
            CragFrame w = Frame(in ride, shaft, light);
            var snow = new ArtPart { Name = GroundScatter.SnowPart, Color = new ArtColor(0.95f, 0.97f, 1.00f), Smoothness = 0.3f };
            w.Parts = new[] { AddPart(built.Model, in Stone).Borrow(), AddPart(built.Model, in DarkStone).Borrow(), snow.Borrow() };
            built.Model.Parts.Add(snow);
            AddPeak(w, shaft);
            AddFoot(w, shaft);
            WindSlabArt.Add(built.Model, shaft, in ride, light);
        }

        private static CragFrame Frame(in BigRide ride, MineShaft shaft, bool light)
        {
            Vec3 at = shaft.At(0, 0, 0);
            return new CragFrame
            {
                Crag = MineMountain.Of(in ride), Seed = ride.Id, OriginX = ride.X - at.X, OriginZ = ride.Z - at.Z,
                Ground = (x, z) => shaft.Snow(x - shaft.Ride.X, z - shaft.Ride.Z), Light = light
            };
        }

        private static double R(CragFrame w, int a, int b) => TerrainFeatures.U01(w.Seed, a, b, MineShaftShape.SaltMineMountain);

        private static bool Open(double v) => v < MineShaftShape.Portal - 0.01 || v > MineShaftShape.Exit + 0.01;

        // The sections that keep to their place: the ends, the portals and the ledge between them
        private static bool Fixed(double v)
        {
            return Math.Abs(v - MineShaftShape.Portal) < 0.01 || Math.Abs(v - MineShaftShape.Exit) < 0.01 || v < MineMountain.From + 0.01 || v > MineMountain.To - 0.01;
        }

        // One section wherever the ridge has a corner, and more between them where that is far. ends: at the arms' own spacing (m), or 0 for the same as the rest
        private static List<double> Rows(double step, double ends)
        {
            var rows = new List<double>(64);
            for (int i = 0; i + 1 < MineMountain.Knots; i++)
            {
                double from = MineMountain.Knot(i), to = MineMountain.Knot(i + 1), most = ends > 0 && Open(0.5 * (from + to)) ? ends : step;
                int n = Math.Max(1, (int)Math.Ceiling((to - from) / most - 1e-6));
                for (int k = 0; k < n; k++) rows.Add(from + (to - from) * k / n);
            }
            rows.Add(MineMountain.To);
            return rows;
        }

        #region The rock

        // One section's corners on one side, from the ridge out. room: metres to the nearest section above or below it
        private static Vec3[] Section(CragFrame w, MineShaft shaft, int row, double v, double room, int side)
        {
            bool stays = Fixed(v) || v <= MineMountain.LedgeTo + 0.01;
            double height = w.Crag.Height, crest = MineMountain.Crest(v, height), high = crest, ridge = shaft.Ride.Side * MineMountain.Ridge(v), under = 0;
            if (!stays)
            {
                // Out under a top of the ridge, in under a notch
                under = Math.Max(-1, Math.Min(1, (2 * crest - MineMountain.Crest(v - 7, height) - MineMountain.Crest(v + 7, height)) / 24));
                high += 0.07 * crest * (R(w, row, 1) - 0.5);
            }
            double top = MineMountain.Top(v, crest), rim = Math.Max(top + 0.02, MineMountain.HalfAt(v) - CragArt.Inside);
            int block = Block(w, side, v);
            int[] levels = w.Light ? Fewer : Full;
            int last = Out.Length - 1;
            var line = new Vec3[levels.Length];
            for (int n = 0; n < levels.Length; n++)
            {
                int k = levels[n];
                double a = Out[k], up = Up[k], at = v;
                bool peak = k == Peaks && IsPeak(side * shaft.Ride.Side, v, ref a);
                if (k > 0 && k < last - 1 && !peak)
                {
                    int pair = (k + 1) / 2;
                    a += 0.09 * (R(w, 100 + 10 * pair + side, block) - 0.5) + 0.055 * (R(w, 200 + 10 * k + side, row) - 0.5) + 0.05 * under;
                    up += 0.20 * (R(w, 300 + 10 * pair + side, block) - 0.5) * (1 - up) + 0.03 * (R(w, 400 + 10 * k + side, row) - 0.5) + 0.05 * under;
                    if (!stays) at += 0.45 * Math.Min(room, 8) * (R(w, 500 + 10 * k + side, row) - 0.5);
                }
                else if (k == last - 1) a += 0.02 * (R(w, 200 + 10 * k + side, row) - 0.5);
                a = Math.Max(0, Math.Min(1, a));

                double edge = Math.Min(rim, Math.Max(top + 0.02, MineMountain.HalfAt(at) - CragArt.Inside)), wide = edge - top;
                double u = ridge * (1 - a) + side * (top + wide * a);
                double y = k == last ? 0 : Math.Max(high * Math.Max(0, up), Flank(shaft, side, v, a, wide, high, height));
                if (n == levels.Length - 2) y = Math.Max(y, Math.Min(high, FootCliff));
                line[n] = shaft.At(u, k == last ? shaft.Snow(u, v) - Sink : shaft.Snow(u, at) + y, at);
            }
            return line;
        }

        private static int Block(CragFrame w, int side, double v) => (int)Math.Floor((v + 9 * R(w, side, 2)) / 17);

        // True for the section a lesser peak's top is in, with how far out it is
        private static bool IsPeak(int side, double v, ref double a)
        {
            foreach ((int Side, double V, double Long, double Out, double Up) s in MineMountain.Spurs)
            {
                if (s.Side != side || Math.Abs(v - s.V) > 0.01) continue;
                a = s.Out;
                return true;
            }
            return false;
        }

        // How high the lesser peaks of this flank stand over the snow at a, a share of the wide metres from the ridge to the foot; 0 away from them
        private static double Flank(MineShaft shaft, int side, double v, double a, double wide, double high, double summit)
        {
            double y = 0;
            foreach ((int Side, double V, double Long, double Out, double Up) s in MineMountain.Spurs)
            {
                double along = Math.Abs(v - s.V) / s.Long;
                if (s.Side != side * shaft.Ride.Side || along >= 1) continue;
                y = Math.Max(y, s.Up * summit * (1 - 0.92 * (along + Math.Abs(a - s.Out) * wide / (0.8 * s.Long))));

                // One of them is the end of a ridge that comes down to it from the summit and goes on to the snow
                if (s.V == Spur) y = Math.Max(y, high * (1 - 0.80 * a) * (1 - 0.75 * along));
            }
            return y <= 0 ? 0 : Math.Min(y, FootCliff + FootSteep * wide * (1 - a));
        }

        private const double Spur = 178;

        private static void AddPeak(CragFrame w, MineShaft shaft)
        {
            List<double> rows = Rows(w.Light ? LightStep : Step, 0);
            Vec3[] lastLeft = null, lastRight = null;
            for (int r = 0; r < rows.Count; r++)
            {
                double v = rows[r], room = Math.Min(r == 0 ? 99 : v - rows[r - 1], r + 1 == rows.Count ? 99 : rows[r + 1] - v);
                Vec3[] left = Section(w, shaft, r, v, room, -1), right = Section(w, shaft, r, v, room, 1);
                if (r > 0)
                {
                    bool open = Open(0.5 * (v + rows[r - 1]));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec3[] a = side < 0 ? lastLeft : lastRight, b = side < 0 ? left : right;
                        int block = Block(w, side, v);
                        for (int k = 0; k + 1 < a.Length; k++)
                        {
                            int of = R(w, 600 + 10 * k + side, block) < (k % 2 == 1 ? 0.34 : 0.15) ? Dark : Rock;
                            double snowy = 0.64 - 0.26 * Up[(w.Light ? Fewer : Full)[k]];

                            // Cut the one way and the other in turn
                            if (((r + k) & 1) == 0)
                            {
                                Lay(w, a[k], b[k], b[k + 1], side, of, snowy);
                                Lay(w, a[k], b[k + 1], a[k + 1], side, of, snowy);
                            }
                            else
                            {
                                Lay(w, a[k], b[k], a[k + 1], side, of, snowy);
                                Lay(w, b[k], b[k + 1], a[k + 1], side, of, snowy);
                            }
                        }
                        if (open) AddGorge(w, shaft, r, rows[r - 1], v, a[0], b[0], side);
                    }
                    if (!open)
                    {
                        // The ledge, and nothing where the ridge is an edge
                        Lay(w, lastLeft[0], left[0], right[0], 1, Rock, 0.45);
                        Lay(w, lastLeft[0], right[0], lastRight[0], 1, Rock, 0.45);
                    }
                }
                if (Math.Abs(v - MineShaftShape.Portal) < 0.01) AddHead(w, shaft, v, left[0], right[0], -1);
                if (Math.Abs(v - MineShaftShape.Exit) < 0.01) AddHead(w, shaft, v, left[0], right[0], 1);
                lastLeft = left;
                lastRight = right;
            }
        }

        // The snow blown against its foot, all along the outer side of it
        private static void AddFoot(CragFrame w, MineShaft shaft)
        {
            int rows = (int)Math.Ceiling(w.Crag.Length / (w.Light ? 9 : 4.5));
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 lastIn = default, lastOut = default;
                for (int r = 0; r <= rows; r++)
                {
                    double v = MineMountain.From + w.Crag.Length * r / rows, half = MineMountain.HalfAt(v), inner = Math.Max(MineMountain.Top(v, 0) + 0.1, half - 2.2);
                    double deep = Math.Min(1, 0.4 * (half - inner)) * (0.6 + 1.0 * R(w, 800 + side, r));
                    Vec3 into = shaft.At(side * inner, shaft.Snow(side * inner, v) + deep, v), edge = shaft.At(side * half, shaft.Snow(side * half, v) - 0.04, v);
                    if (r > 0)
                    {
                        Lay(w, lastIn, into, edge, side, Snow, -1);
                        Lay(w, lastIn, edge, lastOut, side, Snow, -1);
                    }
                    lastIn = into;
                    lastOut = edge;
                }
            }
        }

        // As CragParts.Lay, turned outward, with a slope of its own from which snow lies
        private static void Lay(CragFrame w, Vec3 a, Vec3 b, Vec3 c, int side, int of, double snowy)
        {
            if (side < 0)
            {
                Vec3 swap = b;
                b = c;
                c = swap;
            }
            Vec3 n = Vec3.Cross(b - a, c - a);
            Flat(w.Parts[n.Y > snowy * n.Length ? Snow : of], a, b, c);
        }

        #endregion

        #region The gorge

        // The gorge's side over the timbers, from one section to the next: courses of rock, the lowest one standing out over the log
        private static void AddGorge(CragFrame w, MineShaft shaft, int row, double v0, double v1, Vec3 top0, Vec3 top1, int side)
        {
            Vec3 low0 = Sill(shaft, side, v0), low1 = Sill(shaft, side, v1), p0 = low0, p1 = low1;
            const int courses = 3;
            for (int k = 1; k <= courses; k++)
            {
                Vec3 h0 = k == courses ? top0 : Course(w, low0, top0, side, v0, k), h1 = k == courses ? top1 : Course(w, low1, top1, side, v1, k);
                Inward(w, p0, p1, h1, side, (row + k) % 4 == 0 ? Dark : Rock);
                Inward(w, p0, h1, h0, side, (row + 2 * k) % 5 == 0 ? Dark : Rock);
                p0 = h0;
                p1 = h1;
            }
        }

        // Where the rock begins at the top of the timbers, behind their log
        private static Vec3 Sill(MineShaft shaft, int side, double v)
        {
            double u = side * (MineShaftShape.Inner(v) + MineMountain.Behind);
            return shaft.At(u, Math.Max(shaft.Snow(u, v) - Sink, shaft.Top(side, v) - 0.4), v);
        }

        // A corner of the gorge's side between its foot and its top: the courses step back as they rise
        private static Vec3 Course(CragFrame w, Vec3 low, Vec3 top, int side, double v, int course)
        {
            int key = (int)Math.Round(v);
            double t = 0.32 * course + 0.16 * (R(w, 700 + 4 * course + side, key) - 0.5);
            Vec3 m = low + (top - low) * (float)t;
            return new Vec3(m.X - side * (float)(0.06 * (top.Y - low.Y) * (R(w, 720 + 4 * course + side, key) - 0.6)), m.Y, m.Z);
        }

        // The head of the gorge over a portal's beams, up to the ledge: a brow of rock over the beams and a nose over that. face: -1 up the hill, +1 down
        private static void AddHead(CragFrame w, MineShaft shaft, double v, Vec3 topLeft, Vec3 topRight, int face)
        {
            Vec3 left = Sill(shaft, -1, v), right = Sill(shaft, 1, v);
            Vec3 left1 = Course(w, left, topLeft, -1, v, 1), right1 = Course(w, right, topRight, 1, v, 1), left2 = Course(w, left, topLeft, -1, v, 2), right2 = Course(w, right, topRight, 1, v, 2);
            Vec3 low = (left + right) * 0.5f, high = (topLeft + topRight) * 0.5f;
            var brow = new Vec3(low.X, low.Y + 0.35f, low.Z + face * 0.55f);
            var nose = new Vec3(0.5f * (left1.X + right1.X) + 0.6f, 0.5f * (left1.Y + right1.Y) + 0.8f, left1.Z + face * 1.3f);
            var chin = new Vec3(0.5f * (left2.X + right2.X) - 0.9f, 0.5f * (left2.Y + right2.Y) + 0.5f, left2.Z + face * 0.5f);
            var toward = new Vec3(0f, 0f, face);
            Facing(w, left, brow, left1, toward, Rock);
            Facing(w, brow, nose, left1, toward, Dark);
            Facing(w, brow, right, right1, toward, Dark);
            Facing(w, brow, right1, nose, toward, Rock);
            Facing(w, left1, nose, left2, toward, Rock);
            Facing(w, nose, chin, left2, toward, Dark);
            Facing(w, nose, right1, right2, toward, Rock);
            Facing(w, nose, right2, chin, toward, Rock);
            Facing(w, left2, chin, topLeft, toward, Rock);
            Facing(w, chin, high, topLeft, toward, Rock);
            Facing(w, chin, right2, topRight, toward, Dark);
            Facing(w, chin, topRight, high, toward, Rock);

            // The underside of the brow
            Facing(w, left, right, brow, new Vec3(0f, -1f, 0f), Dark);
        }

        private static void Inward(CragFrame w, Vec3 a, Vec3 b, Vec3 c, int side, int of) => Facing(w, a, b, c, new Vec3(-side, 0f, 0f), of);

        // The face a, b, c seen from where toward points
        private static void Facing(CragFrame w, Vec3 a, Vec3 b, Vec3 c, Vec3 toward, int of)
        {
            if (Vec3.Dot(Vec3.Cross(b - a, c - a), toward) < 0) Flat(w.Parts[of], a, c, b);
            else Flat(w.Parts[of], a, b, c);
        }

        #endregion

        #region The solid

        // As a crag's (CragParts.AddSolid): the arms climb out of the snow as a keel, so that nobody meets an edge head on
        private const double Keel = 0.50, KeelSide = 0.30, SolidRow = 10, SolidEnds = 4;

        /// <summary>What is ridden into: the mountain's own shape without its ledges, upright round the foot, open over the gorge and shut over the tunnel.</summary>
        private static void AddSolid(CragFrame w, MineShaft shaft, List<Vec3> solid)
        {
            // Its outline has corners of its own, where it is widest first and last
            List<double> rows = Rows(SolidRow, SolidEnds);
            rows.Add(MineMountain.From + w.Crag.Shoulder);
            rows.Add(MineMountain.From + w.Crag.Hip);
            rows.Sort();

            Vec3[] lastLeft = null, lastRight = null;
            for (int r = 0; r < rows.Count; r++)
            {
                double v = rows[r];
                Vec3[] left = Rib(w, shaft, v, -1), right = Rib(w, shaft, v, 1);
                if (r > 0)
                {
                    bool open = Open(0.5 * (v + rows[r - 1]));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec3[] a = side < 0 ? lastLeft : lastRight, b = side < 0 ? left : right;
                        for (int k = 0; k + 1 < a.Length; k++) Quad(solid, a[k], b[k], b[k + 1], a[k + 1], new Vec3(side, 0.3f, 0f));
                        if (open) Quad(solid, Sill(shaft, side, rows[r - 1]), Sill(shaft, side, v), b[0], a[0], new Vec3(-side, 0f, 0f));
                    }
                    if (!open) Quad(solid, lastLeft[0], left[0], right[0], lastRight[0], Vec3.Up);
                }
                int face = Math.Abs(v - MineShaftShape.Portal) < 0.01 ? -1 : Math.Abs(v - MineShaftShape.Exit) < 0.01 ? 1 : 0;
                if (face != 0) Quad(solid, Sill(shaft, -1, v), Sill(shaft, 1, v), right[0], left[0], new Vec3(0f, 0f, face));
                lastLeft = left;
                lastRight = right;
            }
        }

        // From the ridge down to under the snow
        private static Vec3[] Rib(CragFrame w, MineShaft shaft, double v, int side)
        {
            double end = Math.Min(v - MineMountain.From, 2 * (MineMountain.To - v)), crest = MineMountain.Crest(v, w.Crag.Height), top = MineMountain.Top(v, crest);
            double wide = Math.Max(0.02, MineMountain.HalfAt(v) - top), high = Math.Min(crest, Math.Max(0.7, Keel * end * (1 + 0.1 * end)));
            double wall = Math.Min(high, Math.Min(CragArt.Upright, KeelSide * end + 0.35 * Math.Max(0, end - 4)));
            Vec3 P(double a, double y)
            {
                double u = shaft.Ride.Side * MineMountain.Ridge(v) * (1 - a) + side * (top + wide * a);
                return shaft.At(u, shaft.Snow(u, v) + y, v);
            }
            Vec3 Lean(double a, double up) => P(a, Math.Max(wall, Math.Max(up * high, Flank(shaft, side, v, a, wide, high, w.Crag.Height))));
            return new[] { P(0, high), Lean(0.34, 0.55), Lean(Out[Peaks], 0.31), Lean(0.92, 0.13), P(1, wall), P(1, -2) };
        }

        private static void Quad(List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            Tri(solid, a, b, c, outward);
            Tri(solid, a, c, d, outward);
        }

        private static void Tri(List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c, Vec3 outward)
        {
            Vec3 n = Vec3.Cross(b - a, c - a);
            if (n.Length < 1e-4f) return;
            bool flip = Vec3.Dot(n, outward) < 0;
            solid.Add(a);
            solid.Add(flip ? c : b);
            solid.Add(flip ? b : c);
        }

        #endregion
    }
}
