using Shredsquatch.Core;

namespace Shredsquatch.Yukigassen
{
    /// <summary>
    /// How good the two teams are, a row a difficulty: how many play, how often each throws, how close to one another two
    /// throws may leave, how much of the rider's way they aim ahead by and how far they are off, and what a hit leaves of the
    /// rider's speed.
    /// </summary>
    public readonly struct YukigassenLevel
    {
        /// <summary>Who plays, and how many with the light tree line, where fewer bodies can be drawn.</summary>
        public readonly int Throwers, LightThrowers;

        /// <summary>Snowballs each of them has, at most: nobody gets to throw them all at one who goes fast.</summary>
        public readonly int Balls;

        /// <summary>Two throws leave at least this far apart, whoever they are from (s).</summary>
        public readonly float Apart;

        /// <summary>The share of the rider's way during the flight that they aim ahead by, across the lane: down it they are always right.</summary>
        public readonly float Lead;

        /// <summary>They are off by up to this much across (m).</summary>
        public readonly float Scatter;

        /// <summary>From taking the arm back to letting go, and down behind the wall for the next one (s).</summary>
        public readonly float WindUp, Pack;

        /// <summary>The share of the speed a hit leaves.</summary>
        public readonly float Keep;

        /// <summary>The way out is shown when one is about to hit.</summary>
        public readonly bool Warns;

        private YukigassenLevel(int throwers, int lightThrowers, int balls, float apart, float lead, float scatter, float windUp, float pack, float keep, bool warns)
        {
            Throwers = throwers;
            LightThrowers = lightThrowers;
            Balls = balls;
            Apart = apart;
            Lead = lead;
            Scatter = scatter;
            WindUp = windUp;
            Pack = pack;
            Keep = keep;
            Warns = warns;
        }

        private static readonly YukigassenLevel Easy = new YukigassenLevel(12, 7, 1, 1.0f, 0.60f, 1.00f, 0.80f, 1.1f, 0.95f, true);
        private static readonly YukigassenLevel Normal = new YukigassenLevel(14, 8, 2, 0.7f, 0.80f, 0.75f, 0.70f, 0.9f, 0.92f, true);
        private static readonly YukigassenLevel Hard = new YukigassenLevel(16, 9, 2, 0.5f, 0.95f, 0.50f, 0.60f, 0.8f, 0.90f, false);
        private static readonly YukigassenLevel Hardest = new YukigassenLevel(18, 10, 3, 0.4f, 1.00f, 0.35f, 0.55f, 0.7f, 0.88f, false);

        public static YukigassenLevel For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return Easy;
                case Difficulty.Hard: return Hard;
                case Difficulty.Extreme: return Hardest;
                default: return Normal;
            }
        }

        public int Players(bool light) => light ? LightThrowers : Throwers;
    }
}
