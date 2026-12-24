namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Which style of crag (CragStyle) stands in which part of the course, how many of the cells try for
    /// one, and how big each style is. The ridge keeps the sizes and the dice it had before the other styles
    /// came. Every leg of every style is at least 5.8 times as long as it is wide to one side, or its outline
    /// could not open and close within its length (Crag's spreads).
    /// </summary>
    public static class CragMix
    {
        /// <summary>No place has a crag in more of its cells than this.</summary>
        public const double MostChance = 0.8;

        /// <summary>Which style a cell's crag is.</summary>
        public const int SaltStyle = 385;

        // The order of CragStyle: ridge, fins, hoodoos, arch, split boulder, needles, ledge, slab, tunnel, pipes, tors, serac
        private static readonly double[] LowMountain = { 0.20, 0, 0.20, 0, 0.14, 0, 0.18, 0.14, 0, 0, 0.14, 0 };
        private static readonly double[] MiddleMountain = { 0.15, 0.09, 0.09, 0.07, 0.07, 0, 0.15, 0.10, 0.09, 0.11, 0.08, 0 };
        private static readonly double[] HighMountain = { 0.17, 0.12, 0, 0.08, 0.07, 0.11, 0.18, 0, 0.10, 0.17, 0, 0 };
        private static readonly double[] Glacier = { 0.17, 0.15, 0, 0, 0, 0.23, 0, 0, 0, 0, 0, 0.45 };
        private static readonly double[] Boulders = { 0.24, 0, 0.34, 0, 0, 0, 0, 0.16, 0, 0, 0.26, 0 };
        private static readonly double[] Moguls = { 0.18, 0, 0.13, 0, 0.11, 0, 0.20, 0.14, 0.11, 0, 0.13, 0 };
        private static readonly double[] TrickPark = { 0.35, 0.35, 0, 0, 0, 0, 0.30, 0, 0, 0, 0, 0 };
        private static readonly double[] Lodge = { 0.32, 0, 0, 0, 0, 0.36, 0, 0, 0, 0.32, 0, 0 };
        private static readonly double[] TreeLine = { 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0 };
        private static readonly double[] Lake = { 0, 0.45, 0.55, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

        // The ridge small, middling and large: length, half width and height, each a tenth more or less from crag to crag. Length and
        // width are rolled apart, and the widest of a size must still open and close (Crag's spreads) within its shortest
        private static readonly double[] Lengths = { 35, 46, 60 }, HalfWidths = { 4.6, 6.2, 8.0 }, Heights = { 9.5, 14.5, 20 };

        /// <summary>The share of cells that try for a crag. More of them on the high slopes, on the ice and among the moguls, where little else stands.</summary>
        public static double Chance(CragPlace place, double z)
        {
            switch (place)
            {
                case CragPlace.Mountain: return z < 2000 ? 0.40 : z < 5000 ? 0.60 : 0.78;
                case CragPlace.Glacier: return 0.78;
                case CragPlace.Boulders: return 0.55;
                case CragPlace.Moguls: return 0.70;
                case CragPlace.TrickPark: return MostChance;
                case CragPlace.TreeLine: return 0.30;
                case CragPlace.Lake: return 1;
                default: return 0.65;
            }
        }

        /// <summary>The share of each style (CragStyle's order) among the crags that try to stand at z in place.</summary>
        public static double[] Shares(CragPlace place, double z)
        {
            switch (place)
            {
                case CragPlace.Mountain: return z < 2000 ? LowMountain : z < 5000 ? MiddleMountain : HighMountain;
                case CragPlace.Glacier: return Glacier;
                case CragPlace.Boulders: return Boulders;
                case CragPlace.Moguls: return Moguls;
                case CragPlace.TrickPark: return TrickPark;
                case CragPlace.TreeLine: return TreeLine;
                case CragPlace.Lake: return Lake;
                default: return Lodge;
            }
        }

        /// <summary>The style that roll (0 to 1) picks at z in place.</summary>
        public static CragStyle Pick(CragPlace place, double z, double roll)
        {
            double[] shares = Shares(place, z);
            for (int k = 0; k < shares.Length; k++)
            {
                if (roll < shares[k]) return (CragStyle)k;
                roll -= shares[k];
            }
            for (int k = shares.Length - 1; k > 0; k--) if (shares[k] > 0) return (CragStyle)k;
            return CragStyle.Ridge;
        }

        /// <summary>True for the styles that are ridden through, between two legs.</summary>
        public static bool IsPair(CragStyle style) => style == CragStyle.Arch || style == CragStyle.Split || style == CragStyle.Tunnel;

        /// <summary>True for the styles that are ridden over (CragDeck).</summary>
        public static bool IsRidden(CragStyle style) => style == CragStyle.Ledge || style == CragStyle.Slab;

        /// <summary>
        /// The clear snow kept below a ledge's end and a slab's lip (m): a rider who rides off the ledge at 120 km/h, or whom the slab's
        /// takeoff throws up at 100, is down again within it.
        /// </summary>
        public const double LedgeLanding = 44, SlabLanding = 65;

        /// <summary>
        /// Gives crag its style's measures. size, shape and more are rolls of 0 to 1: which size of ridge, and how long
        /// (and so how low) and how wide it is of that size.
        /// </summary>
        public static void Measure(ref Crag crag, double size, double shape, double more)
        {
            Plain(ref crag);
            switch (crag.Style)
            {
                case CragStyle.Fins:
                    Set(ref crag, 40 + 8 * shape, 5.6 + 0.8 * more, 13 + 6 * size);
                    break;
                case CragStyle.Hoodoos:
                    Set(ref crag, 31 + 5 * shape, 4.7 + 0.6 * more, 8 + 6 * size);
                    break;
                case CragStyle.Arch:
                    Set(ref crag, 27 + 2 * shape, 4.0 + 0.4 * more, 15 + 3 * size);
                    crag.LegOffset = crag.HalfWidth + 6.5 + 0.7 * size;
                    break;
                case CragStyle.Split:
                    Set(ref crag, 32 + 2 * shape, 4.8 + 0.4 * more, 10 + 3 * size);
                    crag.LegOffset = crag.HalfWidth + 4.5 + 0.4 * size;
                    break;
                case CragStyle.Needles:
                    Set(ref crag, 26 + 4 * shape, 3.8 + 0.4 * more, 20 + 8 * size);
                    break;
                case CragStyle.Ledge:
                    Set(ref crag, 46 + 6 * shape, 6.5 + more, 6);
                    Ride(ref crag, 4.2, 5.2, LedgeLanding);
                    break;
                case CragStyle.Slab:
                    Set(ref crag, 26 + 3 * shape, 4.7 + 0.5 * more, 4);
                    Ride(ref crag, 3.6, 4.2, SlabLanding);
                    break;
                case CragStyle.Tunnel:
                    Set(ref crag, 35 + 3 * shape, 5.1 + 0.4 * more, 16.2 + 1.8 * size);
                    crag.LegOffset = crag.HalfWidth + 6.6 + 0.4 * size;
                    break;
                case CragStyle.Pipes:
                    Set(ref crag, 38 + 6 * shape, 5.6 + 0.8 * more, 10 + 7 * size);
                    break;
                case CragStyle.Tors:
                    Set(ref crag, 31 + 3 * shape, 4.8 + 0.5 * more, 8.5 + 3.5 * size);
                    break;
                case CragStyle.Serac:
                    Set(ref crag, 37 + 9 * shape, 5.0 + 1.3 * more, 9 + 7 * size);
                    break;
                default:
                    int k = RidgeSize(crag.Place, crag.Z, size);
                    Set(ref crag, Lengths[k] * (0.9 + 0.2 * shape), HalfWidths[k] * (0.9 + 0.2 * more), Heights[k] * (1.1 - 0.2 * shape));
                    break;
            }
        }

        // One body, pointed at both ends, with nothing to ride on
        private static void Plain(ref Crag crag)
        {
            crag.LegOffset = crag.Mouth = crag.Stern = 0;
            crag.Landing = crag.LandingFrom = crag.LandingX = crag.LandingHalf = 0;
        }

        private static void Ride(ref Crag crag, double mouth, double stern, double landing)
        {
            crag.Mouth = mouth;
            crag.Stern = stern;
            crag.Landing = landing;
            crag.LandingFrom = crag.Length;
            crag.LandingHalf = stern + 3;
        }

        /// <summary>The smallest ridge: what stands where there was no room for a pair, or for a ridden rock and its landing.</summary>
        public static void MeasureSmall(ref Crag crag, double shape, double more)
        {
            crag.Style = CragStyle.Ridge;
            Plain(ref crag);
            Set(ref crag, Lengths[0] * (0.9 + 0.2 * shape), HalfWidths[0] * (0.9 + 0.2 * more), Heights[0] * (1.1 - 0.2 * shape));
        }

        private static void Set(ref Crag crag, double length, double halfWidth, double height)
        {
            crag.Length = length;
            crag.HalfWidth = halfWidth;
            crag.Height = height;
        }

        // 0 small, 1 middling, 2 large
        private static int RidgeSize(CragPlace place, double z, double roll)
        {
            switch (place)
            {
                case CragPlace.Mountain:
                    if (z < 2000) return 0;
                    return z < 5000 ? (roll < 0.45 ? 0 : roll < 0.90 ? 1 : 2) : (roll < 0.25 ? 0 : roll < 0.68 ? 1 : 2);
                case CragPlace.Boulders:
                case CragPlace.Moguls:
                    return roll < 0.5 ? 0 : 1;
                default:
                    return roll < 0.55 ? 1 : 2;
            }
        }
    }
}
