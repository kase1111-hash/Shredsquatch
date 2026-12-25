using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// How a canyon is cut into the snow (BigRideKind.Canyon), as a height added to the slope: a lip to drop in from with a softer
    /// ramp to either side of it, a floor that bends between walls 14 to 18 m high, and a long rise back to the level of the slope.
    /// Everything is measured from the strip: u metres across from its middle, v metres down from its first metre. The canyon goes on
    /// falling with the mountain all the way, only less steeply at the end, so nobody has to climb out of it.
    ///
    /// Across, from the middle of the floor out: the floor to its edge, a bank of snow up to the rock's foot, the rock's line
    /// (RockX), and StepBehind further out the step of the snow itself (StepX), which takes one cell of the 4 m grid and always has
    /// the rock in front of it. Where the canyon is shallow, at both ends, the step is a bank to ride down instead (Bank).
    ///
    /// A pure function of the ride, engine-free. It must not ask BigRideLayout or TerrainFeatures' layouts anything: they ask it.
    /// </summary>
    public static partial class CanyonShape
    {
        public const int SaltCanyonBend = 686;
        public const int SaltCanyonRock = 687;
        public const int SaltCanyonPlace = 688;

        /// <summary>The snow steps up this far (m) behind the line its rock stands on, as in the couloir: one cell of the grid, and the line runs off the grid's by up to 0.7 m in the metre.</summary>
        public const double StepBehind = CouloirProfile.StepBehind;

        /// <summary>Course metres from the strip's first metre: the lip, the end of the drop, the first bend, the end of the last, and where the floor starts to rise.</summary>
        public const double LipV = 44, LandV = 92, BendsFrom = 112, BendsTo = 402, RiseFrom = 384;

        /// <summary>The rock's line comes out of the snow's bank at the first of these, stands clear of it at the second, and goes back into it between the last two.</summary>
        public const double RockFrom = 20, RockOut = 58, RockIn = 482, RockTo = 508;

        /// <summary>The depth (m) where the funnel ends and where the floor starts to rise. In between it is DeepestLeast to DeepestMost.</summary>
        public const double Depth = 14, DeepestLeast = 15.5, DeepestMost = 18;

        /// <summary>Half the mouth, half the end, and half of the chamber where the floor is widest (m), to the rock's line.</summary>
        public const double MouthHalf = 21.5, EndHalf = 14.5, ChamberHalf = 11;

        /// <summary>Half the floor between the bends (m), to the rock's line: this and up to HalfMore of it.</summary>
        public const double HalfLeast = 7.8, HalfMore = 0.9;

        /// <summary>The bank of snow against the foot of the rock: so high, and so wide, inside the rock's line.</summary>
        public const double BankHigh = 1.2, BankWide = 4;

        /// <summary>The middle of the mouth stays level out to the lip: this far (m) to either side, and falling off to the ramps by the second.</summary>
        public const double LipHalf = 8, LipShoulder = 20;

        /// <summary>The first metres under the lip: a step of this much, one cell of the grid.</summary>
        public const double LipDrop = 2.2;

        /// <summary>The middles of the canyon's bends; between them it swings from side to side.</summary>
        public const int Bends = 3;

        private const double Dip = 0.9;             // the run-in dips this much before the lip, which so points up a little
        private const double Even = 0.15;           // the share of the rise at each end over which it starts and stops
        private const double End = 552;             // level again, the last cells of the strip untouched

        /// <summary>One canyon with its dice cast. Cheap to make; ask it instead of the ride when there is more than one thing to ask.</summary>
        public struct Canyon
        {
            public double Length, HalfWidth;
            public int Side, Id;

            /// <summary>The deepest of it, and half its floor between the bends.</summary>
            public double Deepest, Half;

            /// <summary>Where the bends' middles lie, down and across.</summary>
            public double V1, V2, V3, U1, U2, U3;

            /// <summary>Metres down and across of bend number k (0 to Bends - 1); -1 and Bends are the straight before the first and after the last.</summary>
            public void Bend(int k, out double v, out double u)
            {
                v = k < 0 ? BendsFrom : k == 0 ? V1 : k == 1 ? V2 : k == 2 ? V3 : BendsTo;
                u = k == 0 ? U1 : k == 1 ? U2 : k == 2 ? U3 : 0;
            }
        }

        public static Canyon Of(in BigRide ride)
        {
            int id = ride.Id;
            double U(int n) => TerrainFeatures.U01(id, n, 0, SaltCanyonBend);
            var c = new Canyon { Length = ride.Length, HalfWidth = ride.HalfWidth, Side = ride.Side, Id = id };
            c.Deepest = DeepestLeast + (DeepestMost - DeepestLeast) * U(0);
            c.Half = HalfLeast + HalfMore * U(1);

            // One canyon in four runs nearly straight, the others from wall to wall
            double swing = U(2) < 0.25 ? 4.5 : 8.5;
            c.V1 = 182 + 10 * (U(3) - 0.5);
            c.V2 = 258 + 10 * (U(4) - 0.5);
            c.V3 = 334 + 10 * (U(5) - 0.5);
            c.U1 = c.Side * (swing + 2 * U(6));
            c.U2 = -c.Side * (swing + 2 * U(7));
            c.U3 = c.Side * (swing + 2 * U(8));
            return c;
        }

        /// <summary>
        /// Metres added to the ground at a place of a canyon's strip, 0 and never more: BigRideLayout.HeightAt asks it for |u| up to
        /// the strip's half width and v from 0 to its length. It is 0 all round that edge, so the slope beside the strip is left alone.
        /// </summary>
        public static double Offset(in BigRide ride, double u, double v)
        {
            if (v <= 0 || v >= End) return 0;
            Canyon c = Of(in ride);
            return Offset(in c, u, v);
        }

        /// <summary>The same for a canyon.</summary>
        public static double Offset(in Canyon c, double u, double v)
        {
            if (v <= 0 || v >= End || v >= c.Length || Math.Abs(u) >= c.HalfWidth) return 0;
            double across = Math.Abs(u - MiddleAt(in c, v)), step = StepAt(in c, v) - across, bank = Bank(v);

            // 0 up on the rim, 1 down in the canyon
            double down = bank <= 0 ? (step > 0 ? 1 : 0) : Math.Max(0, Math.Min(1, 0.5 + 0.5 * step / bank));
            return down <= 0 ? 0 : down * FloorAt(in c, across, v);
        }

        /// <summary>The floor's own offset (below 0) so many metres across from the floor's middle: the lip, the ramps beside it and the bank at the rock's foot.</summary>
        public static double FloorAt(in Canyon c, double across, double v)
        {
            double deep = -DeepAt(in c, v);
            if (v < LandV)
            {
                double lip = across <= LipHalf ? 1 : across >= LipShoulder ? 0 : 0.5 + 0.5 * Math.Cos(Math.PI * (across - LipHalf) / (LipShoulder - LipHalf));
                if (lip > 0) deep += (LipAt(v) - deep) * lip;
            }
            double foot = HalfAt(in c, v), t = (across - (foot - BankWide)) / BankWide;
            if (t <= 0) return deep;
            t = Math.Min(1, t);
            return Math.Min(0, deep + BankHigh * t * t * Smooth((v - RockFrom) / 60) * Smooth((RockTo - v) / 60));
        }

        /// <summary>How deep the canyon is (m), away from the lip in its mouth.</summary>
        public static double DeepAt(in Canyon c, double v)
        {
            const double ramp = 96, deepest = 214;
            if (v <= 4 || v >= End) return 0;
            if (v < ramp) return Depth * Smooth((v - 4) / (ramp - 4));
            if (v < deepest) return Depth + (c.Deepest - Depth) * Smooth((v - ramp) / (deepest - ramp));
            if (v < RiseFrom) return c.Deepest + (Depth - c.Deepest) * Smooth((v - deepest) / (RiseFrom - deepest));
            return Depth * (1 - Steady((v - RiseFrom) / (End - RiseFrom)));
        }

        // The height of the middle of the mouth: a dip, up to the lip, over it, and down onto the floor in one long curve
        private static double LipAt(double v)
        {
            if (v <= LipV)
            {
                double t = (v - 10) / (LipV - 10);
                return t <= 0 ? 0 : -Dip * 0.5 * (1 - Math.Cos(2 * Math.PI * t));
            }
            double down = Math.Min(1, (v - LipV) / (LandV - LipV)), left = 1 - down;
            return -LipDrop * Math.Min(1, (v - LipV) / CliffStep.Cell) - (Depth - LipDrop) * (1 - left * left);
        }

        /// <summary>Metres across to the middle of the floor.</summary>
        public static double MiddleAt(in Canyon c, double v)
        {
            if (v <= BendsFrom || v >= BendsTo) return 0;
            int k = v < c.V1 ? 0 : v < c.V2 ? 1 : v < c.V3 ? 2 : 3;
            c.Bend(k - 1, out double v0, out double u0);
            c.Bend(k, out double v1, out double u1);
            return u0 + (u1 - u0) * 0.5 * (1 - Math.Cos(Math.PI * (v - v0) / (v1 - v0)));
        }

        /// <summary>Metres from the middle of the floor to the rock's line, where nothing juts out of the wall: the funnel, the bends, the chamber at the second bend and the end.</summary>
        public static double HalfAt(in Canyon c, double v)
        {
            if (v < BendsFrom + 6) return MouthHalf + (c.Half - MouthHalf) * Smooth((v - 22) / (BendsFrom + 6 - 22));
            if (v > BendsTo) return c.Half + (EndHalf - c.Half) * Smooth((v - BendsTo) / (RockTo - BendsTo));
            return c.Half + (ChamberHalf - c.Half) * Smooth(1 - Math.Max(0, Math.Abs(v - c.V2) - 8) / 24);
        }

        /// <summary>Metres from the middle of the floor to the step in the snow.</summary>
        public static double StepAt(in Canyon c, double v) => HalfAt(in c, v) + StepBehind;

        /// <summary>Half the width (m) of the bank there is in place of the step at the ends of the canyon; 0 where the step is sheer.</summary>
        public static double Bank(double v)
        {
            const double wide = 5.5, gone = 12;
            if (v < RockOut - gone) return wide;
            if (v < RockOut) return wide * (RockOut - v) / gone;
            if (v > RockIn + gone) return wide;
            return v > RockIn ? wide * (v - RockIn) / gone : 0;
        }

        /// <summary>True where there is rock along the canyon.</summary>
        public static bool HasRock(double v) => v > RockFrom && v < RockTo;

        /// <summary>
        /// Metres from the middle of the floor to the rock's line on a side (-1 left, +1 right), spurs and all. At its two ends it
        /// runs back into the bank, so that no end of a wall stands across anybody's way.
        /// </summary>
        public static double RockAt(in Canyon c, int side, double v)
        {
            double back = Math.Max(1 - (v - RockFrom) / (RockOut - RockFrom), 1 - (RockTo - v) / (RockTo - RockIn));
            back = Smooth(back);
            return HalfAt(in c, v) + (StepBehind + 3) * back - SpurAt(in c, side, v);
        }

        // Smooth over the first and last Even of the way, and in between a steady slope
        private static double Steady(double t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            double most = 1 / (1 - Even);
            if (t < Even) return most * t * t / (2 * Even);
            if (t > 1 - Even) return 1 - most * (1 - t) * (1 - t) / (2 * Even);
            return most * (t - 0.5 * Even);
        }

        private static double Smooth(double t)
        {
            t = t < 0 ? 0 : t > 1 ? 1 : t;
            return t * t * (3 - 2 * t);
        }
    }
}
