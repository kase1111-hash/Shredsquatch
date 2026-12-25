using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Ice fishing: the bait, the bite, the line, the rack, and what the difficulties are worth to a clumsy, a fair and a good hand.</summary>
    [TestFixture]
    public class FishingGameTests
    {
        private const float Frame = 1f / 60f;
        private static readonly MiniGameInput Held = new MiniGameInput { Button = true };

        private static FishingGame New(int seed = 1, Difficulty difficulty = Difficulty.Normal)
        {
            var game = new FishingGame();
            game.Begin(difficulty, seed);
            game.Step(Frame, default);
            return game;
        }

        private static void Until(FishingGame game, FishingPhase phase, MiniGameInput input = default)
        {
            for (int i = 0; i < 60 * 80 && game.Phase != phase; i++) game.Step(Frame, input);
            Assert.AreEqual(phase, game.Phase);
        }

        [Test]
        public void EvenWigglesBringAFish_SoonerThanNone_AndHurriedOnesDriveItOff()
        {
            float After(float every)
            {
                FishingGame game = New();
                for (float t = 0f; t < 4f; t += Frame) game.Step(Frame, new MiniGameInput { Button = every > 0f && t % every < 0.05f });
                return game.Phase == FishingPhase.Jig ? game.Interest : 1f;
            }
            float none = After(0f), even = After(0.8f), hurried = After(0.12f);
            Assert.Greater(none, 0.05f, "one comes by itself, late");
            Assert.Greater(even, none + 0.3f);
            Assert.Less(hurried, even - 0.3f);
        }

        [Test]
        public void ABite_IsPressed_NotBefore_AndNotTooLate()
        {
            FishingGame soon = New(), late = New();
            Until(soon, FishingPhase.Nibble);
            for (int i = 0; i < 40 && soon.Phase == FishingPhase.Nibble; i++) soon.Step(Frame, default);
            Assert.AreEqual(FishingPhase.Nibble, soon.Phase, "it takes its time: at least 0.95 s");
            soon.Step(Frame, Held);
            Assert.AreEqual(FishingPhase.Jig, soon.Phase);
            Assert.IsTrue((soon.TakeNews() & MiniGameNews.Poor) != 0);

            Until(late, FishingPhase.Bite);
            Assert.IsTrue((late.TakeNews() & MiniGameNews.Bite) != 0, "the bell rings");
            for (float t = 0f; t < late.Level.BiteSeconds + 0.05f; t += Frame) late.Step(Frame, default);
            Assert.AreEqual(FishingPhase.Jig, late.Phase);

            Until(late, FishingPhase.Bite);
            late.Step(Frame, Held);
            Assert.AreEqual(FishingPhase.Reel, late.Phase);
        }

        [Test]
        public void ReelingAgainstAStrongFish_BreaksTheLine_AndLettingGoSavesIt()
        {
            int broke = 0, saved = 0, strong = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                FishingGame blunt = New(seed), careful = New(seed);
                Until(blunt, FishingPhase.Bite);
                Until(careful, FishingPhase.Bite);
                Assert.AreEqual(blunt.Grams, careful.Grams, "the same fish");
                if (blunt.Grams < 3500) continue;
                strong++;
                for (int i = 0; i < 60 * 40 && (blunt.Phase == FishingPhase.Bite || blunt.Phase == FishingPhase.Reel); i++) blunt.Step(Frame, Held);
                if (blunt.Phase == FishingPhase.Jig) broke++;
                careful.Step(Frame, Held);
                for (int i = 0; i < 60 * 40 && careful.Phase == FishingPhase.Reel; i++) careful.Step(Frame, new MiniGameInput { Button = careful.Tension < 0.75f, X = -Math.Sign(careful.Swims) });
                if (careful.Phase == FishingPhase.Land) saved++;
            }
            Assert.Greater(strong, 5);
            Assert.GreaterOrEqual(broke, strong * 0.8f);
            Assert.GreaterOrEqual(saved, strong * 0.8f);
        }

        [Test]
        public void TheRack_HasTheHeaviest_AndTheScoreEveryOne()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                FishingGame game = Hand.Fish(Difficulty.Easy, Hand.Good, seed);
                Assert.IsTrue(game.Over);
                Assert.That(game.Caught, Is.InRange(1, FishingGame.MostShown));
                int shown = 0, best = 0;
                for (int i = 0; i < game.Caught; i++)
                {
                    shown += game.At(i).Grams;
                    best = Math.Max(best, game.At(i).Grams);
                }
                MiniGameResult result = game.Result;
                Assert.LessOrEqual(shown, result.Score);
                if (game.Caught < FishingGame.MostShown) Assert.AreEqual(shown, result.Score);
                Assert.AreEqual(best, result.BestGrams);
                Assert.AreEqual(result.Score >= result.Against, result.Outcome == MiniGameOutcome.Won);
                var kind = (FishingCatch)result.BestKind;
                Assert.That(result.BestGrams, Is.InRange(FishingKinds.Lightest(kind), FishingKinds.Heaviest(kind)));
            }
        }

        [Test]
        public void Dropped_TheReelIsLetGo_AndTheButtonStartsAfresh()
        {
            FishingGame game = New();
            Until(game, FishingPhase.Bite);
            game.Step(Frame, Held);
            game.Step(Frame, Held);
            Assert.IsTrue(game.Reeling);
            game.Drop();
            game.Step(Frame, Held);
            Assert.IsFalse(game.Reeling, "still the old press");
            game.Step(Frame, default);
            game.Step(Frame, Held);
            Assert.IsTrue(game.Reeling);
        }

        [Test]
        public void TheSameFishCome_AtAnyFrameRate()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                FishingGame fast = New(seed), slow = New(seed);
                for (int i = 0; i < 144 * 30; i++) fast.Step(1f / 144f, default);
                for (int i = 0; i < 300; i++) slow.Step(0.1f, default);
                Assert.AreEqual(fast.Phase, slow.Phase, "seed " + seed);
                Assert.AreEqual(fast.Fish, slow.Fish);
                Assert.AreEqual(fast.Grams, slow.Grams);
                Assert.AreEqual(fast.Left, slow.Left, 0.05f);
            }
        }

        [Test]
        public void TheClock_EndsIt_AndAFishOnTheHookIsStillLanded()
        {
            FishingGame game = New();
            float t = 0f;
            for (; !game.Over && t < 300f; t += Frame) game.Step(Frame, default);
            Assert.AreEqual(FishingGame.PlaySeconds, t, 3f, "with nobody's hand on it");
            Assert.AreEqual(0, game.Result.Score);
            Assert.AreEqual(MiniGameOutcome.Lost, game.Result.Outcome);

            for (int seed = 1; seed <= 20; seed++)
            {
                game.Begin(Difficulty.Easy, seed);
                var hand = new Hand(Hand.Good, seed);
                t = 0f;
                for (; !game.Over && t < 300f; t += Frame) game.Step(Frame, hand.Fishing(game));
                Assert.LessOrEqual(t, FishingGame.PlaySeconds + FishingGame.ExtraSeconds + 12 * FishingGame.LandSeconds + 1f, "seed " + seed);
            }
        }

        [Test]
        public void EveryDifficulty_IsHarderThanTheLast_AndNoneIsHopeless()
        {
            MiniGameOdds.Holds((difficulty, skill, seed) => Hand.Fish(difficulty, skill, seed), 80,
                clumsyOnEasy: 0.45f, fair: new[] { (0.80f, 1f), (0.55f, 0.90f), (0.28f, 0.65f), (0.15f, 0.50f) }, goodOnHardest: 0.40f);
        }

        [Test]
        public void EverythingItSays_IsInTheFont_AndFitsItsLine()
        {
            MiniGameOdds.Fit(25, FishingText.Wiggle, FishingText.Slower, FishingText.Coming, FishingText.Wait, FishingText.Bite, FishingText.TooSoon, FishingText.TooLate,
                FishingText.Reel, FishingText.LetOut, FishingText.Tighter, FishingText.Snapped, FishingText.Slipped, FishingText.TimeUp, FishingText.Boot);
            MiniGameOdds.Fit(17, FishingText.Tap, FishingText.Still, FishingText.Press, FishingText.Hold, FishingText.LetGo);
            MiniGameOdds.Fit(11, FishingText.You, FishingText.ToWin);
            for (int i = 1; i < FishingKinds.Count; i++)
            {
                var kind = (FishingCatch)i;
                foreach (bool best in new[] { false, true })
                {
                    MiniGameOdds.Fit(25, FishingText.Caught(kind, FishingKinds.Lightest(kind), best), FishingText.Caught(kind, FishingKinds.Heaviest(kind), best));
                }
            }
            for (float left = 0f; left < 76f; left += 0.5f)
            {
                foreach (bool on in new[] { false, true }) if (FishingText.Hint(left, on, on) != null) MiniGameOdds.Fit(30, FishingText.Hint(left, on, on));
            }
            Assert.AreEqual("12.4", FishingText.Total(12490));
            Assert.AreEqual("0.0", FishingText.Total(0));
            MiniGameOdds.Fit(5, FishingText.Total(99900));
        }

        [Test]
        public void NothingIsAllocated_InPlay()
        {
            var game = new FishingGame();
            MiniGameOdds.NoGarbage(game, new Hand(Hand.Good, 3).Fishing);
        }
    }
}
