using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>One solid box of a mine shaft: turned about the vertical and then leant along its length, never rolled, so its sides stand upright.</summary>
    public struct MineBox
    {
        /// <summary>Its middle, and its size across, up and along (m), in the frame the shaft is built in.</summary>
        public Vec3 Middle, Size;

        /// <summary>Degrees: Yaw about the vertical, + to the right; Lean along its length, + nose down.</summary>
        public float Yaw, Lean;

        /// <summary>km/h into it that is a wipeout; 0: whatever wrecks the rider anywhere (LodgeWall.CrashKmh).</summary>
        public float CrashKmh;

        /// <summary>It is over the rider's head: a roof.</summary>
        public bool Overhead;
    }

    /// <summary>One box of the row an IndoorZone is made of: a stretch of the tunnel, its roof falling evenly.</summary>
    public struct MineZone
    {
        /// <summary>The middle of the box, its size across, up and along, the roof's underside over the middle, and its fall a metre.</summary>
        public Vec3 Middle, Size;
        public float CeilingY, Fall, Shade;
    }

    /// <summary>
    /// One mine shaft on its own snow (MineShaftShape on a BigRide): where its roof, its hillock, its walls and its rails
    /// are. It is cut into Parts stretches down the slope, none longer than TunnelPart, and each is built by the chunk it begins in.
    /// Everything comes out in the frame the origin is in: a chunk's. Engine-free.
    /// </summary>
    public sealed class MineShaft
    {
        /// <summary>The tunnel's parts are this long (m); a wall box Bay, a zone Room.</summary>
        public const double TunnelPart = 72, Bay = 8, Room = 24;

        /// <summary>The way in, the tunnel in three, and the way out.</summary>
        public const int Parts = 5;

        public readonly BigRide Ride;

        private readonly Func<double, double, double> _snow;
        private readonly double _originX, _originZ;
        private readonly double[] _roof = new double[Knots];

        private const int Knots = (int)((MineShaftShape.Exit - MineShaftShape.Portal) / Bay) + 1;

        /// <summary>snow: the drawn snow's height at a course x and z, in the frame whose origin is at course (originX, originZ).</summary>
        public MineShaft(in BigRide ride, Func<double, double, double> snow, double originX, double originZ)
        {
            Ride = ride;
            _snow = snow;
            _originX = originX;
            _originZ = originZ;
            for (int i = 0; i < Knots; i++)
            {
                double v = MineShaftShape.Portal + i * Bay, half = MineShaftShape.HalfInside;
                _roof[i] = Math.Max(Snow(0, v), Math.Max(Snow(-half, v), Snow(half, v))) + MineShaftShape.Headroom;
            }
        }

        /// <summary>Where part begins and ends down the strip (v).</summary>
        public static void PartOf(int part, out MineShaftPart kind, out double from, out double to)
        {
            if (part <= 0)
            {
                kind = MineShaftPart.Entry;
                from = MineShaftShape.From;
                to = MineShaftShape.Portal;
            }
            else if (part >= Parts - 1)
            {
                kind = MineShaftPart.Exit;
                from = MineShaftShape.Exit;
                to = MineShaftShape.To;
            }
            else
            {
                kind = MineShaftPart.Tunnel;
                from = MineShaftShape.Portal + (part - 1) * TunnelPart;
                to = from + TunnelPart;
            }
        }

        /// <summary>The snow under (u, v).</summary>
        public double Snow(double u, double v) => _snow(Ride.X + u, Ride.Z + v);

        /// <summary>The underside of the roof at v; past the portals it goes on as it is there.</summary>
        public double Roof(double v)
        {
            double at = Math.Max(0, Math.Min(Knots - 1.0001, (v - MineShaftShape.Portal) / Bay));
            int i = (int)at;
            return _roof[i] + (_roof[i + 1] - _roof[i]) * (at - i);
        }

        /// <summary>The floor the frames stand on at v: the highest snow between the walls.</summary>
        public double Floor(double v) => Roof(v) - MineShaftShape.Headroom;

        // Where the hillock is hardly there it goes under the snow, so that the two never lie in each other
        private const double Sinks = 0.5, SunkBy = 0.35;

        /// <summary>The top of the hillock at (u, v), a little under the snow round its rim.</summary>
        public double Mound(double u, double v)
        {
            double cover = MineShaftShape.Cover(u, v);
            return Snow(u, v) + cover - SunkBy * Math.Max(0, 1 - cover / Sinks);
        }

        /// <summary>A place of the shaft in the frame it is built in.</summary>
        public Vec3 At(double u, double y, double v) => new Vec3((float)(Ride.X + u - _originX), (float)y, (float)(Ride.Z + v - _originZ));

        #region The hillock

        // The columns either side, as shares of the way from the inner edge to the foot, and one more under the snow
        private static readonly double[] Columns = { 0, 0.13, 0.27, 0.42, 0.58, 0.79, 1 };
        private const double Buried = 0.8, Row = 4;

        /// <summary>
        /// The hillock's snow over one part, three points a triangle, seen (and ridden) from above. It is one skin from side to
        /// side over the tunnel, and two banks either side of the cuttings.
        /// </summary>
        public void AddMound(int part, List<Vec3> triangles)
        {
            PartOf(part, out MineShaftPart kind, out double from, out double to);
            if (kind == MineShaftPart.Entry) from -= 1;
            if (kind == MineShaftPart.Exit) to += 1;
            int rows = (int)Math.Ceiling((to - from) / Row - 1e-6);
            for (int i = 0; i < rows; i++)
            {
                // Rows on the snow's own grid, the one that goes under the snow short of it
                double a = kind == MineShaftPart.Entry && i > 0 ? MineShaftShape.From + (i - 1) * Row : from + i * Row;
                double b = kind == MineShaftPart.Entry ? MineShaftShape.From + i * Row : Math.Min(to, from + (i + 1) * Row);
                for (int side = -1; side <= 1; side += 2)
                {
                    int columns = kind == MineShaftPart.Tunnel ? Columns.Length + 1 : Columns.Length;
                    for (int k = 0; k < columns; k++)
                    {
                        Vec3 p = Skin(side, k, a, kind), q = Skin(side, k + 1, a, kind), r = Skin(side, k, b, kind), s = Skin(side, k + 1, b, kind);
                        if (side > 0)
                        {
                            Add(triangles, p, r, s);
                            Add(triangles, p, s, q);
                        }
                        else
                        {
                            Add(triangles, p, s, r);
                            Add(triangles, p, q, s);
                        }
                    }
                }
            }
        }

        private Vec3 Skin(int side, int column, double v, MineShaftPart kind)
        {
            // Over the tunnel there is one more, down the middle: the others go on where the cuttings' are, so that no crack is
            // left between the two at a portal
            if (kind == MineShaftPart.Tunnel && --column < 0) return At(0, Mound(0, v), v);
            double inner = MineShaftShape.Inner(v) + MineShaftShape.WallThick;
            if (column == Columns.Length) return At(side * (MineShaftShape.Foot + Buried), Mound(side * (MineShaftShape.Foot + Buried), v) - 0.3, v);
            double u = side * (inner + (MineShaftShape.Foot - inner) * Columns[column]);
            return At(u, Mound(u, v), v);
        }

        private static void Add(List<Vec3> triangles, Vec3 a, Vec3 b, Vec3 c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        #endregion

        #region Solids

        private const double Thick = 0.6, Deep = 1.0, Lap = 0.1;

        /// <summary>Lower than this the bank of a cutting is only a step up onto the hillock (m).</summary>
        private const double LeastWall = 0.3;

        /// <summary>The walls of one part, its roof, and over the portals what fills the hillock's end.</summary>
        public void AddSolids(int part, List<MineBox> boxes)
        {
            PartOf(part, out MineShaftPart kind, out double from, out double to);
            if (kind == MineShaftPart.Tunnel)
            {
                for (double v = from; v < to - 1e-6; v += Bay) AddBay(v, boxes);
                if (from <= MineShaftShape.Portal)
                {
                    AddLintel(MineShaftShape.Portal, 1, boxes);
                    AddJambs(MineShaftShape.Portal, 1, boxes);
                    AddTower(boxes);
                }
                if (to >= MineShaftShape.Exit)
                {
                    AddLintel(MineShaftShape.Exit, -1, boxes);
                    AddJambs(MineShaftShape.Exit, -1, boxes);
                }
                return;
            }

            for (double v = from; v < to - 1e-6; v += Row)
            {
                for (int side = -1; side <= 1; side += 2) AddBank(side, v, v + Row, boxes);
            }

            CartPlace(kind == MineShaftPart.Entry, out double u, out double cart);
            boxes.Add(new MineBox
            {
                Middle = At(u, Snow(u, cart) + 0.6, cart),
                Size = new Vec3(1.2f, 1.3f, 1.8f),
                Lean = Lean(Snow(u, cart - 0.8), Snow(u, cart + 0.8), 1.6)
            });
        }

        /// <summary>Where the ore cart in one of the cuttings stands (u, v).</summary>
        public void CartPlace(bool entry, out double u, out double v)
        {
            v = entry ? MineShaftShape.From + MineShaftShape.CartIn : MineShaftShape.To - MineShaftShape.CartOut;
            u = Ride.Side * (entry ? 1 : -1) * (MineShaftShape.Inner(v) - MineShaftShape.CartOffWall);
        }

        /// <summary>The foot and the head of one of the winding tower's four legs: side is -1 or +1, and so is end, + down the slope.</summary>
        public void TowerLeg(int side, int end, out Vec3 foot, out Vec3 head)
        {
            double u = side * MineShaftShape.TowerAcross, v = MineShaftShape.TowerAt + end * MineShaftShape.TowerSpread;
            foot = At(u, Mound(u, v) - 0.4, v);
            head = At(side * (MineShaftShape.TowerAcross - 0.9), Mound(0, MineShaftShape.TowerAt) + MineShaftShape.TowerHeight, MineShaftShape.TowerAt + end * 0.35);
        }

        // The legs of the tower, as high as a rider reaches: they lean in a little as they rise, which the box is made wide enough for
        private void AddTower(List<MineBox> boxes)
        {
            const float reach = 4.4f;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    TowerLeg(side, end, out Vec3 foot, out Vec3 head);
                    Vec3 way = head - foot, middle = foot + way * (0.5f * reach / way.Length);
                    boxes.Add(new MineBox
                    {
                        Middle = middle,
                        Size = new Vec3((float)MineShaftShape.TowerLeg + 0.2f, reach, (float)MineShaftShape.TowerLeg),
                        Lean = (float)(Math.Atan2(way.Z, way.Y) * 180 / Math.PI)
                    });
                }
            }
        }

        // Both walls and the roof over Bay metres of the tunnel
        private void AddBay(double v, List<MineBox> boxes)
        {
            double a = Roof(v), b = Roof(v + Bay), roof = 0.5 * (a + b), long_ = Math.Sqrt(Bay * Bay + (a - b) * (a - b)) + Lap;
            float lean = Lean(a, b, Bay);

            // Down past the lowest snow there is between the walls
            double high = MineShaftShape.Headroom + Deep + Deep + 0.4;
            for (int side = -1; side <= 1; side += 2)
            {
                boxes.Add(new MineBox
                {
                    Middle = At(side * (MineShaftShape.HalfInside + 0.5 * Thick), roof + 0.4 - 0.5 * high, v + 0.5 * Bay),
                    Size = new Vec3((float)Thick, (float)high, (float)long_),
                    Lean = lean,
                    CrashKmh = MineShaftShape.CrashKmh
                });
            }
            boxes.Add(new MineBox
            {
                Middle = At(0, roof + 0.2, v + 0.5 * Bay),
                Size = new Vec3((float)(2 * MineShaftShape.HalfInside + 0.4), 0.4f, (float)long_),
                Lean = lean,
                Overhead = true
            });
        }

        // The walls lean with the slope and so end askew: upright pieces at a portal fill the wedge that leaves
        private void AddJambs(double v, int inward, List<MineBox> boxes)
        {
            const double along = 1.6;
            double middle = v + inward * 0.5 * along, high = MineShaftShape.Headroom + Deep + 0.4;
            for (int side = -1; side <= 1; side += 2)
            {
                boxes.Add(new MineBox
                {
                    Middle = At(side * (MineShaftShape.HalfInside + 0.5 * Thick), Roof(middle) + 0.4 - 0.5 * high, middle),
                    Size = new Vec3((float)Thick, (float)high, (float)along),
                    CrashKmh = MineShaftShape.CrashKmh
                });
            }
        }

        // The hillock's face over a portal, from the roof up to just under the snow on top
        private void AddLintel(double v, int inward, List<MineBox> boxes)
        {
            double low = Roof(v), high = Math.Min(Mound(0, v), Math.Min(Mound(-MineShaftShape.HalfInside, v), Mound(MineShaftShape.HalfInside, v))) - 0.15;
            if (high - low < 0.2) return;
            boxes.Add(new MineBox
            {
                Middle = At(0, 0.5 * (low + high), v + inward * 0.3),
                Size = new Vec3((float)(2 * (MineShaftShape.HalfInside + MineShaftShape.WallThick)), (float)(high - low), 0.6f)
            });
        }

        // One side of a cutting from v to w, its top along the edge of the hillock
        private void AddBank(int side, double v, double w, List<MineBox> boxes)
        {
            double a = Top(side, v), b = Top(side, w), snowA = Snow(side * MineShaftShape.Inner(v), v), snowB = Snow(side * MineShaftShape.Inner(w), w);
            if (Math.Max(a - snowA, b - snowB) < LeastWall) return;

            double inA = MineShaftShape.Inner(v), inB = MineShaftShape.Inner(w), along = w - v;
            double plan = Math.Sqrt(along * along + (inB - inA) * (inB - inA)), half = 0.5 * MineShaftShape.WallThick;
            double top = 0.5 * (a + b) - 0.1, high = Math.Max(top - snowA, top - snowB) + Deep + 0.5 * Math.Abs(a - b);
            boxes.Add(new MineBox
            {
                Middle = At(side * (0.5 * (inA + inB) + half), top - 0.5 * high, 0.5 * (v + w)),
                Size = new Vec3((float)MineShaftShape.WallThick, (float)high, (float)(Math.Sqrt(plan * plan + (a - b) * (a - b)) + Lap)),
                Yaw = (float)(Math.Atan2(side * (inB - inA), along) * 180 / Math.PI),
                Lean = Lean(a, b, plan)
            });
        }

        /// <summary>The top of a cutting's wall at v: the snow of the hillock behind it.</summary>
        public double Top(int side, double v) => Mound(side * (MineShaftShape.Inner(v) + MineShaftShape.WallThick), v);

        private static float Lean(double from, double to, double along) => (float)(Math.Atan2(from - to, along) * 180 / Math.PI);

        #endregion

        /// <summary>The row of zones of one part of the tunnel: what is under the roof, floor and all, and nothing that is ridden above it.</summary>
        public void AddZones(int part, List<MineZone> zones)
        {
            PartOf(part, out MineShaftPart kind, out double from, out double to);
            if (kind != MineShaftPart.Tunnel) return;
            for (double v = from; v < to - 1e-6; v += Room)
            {
                // Even over its length, and nowhere over the roof's own line
                double a = Roof(v), b = Roof(v + Room), over = 0;
                for (double at = v; at <= v + Room; at += Bay) over = Math.Max(over, a + (b - a) * (at - v) / Room - Roof(at));
                double roof = 0.5 * (a + b) - over, high = MineShaftShape.Headroom + Deep;
                bool mouth = v <= MineShaftShape.Portal || v + Room >= MineShaftShape.Exit;
                zones.Add(new MineZone
                {
                    Middle = At(0, roof - 0.5 * high, v + 0.5 * Room),
                    Size = new Vec3((float)(2 * MineShaftShape.HalfInside + 0.2), (float)high, (float)Room + 0.4f),
                    CeilingY = (float)roof,
                    Fall = (float)((a - b) / Room),
                    Shade = mouth ? 0.7f : 1f
                });
            }
        }

        /// <summary>The rail on one side (-1 left, +1 right): both are one line group, so a ride of the two is one grind.</summary>
        public RailLineSpec Rail(int side, bool light)
        {
            double x = Ride.X + side * MineShaftShape.RailAcross;
            RailLineSpec spec = RailLineSpec.Straight(RailLineLook.MineRail, x, Ride.Z + MineShaftShape.RailFrom, x, Ride.Z + MineShaftShape.RailTo);
            spec.Height = MineShaftShape.RailHeight;
            spec.LineGroup = RailLineLooks.GroupOf(Ride.X, Ride.Z);
            spec.Variant = side < 0 ? 0 : 1;
            spec.Ground = _snow;
            spec.OriginX = _originX;
            spec.OriginZ = _originZ;
            spec.Light = light;
            return spec;
        }
    }
}
