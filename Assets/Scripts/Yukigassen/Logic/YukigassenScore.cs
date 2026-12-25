namespace Shredsquatch.Yukigassen
{
    public enum YukigassenResult
    {
        Lost = 0,
        Even = 1,
        Won = 2
    }

    /// <summary>
    /// A snow gauntlet's count: snowballs of the rider's that found a thrower, and theirs that found the rider. More
    /// landed than taken wins, so nobody wins by only riding past.
    /// </summary>
    public struct YukigassenScore
    {
        public int Landed, Taken;

        public YukigassenScore(int landed, int taken)
        {
            Landed = landed;
            Taken = taken;
        }

        public YukigassenResult Result => Landed > Taken ? YukigassenResult.Won : Landed < Taken ? YukigassenResult.Lost : YukigassenResult.Even;
    }

    /// <summary>What a gauntlet pays at its end, once to a river, and a hit at once.</summary>
    public static class YukigassenPay
    {
        /// <summary>For each thrower hit, as it happens (ScoreSource.GauntletHit): the director's to pay.</summary>
        public const int HitPoints = 100;

        public static int Points(YukigassenResult result) => result == YukigassenResult.Won ? 1500 : result == YukigassenResult.Even ? 750 : 300;

        /// <summary>None for a lost one: it is over in seconds, and nobody has to do anything for it.</summary>
        public static int Coins(YukigassenResult result) => result == YukigassenResult.Won ? 15 : result == YukigassenResult.Even ? 5 : 0;

        /// <summary>A number of its own for every river of the course, never below 0: what has paid is remembered by it (KeptRun.YukigassenRiver).</summary>
        public static long River(int cycle, int lane) => (long)cycle << 32 | (uint)lane;
    }
}
