using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The chase down the ice river, engine-free: the Sasquatch goes after the rider on to the ice or in under it. From one to the other
    /// it goes only at the head, at the foot and through a hole: it drops in, or leaps up out of it (SasquatchLeap), and never comes through the
    /// ice. Course space; levels are RiverFloors.WayAt's.
    /// </summary>
    public static class RiverChase
    {
        /// <summary>It steers for a place this far ahead of itself (m)...</summary>
        public const float Ahead = 20f;

        /// <summary>...unless it is within this of the rider, on the same level (m).</summary>
        public const float Close = 25f;

        /// <summary>On the other level it keeps at least this far behind the rider (m), for its hole lies ahead of them both...</summary>
        public const float Behind = 14f;

        /// <summary>...but does not wait for one slower than this (m/s): it goes on to the next hole and comes back for them.</summary>
        public const float SlowRider = 4f;

        // Its middle from the foot of the bed's walls (and when it reaches for a rider there), and from a hole's rim (m)
        private const float WallRoom = 3f, WallReach = 1.2f, RimRoom = 2.5f;

        // Where the frozen walls stand it runs no further on to their bend than this, but after a rider or round something up to so far short of where the
        // bend ends (m)
        private const double OntoBend = 0.5, BendRoom = 0.15;

        // Its middle from clear ice and from a log's side; between it and the wall, where there is less, at least this, and to a rider who is in there it
        // squeezes in (m)
        private const double IceRoom = 1.6, LeastRoom = 0.6, NoRoom = 0.1;

        // As near as this to a rider beside the ice it has them (m)
        private const double AtTheRider = 2.4;

        // Ice whose middle is so far up or down the river from the stretch it looks at counts too (m)
        private const double LookBeside = 9;

        // There the box's corner lies in the wall by nearly as much as a line may cut it (StandingBox), so that what passes by keeps to the wall and off the ice (m)
        private const double Squeeze = 0.35;

        // On top at the head it keeps this far out from the middle, on the bank beside the ramp; under it, this near it (m)
        private const float BankLine = 33f, RampLine = 14f;

        // Below this far into the section it no longer changes over between the bank and the ramp: the ice begins too soon (m)
        private const float LastTurn = 145f;

        // How far ahead a hole is gone round on top (m)
        private const float LookForHoles = 45f;

        // In a hole: this far inside its rim until it is through (m), its height, and how near the ice's top is out (m)
        private const float InsideRim = 1f, Tall = 3f, OutOfIt = 0.1f;

        /// <summary>
        /// Which way it wants to be on: the rider's. While theirs is open (above the ramp, below the foot, off the river) it keeps
        /// to its own.
        /// </summary>
        public static RiverLevel Wanted(RiverLevel own, RiverLevel rider) => rider != RiverLevel.None ? rider : own;

        /// <summary>
        /// How far its floor lies over the height field at (x, z), on its way own and wanting to be on want: the ice for one on
        /// top, the bed under it and the bend of its frozen walls; and in a hole the top of the ice for one who wants up through it, and nothing for one who wants down.
        /// </summary>
        public static float Rise(int seed, TerrainFeatureSettings s, RiverLevel own, RiverLevel want, float x, double z)
        {
            if (own != RiverLevel.Top && want != RiverLevel.Top) return own == RiverLevel.Under ? OnTheBend(seed, s, x, z) : 0f;
            if (IceRiverLayout.TryTop(seed, s, x, z, out float rise)) return own == RiverLevel.Top ? rise : own == RiverLevel.Under ? OnTheBend(seed, s, x, z) : 0f;
            return want == RiverLevel.Top && RiverFloors.TryPlane(seed, s, x, z, out rise) ? rise : 0f;
        }

        // How far the frozen wall's bend, as it is ridden, lies over the bed there: 0 on the level floor
        private static float OnTheBend(int seed, TerrainFeatureSettings s, float x, double z)
        {
            if (!IceRiverLayout.TryAt(seed, s, x, z, out RiverPlace p) || p.V <= IceRiverLayout.WallFrom || p.V >= IceRiverLayout.WallTo) return 0f;
            double off = x - IceRiverLayout.LineX(seed, p.Cycle, p.Lane, p.V), lastU = 0, last = 0;
            int side = off < 0 ? -1 : 1;
            off = Math.Abs(off);
            for (int point = 0; point <= IceRiverLayout.WallRidden; point++)
            {
                IceRiverLayout.WallAt(seed, p.Cycle, p.Lane, side, point, p.V, out double u, out double height);
                u = Math.Abs(u);
                height = Math.Max(0, height + IceRiverLayout.DepthAt(p.V));
                if (off <= u) return point == 0 ? 0f : (float)(last + (height - last) * (off - lastU) / (u - lastU));
                lastU = u;
                last = height;
            }
            return (float)last;
        }

        /// <summary>
        /// Where it runs to from (x, z) with the rider at (riderX, riderZ). False where it goes as it does anywhere else: off the
        /// river, or close to a rider on its own level with nothing in between. slow: the rider dawdles (SlowRider).
        /// </summary>
        public static bool TrySteer(int seed, TerrainFeatureSettings s, float x, double z, RiverLevel own, RiverLevel want, float riderX, double riderZ, bool slow,
            out double toX, out double toZ)
        {
            toX = riderX;
            toZ = riderZ;
            if (!IceRiverLayout.TryAt(seed, s, x, z, out RiverPlace p)) return false;

            double dx = riderX - x, dz = riderZ - z;
            bool close = dx * dx + dz * dz <= Close * Close;
            bool turns = own != RiverLevel.None && own != want && p.V > LastTurn;
            if (p.V < IceRiverLayout.SheetFrom + 4f && !turns) return want != RiverLevel.None && AtTheHead(seed, in p, own, want, riderX, close, ref toX, ref toZ);
            if (own == RiverLevel.None || p.V >= IceRiverLayout.SheetTo - 24f && own == want) return own == RiverLevel.Under && KeepOffWalls(seed, in p, riderX, dz, ref toX, ref toZ);

            if (own != want && want != RiverLevel.None && ToAHole(seed, in p, own, dz, slow, ref toX, ref toZ))
            {
                if (own == RiverLevel.Under) RoundTheIce(seed, in p, false, ref toX, ref toZ);
                return true;
            }
            if (close && own == want && own == RiverLevel.Top) return false;
            return own == RiverLevel.Under ? DownTheTunnel(seed, in p, riderX, riderZ, close, ref toX, ref toZ) : OverTheIce(seed, in p, riderX, riderZ, ref toX, ref toZ);
        }

        // Above the ice: to the banks beside the ramp, or into it
        private static bool AtTheHead(int seed, in RiverPlace p, RiverLevel own, RiverLevel want, float riderX, bool close, ref double toX, ref double toZ)
        {
            if (close && own == want) return false;
            float v = p.V + Ahead, middle = IceRiverLayout.CentreX(seed, p.Cycle, p.Lane, v), theirs = riderX - middle, u;
            if (want == RiverLevel.Under) u = Clamp(theirs, -RampLine, RampLine);
            else
            {
                float side = Math.Abs(p.U) > 4f ? Math.Sign(p.U) : theirs < 0f ? -1f : 1f;
                u = side * Math.Max(BankLine, side * theirs);
            }
            toX = middle + u;
            toZ = IceRiverLayout.Start(p.Cycle) + v;
            return true;
        }

        // On the bed, where the river comes out from under the ice: straight for the rider, but not into the side of it
        private static bool KeepOffWalls(int seed, in RiverPlace p, float riderX, double riderAhead, ref double toX, ref double toZ)
        {
            float v = riderAhead < 0 ? p.V - Ahead : p.V + Ahead;
            if (IceRiverLayout.DepthAt(v) < IceRiverLayout.GentleDepth) return false;
            Bed(seed, in p, riderX, v, WallReach, out toX, out toZ);
            return true;
        }

        private static void Bed(int seed, in RiverPlace p, float riderX, float v, float room, out double toX, out double toZ)
        {
            Floor(seed, p.Cycle, p.Lane, v, room, out float least, out float most);
            toX = Clamp(riderX, least, most);
            toZ = IceRiverLayout.Start(p.Cycle) + v;
        }

        // The course x between which its middle may be down there, room from the foot of the snow's walls (WallRoom or WallReach) and before the frozen ones,
        // which stand further in and follow a line of their own
        private static void Floor(int seed, int cycle, int lane, float v, float room, out float least, out float most)
        {
            float middle = IceRiverLayout.CentreX(seed, cycle, lane, v), half = FootAt(v) - room;
            least = middle - half;
            most = middle + half;
            if (v <= IceRiverLayout.WallFrom || v >= IceRiverLayout.WallTo) return;
            double line = IceRiverLayout.LineX(seed, cycle, lane, v);
            IceRiverLayout.WallAt(seed, cycle, lane, 1, room < WallRoom ? IceRiverLayout.WallRidden : 0, v, out double u, out _);
            u += room < WallRoom ? -BendRoom : OntoBend;
            least = Math.Max(least, (float)(line - u));
            most = Math.Min(most, (float)(line + u));
        }

        private static float FootAt(float v)
        {
            IceRiverLayout.Sides(v, out double foot, out _);
            return Math.Max((float)foot, WallRoom + 1f);
        }

        // Under the ice: down the bed with its bends, over to the rider's side, and round what stands on it
        private static bool DownTheTunnel(int seed, in RiverPlace p, float riderX, double riderZ, bool close, ref double toX, ref double toZ)
        {
            double start = IceRiverLayout.Start(p.Cycle);
            float v = close ? (float)(riderZ - start) : riderZ - start < p.V ? p.V - Ahead : p.V + Ahead;
            Bed(seed, in p, riderX, v, close ? WallReach : WallRoom, out toX, out toZ);
            RoundTheIce(seed, in p, close, ref toX, ref toZ);
            return true;
        }

        #region What stands on the bed

        // The first stretch of the shortest way to a place on the bed, round the clear ice and the logs' low ends. The rider may stand right against one of
        // them: then to as near to them as it can be, and where that is not near enough to catch them (they are in some gap that is too narrow for it) the ice
        // does not save them. close: that place is the rider's own
        private static void RoundTheIce(int seed, in RiverPlace p, bool close, ref double toX, ref double toZ)
        {
            double start = IceRiverLayout.Start(p.Cycle), toV = toZ - start, from = Math.Min(p.V, toV) - LookBeside, to = Math.Max(p.V, toV) + LookBeside;
            Span<StandingBox> boxes = stackalloc StandingBox[StandingBox.Most];
            int count = 0;

            // Logs, where they are too low to run under
            const double Under = -IceRiverLayout.Depth + Tall + 2 * IceRiverLayout.LogRadius, Thick = IceRiverLayout.LogRadius;
            for (int i = IceRiverLayout.Logs(seed, p.Cycle, p.Lane) - 1; i >= 0; i--)
            {
                RiverLog log = IceRiverLayout.Log(seed, p.Cycle, p.Lane, i);
                double low = log.FootV + (log.TipV - log.FootV) * (Under - log.FootHeight) / (log.TipHeight - log.FootHeight);
                if (low > from && log.FootV < to) Stand(seed, in p, log.X - Thick, log.X + Thick, log.FootV, low, toX, toV, boxes, ref count);
            }
            for (int i = IceRiverLayout.Slides(seed, p.Cycle, p.Lane) - 1; i >= 0; i--)
            {
                RiverSlide log = IceRiverLayout.Slide(seed, p.Cycle, p.Lane, i);
                double low = log.FootV + (log.TopV - log.FootV) * (Under - log.FootHeight) / (log.TopHeight - log.FootHeight);
                if (log.FootV > from && low < to) Stand(seed, in p, log.X - Thick, log.X + Thick, low, log.FootV, toX, toV, boxes, ref count);
            }

            ClearIce[] all = ClearIceLayout.All(seed, p.Cycle, p.Lane);
            for (int i = 0; i < all.Length && all[i].V < to; i++)
            {
                ref ClearIce ice = ref all[i];
                if (ice.V < from) continue;
                double x0 = ice.X - ice.HalfWide, x1 = ice.X + ice.HalfWide, v0 = ice.V - ice.HalfLong, v1 = ice.V + ice.HalfLong;
                if (ice.Kind != ClearIceKind.Arch)
                {
                    Stand(seed, in p, x0, x1, v0, v1, toX, toV, boxes, ref count);
                    continue;
                }

                // Through an arch, or by it: only its legs are in the way
                Stand(seed, in p, x0, ice.X - ClearIceLayout.ArchOpen, v0, v1, toX, toV, boxes, ref count);
                Stand(seed, in p, ice.X + ClearIceLayout.ArchOpen, x1, v0, v1, toX, toV, boxes, ref count);
            }

            // Not for one who is over the ice itself, in a jump
            bool beside = close && !ClearIceLayout.TryAt(seed, p.Cycle, p.Lane, toX, toV, 0f, out _);
            StandingBox.NextStop(boxes.Slice(0, count), beside ? AtTheRider : double.PositiveInfinity, p.CentreX + p.U, p.V, ref toX, ref toV);
            toZ = start + toV;
        }

        // One of them, from x0 to x1 and v0 to v1: with room round it, as much as the wall leaves. to: where it wants to be
        private static void Stand(int seed, in RiverPlace p, double x0, double x1, double v0, double v1, double toX, double toV, Span<StandingBox> boxes, ref int count)
        {
            if (count >= boxes.Length) return;
            var box = new StandingBox(x0 - IceRoom, x1 + IceRoom, v0 - IceRoom, v1 + IceRoom);
            Floor(seed, p.Cycle, p.Lane, (float)box.Z0, WallReach, out float least, out float most);
            for (int i = 1; i <= 3; i++)
            {
                // The wall bends beside it: where that leaves the least
                Floor(seed, p.Cycle, p.Lane, (float)(box.Z0 + (box.Z1 - box.Z0) * i / 3), WallReach, out float least1, out float most1);
                least = Math.Max(least, least1);
                most = Math.Min(most, most1);
            }
            bool beside = toV > box.Z0 && toV < box.Z1;
            if (box.X0 < least) box.X0 = least <= x0 - (beside && toX < x0 ? NoRoom : LeastRoom) ? least - Squeeze : double.NegativeInfinity;
            if (box.X1 > most) box.X1 = most >= x1 + (beside && toX > x1 ? NoRoom : LeastRoom) ? most + Squeeze : double.PositiveInfinity;
            boxes[count++] = box;
        }

        #endregion

        // On top: straight for the rider, but round the holes in between, down the river or back up it
        private static bool OverTheIce(int seed, in RiverPlace p, float riderX, double riderZ, ref double toX, ref double toZ)
        {
            double start = IceRiverLayout.Start(p.Cycle);
            float riderV = (float)(riderZ - start), way = riderV < p.V ? -1f : 1f, nearest = float.MaxValue;
            int next = -1;
            for (int i = 0; i < IceRiverLayout.Holes(seed, p.Cycle, p.Lane); i++)
            {
                RiverHole other = IceRiverLayout.Hole(seed, p.Cycle, p.Lane, i);
                float until = (other.V - p.V) * way - other.HalfLong;       // to the lip it comes to first
                if (until + 2f * other.HalfLong <= 0f || until > LookForHoles || until >= nearest) continue;
                nearest = until;
                next = i;
            }
            if (next < 0) return false;

            RiverHole h = IceRiverLayout.Hole(seed, p.Cycle, p.Lane, next);
            float first = h.V - way * h.HalfLong, last = h.V + way * h.HalfLong;
            if ((riderV - first) * way < 0f) return false;     // it gets to them before that

            // Where the straight way crosses it, at the one lip and at the other
            float wide = h.HalfWide + RimRoom, x = p.CentreX + p.U, from = (first - p.V) * way > 0f ? first : p.V;
            float slant = (riderX - x) / Math.Max(1f, Math.Abs(riderV - p.V)) * way;
            float atFirst = AcrossAt(seed, in p, x, slant, from) - h.U, atLast = AcrossAt(seed, in p, x, slant, last) - h.U;
            if (Math.Abs(atFirst) >= wide && Math.Abs(atLast) >= wide && Math.Sign(atFirst) == Math.Sign(atLast)) return false;

            // Round by the nearer side, on the ice and not off its edge
            float own = p.U - h.U, side = Math.Abs(own) > 1f ? Math.Sign(own) : -Math.Sign(h.U);
            float v = nearest > 1f ? first : p.V + way * Ahead * 0.5f;
            if ((v - last) * way > 1f) v = last + way;
            toX = IceRiverLayout.CentreX(seed, p.Cycle, p.Lane, v) + h.U + side * (wide + 0.5f);
            toZ = start + v;
            return true;
        }

        private static float AcrossAt(int seed, in RiverPlace p, float x, float slant, float v)
        {
            return x + slant * (v - p.V) - IceRiverLayout.CentreX(seed, p.Cycle, p.Lane, v);
        }

        // The hole it changes levels through: the one it is in, else the next one down the river. For a rider who is slow, or up the river from it, the one
        // that is least out of its way
        private static bool ToAHole(int seed, in RiverPlace p, RiverLevel own, double riderAhead, bool slow, ref double toX, ref double toZ)
        {
            int best = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < IceRiverLayout.Holes(seed, p.Cycle, p.Lane); i++)
            {
                RiverHole h = IceRiverLayout.Hole(seed, p.Cycle, p.Lane, i);
                if (h.Contains(p.U, p.V))
                {
                    best = i;
                    break;
                }
                float way = h.V - h.HalfLong * 0.5f - p.V;
                bool back = slow || riderAhead < -Close;
                if (way < 0f && !back) continue;
                float cost = Math.Abs(way) + (back ? (float)Math.Abs(way - riderAhead) : 0f);
                if (cost >= nearest) continue;
                nearest = cost;
                best = i;
            }
            if (best < 0) return false;

            RiverHole hole = IceRiverLayout.Hole(seed, p.Cycle, p.Lane, best);
            float inV = Math.Min(hole.HalfLong, 4f), top = hole.V - hole.HalfLong + inV, end = hole.V + hole.HalfLong - inV;
            float v = hole.V > p.V ? top : end;
            if (hole.Contains(p.U, p.V)) v = riderAhead < 0 ? hole.V - hole.HalfLong : hole.V + hole.HalfLong + 1f;

            // Beside the log that comes up or leads down through it
            float u = hole.U;
            if (hole.Log >= 0 || hole.Slide >= 0) u += (p.U < hole.U ? -1f : 1f) * hole.HalfWide * 0.55f;

            // A long way off it comes down the river with its bends, and only the last stretch over to the hole
            bool far = Math.Abs(v - p.V) > Ahead;
            if (far) v = p.V + Math.Sign(v - p.V) * Ahead;
            toX = IceRiverLayout.CentreX(seed, p.Cycle, p.Lane, v) + u;
            toZ = IceRiverLayout.Start(p.Cycle) + v;
            if (far && own == RiverLevel.Under) Bed(seed, in p, (float)toX, v, WallRoom, out toX, out toZ);
            return true;
        }

        /// <summary>
        /// Holds its next step (x, z) where it can be: under the ice between the bed's walls, and in a hole that it drops or leaps through (inAir) inside the
        /// rim until it is through, over metres its feet are over the top of the ice there. fromX, fromZ: where it is. True when the step was changed.
        /// </summary>
        public static bool Hold(int seed, TerrainFeatureSettings s, RiverLevel own, RiverLevel want, float fromX, double fromZ, float over, bool inAir, ref float x, ref double z)
        {
            if (!IceRiverLayout.TryAt(seed, s, fromX, fromZ, out RiverPlace p) || p.V <= IceRiverLayout.SheetFrom || p.V >= IceRiverLayout.SheetTo) return false;

            int hole = IceRiverLayout.HoleAt(seed, p.Cycle, p.Lane, p.U, p.V);
            double start = IceRiverLayout.Start(p.Cycle);
            bool through = want == RiverLevel.Top ? over >= -OutOfIt : over < -(IceRiverLayout.SheetThick + Tall);
            if (hole >= 0 && inAir && !through)
            {
                RiverHole h = IceRiverLayout.Hole(seed, p.Cycle, p.Lane, hole);
                double heldZ = start + Clamp((float)(z - start), h.V - h.HalfLong + InsideRim, h.V + h.HalfLong - InsideRim);
                float middle = IceRiverLayout.CentreX(seed, p.Cycle, p.Lane, (float)(heldZ - start)) + h.U;
                float heldX = Clamp(x, middle - h.HalfWide + InsideRim, middle + h.HalfWide - InsideRim);
                if (heldX == x && heldZ == z) return false;
                x = heldX;
                z = heldZ;
                return true;
            }

            if (own != RiverLevel.Under) return false;
            Floor(seed, p.Cycle, p.Lane, (float)(z - start), WallReach, out float least, out float most);
            float kept = Clamp(x, least, most);
            if (kept == x) return false;
            x = kept;
            return true;
        }

        /// <summary>Course x where it appears at z, up the course from a rider at riderX whose way is way: in the bed, on the ice clear of a hole, or straight up the course from them.</summary>
        public static double SpawnX(int seed, TerrainFeatureSettings s, RiverLevel way, double riderX, double z)
        {
            if (way == RiverLevel.None || !IceRiverLayout.TryAt(seed, s, (float)riderX, z, out RiverPlace p) || p.V < IceRiverLayout.RampFrom || p.V > IceRiverLayout.RiseTo) return riderX;
            if (way == RiverLevel.Under)
            {
                Floor(seed, p.Cycle, p.Lane, p.V, WallRoom, out float least, out float most);
                double x = Clamp((float)riderX, least, most);
                if (Math.Abs(p.V - IceRiverLayout.SheetFrom) > 4) x = IceRiverLayout.NearestOpenX(seed, x, z);

                // Not in the wall beside ice that reaches so far: on the way that is clear of it
                Floor(seed, p.Cycle, p.Lane, p.V, WallReach, out least, out most);
                return x >= least && x <= most ? x : IceRiverLayout.NearestOpenX(seed, p.CentreX + ClearIceLayout.Way(seed, p.Cycle, p.Lane, p.V), z);
            }
            if (p.V < IceRiverLayout.SheetFrom + 4f) return Math.Abs(p.U) >= BankLine ? riderX : p.CentreX + (p.U < 0f ? -BankLine : BankLine);
            int hole = IceRiverLayout.HoleAt(seed, p.Cycle, p.Lane, p.U, p.V);
            if (hole < 0) return riderX;
            RiverHole h = IceRiverLayout.Hole(seed, p.Cycle, p.Lane, hole);
            return p.CentreX + h.U + (p.U < h.U ? -1f : 1f) * (h.HalfWide + RimRoom);
        }

        /// <summary>
        /// Its pace (m/s) while the rider is on the other level: no nearer to them than Behind, so that it is not there first when they
        /// come up or down to it, unless they dawdle. gap: metres up the course from them.
        /// </summary>
        public static float Pace(float pace, RiverLevel own, RiverLevel want, float gap, float riderSpeed)
        {
            if (own == want || own == RiverLevel.None || want == RiverLevel.None || gap < 0f || !(riderSpeed >= SlowRider)) return pace;
            return Math.Min(pace, Math.Max(0f, riderSpeed + gap - Behind));
        }

        private static float Clamp(float value, float least, float most) => value < least ? least : value > most ? most : value;
    }
}
