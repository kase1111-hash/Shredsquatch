using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The room between a crevasse's walls for a rider falling down it, as plain arithmetic on the layout: which hole they
    /// are in, how much of the ride's own motion is left to them, and the pull to the middle, so that no fall
    /// goes through a wall whatever the hole's shape. x and z are the course's.
    /// </summary>
    public static class CrevasseRoom
    {
        /// <summary>Per second: the ride's own motion dies away.</summary>
        public const double CarryDecay = 4;

        /// <summary>Kept between the rider and the walls, and from the hole's ends while carried along it (m).</summary>
        public const double WallMargin = 1.5;
        public const double EndMargin = 6;

        // Never nearer to a wall than this (m)
        private const double Skin = 0.3;

        /// <summary>The pull toward the middle, per second, and at most (m/s).</summary>
        public const double CentreGain = 1.5;
        public const double MaxCentreSpeed = 2;

        /// <summary>The hole over (or nearest to) x and z among these; false when there are none.</summary>
        public static bool Find(List<Crevasse> near, double x, double z, out Crevasse slot)
        {
            slot = default;
            double best = double.MaxValue;
            for (int i = 0; i < near.Count; i++)
            {
                double distance = near[i].Distance(x, z);
                if (distance < best)
                {
                    best = distance;
                    slot = near[i];
                }
            }
            return best < double.MaxValue;
        }

        /// <summary>The open span across the hole at the row of z, clamped to the hole's rows.</summary>
        public static void SpanAt(in Crevasse slot, double z, out double minX, out double maxX)
        {
            int row = (int)Math.Floor(z / GlacierLayout.Quad);
            row = Math.Max(slot.Top, Math.Min(slot.Bottom - 1, row));
            if (slot.TryGetSpan(row, out int first, out int end))
            {
                minX = first * GlacierLayout.Quad;
                maxX = end * GlacierLayout.Quad;
            }
            else
            {
                minX = slot.MinX;
                maxX = slot.MaxX;
            }
        }

        /// <summary>
        /// Where a fall that begins at (x, z) starts, back over the hole if the rider was carried in under
        /// its edge, and how much of their velocity they keep: never so much that it takes them through a
        /// wall before it has died away.
        /// </summary>
        public static void Enter(in Crevasse slot, ref double x, ref double z, ref double velX, ref double velZ)
        {
            // In the row nearest to them: straight across from where they are it may be a long way off, where the hole bends
            z = Clamp(z, slot.MinZ + WallMargin, slot.MaxZ - WallMargin);
            const double q = GlacierLayout.Quad;
            double nearest = double.MaxValue, at = z;
            for (int row = slot.Top; row < slot.Bottom; row++)
            {
                slot.TryGetSpan(row, out int first, out int end);
                double here = Clamp(z, row * q + Skin, (row + 1) * q - Skin), dx = Clamp(x, first * q, end * q) - x;
                double far = dx * dx + (here - z) * (here - z);
                if (far >= nearest) continue;
                nearest = far;
                at = here;
            }
            z = Clamp(at, slot.MinZ + WallMargin, slot.MaxZ - WallMargin);

            SpanAt(in slot, z, out double minX, out double maxX);
            double left = minX + WallMargin, right = maxX - WallMargin;
            if (left > right) left = right = (minX + maxX) * 0.5;
            x = Clamp(x, left, right);

            double top = slot.MinZ + EndMargin, bottom = slot.MaxZ - EndMargin;
            if (top > bottom) top = bottom = (slot.MinZ + slot.MaxZ) * 0.5;
            velX = Clamp(velX, (left - x) * CarryDecay, (right - x) * CarryDecay);
            velZ = Clamp(velZ, Math.Min(0, (top - z) * CarryDecay), Math.Max(0, (bottom - z) * CarryDecay));
        }

        /// <summary>
        /// How a falling rider at (x, z) moves across for the next dt seconds (m/s): what is left of the ride's own motion
        /// (vel, which dies away), and the pull to the middle of the hole's row and off its ends. Never into a wall:
        /// a hole's rows are not all as wide, so a row that is shut below or above where they are holds them in theirs.
        /// </summary>
        public static void Steer(in Crevasse slot, double x, double z, double dt, ref double velX, ref double velZ,
            out double driftX, out double driftZ)
        {
            double keep = Math.Exp(-CarryDecay * dt);
            velX *= keep;
            velZ *= keep;

            SpanAt(in slot, z, out double minX, out double maxX);
            driftX = velX + Clamp(((minX + maxX) * 0.5 - x) * CentreGain, -MaxCentreSpeed, MaxCentreSpeed);
            double top = slot.MinZ + WallMargin, bottom = slot.MaxZ - WallMargin;
            driftZ = velZ + (z < top ? Math.Min((top - z) * CentreGain, MaxCentreSpeed)
                : z > bottom ? -Math.Min((z - bottom) * CentreGain, MaxCentreSpeed) : 0);
            if (!(dt > 0)) return;

            double nextX = Clamp(x + driftX * dt, Math.Min(x, minX + Skin), Math.Max(x, maxX - Skin));
            driftX = (nextX - x) / dt;

            double nextZ = z + driftZ * dt + (driftZ < 0 ? -Skin : Skin);
            if ((int)Math.Floor(nextZ / GlacierLayout.Quad) == (int)Math.Floor(z / GlacierLayout.Quad)) return;
            SpanAt(in slot, nextZ, out minX, out maxX);
            if (nextZ >= slot.MinZ && nextZ < slot.MaxZ && nextX >= minX + Skin && nextX <= maxX - Skin) return;
            driftZ = 0;
            velZ = 0;
        }

        private static double Clamp(double v, double least, double most) => v < least ? least : (v > most ? most : v);
    }
}
