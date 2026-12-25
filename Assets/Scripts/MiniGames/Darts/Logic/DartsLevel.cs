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

        // In the order they are saved in: Normal, Easy, Hard and the one past it
        private static readonly DartsLevel[] Levels =
        {
            new DartsLevel(0.046f, 1.00f, 0.38f, 1.2f, 0.068f),
            new DartsLevel(0.038f, 0.80f, 0.32f, 1.6f, 0.094f),
            new DartsLevel(0.054f, 1.15f, 0.44f, 1.0f, 0.049f),
            new DartsLevel(0.062f, 1.30f, 0.48f, 0.8f, 0.033f)
        };

        public static DartsLevel For(Difficulty difficulty) => Levels[(int)Difficulties.Resolve((int)difficulty)];
    }
}
