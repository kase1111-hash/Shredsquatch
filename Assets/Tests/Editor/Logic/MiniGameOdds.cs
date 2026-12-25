using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests
{
    /// <summary>What every one of the small games has to be: fair, winnable, readable, and quiet on the heap.</summary>
    internal static class MiniGameOdds
    {
        private static readonly Difficulty[] All = { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme };

        /// <summary>The share of games won by each hand on each difficulty is where it should be.</summary>
        public static void Holds(Func<Difficulty, int, int, IMiniGame> play, int games, float clumsyOnEasy, (float From, float To)[] fair, float goodOnHardest)
        {
            var share = new float[All.Length, 3];
            var told = string.Empty;
            for (int d = 0; d < All.Length; d++)
            {
                for (int skill = 0; skill < 3; skill++)
                {
                    float won = 0f;
                    for (int seed = 1; seed <= games; seed++)
                    {
                        IMiniGame game = play(All[d], skill, seed * 7919);
                        Assert.IsTrue(game.Over, $"{All[d]}, {Hand.Names[skill]}, seed {seed}: it ends");
                        if (game.Result.Outcome == MiniGameOutcome.Won) won++;
                    }
                    share[d, skill] = won / games;
                    told += $"{All[d]} {Hand.Names[skill]} {share[d, skill]:0.00}; ";
                }
            }
            Assert.GreaterOrEqual(share[0, Hand.Clumsy], clumsyOnEasy, told);
            for (int d = 0; d < All.Length; d++)
            {
                Assert.That(share[d, Hand.Fair], Is.InRange(fair[d].From, fair[d].To), told);
                // The better hand wins more; no closer than this many games can tell
                Assert.GreaterOrEqual(share[d, Hand.Fair] + 0.02f, share[d, Hand.Clumsy], told);
                Assert.GreaterOrEqual(share[d, Hand.Good] + 0.09f, share[d, Hand.Fair], told);
                if (d > 0) for (int skill = 0; skill < 3; skill++) Assert.LessOrEqual(share[d, skill], share[d - 1, skill] + 0.09f, told);
            }
            Assert.GreaterOrEqual(share[All.Length - 1, Hand.Good], goodOnHardest, told);
        }

        /// <summary>Plain characters, and no longer than the page's line for it.</summary>
        public static void Fit(int most, params string[] lines)
        {
            foreach (string line in lines)
            {
                Assert.That(line.Length, Is.InRange(1, most), line);
                foreach (char c in line) Assert.That(c, Is.InRange(' ', '~'), line);
            }
        }

        /// <summary>
        /// A second game of the same seed allocates nothing but the few lines with a number in them, which are kept or
        /// made once an event: no more than this many bytes a second.
        /// </summary>
        public static void NoGarbage<T>(T game, Func<T, MiniGameInput> hand) where T : class, IMiniGame
        {
            var view = new MiniGameView();
            for (int round = 0; round < 2; round++)
            {
                game.Begin(Difficulty.Normal, 5);
                long before = GC.GetAllocatedBytesForCurrentThread();
                int frames = 0;
                for (; frames < 60 * 200 && !game.Over; frames++)
                {
                    game.Step(1f / 60f, hand(game));
                    game.TakeNews();
                    view = default;
                    game.Tell(ref view);
                    game.Stage((frames & 1) == 0, out Vec3 _, out Vec3 _, out float _);
                }
                long made = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.IsTrue(game.Over);
                if (round == 1) Assert.Less(made, 6000, "a whole game: a few lines of text");
            }
        }
    }
}
