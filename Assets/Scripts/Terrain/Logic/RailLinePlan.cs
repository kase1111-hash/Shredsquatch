using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where a long rail goes over the snow: a knot about every 8 m along its path, each at the
    /// line's riding height, eased so that no two stretches meet at more than MaxKink degrees, with
    /// the snow kept clear under every stretch, and a snow ramp up to it at the uphill end. Engine-free.
    /// </summary>
    public sealed class RailLinePlan
    {
        /// <summary>Metres between knots along the path, about (a whole number of them fill the line).</summary>
        public const double KnotSpacing = 8;
        /// <summary>The sharpest two stretches may meet at (degrees), height and plan together.</summary>
        public const double MaxKink = 12;
        /// <summary>The sharpest the path may bend in plan at a knot (degrees): sharper bends are eased.</summary>
        public const double MaxBend = 8;
        /// <summary>A long rail's shortest and longest length (m), and the longest of the ordinary ones.</summary>
        public const double MinLength = 80, MaxLength = 275, MaxUsual = 120;
        /// <summary>The ramp's foot is this far over the snow (m), low enough to ride onto (GrindLineRules.StepUpHeight).</summary>
        public const double RampFoot = 0.1;
        /// <summary>The snow stays this far under the line between knots (m), and under the ramp.</summary>
        public const double Clearance = 0.3, RampClearance = 0.04;
        /// <summary>Easing may bring a knot down to this share of the riding height, over its snow.</summary>
        public const double LeastHeight = 0.8;
        /// <summary>One 8 m stretch of ramp for each of these metres of height.</summary>
        public const double RampRise = 1.2;
        /// <summary>The snow is looked at this often along the line (m).</summary>
        public const double SampleStep = 1;

        // The easing works a little inside the limits, so what is left when it stops is inside them
        private const double Ease = 0.97;
        private const int MaxSweeps = 4000;
        private const double Settled = 1e-4;

        /// <summary>The knots in riding order: course x and z, and the riding height in the frame of the spec's Ground.</summary>
        public readonly double[] X, Z, Y;
        /// <summary>The snow's height under each knot (Y less the spec's height where the spec has no Ground).</summary>
        public readonly double[] Snow;
        /// <summary>The ramp covers the stretches before this knot (0 = no ramp).</summary>
        public readonly int RampKnot;
        /// <summary>
        /// The line's pieces: piece p runs from knot Pieces[p] to knot Pieces[p + 1], straight in plan.
        /// </summary>
        public readonly int[] Pieces;

        private RailLinePlan(double[] x, double[] z, double[] y, double[] snow, int rampKnot, int[] pieces)
        {
            X = x;
            Z = z;
            Y = y;
            Snow = snow;
            RampKnot = rampKnot;
            Pieces = pieces;
        }

        /// <summary>Knots.</summary>
        public int Count => X.Length;

        /// <summary>The line's length (m), ramp and falls included.</summary>
        public double Length
        {
            get
            {
                double length = 0;
                for (int i = 1; i < Count; i++)
                {
                    double dx = X[i] - X[i - 1], dy = Y[i] - Y[i - 1], dz = Z[i] - Z[i - 1];
                    length += Math.Sqrt(dx * dx + dy * dy + dz * dz);
                }
                return length;
            }
        }

        /// <summary>The angle (degrees) the stretches before and after a knot meet at; 0 at the ends.</summary>
        public double KinkAt(int knot)
        {
            if (knot <= 0 || knot >= Count - 1) return 0;
            double ax = X[knot] - X[knot - 1], ay = Y[knot] - Y[knot - 1], az = Z[knot] - Z[knot - 1];
            double bx = X[knot + 1] - X[knot], by = Y[knot + 1] - Y[knot], bz = Z[knot + 1] - Z[knot];
            double cx = ay * bz - az * by, cy = az * bx - ax * bz, cz = ax * by - ay * bx;
            double dot = ax * bx + ay * by + az * bz;
            return Math.Atan2(Math.Sqrt(cx * cx + cy * cy + cz * cz), dot) * 180.0 / Math.PI;
        }

        /// <summary>The line's height above a point along stretch i (0 at knot i, 1 at the next).</summary>
        public double HeightOn(int stretch, double t)
        {
            return Y[stretch] + (Y[stretch + 1] - Y[stretch]) * t;
        }

        /// <summary>
        /// The plan of a spec, or null when its path has no two points apart. Needs spec.Ground unless
        /// spec.Tops gives the heights. Asks the ground at the knots and every SampleStep between them.
        /// </summary>
        public static RailLinePlan Make(in RailLineSpec spec)
        {
            if (spec.X == null || spec.Z == null || spec.X.Length < 2 || spec.X.Length != spec.Z.Length) return null;
            double plan = spec.PlanLength;
            if (!(plan > 1.0) || plan > 1000.0) return null;
            if (spec.Ground == null && (spec.Tops == null || spec.Tops.Length != spec.X.Length)) return null;

            int spans = Math.Max(1, (int)Math.Round(plan / KnotSpacing));
            var x = new double[spans + 1];
            var z = new double[spans + 1];
            var tops = spec.Tops != null && spec.Tops.Length == spec.X.Length ? new double[spans + 1] : null;
            Walk(spec, plan, x, z, tops);
            EaseBends(x, z);

            double height = spec.Height > 0 ? spec.Height : RailLineLooks.Height(spec.Look);
            var snow = new double[spans + 1];
            for (int i = 0; i <= spans; i++) snow[i] = spec.Ground != null ? spec.Ground(x[i], z[i]) : tops[i] - height;

            int ramp = 0;
            double[] y;
            if (tops != null)
            {
                y = tops;
            }
            else
            {
                ramp = spec.NoLeadIn ? 0 : Math.Min(spans, (int)Math.Ceiling(height / RampRise - 1e-9));
                y = new double[spans + 1];
                var lowest = new double[spans + 1];
                for (int i = 0; i <= spans; i++)
                {
                    double share = i < ramp ? (double)i / ramp : 1.0;
                    y[i] = snow[i] + RampFoot + (height - RampFoot) * share;
                    lowest[i] = snow[i] + (i < ramp ? RampFoot : height * LeastHeight);
                }
                EaseHeights(spec.Ground, x, z, y, lowest, ramp, Math.Min(Clearance, height * 0.5), RailLineLooks.Bend(spec.Look));
            }

            return new RailLinePlan(x, z, y, snow, ramp, Cut(x, z));
        }

        // The knots, evenly spaced along the path
        private static void Walk(in RailLineSpec spec, double plan, double[] x, double[] z, double[] tops)
        {
            int n = x.Length - 1, segment = 1;
            double before = 0;
            for (int i = 0; i <= n; i++)
            {
                double at = plan * i / n;
                double length = SegmentLength(spec, segment);
                while (segment < spec.X.Length - 1 && at > before + length)
                {
                    before += length;
                    segment++;
                    length = SegmentLength(spec, segment);
                }
                double t = length > 1e-9 ? Math.Max(0.0, Math.Min(1.0, (at - before) / length)) : 1.0;
                x[i] = spec.X[segment - 1] + (spec.X[segment] - spec.X[segment - 1]) * t;
                z[i] = spec.Z[segment - 1] + (spec.Z[segment] - spec.Z[segment - 1]) * t;
                if (tops != null) tops[i] = spec.Tops[segment - 1] + (spec.Tops[segment] - spec.Tops[segment - 1]) * t;
            }
        }

        private static double SegmentLength(in RailLineSpec spec, int segment)
        {
            double dx = spec.X[segment] - spec.X[segment - 1], dz = spec.Z[segment] - spec.Z[segment - 1];
            return Math.Sqrt(dx * dx + dz * dz);
        }

        // Cut the corners of any bend over MaxBend: the knot moves toward the middle of its neighbours
        private static void EaseBends(double[] x, double[] z)
        {
            for (int sweep = 0; sweep < MaxSweeps; sweep++)
            {
                bool moved = false;
                for (int i = 1; i < x.Length - 1; i++)
                {
                    if (Bend(x, z, i) <= MaxBend) continue;
                    x[i] += ((x[i - 1] + x[i + 1]) * 0.5 - x[i]) * 0.25;
                    z[i] += ((z[i - 1] + z[i + 1]) * 0.5 - z[i]) * 0.25;
                    moved = true;
                }
                if (!moved) return;
            }
        }

        // The bend in plan at a knot (degrees)
        private static double Bend(double[] x, double[] z, int i)
        {
            double ax = x[i] - x[i - 1], az = z[i] - z[i - 1], bx = x[i + 1] - x[i], bz = z[i + 1] - z[i];
            return Math.Atan2(Math.Abs(ax * bz - az * bx), ax * bx + az * bz) * 180.0 / Math.PI;
        }

        /// <summary>
        /// Moves the knots, as little as it can, until the snow is clear under every stretch, no knot
        /// is under the lowest it may be and no two stretches meet too sharply. Each of those is a
        /// half space of the knots' heights, and stepping onto each in turn, over and over, settles on
        /// heights that meet them all. The foot of a ramp stays where it is.
        /// </summary>
        private static void EaseHeights(Func<double, double, double> ground, double[] x, double[] z, double[] y, double[] lowest,
            int ramp, double clearance, double bend)
        {
            int n = x.Length - 1;
            int still = ramp > 0 ? 0 : -1;
            var run = new double[n];
            var limit = new double[n + 1];
            var snow = new double[n][];
            for (int i = 0; i < n; i++)
            {
                double dx = x[i + 1] - x[i], dz = z[i + 1] - z[i];
                run[i] = Math.Max(1e-6, Math.Sqrt(dx * dx + dz * dz));

                double clear = i < ramp ? RampClearance : clearance;
                snow[i] = new double[Math.Max(2, (int)Math.Ceiling(run[i] / SampleStep)) - 1];
                for (int k = 0; k < snow[i].Length; k++)
                {
                    double t = (k + 1.0) / (snow[i].Length + 1);
                    snow[i][k] = ground(x[i] + dx * t, z[i] + dz * t) + clear;
                }
            }
            for (int i = 1; i < n; i++)
            {
                double plan = Bend(x, z, i);
                double allowed = Math.Sqrt(Math.Max(0.01, MaxKink * MaxKink - plan * plan));

                // The ramp and the knot it ends at may bend as sharply as any line: it is short
                if (i > ramp) allowed = Math.Min(allowed, bend);
                limit[i] = Math.Tan(allowed * Ease * Math.PI / 180.0);
            }

            for (int sweep = 0; sweep < MaxSweeps; sweep++)
            {
                double most = 0;
                for (int i = 1; i < n; i++)
                {
                    double a = 1 / run[i - 1], b = 1 / run[i];
                    double turn = (y[i + 1] - y[i]) * b - (y[i] - y[i - 1]) * a;
                    double over = turn > limit[i] ? turn - limit[i] : turn < -limit[i] ? turn + limit[i] : 0;
                    if (over == 0) continue;

                    double first = i - 1 == still ? 0 : a;
                    double move = over / (first * first + (a + b) * (a + b) + b * b);
                    y[i - 1] -= move * first;
                    y[i] += move * (a + b);
                    y[i + 1] -= move * b;
                    most = Math.Max(most, Math.Abs(move) * (a + b));
                }
                for (int i = 0; i < n; i++)
                {
                    for (int k = 0; k < snow[i].Length; k++)
                    {
                        double t = (k + 1.0) / (snow[i].Length + 1);
                        double need = snow[i][k] - (y[i] + (y[i + 1] - y[i]) * t);
                        if (need <= 0) continue;

                        double first = i == still ? 0 : 1 - t;
                        double move = need / (first * first + t * t);
                        y[i] += move * first;
                        y[i + 1] += move * t;
                        most = Math.Max(most, move);
                    }
                }
                for (int i = 0; i <= n; i++)
                {
                    if (i == still || y[i] >= lowest[i]) continue;
                    most = Math.Max(most, lowest[i] - y[i]);
                    y[i] = lowest[i];
                }
                if (most < Settled) return;
            }
        }

        // A new piece at every bend in plan: a grind line is straight in plan
        private static int[] Cut(double[] x, double[] z)
        {
            const double Straight = 0.05;
            const int MostSpans = 4;
            var cuts = new List<int> { 0 };
            for (int i = 1; i < x.Length - 1; i++)
            {
                if (Bend(x, z, i) > Straight || i - cuts[cuts.Count - 1] >= MostSpans) cuts.Add(i);
            }
            cuts.Add(x.Length - 1);
            return cuts.ToArray();
        }
    }
}
