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

        // Its middle from the foot of the bed's walls (and when it reaches for a rider there), from a hole's rim, and from a log's (m)
        private const float WallRoom = 3f, WallReach = 1.2f, RimRoom = 2.5f, LogRoom = 2.2f;

        // On top at the head it keeps this far out from the middle, on the bank beside the ramp; under it, this near it (m)
        private const float BankLine = 33f, RampLine = 14f;

        // Below this far into the section it no longer changes over between the bank and the ramp: the ice begins too soon (m)
        private const float LastTurn = 145f;

        // How far ahead a hole is gone round on top, and a log under the ice (m)
        private const float LookForHoles = 45f, LookForLogs = 25f;

        // In a hole: this far inside its rim until it is through (m), its height, and how near the ice's top is out (m)
        private const float InsideRim = 1f, Tall = 3f, OutOfIt = 0.1f;

        /// <summary>
        /// Which way it wants to be on: the rider's. While theirs is open (above the ramp, below the foot, off the river) it keeps
        /// to its own.
        /// </summary>
        public static RiverLevel Wanted(RiverLevel own, RiverLevel rider) => rider != RiverLevel.None ? rider : own;

        /// <summary>
        /// How far its floor lies over the height field at (x, z), on its way own and wanting to be on want: the ice for one on
        /// top, the bed under it; and in a hole the top of the ice for one who wants up through it, and nothing for one who wants down.
        /// </summary>
        public static float Rise(int seed, TerrainFeatureSettings s, RiverLevel own, RiverLevel want, float x, double z)
        {
            if (own != RiverLevel.Top && want != RiverLevel.Top) return 0f;
            if (IceRiverLayout.TryTop(seed, s, x, z, out float rise)) return own == RiverLevel.Top ? rise : 0f;
            return want == RiverLevel.Top && RiverFloors.TryPlane(seed, s, x, z, out rise) ? rise : 0f;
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

            if (own != want && want != RiverLevel.None && ToAHole(seed, in p, own, dz, slow, ref toX, ref toZ)) return true;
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
            float middle = IceRiverLayout.CentreX(seed, p.Cycle, p.Lane, v);
            float most = FootAt(v) - room;
            toX = middle + Clamp(riderX - middle, -most, most);
            toZ = IceRiverLayout.Start(p.Cycle) + v;
        }

        private static float FootAt(float v)
        {
            IceRiverLayout.Sides(v, out double foot, out _);
            return Math.Max((float)foot, WallRoom + 1f);
        }

        // Under the ice: down the bed with its bends, over to the rider's side, and round the logs' feet
        private static bool DownTheTunnel(int seed, in RiverPlace p, float riderX, double riderZ, bool close, ref double toX, ref double toZ)
        {
            double start = IceRiverLayout.Start(p.Cycle);
            float v = close ? (float)(riderZ - start) : riderZ - start < p.V ? p.V - Ahead : p.V + Ahead;
            Bed(seed, in p, riderX, v, close ? WallReach : WallRoom, out toX, out toZ);

            for (int i = IceRiverLayout.Logs(seed, p.Cycle, p.Lane) - 1; i >= 0; i--)
            {
                RiverLog log = IceRiverLayout.Log(seed, p.Cycle, p.Lane, i);
                float low = LowUntil(in log);
                if (p.V > low || p.V + LookForLogs < log.FootV) continue;
                float from = p.CentreX + p.U - log.X, to = (float)toX - log.X;
                if (Math.Abs(to) >= LogRoom && Math.Sign(to) == Math.Sign(from) || close && riderZ - start < log.FootV) break;

                // By on the side it is on already
                float side = from < 0f ? -1f : 1f;
                toX = log.X + side * Math.Max(LogRoom + 0.3f, side * to);
                break;
            }
            return true;
        }

        // How far down a log it has to go round it and not under (v)
        private static float LowUntil(in RiverLog log)
        {
            float under = (float)-IceRiverLayout.Depth + Tall + 2f * IceRiverLayout.LogRadius;
            return log.FootV + (log.TipV - log.FootV) * (under - log.FootHeight) / (log.TipHeight - log.FootHeight);
        }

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

            // Beside the log that comes up through it
            float u = hole.U;
            if (hole.Log >= 0) u += (p.U < hole.U ? -1f : 1f) * hole.HalfWide * 0.55f;

            // A long way off it comes down the river with its bends, and only the last stretch over to the hole
            if (Math.Abs(v - p.V) > Ahead)
            {
                v = p.V + Math.Sign(v - p.V) * Ahead;
                float most = FootAt(v) - WallRoom;
                if (own == RiverLevel.Under) u = Clamp(u, -most, most);
            }
            toX = IceRiverLayout.CentreX(seed, p.Cycle, p.Lane, v) + u;
            toZ = IceRiverLayout.Start(p.Cycle) + v;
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
            float v = (float)(z - start), centre = IceRiverLayout.CentreX(seed, p.Cycle, p.Lane, v), most = FootAt(v) - 1f;
            float kept = Clamp(x, centre - most, centre + most);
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
                float most = FootAt(p.V) - WallRoom;
                double x = p.CentreX + Clamp(p.U, -most, most);
                return Math.Abs(p.V - IceRiverLayout.SheetFrom) > 4 ? IceRiverLayout.NearestOpenX(seed, x, z) : x;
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
