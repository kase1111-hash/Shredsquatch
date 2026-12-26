using System;
using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    /// <summary>How hard the darts are: the player's hand and the regular's eye, for each of the difficulties.</summary>
    public readonly struct DartsLevel
    {
        /// <summary>How far the hand wanders while nothing is held (m on the board), and how quickly (1 is easy to follow).</summary>
        public readonly float Wander, Pace;

        /// <summary>What is left of it once the hand is steady, and for how long it stays so (s).</summary>
        public readonly float Steady, SteadyFor;

        /// <summary>How far off the middle the regular's darts land, both ways (m: a standard deviation).</summary>
        public readonly float Spread;

        private DartsLevel(float wander, float pace, float steady, float steadyFor, float spread)
        {
            Wander = wander;
            Pace = pace;
            Steady = steady;
            SteadyFor = steadyFor;
            Spread = spread;
        }

        // In the order they are saved in: Normal, Easy, Hard and the one past it. But for Easy, even a steady hand wanders
        // out of the bullseye and back: it has to be let go at the right moment
        private static readonly DartsLevel[] Levels =
        {
            new DartsLevel(0.062f, 1.15f, 0.58f, 1.0f, 0.045f),
            new DartsLevel(0.044f, 0.85f, 0.40f, 1.5f, 0.082f),
            new DartsLevel(0.070f, 1.30f, 0.62f, 0.9f, 0.036f),
            new DartsLevel(0.076f, 1.45f, 0.66f, 0.8f, 0.030f)
        };

        public static DartsLevel For(Difficulty difficulty) => Levels[(int)Difficulties.Resolve((int)difficulty)];
    }
}
