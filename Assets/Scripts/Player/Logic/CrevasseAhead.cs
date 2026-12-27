using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>What the crevasse warning makes of the ice ahead of the rider.</summary>
    public struct CrevasseWarning
    {
        /// <summary>The rider's line runs into an open crevasse within range: turn off it, either way.</summary>
        public bool OnLine;

        /// <summary>A crevasse lies just off the line on that side, within range.</summary>
        public bool Left;
        public bool Right;

        /// <summary>The one that matters most: the first on the line, else the nearest beside it.</summary>
        public Crevasse Crevasse;

        /// <summary>How far ahead along the line it starts (OnLine), metres.</summary>
        public double Distance;

        /// <summary>The point of it nearest the rider (world X and Z), where its ice creaks from.</summary>
        public double NearestX;
        public double NearestZ;

        public bool Found => OnLine || Left || Right;

        /// <summary>The same number for the same crevasse every time, so it creaks once.</summary>
        public long Id => ((long)Crevasse.Column << 32) ^ (uint)(Crevasse.Row * GlacierLayout.MostPieces + Crevasse.Piece);
    }

    /// <summary>
    /// Looks along the rider's line of travel for open crevasses: dead ahead, or close beside
    /// the line, within Range metres, or further ahead at speed (RangeAt). Pure: the glacier layout, the rider's position and the way
    /// they are moving are all it needs.
    /// </summary>
    public static class CrevasseAhead
    {
        /// <summary>How far ahead along the line of travel crevasses are warned about, metres, at an easy pace...</summary>
        public const double Range = 25;

        /// <summary>... and when riding faster this many seconds ahead, up to MostRange (one beside the line within Range as ever).</summary>
        public const double Notice = 1.25;
        public const double MostRange = 45;

        /// <summary>Half the width of the rider's line: the board plus a little slide.</summary>
        public const double LineHalfWidth = 2.5;

        /// <summary>Beside the line out to here (from its middle) still sounds the alarm.</summary>
        public const double SideReach = 8.5;

        private const double Step = 1;
        private const double SideStep = 1.5;

        /// <summary>How far ahead a rider at this speed (m/s) is warned: Range, or Notice seconds of riding.</summary>
        public static double RangeAt(double speed) => Math.Max(Range, Math.Min(MostRange, speed * Notice));

        /// <summary>
        /// Scan the line from (x, z) heading (dirX, dirZ) (any length; +Z when zero), range metres ahead (RangeAt).
        /// scratch is used for the crevasse lookup and cleared first.
        /// </summary>
        public static CrevasseWarning Scan(int seed, TerrainFeatureSettings s, double x, double z,
            double dirX, double dirZ, List<Crevasse> scratch, double range = Range)
        {
            var warning = new CrevasseWarning();
            if (scratch == null || !GlacierLayout.Enabled(s)) return warning;

            double length = Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (length < 1e-6)
            {
                dirX = 0;
                dirZ = 1;
            }
            else
            {
                dirX /= length;
                dirZ /= length;
            }

            // The rider's right, looking along the line
            double rightX = dirZ;
            double rightZ = -dirX;

            double endX = x + dirX * range;
            double endZ = z + dirZ * range;
            if (Math.Max(z, endZ) + SideReach < GlacierLayout.StartZ + GlacierLayout.CrevasseInset) return warning;

            scratch.Clear();
            GlacierLayout.CrevassesInRect(seed, s,
                Math.Min(x, endX) - SideReach - 1, Math.Min(z, endZ) - SideReach - 1,
                Math.Max(x, endX) + SideReach + 1, Math.Max(z, endZ) + SideReach + 1, scratch);

            double nearestBeside = double.MaxValue;
            int steps = (int)Math.Round(range / Step);

            for (int k = 0; k < scratch.Count; k++)
            {
                Crevasse c = scratch[k];
                bool onLine = false;
                bool left = false;
                bool right = false;
                double ahead = 0;

                for (int i = 0; i <= steps && !onLine; i++)
                {
                    double d = i * Step;
                    double px = x + dirX * d;
                    double pz = z + dirZ * d;

                    // Too far from this one for anything across the line to reach it
                    if (c.BoxDistance(px, pz) > SideReach) continue;

                    for (double o = -LineHalfWidth; o <= LineHalfWidth + 1e-9; o += LineHalfWidth)
                    {
                        if (Open(c, px + rightX * o, pz + rightZ * o))
                        {
                            onLine = true;
                            ahead = d;
                            break;
                        }
                    }
                    if (onLine) break;
                    if (d > Range) continue;

                    for (double o = LineHalfWidth + SideStep; o <= SideReach + 1e-9; o += SideStep)
                    {
                        if (!right && Open(c, px + rightX * o, pz + rightZ * o)) right = true;
                        if (!left && Open(c, px - rightX * o, pz - rightZ * o)) left = true;
                    }
                }

                if (onLine)
                {
                    // The first one the line meets is the one to warn about
                    if (!warning.OnLine || ahead < warning.Distance)
                    {
                        warning.OnLine = true;
                        warning.Distance = ahead;
                        SetNearest(ref warning, c, x, z);
                    }
                    continue;
                }

                if (!left && !right) continue;
                warning.Left |= left;
                warning.Right |= right;

                double beside = c.Distance(x, z);
                if (!warning.OnLine && beside < nearestBeside)
                {
                    nearestBeside = beside;
                    SetNearest(ref warning, c, x, z);
                }
            }

            return warning;
        }

        /// <summary>
        /// For a crevasse dead ahead (distance along the line, as Scan gives it): true when the
        /// quicker way round is to the rider's left, that is when the middle of its open span,
        /// where the line meets it, lies to the right of the line. Dead centre counts as left.
        /// </summary>
        public static bool WayOutLeft(Crevasse c, double x, double z, double dirX, double dirZ, double distance)
            => WayOut(c, x, z, dirX, dirZ, distance) >= 0;

        /// <summary>How far to the right of the line that middle lies, metres: the further, the quicker the way round to the left (below 0: to the right).</summary>
        public static double WayOut(Crevasse c, double x, double z, double dirX, double dirZ, double distance)
        {
            double length = Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (length < 1e-6)
            {
                dirX = 0;
                dirZ = 1;
            }
            else
            {
                dirX /= length;
                dirZ /= length;
            }

            double hitX = x + dirX * distance;
            double hitZ = z + dirZ * distance;
            int row = (int)Math.Floor(hitZ / GlacierLayout.Quad);
            if (row < c.Top) row = c.Top;
            else if (row >= c.Bottom) row = c.Bottom - 1;

            double middle = (c.MinX + c.MaxX) * 0.5;
            if (c.TryGetSpan(row, out int first, out int end))
            {
                middle = (first + end) * 0.5 * GlacierLayout.Quad;
            }

            // The rider's right is (dirZ, -dirX); the slot runs down the slope, so across it is x
            return (middle - hitX) * dirZ;
        }

        private static bool Open(Crevasse c, double x, double z)
        {
            return c.ContainsQuad((int)Math.Floor(x / GlacierLayout.Quad), (int)Math.Floor(z / GlacierLayout.Quad));
        }

        private static void SetNearest(ref CrevasseWarning warning, Crevasse c, double x, double z)
        {
            warning.Crevasse = c;
            c.Nearest(x, z, out warning.NearestX, out warning.NearestZ);
        }
    }
}
