using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The shape of the couloir's walls. Each ridge between two gullies starts at the couloir's first metre
    /// as a sharp prow of rock, and widens down the mountain until only the gullies' floors are left between
    /// the ridges: a funnel, whose sides turn riders in at about 15 degrees. From there the walls stand in
    /// three uneven faces with ledges between them, and over the last CouloirExit metres they draw back to
    /// a point again. A face is never low: it begins and ends at its full height.
    /// </summary>
    public static partial class CourseMap
    {
        /// <summary>A bank of snow this wide (m) and this high lies along the foot of the rock, outside the flat floor.</summary>
        public const double CouloirBankWidth = 4;
        public const double CouloirBankHeight = 1.2;

        /// <summary>The first face's edge stands this high (m) over the snow at its foot; it rises and falls along the gully, each wall on its own.</summary>
        public const double CouloirFaceMin = 12;
        public const double CouloirFaceMax = 24;

        /// <summary>The second face's height (m) over its ledge.</summary>
        public const double CouloirUpperMin = 7.5;
        public const double CouloirUpperMax = 13;

        /// <summary>The fin along a ridge stands at least this high (m) over the ledges either side, and is this wide.</summary>
        public const double CouloirFinMin = 7.5;
        public const double CouloirFinMax = 13;
        public const double CouloirFinWidth = 12;

        /// <summary>The first face stands back from the floor by up to this much more (m), in bays between its buttresses.</summary>
        public const double CouloirBay = 4;

        // Where the second face and the fin begin (metres into the couloir) and end (metres before its end),
        // and over how far each widens and narrows
        private const double UpperFrom = 60, UpperGrow = 140, UpperUntil = 45, UpperShrink = 95;
        private const double FinFrom = 120, FinGrow = 50, FinUntil = 85, FinShrink = 40;

        // The two sides of a ridge differ only where the fin stands between them (metres in, metres before the end)
        private const double UnevenFrom = 170, UnevenFull = 215, UnevenUntil = 185, UnevenGone = 130;

        public const int SaltCouloirFace = 310;
        public const int SaltCouloirBay = 311;
        public const int SaltCouloirUpper = 312;
        public const int SaltCouloirLedge = 313;
        public const int SaltCouloirFin = 314;

        /// <summary>How far down the couloir (metres in) face number tier (1-3) begins and ends: a point there, on the ridge line.</summary>
        public static void CouloirFaceSpan(int tier, out double from, out double to)
        {
            from = tier == 1 ? 0 : (tier == 2 ? UpperFrom : FinFrom);
            to = CouloirLength - (tier == 1 ? 0 : (tier == 2 ? UpperUntil : FinUntil));
        }

        /// <summary>World x of ridge number ridge's line at v metres into the cycle's couloir (it stands between gullies ridge and ridge + 1).</summary>
        public static double CouloirRidgeX(int seed, int cycle, int ridge, double v)
        {
            Ridge(seed, cycle, ridge, out double line, out _);
            return line + CouloirShift(seed, cycle, v);
        }

        /// <summary>
        /// One side of ridge number ridge at v metres into the cycle's couloir: side -1 is the wall right of
        /// gully ridge, +1 the wall left of gully ridge + 1.
        /// </summary>
        public static CouloirProfile CouloirSide(int seed, int cycle, int ridge, int side, double v)
        {
            // A chunk asks for the same few sides at every vertex of a row, and each takes a dozen noises
            CouloirSideMemo[] memo = s_couloirSides ?? (s_couloirSides = new CouloirSideMemo[CouloirSideMemos]);
            int slot = (int)((uint)(unchecked((int)Math.Floor(v * 4) * 31 + ridge * 2 + side)) % CouloirSideMemos);
            ref CouloirSideMemo m = ref memo[slot];
            if (!m.Known || m.V != v || m.Ridge != ridge || m.Side != side || m.Cycle != cycle || m.Seed != seed)
            {
                m.Profile = CouloirSideOf(seed, cycle, ridge, side, v);
                m.Seed = seed;
                m.Cycle = cycle;
                m.Ridge = ridge;
                m.Side = side;
                m.V = v;
                m.Known = true;
            }
            return m.Profile;
        }

        private struct CouloirSideMemo
        {
            public bool Known;
            public int Seed, Cycle, Ridge, Side;
            public double V;
            public CouloirProfile Profile;
        }

        private const int CouloirSideMemos = 1021;
        [ThreadStatic] private static CouloirSideMemo[] s_couloirSides;

        private static CouloirProfile CouloirSideOf(int seed, int cycle, int ridge, int side, double v)
        {
            Ridge(seed, cycle, ridge, out _, out double run);
            double open = RidgeOpen(v), left = CouloirLength - v;
            double uneven = TerrainFeatures.Smooth(UnevenFrom, UnevenFull, v) * TerrainFeatures.Smooth(UnevenGone, UnevenUntil, left);

            CouloirProfile p = Faces(seed, cycle, ridge, side, v, run, open, uneven);
            double top = p.OnTop(p.W2 > 0 ? 2 : 1, p.W3);

            // The fin's edge is level across the ridge: over the higher of the two ledges
            if (uneven > 0)
            {
                CouloirProfile other = Faces(seed, cycle, ridge, -side, v, run, open, uneven);
                top = Math.Max(top, other.OnTop(other.W2 > 0 ? 2 : 1, other.W3));
            }
            if (p.W3 > 0)
            {
                p.Y3 = top + CouloirFinMin + (CouloirFinMax - CouloirFinMin) * Uneven(seed, cycle, ridge, 0, v, 27, SaltCouloirFin);
                top = p.OnTop(3, 0);
            }
            p.Crest = p.W1 > 0 ? top : 0;
            return p;
        }

        // The side's faces, all but the fin's height
        private static CouloirProfile Faces(int seed, int cycle, int ridge, int side, double v, double run, double open, double uneven)
        {
            double left = CouloirLength - v;
            double own = side > 0 ? uneven : 0;    // the side left of the ridge has the ridge's own shape
            double Shape(double length, int salt)
            {
                double shared = Uneven(seed, cycle, ridge, 0, v, length, salt);
                return own > 0 ? shared + own * (Uneven(seed, cycle, ridge, 1, v, length, salt) - shared) : shared;
            }

            var p = new CouloirProfile();
            p.Half = run * open;
            p.Bank = CouloirBankHeight * Math.Min(1, Math.Min(v, left) / 40);
            p.W1 = Math.Max(0, (run - CouloirBankWidth) * open - CouloirBay * uneven * Shape(60, SaltCouloirBay));
            p.W2 = (0.5 * (run - CouloirBankWidth) + 3 + 5 * uneven * (Shape(47, SaltCouloirLedge) - 0.5))
                * Math.Min(Widening((v - UpperFrom) / UpperGrow), Widening((left - UpperUntil) / UpperShrink));
            p.W3 = 0.5 * CouloirFinWidth * Math.Min(Widening((v - FinFrom) / FinGrow), Widening((left - FinUntil) / FinShrink));

            p.Y1 = p.Bank + CouloirFaceMin + (CouloirFaceMax - CouloirFaceMin) * Shape(38, SaltCouloirFace);
            p.Y2 = p.OnTop(1, p.W2) + CouloirUpperMin + (CouloirUpperMax - CouloirUpperMin) * Shape(33, SaltCouloirUpper);
            return p;
        }

        // 0 to 1 down the couloir, with flats at both ends: a face that keeps a height, then breaks to another
        private static double Uneven(int seed, int cycle, int ridge, int side, double v, double length, int salt)
        {
            return TerrainFeatures.Smooth(0.15, 0.85, TerrainFeatures.ValueNoise(seed, v / length, cycle * 8192.0 + 2 * ridge + side, salt));
        }

        // The share of the way from the ridge line to the floors that the ridges fill, v metres in
        private static double RidgeOpen(double v)
        {
            return Math.Min(Widening(v / CouloirEntry), Widening((CouloirLength - v) / CouloirExit));
        }

        // From nothing at 0, straight, rounded off to 1 at 1
        private static double Widening(double t)
        {
            t *= 1.1;
            if (!(t > 0)) return 0;
            if (t < 0.9) return t;
            return t < 1.1 ? 1 - (1.1 - t) * (1.1 - t) / 0.4 : 1;
        }
    }
}
