using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// A snow tunnel cut across, engine-free: the hollow (a flat floor, banks to ride up on both sides, a wall that closes over
    /// into a vault) and the hump of snow outside. Every line of it is drawn, ridden and simulated from here. All in metres,
    /// u across from the middle, y up from the snow; the two sides are alike.
    /// The floor itself is the mountain's own snow: the shell only stands on it.
    /// </summary>
    public sealed class SnowTunnelShape
    {
        /// <summary>The banks' facets, from the floor up: four of them, and the last is still ground to stand on (under 40 degrees).</summary>
        public const int BankFacets = 4;

        /// <summary>Points of the hollow's line, from the floor's edge to the middle of the vault, and of the hump's, from its foot to its top.</summary>
        public const int InnerPoints = 12, OuterPoints = 8;

        /// <summary>The first point of the hollow that is wall, not bank, and the one where it is widest.</summary>
        public const int BankTop = BankFacets, Widest = 6;

        /// <summary>How deep the banks' and the hump's feet go under the snow (m): the snow is not as even as they are.</summary>
        public const double Toe = 0.10, Foot = 0.45;

        /// <summary>Half the flat floor; half the width where it is widest; how high the vault is; half the hump on the snow; how high the hump is.</summary>
        public readonly double Flat, Half, High, Outer, Top;

        public readonly double[] InnerU = new double[InnerPoints], InnerY = new double[InnerPoints];
        public readonly double[] OuterU = new double[OuterPoints], OuterY = new double[OuterPoints];

        /// <summary>On the glacier, where the holes leave room for no more.</summary>
        public static readonly SnowTunnelShape Ice = new SnowTunnelShape(2.7, 0.78, new[] { 8.0, 19, 30, 38 }, 6.4, 3.0, 6.6, 11.6, 7.2, 41);

        /// <summary>Through the couloir's rock: as wide, with flatter banks, for the way slants across a steep mountain, and that tips them further.</summary>
        public static readonly SnowTunnelShape Rock = new SnowTunnelShape(2.7, 0.80, new[] { 7.0, 16, 26, 34 }, 6.4, 2.9, 6.6, 11.9, 7.2, 40);

        /// <summary>In the tree line: a hall.</summary>
        public static readonly SnowTunnelShape Wood = new SnowTunnelShape(3.4, 1.08, new[] { 8.0, 19, 30, 38 }, 8.4, 3.8, 7.8, 14.6, 8.5, 40);

        public static SnowTunnelShape Of(SnowTunnelPlace place)
        {
            switch (place)
            {
                case SnowTunnelPlace.Ridge: return Rock;
                case SnowTunnelPlace.TreeLine: return Wood;
                default: return Ice;
            }
        }

        private SnowTunnelShape(double flat, double facet, double[] degrees, double half, double wide, double high, double outer, double top, double side)
        {
            Flat = flat;
            Half = half;
            High = high;
            Outer = outer;
            Top = top;

            // The banks
            InnerU[0] = flat;
            InnerY[0] = 0;
            for (int k = 0; k < BankFacets; k++)
            {
                InnerU[k + 1] = InnerU[k] + facet;
                InnerY[k + 1] = InnerY[k] + facet * Math.Tan(degrees[k] * Math.PI / 180);
            }

            // The wall leaves them at more than 45 degrees and is upright where it is widest; from there an arch of an ellipse
            double u = InnerU[BankTop], y = InnerY[BankTop], bend = y + (half - u) * Math.Tan(52 * Math.PI / 180);
            InnerU[BankTop + 1] = 0.25 * u + 0.75 * half;
            InnerY[BankTop + 1] = 0.25 * y + 0.5 * bend + 0.25 * wide;
            for (int k = Widest; k < InnerPoints; k++)
            {
                double turn = 0.5 * Math.PI * (k - Widest) / (InnerPoints - 1 - Widest);
                InnerU[k] = k == InnerPoints - 1 ? 0 : half * Math.Cos(turn);
                InnerY[k] = wide + (high - wide) * Math.Sin(turn);
            }

            // The hump: straight up at side degrees (on the mountain's own slope that is still ground to ride), then rounded over the top
            double slope = Math.Tan(side * Math.PI / 180), corner = outer - top / slope;
            double from = 0.48 * outer, fromY = slope * (outer - from);
            OuterU[0] = outer;
            OuterU[1] = outer - (outer - from) * 0.3;
            OuterU[2] = outer - (outer - from) * 0.65;
            OuterU[3] = from;
            for (int k = 0; k <= 3; k++) OuterY[k] = slope * (outer - OuterU[k]);
            for (int k = 4; k < OuterPoints; k++)
            {
                double t = (k - 3) / (double)(OuterPoints - 4), a = (1 - t) * (1 - t), b = 2 * t * (1 - t), c = t * t;
                OuterU[k] = k == OuterPoints - 1 ? 0 : a * from + b * corner;
                OuterY[k] = a * fromY + (b + c) * top;
            }
        }

        /// <summary>The banks' edge: past it the hollow is wall.</summary>
        public double BankU => InnerU[BankTop];

        /// <summary>How high the bank is over the snow at u: 0 on the floor, and no higher than its top past it.</summary>
        public double BankRise(double u)
        {
            u = Math.Abs(u);
            for (int k = 1; k <= BankTop; k++)
            {
                if (u < InnerU[k]) return u <= InnerU[k - 1] ? InnerY[k - 1] : InnerY[k - 1] + (InnerY[k] - InnerY[k - 1]) * (u - InnerU[k - 1]) / (InnerU[k] - InnerU[k - 1]);
            }
            return InnerY[BankTop];
        }

        /// <summary>How steep the bank is at u: metres up for a metre outward.</summary>
        public double BankSlope(double u)
        {
            u = Math.Abs(u);
            if (u < Flat) return 0;
            int k = 1;
            while (k < BankTop && u >= InnerU[k]) k++;
            return (InnerY[k] - InnerY[k - 1]) / (InnerU[k] - InnerU[k - 1]);
        }

        /// <summary>The underside of the vault over u; 0 past the widest place.</summary>
        public double RoofAt(double u)
        {
            u = Math.Abs(u);
            for (int k = Widest + 1; k < InnerPoints; k++)
            {
                if (u >= InnerU[k]) return InnerY[k] + (InnerY[k - 1] - InnerY[k]) * (u - InnerU[k]) / (InnerU[k - 1] - InnerU[k]);
            }
            return u < Half ? High : 0;
        }

        /// <summary>The top of the hump at u; 0 past its foot.</summary>
        public double HumpAt(double u)
        {
            u = Math.Abs(u);
            for (int k = 1; k < OuterPoints; k++)
            {
                if (u >= OuterU[k]) return u >= OuterU[0] ? 0 : OuterY[k] + (OuterY[k - 1] - OuterY[k]) * (u - OuterU[k]) / (OuterU[k - 1] - OuterU[k]);
            }
            return Top;
        }

        /// <summary>How far along the hollow's line (counted in its points) it is y high.</summary>
        public double InnerAt(double y) => Along(InnerY, y);

        /// <summary>The same for the hump's line.</summary>
        public double OuterAt(double y) => Along(OuterY, y);

        /// <summary>How far along the hollow's line the vault is u from the middle: where a hole in it that wide ends.</summary>
        public double VaultAt(double u)
        {
            for (int k = Widest + 1; k < InnerPoints; k++)
            {
                if (u >= InnerU[k]) return k - (u - InnerU[k]) / (InnerU[k - 1] - InnerU[k]);
            }
            return InnerPoints - 1;
        }

        /// <summary>A point of a line at a place along it (InnerAt, OuterAt).</summary>
        public static void Point(double[] us, double[] ys, double at, out double u, out double y)
        {
            int k = Math.Max(0, Math.Min(us.Length - 2, (int)at));
            double t = Math.Max(0, Math.Min(1, at - k));
            u = us[k] + (us[k + 1] - us[k]) * t;
            y = ys[k] + (ys[k + 1] - ys[k]) * t;
        }

        private static double Along(double[] ys, double y)
        {
            for (int k = 1; k < ys.Length; k++)
            {
                if (y < ys[k]) return k - 1 + Math.Max(0, (y - ys[k - 1]) / (ys[k] - ys[k - 1]));
            }
            return ys.Length - 1;
        }
    }
}
