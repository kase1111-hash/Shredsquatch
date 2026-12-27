using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The snow tunnels (SnowTunnel, SnowTunnelShape) as triangles, a stretch at a time: what is ridden and run into, and
    /// what is seen. Everything hangs on the same stations down the tunnel, 4 m or less apart and always on the corners of the
    /// drawn snow, so two stretches that meet share their edge, whichever chunks they belong to, and the shell stands
    /// on the snow without a gap. At the ends and at the holes the hollow's line and the hump's stop short of the middle and a rim
    /// joins them: the mouth's arch, the ridges that lead to it and the skylights are all the one surface.
    /// No engine: heights come from outside.
    /// </summary>
    public static class SnowTunnelArt
    {
        /// <summary>The part that wears SnowTunnelPalette, with its UVs.</summary>
        public const string InsidePart = "SnowTunnelInside";

        // One side's line: the hollow from the floor to the cut, the rim, the hump from the cut down to its foot
        private const int Inner = SnowTunnelShape.InnerPoints, Outer = SnowTunnelShape.OuterPoints, Points = Inner + 1 + Outer, Rim = Inner;

        /// <summary>What stands where in a tunnel, in metres down it: the ribs, and the lanterns between them on one side and the other.</summary>
        public const double RibEvery = 16, RibFirst = 10, LampEvery = 32, LampFirst = 18;

        /// <summary>The model a chunk's tunnels are drawn into.</summary>
        public static ArtModel NewModel()
        {
            var model = new ArtModel { Name = "SnowTunnel" };
            model.Parts.Add(new ArtPart { Name = InsidePart, Color = new ArtColor(1f, 1f, 1f), Smoothness = SnowTunnelPalette.Smoothness });
            model.Parts.Add(new ArtPart { Name = GroundScatter.SnowPart, Color = new ArtColor(0.95f, 0.97f, 1f), Smoothness = 0.3f });
            return model;
        }

        /// <summary>What there is to meet in a stretch: the banks, the wall with its vault, and the hump with the rims.</summary>
        public sealed class Solid
        {
            public readonly ArtPart Banks = new ArtPart { Name = "Banks" }, Walls = new ArtPart { Name = "Walls" }, Hump = new ArtPart { Name = "Hump" };
        }

        // One station: both sides' lines, left (0) and right (1)
        private sealed class Station
        {
            public double Z, CentreX, Widen;
            public bool Whole;
            public double Open;         // how far along the hollow's line the cut is
            public readonly Vec3[][] At = { new Vec3[Points], new Vec3[Points] };
            public readonly Vec3[][] Normal = { new Vec3[Points], new Vec3[Points] };
            public readonly double[] InnerY = new double[Inner];
        }

        #region The surface

        /// <summary>Where a tunnel has its stations between from and to (course z, both among them): every 4 m, and closer at the mouths and the holes.</summary>
        public static void Stations(in SnowTunnel t, double from, double to, List<double> output)
        {
            const double Grid = GlacierLayout.Quad;
            int first = output.Count;
            for (double z = Math.Ceiling(from / Grid) * Grid; z <= to + 1e-6; z += Grid) output.Add(z);

            Extra(output, first, t.TopZ + 18, from, to);
            for (double u = 2; u <= 10; u += 4) Extra(output, first, t.StartZ - u, from, to);
            Extra(output, first, t.StartZ - 0.7, from, to);
            Extra(output, first, t.EndZ + 0.6, from, to);
            Extra(output, first, t.EndZ + 2, from, to);
            Extra(output, first, t.EndZ + 6, from, to);
            for (int k = 0; k < t.Holes; k++)
            {
                SnowTunnelHole hole = t.HoleAt(k);
                if (hole.Z + hole.HalfLong < from || hole.Z - hole.HalfLong > to) continue;
                Extra(output, first, hole.Z, from, to);
                for (int side = -1; side <= 1; side += 2)
                {
                    Extra(output, first, hole.Z + side * hole.HalfLong, from, to);
                    Extra(output, first, hole.Z + side * hole.HalfLong * 0.9, from, to);
                    Extra(output, first, hole.Z + side * hole.HalfLong * 0.55, from, to);
                }
            }
            output.Sort(first, output.Count - first, null);
        }

        private static void Extra(List<double> output, int first, double z, double from, double to)
        {
            if (z <= from || z >= to) return;
            for (int i = first; i < output.Count; i++) if (Math.Abs(output[i] - z) < 0.25) return;
            output.Add(z);
        }

        private static Station Measure(in SnowTunnel t, double z, double originX, double originZ, Func<double, double, double> snow)
        {
            SnowTunnelShape shape = t.Shape;
            var s = new Station { Z = z, CentreX = t.CentreX(z), Widen = SnowTunnel.Widen(t.Drift(z)), Open = t.OpenAt(z) };
            s.Whole = s.Open >= Inner - 1 - 1e-6;
            double middle = snow(s.CentreX, z);

            // Where the cut is on both lines: as high on the hump as in the hollow, for its height
            SnowTunnelShape.Point(shape.InnerU, shape.InnerY, s.Open, out _, out double cutY);
            double cut = s.Whole ? Outer - 1 : shape.OuterAt(cutY * shape.Top / shape.High);

            // The arch at the mouth stands out of the hump, and so do the rims of the holes, a little; the hump's lower sides stay as they are, to be ridden
            double proud = 1 + 0.42 * Bump(z, t.StartZ + 1, 13) + 0.12 * Bump(z, t.EndZ - 1, 8);
            if (z > t.StartZ && z < t.EndZ)
            {
                SnowTunnelHole hole = t.NearestHole(z, out double away);
                proud += 0.045 * (1 - Smooth((away - hole.HalfLong) / 4));
            }

            bool ridge = t.Place == SnowTunnelPlace.Ridge;
            SnowTunnelHood hood = ridge ? SnowTunnelHood.At(in t, z) : default;
            for (int side = 0; side < 2; side++)
            {
                double sign = side == 0 ? -1 : 1;
                Vec3[] at = s.At[side];
                for (int k = 0; k < Inner; k++)
                {
                    SnowTunnelShape.Point(shape.InnerU, shape.InnerY, Math.Min(k, s.Open), out double u, out double y);
                    s.InnerY[k] = y;
                    at[k] = Place(s, u * sign, k == 0 ? -SnowTunnelShape.Toe : y, middle, originX, originZ, snow);
                }
                if (ridge) Lean(s, in hood, side, ArchBump(in t, z), middle, originX, originZ, snow);
                else for (int k = 0; k < Outer; k++)
                {
                    // From the cut down to the foot
                    SnowTunnelShape.Point(shape.OuterU, shape.OuterY, Math.Min(Outer - 1 - k, cut), out double u, out double y);
                    double x = s.CentreX + u * sign * s.Widen, drift = Wind(x, z) * Smooth(y / 3);
                    at[Inner + 1 + k] = Place(s, u * sign, k == Outer - 1 ? -SnowTunnelShape.Foot : y * (1 + (proud - 1) * Smooth((y - 1.5) / 4)) + drift, middle, originX, originZ, snow);
                }

                // The rim is rounded: broad and flat between the ridges, a thick lip round the arch and the holes
                Vec3 a = at[Inner - 1], b = at[Inner + 1], mid = Vec3.Lerp(a, b, 0.5f);
                mid.Y += s.Whole ? 0f : z > t.StartZ ? 0.1f : (float)Math.Min(0.35, 0.05 + 0.12 * cutY);
                at[Rim] = mid;
            }
            return s;
        }

        // How much further the arch of a tunnel through a ridge stands out than its hump
        private static double ArchBump(in SnowTunnel t, double z) => 0.26 * Bump(z, t.StartZ + 1, 11) + 0.14 * Bump(z, t.EndZ - 1, 8);

        // One side of the outside of such a tunnel, from the cut out to its foot in the gully, or on into the rock beside it. Inside the mountain all its points fall together, over the roof
        private static void Lean(Station s, in SnowTunnelHood hood, int side, double proud, double middle, double originX, double originZ, Func<double, double, double> snow)
        {
            int sign = side == 0 ? -1 : 1;
            bool rock = sign == hood.Wall;
            double from = rock ? Math.Min(hood.Cut, hood.WallTo) : hood.OpenFrom, to = rock ? hood.WallTo : hood.OpenTo;
            bool gone = rock && to < 0;
            if (gone) from = to = 0;
            // Nothing left on the open side either: all in one place, so that nothing hangs over to the other side in the middle, where the two change
            bool shut = !rock && from >= to;
            if (shut) from = to = Math.Min(to, SnowTunnelShape.Of(SnowTunnelPlace.Ridge).Half + 1.5);

            // Cut open, the ridge has a rim as wide as this
            if (!s.Whole && from == hood.Cut) from = Math.Min(to, from + 0.5);
            for (int k = 0; k < Outer; k++)
            {
                double u = from + (to - from) * k / (Outer - 1), y = gone ? SnowTunnelShape.Of(SnowTunnelPlace.Ridge).Top : hood.Height(u * sign), x = s.CentreX + u * sign * s.Widen;
                y *= 1 + proud * Smooth((y - 1.5) / 4) * (1 - Smooth((u - 5) / 5));
                bool foot = !rock && !shut && k == Outer - 1;
                s.At[side][Inner + 1 + k] = Place(s, u * sign, foot ? -SnowTunnelShape.Foot : y + Wind(x, s.Z) * Smooth(y / 3), middle, originX, originZ, snow);
            }
        }

        private static Vec3 Place(Station s, double u, double y, double middle, double originX, double originZ, Func<double, double, double> snow)
        {
            // Low down it follows the snow it stands on, higher up the snow in the middle: the vault is even
            double x = s.CentreX + u * s.Widen, share = Smooth(y / 3.5), here = share >= 1 ? middle : snow(x, s.Z);
            return new Vec3((float)(x - originX), (float)(here + (middle - here) * share + y), (float)(s.Z - originZ));
        }

        private static double Bump(double z, double at, double half)
        {
            double s = Math.Abs(z - at) / half;
            return s >= 1 ? 0 : (1 - s * s) * (1 - s * s);
        }

        // What the wind has made of the hump: soft dunes, the same whichever chunk asks
        private static double Wind(double x, double z)
        {
            return 0.17 * Math.Sin(x * 0.31 + 1.9 * Math.Sin(z * 0.083)) + 0.13 * Math.Sin(z * 0.27 + 0.9 * Math.Sin(x * 0.19));
        }

        private static double Smooth(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        // The stations of a stretch with one more at each end where there is one, for the normals; first: the index of from
        private static List<Station> Lay(in SnowTunnel t, double from, double to, double originX, double originZ, Func<double, double, double> snow, out int first, out int last)
        {
            const double Grid = GlacierLayout.Quad;
            var zs = new List<double>();
            Stations(in t, Math.Max(t.TopZ, from - Grid), Math.Min(t.FootZ, to + Grid), zs);
            var stations = new List<Station>(zs.Count);
            first = last = 0;
            for (int i = 0; i < zs.Count; i++)
            {
                if (zs[i] <= from + 1e-6) first = i;
                if (zs[i] <= to + 1e-6) last = i;
                stations.Add(Measure(in t, zs[i], originX, originZ, snow));
            }

            for (int i = 0; i + 1 < stations.Count; i++)
            {
                for (int side = 0; side < 2; side++)
                {
                    Station a = stations[i], b = stations[i + 1];
                    for (int k = 0; k + 1 < Points; k++)
                    {
                        if (Closed(a, b, k)) continue;
                        Vec3 n = Face(a.At[side][k], b.At[side][k], b.At[side][k + 1], side) + Face(a.At[side][k], b.At[side][k + 1], a.At[side][k + 1], side);
                        a.Normal[side][k] += n;
                        a.Normal[side][k + 1] += n;
                        b.Normal[side][k] += n;
                        b.Normal[side][k + 1] += n;
                    }
                }
            }
            for (int i = 0; i < stations.Count; i++) Share(stations[i]);
            return stations;
        }

        // Where the roof is whole there is no rim: only the inside of the snow
        private static bool Closed(Station a, Station b, int k) => a.Whole && b.Whole && (k == Rim - 1 || k == Rim);

        private static Vec3 Face(Vec3 a, Vec3 b, Vec3 c, int side)
        {
            Vec3 n = Vec3.Cross(b - a, c - a);
            return side == 0 ? n * -1f : n;
        }

        // Points of a line that have fallen together at the cut share a normal, and so do the two sides where they meet
        private static void Share(Station s)
        {
            for (int side = 0; side < 2; side++)
            {
                Vec3[] at = s.At[side], n = s.Normal[side];
                for (int k = 0; k < Points;)
                {
                    int end = k + 1;
                    Vec3 sum = n[k];
                    while (end < Points && (at[end] - at[k]).Length < 1e-3f && end != Rim && k != Rim) sum += n[end++];
                    for (int j = k; j < end; j++) n[j] = sum;
                    k = end;
                }
            }
            if (s.Whole)
            {
                foreach (int k in s_tops)
                {
                    Vec3 both = s.Normal[0][k] + s.Normal[1][k];
                    s.Normal[0][k] = s.Normal[1][k] = both;
                }
            }
            for (int side = 0; side < 2; side++) for (int k = 0; k < Points; k++) s.Normal[side][k] = s.Normal[side][k].Normalized();
        }

        private static readonly int[] s_tops = { Inner - 1, Rim, Inner + 1 };

        #endregion

        #region Solids

        /// <summary>
        /// What there is to meet between two course z (both on the snow's grid or an end of the tunnel), in the space of a chunk whose
        /// middle is at the course origin given. snow: its drawn snow at a course (x, z), in its own heights.
        /// </summary>
        public static Solid BuildSolid(in SnowTunnel t, double from, double to, double originX, double originZ, Func<double, double, double> snow)
        {
            var solid = new Solid();
            List<Station> stations = Lay(in t, from, to, originX, originZ, snow, out int first, out int last);
            for (int i = first; i < last; i++)
            {
                for (int side = 0; side < 2; side++)
                {
                    for (int k = 0; k + 1 < Points; k++)
                    {
                        if (Closed(stations[i], stations[i + 1], k)) continue;
                        Quad(k < SnowTunnelShape.BankTop ? solid.Banks : k < Rim - 1 ? solid.Walls : solid.Hump, stations[i], stations[i + 1], side, k, false, default, default, default, default);
                    }
                }
            }
            return solid;
        }

        private static void Quad(ArtPart part, Station a, Station b, int side, int k, bool uvs, Vec2 ua, Vec2 ub, Vec2 uc, Vec2 ud)
        {
            Vec3[] p = a.At[side], q = b.At[side], m = a.Normal[side], n = b.Normal[side];
            Triangle(part, side, p[k], q[k], q[k + 1], m[k], n[k], n[k + 1], uvs, ua, ub, uc);
            Triangle(part, side, p[k], q[k + 1], p[k + 1], m[k], n[k + 1], m[k + 1], uvs, ua, uc, ud);
        }

        private static void Triangle(ArtPart part, int side, Vec3 a, Vec3 b, Vec3 c, Vec3 na, Vec3 nb, Vec3 nc, bool uvs, Vec2 ua, Vec2 ub, Vec2 uc)
        {
            if (Vec3.Cross(b - a, c - a).Length < 1e-4f) return;
            if (side == 0)
            {
                (b, c) = (c, b);
                (nb, nc) = (nc, nb);
                (ub, uc) = (uc, ub);
            }
            part.Vertices.Add(a);
            part.Vertices.Add(b);
            part.Vertices.Add(c);
            part.Normals.Add(na);
            part.Normals.Add(nb);
            part.Normals.Add(nc);
            if (!uvs) return;
            part.Uvs.Add(ua);
            part.Uvs.Add(ub);
            part.Uvs.Add(uc);
        }

        #endregion

        #region The look

        /// <summary>The same stretch as it is seen, added to a model of NewModel: the hollow with its ribs, lanterns and icicles, and the hump. light: fewer triangles, for a weak machine.</summary>
        public static void AppendLook(ArtModel model, in SnowTunnel t, double from, double to, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            ArtPart inside = model.Parts[0], hump = model.Parts[1];
            List<Station> stations = Lay(in t, from, to, originX, originZ, snow, out int first, out int last);
            for (int i = first; i < last; i++)
            {
                Station a = stations[i], b = stations[i + 1];
                for (int side = 0; side < 2; side++)
                {
                    for (int k = 0; k < Inner - 1; k++)
                    {
                        Quad(inside, a, b, side, k, true, WallUv(in t, a, side, k, k), WallUv(in t, b, side, k, k), WallUv(in t, b, side, k + 1, k), WallUv(in t, a, side, k + 1, k));
                    }
                    if (!(a.Whole && b.Whole))
                    {
                        // A lip of clear ice round the arch and the holes; the ridges in front of the mouth are snow
                        bool ice = 0.5 * (a.Open + b.Open) > SnowTunnelShape.Widest - 0.6;
                        if (ice)
                        {
                            Vec2 edge = SnowTunnelPalette.Of(SnowTunnelPaint.Rim, 0.25f), mid = SnowTunnelPalette.Of(SnowTunnelPaint.Rim, 1f);
                            Quad(inside, a, b, side, Rim - 1, true, edge, edge, mid, mid);
                        }
                        else Quad(hump, a, b, side, Rim - 1, false, default, default, default, default);
                        Quad(hump, a, b, side, Rim, false, default, default, default, default);
                    }
                    for (int k = Inner + 1; k + 1 < Points; k++) Quad(hump, a, b, side, k, false, default, default, default, default);
                }
            }

            Ribs(inside, in t, from, to, originX, originZ, snow, light);
            Lamps(inside, in t, from, to, originX, originZ, snow);
            Icicles(inside, in t, from, to, originX, originZ, snow, light);
        }

        // The wall's shade: daylight from the mouths and the holes, dusk between them, the ploughed grooves along it, the lanterns' pools
        private static Vec2 WallUv(in SnowTunnel t, Station s, int side, int k, int strip)
        {
            double dark = t.Dark(s.Z), high = k / (double)(Inner - 1);
            double tone = 0.97 - 0.62 * dark;
            tone -= 0.13 * dark * Smooth((high - 0.25) / 0.5);
            // Right beside a hole the vault is bright, and the banks under it catch the day
            t.NearestHole(s.Z, out double away);
            if (s.Z > t.StartZ && s.Z < t.EndZ) tone += (0.30 * high + 0.12 * (1 - high)) * (1 - Smooth((away - 3) / 7));
            // The banks are the snow of the floor, ridden smooth, and turn blue toward the wall
            if (k < SnowTunnelShape.BankTop) tone += (0.92 - tone) * (1 - k / (double)SnowTunnelShape.BankTop) * 0.8;
            tone += s_grooves[strip];
            tone += 0.07 * (TerrainFeatures.U01(t.Seed, unchecked(t.Key * 31 + (int)Math.Round(s.Z * 0.25)), side * 16 + k, SnowTunnelLayout.SaltSnowTunnelLook) - 0.5);

            // The nearest lanterns' light on it
            double lamp = 0;
            double y = s.InnerY[k];
            int near = (int)Math.Round((s.Z - t.StartZ - LampFirst) / LampEvery);
            for (int n = Math.Max(0, near - 1); n <= near + 1; n++)
            {
                double z = LampZ(in t, n);
                if (z > t.EndZ - 8) break;
                double dz = s.Z - z, dy = y - (t.Shape.InnerY[SnowTunnelShape.Widest] + 0.4), across = LampSide(n) == side ? 0 : 2 * t.Shape.Half;
                lamp = Math.Max(lamp, Math.Exp(-(dz * dz / 14 + dy * dy / 5 + across * across / 50)));
            }
            return SnowTunnelPalette.Wall((float)tone, (float)lamp);
        }

        // How much lighter or darker each strip along the wall is than its neighbours: grooves that run with the rider
        private static readonly double[] s_grooves = { 0.0, 0.035, -0.045, 0.03, -0.06, 0.045, -0.05, 0.06, -0.04, 0.05, -0.03 };

        private static double LampZ(in SnowTunnel t, int n) => t.StartZ + LampFirst + n * LampEvery;

        private static int LampSide(int n) => n & 1;

        /// <summary>A place on the hollow's line (along, in its points) at any z, off metres from it, by the same rule as the stations': where things on the wall are.</summary>
        public static Vec3 OnWall(in SnowTunnel t, double z, int side, double along, double off, double originX, double originZ, Func<double, double, double> snow)
        {
            SnowTunnelShape shape = t.Shape;
            SnowTunnelShape.Point(shape.InnerU, shape.InnerY, along, out double u, out double y);

            // Off the wall toward the middle of the hollow
            double cu = -u, cy = shape.InnerY[SnowTunnelShape.Widest] - y, length = Math.Sqrt(cu * cu + cy * cy);
            u += cu / length * off;
            y += cy / length * off;
            double x = t.CentreX(z), widen = SnowTunnel.Widen(t.Drift(z)), at = x + (side == 0 ? -u : u) * widen;
            double share = Smooth(y / 3.5), here = snow(at, z), middle = snow(x, z);
            return new Vec3((float)(at - originX), (float)(here + (middle - here) * share + y), (float)(z - originZ));
        }

        // Ribs of clear blue ice that hold the vault up, from the top of the banks over: they glow
        private static void Ribs(ArtPart part, in SnowTunnel t, double from, double to, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            double every = light ? 2 * RibEvery : RibEvery;
            for (double z = t.StartZ + RibFirst; z < t.EndZ - 6; z += every)
            {
                if (z < from || z >= to) continue;
                SnowTunnelHole hole = t.NearestHole(z, out double away);
                if (away < hole.HalfLong + 1.2) continue;
                uint look = TerrainFeatures.Hash(t.Seed, t.Key, (int)Math.Round(z), SnowTunnelLayout.SaltSnowTunnelLook);
                float half = 0.42f + 0.16f * (look & 0xFF) / 255f;
                for (int side = 0; side < 2; side++)
                {
                    const double Start = SnowTunnelShape.BankTop + 0.25;
                    double end = Inner - 1;
                    int steps = 7;
                    Vec3 a0 = default, b0 = default, c0 = default;
                    for (int i = 0; i <= steps; i++)
                    {
                        double along = Start + (end - Start) * i / steps;
                        double thick = 0.30 * Math.Min(1, 0.35 + 0.5 * i) * (0.85 + 0.3 * ((look >> (8 + i)) & 1));
                        double w = half * Math.Min(1, 0.55 + 0.25 * i);
                        Vec3 a = OnWall(in t, z - w, side, along, -0.05, originX, originZ, snow), c = OnWall(in t, z + w, side, along, -0.05, originX, originZ, snow);
                        Vec3 b = OnWall(in t, z, side, along, thick, originX, originZ, snow);
                        if (i > 0)
                        {
                            float tone = 0.35f + 0.4f * ((look >> (16 + i)) & 1);
                            FlatQuad(part, side, a0, b0, b, a, SnowTunnelPalette.Of(SnowTunnelPaint.Ice, tone + 0.25f));
                            FlatQuad(part, side, b0, c0, c, b, SnowTunnelPalette.Of(SnowTunnelPaint.Ice, tone));
                        }
                        a0 = a;
                        b0 = b;
                        c0 = c;
                    }
                }
            }
        }

        // A lantern on an iron hook every so often, on one side and then the other, and two on the arch itself
        private static void Lamps(ArtPart part, in SnowTunnel t, double from, double to, double originX, double originZ, Func<double, double, double> snow)
        {
            for (int n = 0; ; n++)
            {
                double z = LampZ(in t, n);
                if (z > t.EndZ - 8) break;
                if (z < from || z >= to) continue;
                int side = LampSide(n);
                Vec3 wall = OnWall(in t, z, side, SnowTunnelShape.Widest + 0.5, -0.05, originX, originZ, snow), hook = OnWall(in t, z, side, SnowTunnelShape.Widest + 0.5, 0.75, originX, originZ, snow);
                hook.Y = wall.Y + 0.22f;
                Beam(part, wall, hook, 0.05f, SnowTunnelPalette.Of(SnowTunnelPaint.Iron, 0.4f));
                Lantern(part, new Vec3(hook.X, hook.Y - 0.04f, hook.Z), 1.5f);
            }

            double mouth = t.TopZ + t.LeadLong * t.RiseAt(0.62);
            if (mouth < from || mouth >= to) return;
            for (int side = 0; side < 2; side++)
            {
                // On the ridge where it turns into the arch
                double u = t.Shape.Half + 0.9, x = t.CentreX(mouth) + (side == 0 ? -u : u) * SnowTunnel.Widen(t.Drift(mouth));
                double y = snow(x, mouth) * 0.5 + snow(t.CentreX(mouth), mouth) * 0.5 + t.SideHeight(mouth);
                var foot = new Vec3((float)(x - originX), (float)y, (float)(mouth - originZ));
                Beam(part, foot, foot + new Vec3(0f, 1.3f, 0f), 0.12f, SnowTunnelPalette.Of(SnowTunnelPaint.Iron, 0.7f));
                Lantern(part, foot + new Vec3(0f, 2.65f, 0f), 2.8f);
            }
        }

        // The lantern hangs from at: a glass body between an iron foot and an iron roof
        private static void Lantern(ArtPart part, Vec3 at, float size)
        {
            Vec2 iron = SnowTunnelPalette.Of(SnowTunnelPaint.Iron, 0.55f), lamp = SnowTunnelPalette.Of(SnowTunnelPaint.Lamp, 0.5f);
            Tower(part, at, size * 0.02f, size * 0.17f, -0.12f * size, 0f, iron);
            Tower(part, at, size * 0.12f, size * 0.10f, -0.42f * size, -0.12f * size, lamp);
            Tower(part, at, size * 0.13f, size * 0.13f, -0.48f * size, -0.42f * size, iron);
        }

        // Four sides between two heights, topHalf wide above and footHalf below
        private static void Tower(ArtPart part, Vec3 at, float topHalf, float footHalf, float foot, float top, Vec2 uv)
        {
            for (int k = 0; k < 4; k++)
            {
                float ax = k == 0 || k == 3 ? -1f : 1f, az = k < 2 ? -1f : 1f, bx = k < 2 ? 1f : -1f, bz = k == 1 || k == 2 ? 1f : -1f;
                FlatQuad(part, 1, new Vec3(at.X + ax * footHalf, at.Y + foot, at.Z + az * footHalf), new Vec3(at.X + ax * topHalf, at.Y + top, at.Z + az * topHalf),
                    new Vec3(at.X + bx * topHalf, at.Y + top, at.Z + bz * topHalf), new Vec3(at.X + bx * footHalf, at.Y + foot, at.Z + bz * footHalf), uv);
            }
        }

        private static void Beam(ArtPart part, Vec3 a, Vec3 b, float half, Vec2 uv)
        {
            Vec3 way = (b - a).Normalized(), side = Math.Abs(way.Y) > 0.8f ? new Vec3(1f, 0f, 0f) : Vec3.Cross(Vec3.Up, way).Normalized(), up = Vec3.Cross(way, side);
            for (int k = 0; k < 4; k++)
            {
                double p = (k + 0.5) * Math.PI * 0.5, q = p + Math.PI * 0.5;
                Vec3 u = side * (half * 1.4f * (float)Math.Cos(p)) + up * (half * 1.4f * (float)Math.Sin(p)), v = side * (half * 1.4f * (float)Math.Cos(q)) + up * (half * 1.4f * (float)Math.Sin(q));
                FlatQuad(part, 0, a + u, b + u, b + v, a + v, uv);
            }
        }

        // Icicles along the arch's edge and round the holes
        private static void Icicles(ArtPart part, in SnowTunnel t, double from, double to, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            int along = light ? 5 : 11;
            for (int end = 0; end < 2; end++)
            {
                for (int k = 0; k < along; k++)
                {
                    double u = t.Shape.Half * 0.86 * (2 * (k + 0.5) / along - 1), y = t.Shape.RoofAt(u);
                    double s = t.RiseAt(y / t.Shape.High), z = end == 0 ? t.TopZ + t.LeadLong * s : t.FootZ - t.TailLong * s;
                    if (z >= from && z < to) Icicle(part, in t, u, y, z, end * 32 + k, originX, originZ, snow);
                }
            }
            int round = light ? 3 : 7;
            for (int h = 0; h < t.Holes; h++)
            {
                SnowTunnelHole hole = t.HoleAt(h);
                if (hole.Z + hole.HalfLong < from || hole.Z - hole.HalfLong > to) continue;
                for (int k = 0; k < round; k++)
                {
                    double turn = 2 * Math.PI * (k + 0.8 * TerrainFeatures.U01(t.Seed, t.Key, h * 16 + k, SnowTunnelLayout.SaltSnowTunnelLook)) / round;
                    double u = hole.HalfWide * 1.04 * Math.Cos(turn), z = hole.Z + hole.HalfLong * 1.0 * Math.Sin(turn);
                    if (z >= from && z < to) Icicle(part, in t, u, t.Shape.RoofAt(u), z, 64 + h * 16 + k, originX, originZ, snow);
                }
            }
        }

        private static void Icicle(ArtPart part, in SnowTunnel t, double u, double y, double z, int key, double originX, double originZ, Func<double, double, double> snow)
        {
            uint look = TerrainFeatures.Hash(t.Seed, t.Key, key, SnowTunnelLayout.SaltSnowTunnelLook);
            float length = 0.35f + 0.85f * (look & 0xFF) / 255f, half = 0.07f + 0.07f * ((look >> 8) & 0xFF) / 255f;
            double x = t.CentreX(z);
            var root = new Vec3((float)(x + u * SnowTunnel.Widen(t.Drift(z)) - originX), (float)(snow(x, z) + y + 0.12), (float)(z - originZ));
            Vec3 tip = root + new Vec3(0f, -length, 0f);
            Vec2 uv = SnowTunnelPalette.Of(SnowTunnelPaint.Rim, 0.6f), end = SnowTunnelPalette.Of(SnowTunnelPaint.Ice, 1f);
            for (int k = 0; k < 4; k++)
            {
                float ax = k == 0 || k == 3 ? -half : half, az = k < 2 ? -half : half, bx = k < 2 ? half : -half, bz = k == 1 || k == 2 ? half : -half;
                Vec3 a = root + new Vec3(ax, 0f, az), b = root + new Vec3(bx, 0f, bz), n = Vec3.Cross(a - tip, b - tip).Normalized();
                Add(part, tip, n, end);
                Add(part, a, n, uv);
                Add(part, b, n, uv);
            }
        }

        private static void FlatQuad(ArtPart part, int side, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec2 uv)
        {
            if (side == 0) (b, d) = (d, b);
            Vec3 n = Vec3.Cross(b - a, c - a) + Vec3.Cross(c - a, d - a);
            if (n.Length < 1e-6f) return;
            n = n.Normalized();
            Add(part, a, n, uv);
            Add(part, b, n, uv);
            Add(part, c, n, uv);
            Add(part, a, n, uv);
            Add(part, c, n, uv);
            Add(part, d, n, uv);
        }

        private static void Add(ArtPart part, Vec3 v, Vec3 n, Vec2 uv)
        {
            part.Vertices.Add(v);
            part.Normals.Add(n);
            part.Uvs.Add(uv);
        }

        #endregion
    }
}
