using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>The arch (CragStyle.Arch): two long legs and one bow of rock over the way through, thinnest at its crown (CragBowArt).</summary>
    internal static class CragArchArt
    {
        public const int SaltArch = 391;

        // The bow's underside is at least 10.5 m over the snow in the middle, and 7.5 within 4 m of it to either side
        private static readonly double[] LegUp = { -1, 0.30, 0.33, 0.66, 0.69, 1.0 }, LegThick = { 1, 1, 0.94, 0.94, 0.86, 0.84 }, LegLong = { 1, 0.95, 0.84, 0.74, 0.62, 0.56 };
        private static readonly double[] BowTurn = { 24, 44, 66, 90, 114, 136, 156 }, BowLong = { 0.50, 0.42, 0.35, 0.33, 0.35, 0.42, 0.50 };

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            CragBowArt.Add(w, built, new CragBowArt.Form
            {
                Salt = SaltArch, LegUp = LegUp, LegThick = LegThick, LegLong = LegLong, BowTurn = BowTurn, BowLong = BowLong,
                Spring = 0.44, Crown = 1.9 + 0.08 * (w.Crag.Height - 15)
            });
        }
    }
}
