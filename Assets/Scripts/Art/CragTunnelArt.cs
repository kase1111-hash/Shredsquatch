using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The tunnel (CragStyle.Tunnel): a hump of dark blue rock with a long hole right through it, whose walls and roof are the colour of
    /// embers, so that the way in is seen from far up the hill.
    /// </summary>
    internal static class CragTunnelArt
    {
        public const int SaltCragTunnel = 396;

        private static readonly double[] LegUp = { -1, 0.40, 0.44, 1.0 }, LegThick = { 1, 1, 0.95, 0.95 }, LegLong = { 1, 0.98, 0.88, 0.80 };
        private static readonly double[] BowTurn = { 18, 40, 64, 90, 116, 140, 162 }, BowLong = { 0.76, 0.70, 0.60, 0.55, 0.60, 0.70, 0.76 };

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            CragBowArt.Add(w, built, new CragBowArt.Form
            {
                Salt = SaltCragTunnel, LegUp = LegUp, LegThick = LegThick, LegLong = LegLong, BowTurn = BowTurn, BowLong = BowLong,
                Spring = 0.36, Crown = 2.7, Haunch = 0.92, Square = 0.72, Lined = true, SolidLong = 0.50
            });
        }
    }
}
