using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A slow rider on the snow over a cliff's lip, against the real triangles of its rock: a capsule pushed
    /// out of what it meets, slowed and turned by the game's own rules (BoardSpeed, TreeBump, CornerSwing), steered or not.
    /// Not the engine's controller, but the same closed pockets close here. Speeds stay under a wipeout's.
    /// </summary>
    internal sealed class CliffRider
    {
        private const float Dt = 1f / 60f, Radius = 0.58f;      // the controller's, its skin on
        private const double Bin = 4;
        private const float Step = 0.3f;                        // what a controller climbs

        private readonly Dictionary<(int, int), List<int>> _bins = new Dictionary<(int, int), List<int>>();
        private readonly List<Vec3> _solid, _cap;
        private readonly Func<double, double, double> _snow;
        private readonly Dictionary<(int, int), List<int>> _capBins = new Dictionary<(int, int), List<int>>();

        public double X, Z;
        public float Heading, Kmh;

        /// <summary>What is hit is a building with its middle at 0, 0: judged and slid along by WallRules, not as rock.</summary>
        public bool Building;

        /// <summary>solid, cap: a face's triangles; snow: the snow's height, all in the same space.</summary>
        public CliffRider(List<Vec3> solid, List<Vec3> cap, Func<double, double, double> snow)
        {
            _solid = solid;
            _cap = cap;
            _snow = snow;
            Fill(_bins, solid);
            Fill(_capBins, cap);
        }

        private static void Fill(Dictionary<(int, int), List<int>> bins, List<Vec3> t)
        {
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                int x0 = (int)Math.Floor((Math.Min(t[i].X, Math.Min(t[i + 1].X, t[i + 2].X)) - 1) / Bin), x1 = (int)Math.Floor((Math.Max(t[i].X, Math.Max(t[i + 1].X, t[i + 2].X)) + 1) / Bin);
                int z0 = (int)Math.Floor((Math.Min(t[i].Z, Math.Min(t[i + 1].Z, t[i + 2].Z)) - 1) / Bin), z1 = (int)Math.Floor((Math.Max(t[i].Z, Math.Max(t[i + 1].Z, t[i + 2].Z)) + 1) / Bin);
                for (int x = x0; x <= x1; x++)
                {
                    for (int z = z0; z <= z1; z++)
                    {
                        if (!bins.TryGetValue((x, z), out List<int> list)) bins.Add((x, z), list = new List<int>());
                        list.Add(i);
                    }
                }
            }
        }

        /// <summary>What is underfoot at (x, z): the cap where it reaches, else the snow. A cap higher than most is overhead, not underfoot.</summary>
        public double Floor(double x, double z, double most = double.MaxValue)
        {
            double y = _snow(x, z);
            if (!_capBins.TryGetValue(((int)Math.Floor(x / Bin), (int)Math.Floor(z / Bin)), out List<int> near)) return y;
            foreach (int i in near)
            {
                Vec3 a = _cap[i], b = _cap[i + 1], c = _cap[i + 2];
                double area = (b.X - a.X) * (double)(c.Z - a.Z) - (c.X - a.X) * (double)(b.Z - a.Z);
                if (Math.Abs(area) < 1e-9) continue;
                double u = ((x - a.X) * (c.Z - a.Z) - (c.X - a.X) * (z - a.Z)) / area, v = ((b.X - a.X) * (z - a.Z) - (x - a.X) * (b.Z - a.Z)) / area;
                if (u < 0 || v < 0 || u + v > 1) continue;
                double top = a.Y + u * (b.Y - a.Y) + v * (c.Y - a.Y);
                if (top <= most) y = Math.Max(y, top);
            }
            return y;
        }

        /// <summary>
        /// Rides from (x, z) for up to seconds: true when the rider went over the edge (the floor fell away under
        /// them by 3 m in a step) or got past z past another way, false when they covered less than a metre in 4 s. steer: -1 to 1 by the time.
        /// </summary>
        public bool GoesOver(double x, double z, float heading, float kmh, double past, Func<float, float> steer, float seconds = 40)
        {
            X = x;
            Z = z;
            Heading = heading;
            Kmh = kmh;
            double y = Floor(x, z), fromX = x, fromZ = z;
            float still = 0, graze = -10;
            var corner = new CornerSwing();
            for (float t = 0; t < seconds; t += Dt)
            {
                Heading = Math.Max(-80f, Math.Min(80f, Heading + steer(t) * 100f * Dt));
                double yaw = Heading * Math.PI / 180, fx = Math.Sin(yaw), fz = Math.Cos(yaw);
                double grade = Math.Max(-0.8, Math.Min(0.8, y - Floor(X + fx, Z + fz)));
                float speed = BoardSpeed.Step(Kmh / 3.6f, BoardSpeed.SlopeAngle((float)grade), 15f, false, 1.5f, false, 0.5f, false, 33f, 1f, Dt, 1f);
                Kmh = Math.Min(49f, speed * 3.6f);
                X += fx * speed * Dt;
                Z += fz * speed * Dt;

                for (int turn = 0; turn < 3; turn++)
                {
                    if (!Touches(y, out double away, out double nx, out double nz)) break;
                    X += nx * away;
                    Z += nz * away;
                    float swing = turn == 0 ? Dt : 0f;
                    if (Building)
                    {
                        float into = WallRules.Into((float)(fx * speed), (float)(fz * speed), (float)nx, (float)nz) * 3.6f;
                        Heading += WallRules.Turn(Heading, (float)nx, (float)nz, (float)X, (float)Z, swing);
                        if (t - graze < 0.75f) continue;
                        graze = t;
                        Kmh = WallRules.SpeedAfter(Kmh, into);
                        continue;
                    }
                    Heading += corner.Touch(Heading, (float)nx, (float)nz, t) ? corner.Turn(Heading, TreeBump.SwingRate, swing) : TreeBump.Turn(Heading, (float)nx, (float)nz, swing);
                    if (t - graze < 0.75f) continue;
                    graze = t;
                    Kmh = TreeBump.SpeedAfter(Kmh);
                }

                double now = Floor(X, Z);
                if (now < y - 3 || Z > past) return true;
                y = now;

                if ((X - fromX) * (X - fromX) + (Z - fromZ) * (Z - fromZ) >= 1)
                {
                    fromX = X;
                    fromZ = Z;
                    still = 0;
                }
                else if ((still += Dt) >= 4) return false;
            }
            return false;
        }

        /// <summary>The deepest of the rock's triangles in the body of a rider at X, Z whose feet are this high, as a push across the ground.</summary>
        public bool Touches(double feet, out double deepest, out double nx, out double nz)
        {
            deepest = nx = nz = 0;
            if (!_bins.TryGetValue(((int)Math.Floor(X / Bin), (int)Math.Floor(Z / Bin)), out List<int> near)) return false;
            foreach (int i in near)
            {
                Vec3 a = _solid[i], b = _solid[i + 1], c = _solid[i + 2];
                if (Math.Max(a.Y, Math.Max(b.Y, c.Y)) < feet + Step || Math.Min(a.Y, Math.Min(b.Y, c.Y)) > feet + 1.8) continue;
                for (double up = Radius; up <= 1.3; up += 0.36)
                {
                    var middle = new Vec3((float)X, (float)(feet + up), (float)Z);
                    Vec3 d = middle - Closest(middle, a, b, c);
                    double flat = Math.Sqrt(d.X * d.X + d.Z * d.Z), away = Math.Sqrt(Math.Max(0, Radius * Radius - d.Y * d.Y)) - flat;
                    if (d.Length >= Radius || flat < 1e-6 || away <= deepest) continue;
                    if (feet + up - d.Y < feet + Step) continue;        // low enough to ride over
                    deepest = away;
                    nx = d.X / flat;
                    nz = d.Z / flat;
                }
            }
            return deepest > 0;
        }

        // The point of a triangle nearest to p
        private static Vec3 Closest(Vec3 p, Vec3 a, Vec3 b, Vec3 c)
        {
            Vec3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vec3.Dot(ab, ap), d2 = Vec3.Dot(ac, ap);
            if (d1 <= 0 && d2 <= 0) return a;
            Vec3 bp = p - b;
            float d3 = Vec3.Dot(ab, bp), d4 = Vec3.Dot(ac, bp);
            if (d3 >= 0 && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
            Vec3 cp = p - c;
            float d5 = Vec3.Dot(ab, cp), d6 = Vec3.Dot(ac, cp);
            if (d6 >= 0 && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4;
            if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / (d4 - d3 + d5 - d6));
            float all = 1f / (va + vb + vc);
            return a + ab * (vb * all) + ac * (vc * all);
        }
    }
}
