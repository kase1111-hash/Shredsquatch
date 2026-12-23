namespace Shredsquatch.Lake.Curling
{
    public enum CurlingResult
    {
        Lost = 0,
        Even = 1,
        Won = 2
    }

    /// <summary>
    /// The score of the stones as they lie. The side whose stone is closest to the middle gets one point for each
    /// of its stones that lies closer than the other side's best; only stones over the rings count.
    /// </summary>
    public struct CurlingScore
    {
        public int Player, Keeper;

        /// <summary>The closest stone that counts, or -1.</summary>
        public int Closest;

        public CurlingResult Result => Player > Keeper ? CurlingResult.Won : Player < Keeper ? CurlingResult.Lost : CurlingResult.Even;

        public static CurlingScore Of(CurlingSim sim)
        {
            var score = new CurlingScore { Closest = -1 };
            float bestPlayer = float.MaxValue, bestKeeper = float.MaxValue, best = float.MaxValue;
            for (int i = 0; i < sim.Thrown; i++)
            {
                if (!Counts(sim.Stones[i], out float from)) continue;
                if (from < best)
                {
                    best = from;
                    score.Closest = i;
                }
                if (sim.Stones[i].Side == CurlingSide.Player) bestPlayer = from < bestPlayer ? from : bestPlayer;
                else bestKeeper = from < bestKeeper ? from : bestKeeper;
            }

            for (int i = 0; i < sim.Thrown; i++)
            {
                if (!Counts(sim.Stones[i], out float from)) continue;
                if (sim.Stones[i].Side == CurlingSide.Player && from < bestKeeper) score.Player++;
                else if (sim.Stones[i].Side == CurlingSide.Keeper && from < bestPlayer) score.Keeper++;
            }
            return score;
        }

        /// <summary>True for a stone over the rings, and how far it is from the middle.</summary>
        public static bool Counts(in CurlingStone stone, out float from)
        {
            from = stone.FromTee;
            return stone.InPlay && from <= CurlingRink.CountsWithin;
        }
    }

    /// <summary>What a game pays: more for a win, something for playing it out, nothing for walking away.</summary>
    public static class CurlingPay
    {
        public static int Points(CurlingResult result) => result == CurlingResult.Won ? 1500 : result == CurlingResult.Even ? 750 : 300;

        public static int Coins(CurlingResult result) => result == CurlingResult.Won ? 25 : result == CurlingResult.Even ? 15 : 5;
    }
}
