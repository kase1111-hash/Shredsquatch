using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Marshmallows at the hearth: heat, turning, the flares, burning and blowing out, the points, and the odds.</summary>
    [TestFixture]
    public class ToastGameTests
    {
        private const float Frame = 1f / 60f;
        private static readonly MiniGameInput Held = new MiniGameInput { Button = true };

        private static ToastGame New(int seed = 1, Difficulty difficulty = Difficulty.Normal)
        {
            var game = new ToastGame();
            game.Begin(difficulty, seed);
            for (int i = 0; i < 60 && game.Phase != ToastPhase.Toast; i++) game.Step(Frame, default);
            Assert.AreEqual(ToastPhase.Toast, game.Phase);
            return game;
        }

        private static void Run(ToastGame game, float seconds, MiniGameInput input = default)
        {
            for (float t = 0f; t < seconds; t += Frame) game.Step(Frame, input);
        }

        private static float Most(ToastGame game, int i)
        {
            float most = 0f;
            for (int k = 0; k < ToastGame.Sides; k++) most = Math.Max(most, game.Toasted(i, k));
            return most;
        }

        [Test]
        public void TheNearer_TheHotter_AndFarOffNothingHappens()
        {
            float last = 0f;
            foreach (float up in new[] { 0f, 0.25f, 0.45f, 0.7f })
            {
                ToastGame game = New();
                // From where it starts, all the way back and then in so far
                for (float t = 0f; t < 1f; t += Frame) game.Step(Frame, new MiniGameInput { Y = -0.5f });
                if (game.Phase != ToastPhase.Toast) Assert.Fail("a raw one does not come off by itself");
                for (int i = 0; i < 200 && game.Near < up; i++) game.Step(Frame, new MiniGameInput { Y = 1f });
                Run(game, 1.5f);
                float now = Most(game, 0);
                if (up == 0f) Assert.Less(now, 0.02f);
                else Assert.Greater(now, last);
                last = now;
            }
        }

        [Test]
        public void OnlyTheSideToTheFire_Browns_AndTurningBringsTheNext()
        {
            ToastGame game = New();
            for (int i = 0; i < 200 && game.Near < 0.6f; i++) game.Step(Frame, new MiniGameInput { Y = 1f });
            Run(game, 1f);
            Assert.Greater(game.Toasted(0, 0), 0.05f);
            Assert.Less(game.Toasted(0, ToastGame.Sides / 2), 0.005f, "the far side stays white");
            float facing = game.Facing;
            Run(game, 1.1f, Held);
            Assert.Greater(game.Angle, 0.5f);
            Assert.Less(game.Facing, facing);
        }

        [Test]
        public void HeldInTheFlames_ItBurns_AndOnePressBlowsItOut()
        {
            ToastGame game = New();
            for (int i = 0; i < 60 * 20 && !game.Burning; i++) game.Step(Frame, new MiniGameInput { Y = 1f });
            Assert.IsTrue(game.Burning);
            Assert.IsTrue((game.TakeNews() & MiniGameNews.Flare) != 0);
            float angle = game.Angle;
            game.Step(Frame, Held);
            Assert.IsFalse(game.Burning);
            Run(game, 0.3f, Held);
            Assert.AreEqual(angle, game.Angle, 1e-3f, "that press only blew");
        }

        [Test]
        public void AFlare_IsHeardBefore()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                ToastGame game = New(seed);
                float heard = 0f;
                int flares = 0;
                bool was = false;
                for (int i = 0; i < 60 * 55 && !game.Over; i++)
                {
                    game.Step(Frame, default);
                    if (game.Crackle > 0f) heard += Frame;
                    bool flares1 = game.Flare > 0.3f;
                    if (flares1 && !was)
                    {
                        flares++;
                        Assert.GreaterOrEqual(heard, ToastGame.CrackleSeconds - 0.1f, "seed " + seed);
                        heard = 0f;
                    }
                    was = flares1;
                }
                Assert.GreaterOrEqual(flares, 4);
            }
        }

        [Test]
        public void ThreeAreToasted_AndAddUp()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                ToastGame game = Hand.Toast(Difficulty.Normal, Hand.Good, seed);
                Assert.AreEqual(ToastGame.Each, game.Done);
                int sum = 0;
                for (int i = 0; i < ToastGame.Each; i++)
                {
                    Assert.That(game.Points(i), Is.InRange(0, 100));
                    sum += game.Points(i);
                }
                Assert.AreEqual(sum, game.Result.Score);
                Assert.AreEqual(sum >= game.Level.Target, game.Result.Outcome == MiniGameOutcome.Won);
            }
        }

        [Test]
        public void GoldenAllRound_IsAHundred_AndTheBarIsGreenJustThere()
        {
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme })
            {
                ToastLevel level = ToastLevel.For(difficulty);
                Assert.Less(level.GoldFrom, level.GoldTo);
                Assert.Less(level.GoldTo, ToastGame.BurnsAt - 0.2f, "golden is a good way from burning");
                Assert.Less(level.Target, 3 * 90, "three good ones will do");
                ToastGame game = New(1, difficulty);
                var view = new MiniGameView();
                game.Tell(ref view);
                Assert.IsTrue(view.HasBar);
                Assert.AreEqual(level.GoldFrom / ToastGame.BarTo, view.GreenFrom, 1e-5f);
                Assert.AreEqual(level.GoldTo / ToastGame.BarTo, view.GreenTo, 1e-5f);
            }
        }

        [Test]
        public void ItBrownsTheSame_AtAnyFrameRate()
        {
            ToastGame fast = new ToastGame(), slow = new ToastGame();
            fast.Begin(Difficulty.Normal, 4);
            slow.Begin(Difficulty.Normal, 4);
            for (int i = 0; i < 144; i++) fast.Step(1f / 144f, default);
            for (int i = 0; i < 10; i++) slow.Step(0.1f, default);
            fast.Step(1e-5f, new MiniGameInput { DragY = 0.12f });
            slow.Step(1e-5f, new MiniGameInput { DragY = 0.12f });
            for (int i = 0; i < 144 * 4; i++) fast.Step(1f / 144f, default);
            for (int i = 0; i < 40; i++) slow.Step(0.1f, default);
            Assert.AreEqual(fast.Near, slow.Near, 1e-4f);
            Assert.Greater(fast.Facing, 0.05f);
            Assert.AreEqual(fast.Facing, slow.Facing, 0.01f);
            Assert.AreEqual(fast.Left, slow.Left, 0.03f);
        }

        [Test]
        public void Dropped_TheStickStandsStill_AndTheButtonStartsAfresh()
        {
            ToastGame game = New();
            Run(game, 1f, Held);
            game.Drop();
            Run(game, 0.6f, Held);
            float angle = game.Angle;
            Run(game, 0.3f, Held);
            Assert.AreEqual(angle, game.Angle, 0.01f);
            game.Step(Frame, default);
            Run(game, 0.5f, Held);
            Assert.Greater(game.Angle, angle + 0.2f);
        }

        [Test]
        public void ItIsOver_InAboutAMinute()
        {
            ToastGame game = New();
            float t = 0f;
            for (; !game.Over && t < 200f; t += Frame) game.Step(Frame, default);
            Assert.LessOrEqual(t, ToastGame.PlaySeconds + 3f, "with nobody's hand on it");
            Assert.AreEqual(MiniGameOutcome.Lost, game.Result.Outcome);
        }

        [Test]
        public void EveryDifficulty_IsHarderThanTheLast_AndNoneIsHopeless()
        {
            MiniGameOdds.Holds((difficulty, skill, seed) => Hand.Toast(difficulty, skill, seed), 80,
                clumsyOnEasy: 0.60f, fair: new[] { (0.90f, 1f), (0.75f, 1f), (0.42f, 0.82f), (0.22f, 0.62f) }, goodOnHardest: 0.75f);
        }

        [Test]
        public void EverythingItSays_IsInTheFont_AndFitsItsLine()
        {
            MiniGameOdds.Fit(25, ToastText.Closer, ToastText.Toasting, ToastText.Turn, ToastText.Dark, ToastText.PullOut, ToastText.Crackles, ToastText.Hot, ToastText.Burns,
                ToastText.Next, ToastText.TimeUp, ToastText.Done);
            MiniGameOdds.Fit(17, ToastText.HoldToTurn, ToastText.Blow);
            for (int i = 0; i <= 100; i += 5) MiniGameOdds.Fit(25, ToastText.Out(i, 0.2f, 0.7f), ToastText.Out(i, 0.9f, 0.7f));
            for (float left = 0.1f; left < 61f; left += 0.5f) MiniGameOdds.Fit(30, ToastText.Clock(left));
        }

        [Test]
        public void NothingIsAllocated_InPlay()
        {
            MiniGameOdds.NoGarbage(new ToastGame(), new Hand(Hand.Good, 3).Toasting);
        }
    }
}
