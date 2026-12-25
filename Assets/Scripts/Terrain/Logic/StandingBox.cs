using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Something that stands (or gapes) in the way of who runs, as a box on the ground with the room they keep from it already counted, and the
    /// shortest way round several of them, from corner to corner (NextStop). A side that is an infinity away is closed: there is
    /// no way by there. x across, z down the mountain. Engine-free.
    /// </summary>
    public struct StandingBox
    {
        public double X0, X1, Z0, Z1;

        // A line this far inside a box is still taken to pass it by, or who runs along its side would be stopped by it (m)
        private const double Brush = 0.4;

        /// <summary>NextStop looks at no more of them than this.</summary>
        public const int Most = 16;

        // Nearer than this it is at a corner already (m)
        private const double AtIt = 0.05;

        public StandingBox(double x0, double x1, double z0, double z1)
        {
            X0 = x0;
            X1 = x1;
            Z0 = z0;
            Z1 = z1;
        }

        private bool Holds(double x, double z) => x > X0 + Brush && x < X1 - Brush && z > Z0 + Brush && z < Z1 - Brush;

        // True when the straight line from one place to another goes through it
        private bool Meets(double fromX, double fromZ, double toX, double toZ)
        {
            double at = 0, until = 1;
            return Between(fromX, toX - fromX, X0 + Brush, X1 - Brush, ref at, ref until) && Between(fromZ, toZ - fromZ, Z0 + Brush, Z1 - Brush, ref at, ref until) && at < until;
        }

        // Narrows the stretch of the line that lies between two sides
        private static bool Between(double from, double way, double least, double most, ref double at, ref double until)
        {
            if (Math.Abs(way) < 1e-9) return from > least && from < most;
            double a = (least - from) / way, b = (most - from) / way;
            at = Math.Max(at, Math.Min(a, b));
            until = Math.Min(until, Math.Max(a, b));
            return true;
        }

        // Moves a place that is in one of them straight to the nearest side of one where it is in none; not at all when there is no such place. False when it was in none
        private static bool PutOutside(ReadOnlySpan<StandingBox> boxes, ref double x, ref double z)
        {
            double nearest = double.PositiveInfinity, bestX = x, bestZ = z;
            bool held = false;
            for (int i = 0; i < boxes.Length; i++)
            {
                if (!boxes[i].Holds(x, z)) continue;
                held = true;
                for (int side = 0; side < 4; side++)
                {
                    double sideX = side == 0 ? boxes[i].X0 : side == 1 ? boxes[i].X1 : x, sideZ = side == 2 ? boxes[i].Z0 : side == 3 ? boxes[i].Z1 : z;
                    double away = Math.Abs(sideX - x) + Math.Abs(sideZ - z);
                    if (!(away < nearest) || Held(boxes, sideX, sideZ)) continue;
                    nearest = away;
                    bestX = sideX;
                    bestZ = sideZ;
                }
            }
            x = bestX;
            z = bestZ;
            return held;
        }

        private static bool Held(ReadOnlySpan<StandingBox> boxes, double x, double z)
        {
            for (int i = 0; i < boxes.Length; i++) if (boxes[i].Holds(x, z)) return true;
            return false;
        }

        /// <summary>
        /// Where to run to first from a place on the shortest way to another round all of these: that place itself when the straight way is free (or as near to it
        /// as they can stand, when it is in one of them), else a corner. For one who is in one of them, straight out of it.
        /// reach: where they cannot stand as near to it as this (m), what it is in counts for nothing.
        /// </summary>
        public static void NextStop(Span<StandingBox> boxes, double reach, double fromX, double fromZ, ref double toX, ref double toZ)
        {
            if (boxes.Length > Most) boxes = boxes.Slice(0, Most);
            double outX = toX, outZ = toZ;
            if (PutOutside(boxes, ref outX, ref outZ))
            {
                if (Length(outX - toX, outZ - toZ) > reach)
                {
                    int left = 0;
                    for (int i = 0; i < boxes.Length; i++) if (!boxes[i].Holds(toX, toZ)) boxes[left++] = boxes[i];
                    boxes = boxes.Slice(0, left);
                }
                else
                {
                    toX = outX;
                    toZ = outZ;
                }
            }
            outX = fromX;
            outZ = fromZ;
            if (PutOutside(boxes, ref outX, ref outZ))
            {
                toX = outX;
                toZ = outZ;
                return;
            }
            if (Free(boxes, fromX, fromZ, toX, toZ)) return;

            // From the start (the last of the stops) to whatever stop is the least far off, again and again, until that is the one it is all for
            int count = boxes.Length * 4 + 2, goal = count - 2;
            Span<double> xs = stackalloc double[count], zs = stackalloc double[count], way = stackalloc double[count];
            Span<int> before = stackalloc int[count];
            Span<bool> done = stackalloc bool[count];
            for (int i = 0; i < count; i++)
            {
                way[i] = double.PositiveInfinity;
                before[i] = -1;
                done[i] = false;
                if (i >= goal) continue;
                StandingBox box = boxes[i >> 2];
                xs[i] = (i & 1) == 0 ? box.X0 : box.X1;
                zs[i] = (i & 2) == 0 ? box.Z0 : box.Z1;
                done[i] = double.IsInfinity(xs[i]);
            }
            xs[goal] = toX;
            zs[goal] = toZ;
            xs[goal + 1] = fromX;
            zs[goal + 1] = fromZ;
            way[goal + 1] = 0;

            int nearest = goal + 1;
            for (int at = goal + 1; at >= 0 && at != goal;)
            {
                done[at] = true;
                for (int i = 0; i < count; i++)
                {
                    if (done[i]) continue;
                    double there = way[at] + Length(xs[i] - xs[at], zs[i] - zs[at]);
                    if (!(there < way[i]) || !Free(boxes, xs[at], zs[at], xs[i], zs[i])) continue;
                    way[i] = there;
                    before[i] = at;
                }
                at = -1;
                for (int i = 0; i < count; i++) if (!done[i] && !double.IsInfinity(way[i]) && (at < 0 || way[i] < way[at])) at = i;
                if (at >= 0 && Length(xs[at] - toX, zs[at] - toZ) < Length(xs[nearest] - toX, zs[nearest] - toZ)) nearest = at;
            }

            // Back up the way that was found to its first stop. Where there is none, to as near as one gets; and it does not stay there for good, but runs straight on
            int stop = before[goal] >= 0 ? goal : nearest;
            if (stop == goal + 1 || way[stop] < AtIt) return;
            while (before[stop] != goal + 1 && way[before[stop]] >= AtIt) stop = before[stop];
            toX = xs[stop];
            toZ = zs[stop];
        }

        private static bool Free(ReadOnlySpan<StandingBox> boxes, double fromX, double fromZ, double toX, double toZ)
        {
            for (int i = 0; i < boxes.Length; i++) if (boxes[i].Meets(fromX, fromZ, toX, toZ)) return false;
            return true;
        }

        private static double Length(double x, double z) => Math.Sqrt(x * x + z * z);
    }
}
