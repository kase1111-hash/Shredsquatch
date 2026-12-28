using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The mountain over a mine shaft (MineShaft): bare rock with snow on its ledges and its tops, the tunnel right through its
    /// foot. A sharp ridge runs down the middle of it from top to top, with lesser peaks on both flanks. Two arms of it come up the
    /// hill either side of the way in and make a gorge that narrows to the portal, and two short ones hold the way out. Seen from
    /// above it is a boat like a crag (Crag): blunt at the gorge, no wider than a rider slides along, and closed again below.
    /// It is solid and not ridden on. Measured from the strip (BigRide): u across, v down. Engine-free.
    /// </summary>
    public static class MineMountain
    {
        /// <summary>Its first and last metre down the strip, and how far it reaches to either side at its widest (m).</summary>
        public const double From = MineShaftShape.From, To = MineShaftShape.To, HalfWidth = 50;

        /// <summary>The summit stands this high over its own snow (m).</summary>
        public const double Least = 80, Most = 90;

        /// <summary>The rock of the gorge's sides begins this far behind the timbers' face (m), and leans back by this much a metre.</summary>
        public const double Behind = MineShaftShape.WallThick + 0.01, Lean = 0.15;

        /// <summary>The ledge over the portal, where the winding tower stands (v), where it ends, and how high it lies over the snow (m).</summary>
        public const double TowerAt = 72, LedgeTo = 80, LedgeHeight = 20;

        /// <summary>Its ground, as a crag's.</summary>
        public static Crag Of(in BigRide r)
        {
            return new Crag
            {
                X = r.X, Z = r.Z + From, Length = To - From, HalfWidth = HalfWidth, Id = r.Id,
                Height = Least + (Most - Least) * TerrainFeatures.U01(r.Id, 0, 0, MineShaftShape.SaltMineMountain),
                Mouth = MineShaftShape.Inner(From) + MineShaftShape.WallThick, Stern = MineShaftShape.Inner(To) + MineShaftShape.WallThick
            };
        }

        /// <summary>From the middle to its outer edge at v (m); 0 above and below it. The same as Of's.</summary>
        public static double HalfAt(double v)
        {
            double u = v - From, length = To - From;
            if (u < 0 || u > length) return 0;
            return Math.Min(HalfWidth, Math.Min(MineShaftShape.Inner(From) + MineShaftShape.WallThick + Crag.NoseSpread * u,
                MineShaftShape.Inner(To) + MineShaftShape.WallThick + Crag.TailSpread * (length - u)));
        }

        // The ridge from top to notch to top: how high it stands over the snow under it where the summit is KnotTop high, and how
        // far out of the middle it runs, to the ride's side, so that its tops stand beside each other for whoever comes down the hill
        private const double KnotTop = 85;
        private static readonly double[] KnotV = { 24, 30, 42, 60, 80, 84, 96, 104, 118, 126, 136, 144, 156, 163, 172, 178, 184, 198, 206, 214, 224, 232, 242, 252, 264, 276, 290, 308 };
        private static readonly double[] KnotH = { 0.7, 4, 12, 20, 21, 37, 53, 46, 69, 56, 64, 59, 78, 69, 85, 75, 66, 44, 57, 68, 52, 58, 43, 39, 25, 17, 8, 0.7 };
        private static readonly double[] KnotU = { 0, 0, 0, 0, 0, 0, -3, -6, -10, -7, -2, 1, 6, 7, 8, 7, 5, 0, -5, -8, -3, 3, 4, 1, 0, 0, 0, 0 };

        /// <summary>The places down the strip where the ridge has a top, a notch or a corner: whoever draws it has a section at each.</summary>
        public static int Knots => KnotV.Length;

        /// <summary>Where knot i is (v).</summary>
        public static double Knot(int i) => KnotV[i];

        /// <summary>
        /// The lesser peaks on its flanks: on which side (times the ride's), where down the strip, how far they reach up and down it (m),
        /// how far out of the ridge toward the foot (a share), and how high they stand over the snow (a share of the summit's height).
        /// </summary>
        public static readonly (int Side, double V, double Long, double Out, double Up)[] Spurs =
        {
            (-1, 126, 22, 0.68, 0.46), (1, 144, 24, 0.66, 0.60), (-1, 178, 26, 0.66, 0.66), (1, 206, 24, 0.66, 0.62), (-1, 232, 22, 0.62, 0.42)
        };

        /// <summary>How high the ridge stands over the snow at v (m), before its teeth: height is Crag.Height.</summary>
        public static double Crest(double v, double height)
        {
            double h = At(KnotH, v);
            return h > LedgeHeight + 1 ? LedgeHeight + 1 + (h - LedgeHeight - 1) * (height - LedgeHeight - 1) / (KnotTop - LedgeHeight - 1) : h;
        }

        /// <summary>How far to the ride's side of the middle the ridge runs at v (m).</summary>
        public static double Ridge(double v) => At(KnotU, v);

        private static double At(double[] knots, double v)
        {
            if (v <= KnotV[0] || v >= KnotV[KnotV.Length - 1]) return knots[0];
            int i = 0;
            while (v > KnotV[i + 1]) i++;
            return knots[i] + (knots[i + 1] - knots[i]) * (v - KnotV[i]) / (KnotV[i + 1] - KnotV[i]);
        }

        /// <summary>From the ridge to where its top begins to fall away at v (m): the gorge's edge, the ledge's half width, and 0 along the ridge.</summary>
        public static double Top(double v, double crest)
        {
            double inner = MineShaftShape.Inner(v) + Behind;
            if (v <= MineShaftShape.Portal || v >= MineShaftShape.Exit) return inner + Lean * Math.Max(0, crest - 1);
            double portal = MineShaftShape.HalfInside + Behind + Lean * (LedgeHeight - 1);
            if (v <= LedgeTo) return portal + (7.2 - portal) * Math.Min(1, (v - MineShaftShape.Portal) / 6);
            if (v < LedgeTo + 14) return 7.2 * (1 - (v - LedgeTo) / 14);
            double exit = MineShaftShape.Exit - v, tail = MineShaftShape.HalfInside + Behind + Lean * 16;
            return exit < 12 ? tail * (1 - exit / 12) : 0;
        }
    }
}
