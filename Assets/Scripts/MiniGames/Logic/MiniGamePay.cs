using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// What a mini game pays: more for a win, something for playing it out, nothing for walking away. A little less
    /// than the curling (CurlingPay), as there are three in one lodge.
    /// </summary>
    public static class MiniGamePay
    {
        public static int Points(MiniGameOutcome outcome)
        {
            return outcome == MiniGameOutcome.Won ? 1000 : outcome == MiniGameOutcome.Even ? 500 : 200;
        }

        public static int Coins(MiniGameOutcome outcome)
        {
            return outcome == MiniGameOutcome.Won ? 15 : outcome == MiniGameOutcome.Even ? 10 : 5;
        }

        /// <summary>What a game's points are kept under.</summary>
        public static ScoreSource SourceOf(MiniGameKind kind)
        {
            switch (kind)
            {
                case MiniGameKind.Curling: return ScoreSource.Curling;
                case MiniGameKind.IceFishing: return ScoreSource.IceFishing;
                case MiniGameKind.Darts: return ScoreSource.Darts;
                case MiniGameKind.Marshmallow: return ScoreSource.Toasting;
                case MiniGameKind.Shuffleboard: return ScoreSource.Shuffleboard;
                default: return ScoreSource.Other;
            }
        }
    }
}
