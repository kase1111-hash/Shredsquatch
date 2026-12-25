using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// One chunk's piece of an ice river, for IceRiverArt to build: v metres into the section from From to To (whole cells of the snow's
    /// grid). Its own space has x from the middle of the lane, z from the middle of the chunk (Middle, a course z), and y from the section's plain slope there.
    /// </summary>
    public readonly struct RiverStretch
    {
        public readonly int Seed, Cycle, Lane;
        public readonly double From, To, Middle;
        public readonly bool Light;
        private readonly double _start, _drop, _plain;

        /// <summary>plain: how high over the course's own line the mountain lies where its hills are settled (TerrainGenerator.SettledHeight).</summary>
        public RiverStretch(int seed, int cycle, int lane, double fromZ, double toZ, bool light, double plain = 0)
        {
            _plain = plain;
            Seed = seed;
            Cycle = cycle;
            Lane = lane;
            Light = light;
            _start = IceRiverLayout.Start(cycle);
            From = Math.Max(0, fromZ - _start);
            To = Math.Min(CourseMap.IceRiverLength, toZ - _start);
            Middle = (fromZ + toZ) * 0.5;
            _drop = CourseMap.Drop(Middle);
        }

        /// <summary>The course height of y = 0.</summary>
        public double Base => _plain - _drop;

        /// <summary>The river's middle and its own line at v, from the lane's middle (m).</summary>
        public float Mid(double v) => IceRiverLayout.CentreX(Seed, Cycle, Lane, (float)v) - Lane * (float)IceRiverLayout.LanePitch;
        public float Line(double v) => (float)(IceRiverLayout.LineX(Seed, Cycle, Lane, v) - Lane * IceRiverLayout.LanePitch);

        /// <summary>A place x from the lane's middle, v into the section and height over the plain slope (the top of the ice).</summary>
        public Vec3 At(double x, double height, double v)
        {
            double z = _start + v;
            return new Vec3((float)x, (float)(height - (CourseMap.Drop(z) - _drop)), (float)(z - Middle));
        }

        /// <summary>True when a bit of something between two places belongs to this stretch: the one its middle lies in.</summary>
        public bool Owns(double v, double toV)
        {
            double middle = (v + toV) * 0.5;
            return middle >= From && middle < To;
        }

        /// <summary>The snow's height over the plain slope there.</summary>
        public double Snow(double x, double v) => IceRiverLayout.BedOffset(Seed, Cycle, x + Lane * IceRiverLayout.LanePitch, v);
    }

    /// <summary>What is ridden on and met of a piece of the river's ice, each drawn with its own material. Any of them may be empty.</summary>
    public sealed class RiverIce
    {
        /// <summary>The top: clear ice, and the snow gauntlet's packed snow.</summary>
        public ArtPart Ice, Packed;

        /// <summary>The ice's rounded rims, round the holes and at both its ends; and its underside.</summary>
        public ArtPart Rims, Under;

        /// <summary>The frozen walls: the bend out of the floor, that can be ridden, and the falls over it.</summary>
        public ArtPart Bends, Falls;

        /// <summary>The snow packed against the foot of a log, up on to it.</summary>
        public ArtPart Wedges;
    }

    /// <summary>
    /// The ice river as it is seen (IceRiverLayout says where it is): the sheet of ice with its rounded blue rims, the vault under it and the
    /// walls of frozen falls, the logs, and the snow that lies over and against all of it. What can be touched is one mesh with what is seen, so nobody ever meets
    /// ice that is not there. The other file (IceRiverArt.Dressing.cs) has what can only be looked at. Engine-free.
    /// </summary>
    public static partial class IceRiverArt
    {
        /// <summary>The names of the parts whose surface is not simply a colour: the clear ice of the top, the vault and the walls (IceRiverTile).</summary>
        public const string IcePart = "RiverIce", VaultPart = "RiverVault", WallPart = "RiverWall";

        public static readonly ArtColor TopColor = new ArtColor(0.60f, 0.83f, 0.97f), TopGlow = new ArtColor(0.045f, 0.105f, 0.15f);
        public const float TopSmoothness = 0.78f;

        // A glow is light, not a display value: a lit material's emission is taken as it is written. Only the snow's own shader (the clear ice) turns it
        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor RimColor = new ArtColor(0.52f, 0.85f, 0.98f), RimGlow = new ArtColor(0.010f, 0.095f, 0.180f);

        private const int Cell = IceRiverLayout.Cell;
        private const float Thick = IceRiverLayout.SheetThick;

        // The vault hangs this much lower between its highest places (m)
        private const double VaultSag = 0.38;

        /// <summary>
        /// The ice is built this much lower than the layout has it (m): where it reaches on to the banks their snow lies over it, never level with
        /// it, so that nothing flickers there and whoever looks for the ground through the ice finds it.
        /// </summary>
        public const float TopUnder = 0.03f;

        /// <summary>The lowest the vault hangs over the bed's plain slope: from the top of the ice down (m).</summary>
        public const float VaultLow = Thick + 0.38f;

        #region What is ridden and met

        /// <summary>The ice of a stretch, the frozen walls under it and the snow against its logs, in Steps goes (Build), each a frame's worth.</summary>
        public static RiverIce NewIce()
        {
            return new RiverIce
            {
                Ice = new ArtPart { Name = IcePart, Color = TopColor, Emission = TopGlow, Smoothness = TopSmoothness },
                Packed = NewSnow(),
                Rims = new ArtPart { Name = "RiverRims", Color = RimColor, Emission = RimGlow, Smoothness = 0.7f },
                Under = new ArtPart { Name = VaultPart },
                Bends = new ArtPart { Name = WallPart },
                Falls = new ArtPart { Name = WallPart },
                Wedges = NewSnow()
            };
        }

        /// <summary>The top and the vault; the rims and the snow at the logs' feet; the walls.</summary>
        public const int Steps = 3;

        public static void Build(in RiverStretch s, RiverIce ice, int step)
        {
            switch (step)
            {
                case 0:
                    Sheet(in s, ice);
                    break;
                case 1:
                    Rims(in s, ice.Rims);
                    Wedges(in s, ice.Wedges);
                    break;
                case 2:
                    Walls(in s, ice);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(step));
            }
        }

        /// <summary>All of it at once.</summary>
        public static RiverIce Ice(in RiverStretch s)
        {
            RiverIce ice = NewIce();
            for (int step = 0; step < Steps; step++) Build(in s, ice, step);
            return ice;
        }

        // Top and underside, cell by cell: the grid of the snow under them, so that every edge of the ice runs along it
        private static void Sheet(in RiverStretch s, RiverIce ice)
        {
            const int half = (int)IceRiverLayout.SheetHalf / Cell;
            int first = (int)Math.Floor(Math.Max(s.From, IceRiverLayout.SheetFrom) / Cell), last = (int)Math.Ceiling(Math.Min(s.To, IceRiverLayout.SheetTo) / Cell);
            for (int j = first; j < last; j++)
            {
                double v = j * Cell, next = v + Cell;
                float a = s.Mid(v), b = s.Mid(next);
                bool packed = v >= IceRiverLayout.GauntletFrom && v < IceRiverLayout.GauntletTo;
                for (int i = -half; i < half; i++)
                {
                    if (!Solid(in s, i, j)) continue;
                    double u = i * Cell, far = u + Cell;
                    Vec3 p = s.At(a + u, -TopUnder, v), q = s.At(a + far, -TopUnder, v), r = s.At(b + u, -TopUnder, next), t = s.At(b + far, -TopUnder, next);
                    Vec3 up = Vec3.Cross(r - p, q - p).Normalized();
                    ArtPart top = packed ? ice.Packed : ice.Ice;
                    Face(top, p, r, q, up, up, up, default, default, default);
                    Face(top, q, r, t, up, up, up, default, default, default);

                    // The vault only as far out as the walls stand
                    if (i < -half + 1 || i >= half - 1) continue;
                    Vec3 np, nq, nr, nt;
                    p = Vault(in s, i, j, a, out np);
                    q = Vault(in s, i + 1, j, a, out nq);
                    r = Vault(in s, i, j + 1, b, out nr);
                    t = Vault(in s, i + 1, j + 1, b, out nt);
                    Vec2 cp = CaveAt(a + u, v), cq = CaveAt(a + far, v), cr = CaveAt(b + u, next), ct = CaveAt(b + far, next);
                    Face(ice.Under, p, q, r, np, nq, nr, cp, cq, cr);
                    Face(ice.Under, q, t, r, nq, nt, nr, cq, ct, cr);
                }
            }
        }

        // Is the cell i across and j down solid ice?
        private static bool Solid(in RiverStretch s, int i, int j)
        {
            return IceRiverLayout.OnSheet(s.Seed, s.Cycle, s.Lane, (i + 0.5f) * Cell, (j + 0.5f) * Cell);
        }

        // A corner of the vault: it sags in long smooth swells, and is level where it comes to an edge
        private static Vec3 Vault(in RiverStretch s, int i, int j, float mid, out Vec3 normal)
        {
            double x = mid + i * Cell, v = j * Cell;
            bool inside = Solid(in s, i, j) && Solid(in s, i - 1, j) && Solid(in s, i, j - 1) && Solid(in s, i - 1, j - 1);
            double sag = inside ? Sag(x, v) : 0;
            const double d = 0.5;
            double sx = inside ? (Sag(x + d, v) - Sag(x - d, v)) / (2 * d) : 0, sv = inside ? (Sag(x, v + d) - Sag(x, v - d)) / (2 * d) : 0;
            // The slope of the surface along x and v, looked at from below
            normal = new Vec3((float)-sx, -1f, (float)-(sv + CourseMap.Grade(IceRiverLayout.Start(s.Cycle) + v))).Normalized();
            return s.At(x, -Thick - sag, v);
        }

        private static double Sag(double x, double v)
        {
            double a = 0.5 + 0.5 * Math.Sin(x / 4.6 + 1.5 * Math.Sin(v / 11)), b = 0.5 + 0.5 * Math.Sin(v / 5.7 + 1.3 * Math.Sin(x / 8));
            return VaultSag * a * b;
        }

        // Where a place of the vault lies in the picture of the ice (IceRiverTile): metres, as the walls'
        private static Vec2 CaveAt(double x, double v) => new Vec2((float)(x / IceRiverTile.Metres), (float)(v / IceRiverTile.Metres));

        #endregion

        #region Rims

        // One point on the edge of the ice, and the way out from it
        private struct RimPoint
        {
            public double X, V, OutX, OutV;
        }

        private const double RimStep = 2;

        // The rim's cross-section from the top of the ice round to its underside: metres out from the edge, and down
        private static readonly double[] RimOut = { 0, 0.42, 0.72, 0.5, 0 }, RimDown = { TopUnder, 0.14, 0.44, 0.8, Thick };

        /// <summary>How far a rim reaches into a hole, or out from the ice's ends, at the most (m).</summary>
        public const float RimReach = 1.0f;

        private static void Rims(in RiverStretch s, ArtPart part)
        {
            var edges = new List<List<RimPoint>>();
            Edges(in s, edges);
            foreach (List<RimPoint> edge in edges)
            {
                for (int n = 0; n + 1 < edge.Count; n++)
                {
                    if (!s.Owns(edge[n].V, edge[n + 1].V)) continue;
                    for (int k = 0; k + 1 < RimOut.Length; k++)
                    {
                        Vec3 a = RimAt(in s, edge[n], k, out Vec3 na), b = RimAt(in s, edge[n + 1], k, out Vec3 nb);
                        Vec3 c = RimAt(in s, edge[n], k + 1, out Vec3 nc), d = RimAt(in s, edge[n + 1], k + 1, out Vec3 nd);
                        Oriented(part, a, b, c, na, nb, nc);
                        Oriented(part, b, d, c, nb, nd, nc);
                    }
                }
            }
        }

        private static Vec3 RimAt(in RiverStretch s, in RimPoint p, int k, out Vec3 normal)
        {
            double wide = 0.85 + 0.4 * TerrainFeatures.U01(s.Seed, (int)Math.Round(p.X * 4), (int)Math.Round(p.V * 4), SaltIceRiverRim);
            double lean = k / (double)(RimOut.Length - 1) * Math.PI;
            normal = new Vec3((float)(p.OutX * Math.Sin(lean)), (float)Math.Cos(lean), (float)(p.OutV * Math.Sin(lean))).Normalized();
            return s.At(p.X + p.OutX * RimOut[k] * wide, -RimDown[k], p.V + p.OutV * RimOut[k] * wide);
        }

        public const int SaltIceRiverRim = 669;

        // Every edge of the ice that has a part in the stretch, each as a line of points with the open side on its left: the holes, and the two ends
        private static void Edges(in RiverStretch s, List<List<RimPoint>> edges)
        {
            const float half = IceRiverLayout.SheetHalf;
            if (s.From <= IceRiverLayout.SheetFrom + 1 && s.To > IceRiverLayout.SheetFrom)
            {
                var front = new List<RimPoint>();
                float mid = s.Mid(IceRiverLayout.SheetFrom);
                Line(front, mid + half, IceRiverLayout.SheetFrom, mid - half, IceRiverLayout.SheetFrom);
                edges.Add(Outward(front, false));
            }
            for (int i = 0; i < IceRiverLayout.Holes(s.Seed, s.Cycle, s.Lane); i++)
            {
                RiverHole h = IceRiverLayout.Hole(s.Seed, s.Cycle, s.Lane, i);
                if (h.V + h.HalfLong + 1 < s.From || h.V - h.HalfLong - 1 > s.To) continue;
                edges.Add(Around(in s, in h));
            }
            if (s.To > IceRiverLayout.SheetTo - 40)
            {
                var foot = new List<RimPoint>();
                for (float u = -half; u < half; u += Cell)
                {
                    float end = IceRiverLayout.SheetEnd(s.Seed, s.Cycle, s.Lane, u + 1), mid = s.Mid(end);
                    if (foot.Count > 0) Line(foot, foot[foot.Count - 1].X, foot[foot.Count - 1].V, mid + u, end);
                    Line(foot, mid + u, end, mid + u + Cell, end);
                }
                edges.Add(Outward(foot, false));
            }
        }

        private static List<RimPoint> Around(in RiverStretch s, in RiverHole h)
        {
            double top = h.V - h.HalfLong, bottom = h.V + h.HalfLong;
            var edge = new List<RimPoint>();
            Line(edge, s.Mid(top) + h.U - h.HalfWide, top, s.Mid(top) + h.U + h.HalfWide, top);
            for (double v = top; v < bottom; v += Cell) Line(edge, s.Mid(v) + h.U + h.HalfWide, v, s.Mid(v + Cell) + h.U + h.HalfWide, v + Cell);
            Line(edge, s.Mid(bottom) + h.U + h.HalfWide, bottom, s.Mid(bottom) + h.U - h.HalfWide, bottom);
            for (double v = bottom; v > top; v -= Cell) Line(edge, s.Mid(v) + h.U - h.HalfWide, v, s.Mid(v - Cell) + h.U - h.HalfWide, v - Cell);
            return Outward(edge, true);
        }

        // A straight bit of edge, with points no further apart than RimStep; it goes on from the last point when that is where it begins
        private static void Line(List<RimPoint> edge, double x, double v, double toX, double toV)
        {
            double long_ = Math.Sqrt((toX - x) * (toX - x) + (toV - v) * (toV - v));
            if (long_ < 1e-3) return;
            int steps = Math.Max(1, (int)Math.Ceiling(long_ / RimStep - 1e-3));
            for (int i = edge.Count == 0 ? 0 : 1; i <= steps; i++) edge.Add(new RimPoint { X = x + (toX - x) * i / steps, V = v + (toV - v) * i / steps });
        }

        // Which way is out at every point: square to the edge, and between the two at a corner
        private static List<RimPoint> Outward(List<RimPoint> edge, bool ring)
        {
            int count = edge.Count;
            for (int i = 0; i < count; i++)
            {
                RimPoint here = edge[i];
                RimPoint before = edge[i > 0 ? i - 1 : ring ? count - 2 : 0], after = edge[i + 1 < count ? i + 1 : ring ? 1 : count - 1];
                double ax = here.X - before.X, av = here.V - before.V, bx = after.X - here.X, bv = after.V - here.V;
                double la = Math.Max(1e-6, Math.Sqrt(ax * ax + av * av)), lb = Math.Max(1e-6, Math.Sqrt(bx * bx + bv * bv));
                double dx = ax / la + bx / lb, dv = av / la + bv / lb, ld = Math.Max(1e-6, Math.Sqrt(dx * dx + dv * dv));
                here.OutX = -dv / ld;
                here.OutV = dx / ld;
                edge[i] = here;
            }
            return edge;
        }

        #endregion

        #region The walls

        private static void Walls(in RiverStretch s, RiverIce ice)
        {
            const int points = IceRiverLayout.WallPoints;
            int first = (int)Math.Floor(Math.Max(s.From, IceRiverLayout.WallFrom) / Cell), last = (int)Math.Ceiling(Math.Min(s.To, IceRiverLayout.WallTo) / Cell);
            if (last <= first) return;

            // One row more at both ends, for the normals
            int rows = last - first + 3;
            var at = new Vec3[rows, points];
            // How far up its picture each point lies: by its way along the plain cross-section
            var tall = new float[points];
            for (int k = 1; k < points; k++) tall[k] = tall[k - 1] + IceRiverLayout.WallLength(k - 1, k);
            for (int k = 1; k < points; k++) tall[k] = 0.01f + 0.98f * tall[k] / tall[points - 1];
            foreach (int side in new[] { -1, 1 })
            {
                for (int j = 0; j < rows; j++)
                {
                    double v = (first + j - 1) * Cell;
                    float line = s.Line(v);
                    for (int k = 0; k < points; k++)
                    {
                        IceRiverLayout.WallAt(s.Seed, s.Cycle, s.Lane, side, k, v, out double u, out double height);
                        at[j, k] = s.At(line + u, height, v);
                    }
                }
                Vec3 Normal(int j, int k)
                {
                    Vec3 down = at[j + 1, k] - at[j - 1, k], up = at[j, Math.Min(points - 1, k + 1)] - at[j, Math.Max(0, k - 1)];
                    Vec3 n = side > 0 ? Vec3.Cross(down, up) : Vec3.Cross(up, down);
                    return n.Normalized();
                }
                for (int j = 1; j + 2 < rows; j++)
                {
                    float here = (float)((first + j - 1) * Cell / (double)IceRiverTile.WallMetres) + side * 0.17f, next = here + Cell / IceRiverTile.WallMetres;
                    for (int k = 0; k + 1 < points; k++)
                    {
                        ArtPart part = k < IceRiverLayout.WallRidden ? ice.Bends : ice.Falls;
                        Vec3 a = at[j, k], b = at[j + 1, k], c = at[j, k + 1], d = at[j + 1, k + 1];
                        Vec3 na = Normal(j, k), nb = Normal(j + 1, k), nc = Normal(j, k + 1), nd = Normal(j + 1, k + 1);
                        Vec2 ta = new Vec2(here, tall[k]), tb = new Vec2(next, tall[k]), tc = new Vec2(here, tall[k + 1]), td = new Vec2(next, tall[k + 1]);
                        if (side > 0)
                        {
                            Face(part, a, b, c, na, nb, nc, ta, tb, tc);
                            Face(part, b, d, c, nb, nd, nc, tb, td, tc);
                        }
                        else
                        {
                            Face(part, a, c, b, na, nc, nb, ta, tc, tb);
                            Face(part, b, c, d, nb, nc, nd, tb, tc, td);
                        }
                    }
                }
            }
        }

        #endregion

        #region Snow at the logs' feet

        /// <summary>The snow at a log's foot begins so far before it, and goes on so far past it, just under its top (m).</summary>
        public const float WedgeBefore = 4.9f, WedgePast = 3f, WedgeUnder = 0.02f;
        private const float WedgeHalf = 1.15f, WedgeSide = 1.6f;

        // A drift that lifts a board from the bed on to the log, as steep at its end as the log is
        private static void Wedges(in RiverStretch s, ArtPart part)
        {
            for (int i = 0; i < IceRiverLayout.Logs(s.Seed, s.Cycle, s.Lane); i++)
            {
                RiverLog log = IceRiverLayout.Log(s.Seed, s.Cycle, s.Lane, i);
                if (log.FootV < s.From || log.FootV >= s.To) continue;
                float x = log.X - s.Lane * (float)IceRiverLayout.LanePitch;
                const int steps = 8;
                const float whole = WedgeBefore + WedgePast;
                var rows = new Vec3[steps + 2, 4];
                for (int j = 0; j <= steps + 1; j++)
                {
                    float past = j <= steps ? whole * j / steps : whole + 0.9f, v = log.FootV - WedgeBefore + past;
                    double floor = -IceRiverLayout.DepthAt(v), top = j <= steps ? floor + WedgeOver(in log, past) : floor - 0.05;
                    double side = WedgeHalf + WedgeSide * (0.25 + 0.75 * j / steps);
                    rows[j, 0] = s.At(x - side, floor - 0.06, v);
                    rows[j, 1] = s.At(x - WedgeHalf, top, v);
                    rows[j, 2] = s.At(x + WedgeHalf, top, v);
                    rows[j, 3] = s.At(x + side, floor - 0.06, v);
                }
                for (int j = 0; j <= steps; j++)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        Vec3 a = rows[j, k], b = rows[j + 1, k], c = rows[j, k + 1], d = rows[j + 1, k + 1];
                        Vec3 n = Vec3.Cross(b - a, d - a) + Vec3.Cross(d - a, c - a);
                        if (n.Length < 1e-6f) continue;
                        n = n.Normalized();
                        Oriented(part, a, b, c, n, n, n);
                        Oriented(part, b, d, c, n, n, n);
                    }
                }
            }
        }

        // Its height over the bed so far along it (m): a curve that ends in the log's own line
        private static double WedgeOver(in RiverLog log, float past)
        {
            float rise = (log.TipHeight - log.FootHeight) / (log.TipV - log.FootV), foot = log.FootHeight + (float)IceRiverLayout.Depth - WedgeUnder;
            // From the snow (a hand deep, so that there is no edge to meet) with the slope the log has where they meet
            float meet = WedgeBefore;
            if (past >= meet) return foot + rise * (past - meet);
            float t = past / meet;
            const float from = -0.05f;
            // The curve through both ends that leaves the snow level and comes to the log as steep as it is
            float h00 = 2 * t * t * t - 3 * t * t + 1, h01 = -2 * t * t * t + 3 * t * t, h11 = t * t * t - t * t;
            return h00 * from + h01 * foot + h11 * rise * meet;
        }

        #endregion

        #region Triangles

        private static ArtPart NewSnow() => new ArtPart { Name = GroundScatter.SnowPart, Color = SnowColor, Smoothness = 0.3f };

        // A triangle as it is, facing the way cross(b - a, c - a) points
        private static void Face(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 na, Vec3 nb, Vec3 nc, Vec2 ta, Vec2 tb, Vec2 tc)
        {
            part.Vertices.Add(a);
            part.Vertices.Add(b);
            part.Vertices.Add(c);
            part.Normals.Add(na);
            part.Normals.Add(nb);
            part.Normals.Add(nc);
            if (part.Name != VaultPart && part.Name != WallPart) return;
            part.Uvs.Add(ta);
            part.Uvs.Add(tb);
            part.Uvs.Add(tc);
        }

        // The same, turned to the side its normals point to
        private static void Oriented(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 na, Vec3 nb, Vec3 nc)
        {
            Vec3 face = Vec3.Cross(b - a, c - a);
            if (face.Length < 1e-7f) return;
            if (Vec3.Dot(face, na + nb + nc) >= 0f) Face(part, a, b, c, na, nb, nc, default, default, default);
            else Face(part, a, c, b, na, nc, nb, default, default, default);
        }

        #endregion
    }
}
