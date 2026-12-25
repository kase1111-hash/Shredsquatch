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

        // A game only begun, to ask it things
        private sealed class ToastGameAt
        {
            private readonly ToastGame _game = new ToastGame();
            public ToastGameAt(Difficulty difficulty) => _game.Begin(difficulty, 1);
            public float Becomes(float hot) => _game.Becomes(hot);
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
                Assert.AreEqual(level.GreenFrom / ToastGame.BarTo, view.GreenFrom, 1e-5f);
                Assert.AreEqual(level.GreenTo / ToastGame.BarTo, view.GreenTo, 1e-5f);
            }
        }

        // The stick wherever it takes to have the heat just so
        private static void Keep(ToastGame game, float hot, float seconds, bool turn)
        {
            for (float t = 0f; t < seconds && game.Phase == ToastPhase.Toast; t += Frame)
            {
                float off = hot - game.Hot;
                game.Step(Frame, new MiniGameInput { Button = turn, DragY = Math.Clamp(off * 0.25f, -0.03f, 0.03f) });
                if (t < 1f) continue;
                Assert.AreEqual(hot, game.Hot, 0.06f, "the stick can follow the fire");
            }
        }

        [Test]
        public void KeptInTheGreen_ItNeverBurns_HoweverLong()
        {
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme })
            {
                foreach (float share in new[] { 0f, 0.5f, 1f })
                {
                    ToastLevel level = ToastLevel.For(difficulty);
                    float hot = level.GreenFrom + share * (level.GreenTo - level.GreenFrom), ends = new ToastGameAt(difficulty).Becomes(hot);
                    Assert.That(ends, Is.InRange(level.GoldFrom, level.GoldTo));
                }
                // Not turned at all, for longer than any would hold it, in the middle of the green
                ToastGame game = New(3, difficulty);
                ToastLevel at = game.Level;
                Keep(game, 0.5f * (at.GreenFrom + at.GreenTo), 25f, false);
                Assert.IsFalse(game.Burning);
                Assert.That(game.Facing, Is.InRange(at.GoldFrom, at.GoldTo), difficulty + ": the side to the fire is golden, and no more");
            }
        }

        [Test]
        public void KeptInTheGreen_AndTurned_ThereIsTimeForThree()
        {
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme })
            {
                ToastGame game = New(3, difficulty);
                Keep(game, 0.5f * (game.Level.GreenFrom + game.Level.GreenTo), 0.31f * ToastGame.PlaySeconds, true);
                Assert.IsTrue(game.AllGolden);
                Assert.GreaterOrEqual(game.Worth(0, out _), 97, difficulty.ToString());
            }
        }

        [Test]
        public void BelowTheGreen_ItStaysPale_AndAboveIt_ItGoesDark()
        {
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme })
            {
                var game = new ToastGameAt(difficulty);
                ToastLevel level = ToastLevel.For(difficulty);
                float last = -1f;
                for (float hot = 0f; hot < 1.8f; hot += 0.01f)
                {
                    float ends = game.Becomes(hot);
                    Assert.GreaterOrEqual(ends, last, "never less for more heat");
                    if (hot < level.GreenFrom) Assert.LessOrEqual(ends, level.GoldFrom);
                    if (hot > level.GreenTo) Assert.GreaterOrEqual(ends, level.GoldTo);
                    last = ends;
                }
                Assert.Less(game.Becomes(level.GreenTo + 0.05f), ToastGame.BurnsAt, "a little too hot is no fire yet");
                Assert.Greater(game.Becomes(1f), ToastGame.BurnsAt, "in the flames it burns");
            }
        }

        private static string Says(ToastGame game)
        {
            var view = new MiniGameView();
            game.Tell(ref view);
            return view.Headline;
        }

        [Test]
        public void WhatItSays_NeverLeadsOutOfTheGreen()
        {
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme })
            {
                for (int seed = 1; seed <= 6; seed++)
                {
                    ToastGame game = New(seed, difficulty);
                    for (int i = 0; i < 60 * 40 && !game.Over; i++)
                    {
                        // In and out of the fire all the time
                        game.Step(Frame, new MiniGameInput { Y = MathF.Sin(i * 0.021f) * 0.5f, Button = i % 90 < 45 });
                        if (game.Phase != ToastPhase.Toast || game.Burning || game.AllGolden) continue;
                        string says = Says(game);
                        bool back = says == ToastText.Hot || says == ToastText.TooHot, on = says == ToastText.Closer;
                        Assert.AreEqual(game.Hot > game.Level.GreenTo, back, says);
                        Assert.AreEqual(game.Hot < game.Level.GreenFrom, on, says);
                    }
                }
            }
        }

        [Test]
        public void ABurntOne_DoesNotCatchFireAgain_AtTheEdgeOfTheGreen_AndIsNotCalledGolden()
        {
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme })
            {
                ToastGame game = New(2, difficulty);
                for (int i = 0; i < 60 * 20 && !game.Burning; i++) game.Step(Frame, new MiniGameInput { Y = 1f });
                game.Step(Frame, Held);
                Assert.IsFalse(game.Burning);
                game.Step(Frame, default);
                for (int i = 0; i < 60 * 8; i++)
                {
                    float off = game.Level.GreenTo + 0.02f - game.Hot;
                    game.Step(Frame, new MiniGameInput { DragY = Math.Clamp(off * 0.25f, -0.03f, 0.03f) });
                    if (i > 60) Assert.IsFalse(game.Burning, difficulty.ToString());
                }
                for (int i = 0; i < 60; i++) game.Step(Frame, new MiniGameInput { DragY = Math.Clamp((0.5f * (game.Level.GreenFrom + game.Level.GreenTo) - game.Hot) * 0.25f, -0.03f, 0.03f) });
                string says = Says(game);
                Assert.IsFalse(says == ToastText.Turn || says == ToastText.PullOut, says);
            }
        }

        // Somebody at the keys: all or nothing, and late by a fifth of a second
        private static float InTheGreenOnKeys(Difficulty difficulty, out int won)
        {
            float green = 0f, all = 0f;
            won = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                ToastGame game = New(seed, difficulty);
                var hand = new Hand(Hand.Fair, seed);
                float y = 0f, middle = 0.5f * (game.Level.GreenFrom + game.Level.GreenTo), loose = 0.3f * (game.Level.GreenTo - game.Level.GreenFrom), golden = 0f;
                bool there = false;
                while (!game.Over)
                {
                    float hot = hand.Late(game.Hot, 0.2f);
                    if (game.Phase != ToastPhase.Toast) there = false;
                    golden = game.Phase == ToastPhase.Toast && game.AllGolden ? golden + Frame : 0f;
                    y = golden > 0.3f ? -1f : hot < middle - loose ? 1f : hot > middle + loose ? -1f : 0f;
                    game.Step(Frame, new MiniGameInput { Y = y, Button = true });
                    if (game.Phase != ToastPhase.Toast || golden > 0f) continue;
                    there |= game.Hot > game.Level.GreenFrom;
                    if (!there) continue;
                    all += Frame;
                    if (game.Hot >= game.Level.GreenFrom && game.Hot <= game.Level.GreenTo) green += Frame;
                }
                if (game.Result.Outcome == MiniGameOutcome.Won) won++;
            }
            return green / all;
        }

        [Test]
        public void OnKeys_TheBarCanBeKeptInTheGreen()
        {
            var least = new[] { (Difficulty.Easy, 0.9f), (Difficulty.Normal, 0.75f), (Difficulty.Hard, 0.55f), (Difficulty.Extreme, 0.4f) };
            string told = string.Empty;
            foreach ((Difficulty difficulty, float share) in least) told += $"{difficulty} {InTheGreenOnKeys(difficulty, out int won):0.00}, {won} of 30 won; ";
            foreach ((Difficulty difficulty, float share) in least) Assert.Greater(InTheGreenOnKeys(difficulty, out int _), share, told);
        }

        [Test]
        public void TheFireBreathes_AndTheStickCanAlwaysMakeUpForIt()
        {
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme })
            {
                ToastGame game = New(5, difficulty);
                float least = 9f, most = -9f;
                for (int i = 0; i < 60 * 50; i++)
                {
                    game.Step(Frame, default);
                    least = Math.Min(least, game.Breath);
                    most = Math.Max(most, game.Breath);
                }
                ToastLevel level = game.Level;
                Assert.Greater(most - least, level.Breath, "it is to be seen");
                Assert.That(most, Is.InRange(0f, level.Breath + 1e-4f));
                Assert.GreaterOrEqual(1f - level.Breath, level.GreenTo, "never too cold to toast at");
                Assert.Greater(level.GreenFrom, 0.05f + 0.22f, "out of the fire is out of the green");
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
                clumsyOnEasy: 0.75f, fair: new[] { (0.90f, 1f), (0.85f, 1f), (0.80f, 1f), (0.55f, 0.95f) }, goodOnHardest: 0.85f);
        }

        [Test]
        public void EverythingItSays_IsInTheFont_AndFitsItsLine()
        {
            MiniGameOdds.Fit(25, ToastText.Closer, ToastText.Toasting, ToastText.Turn, ToastText.TooHot, ToastText.Dark, ToastText.Finished, ToastText.PullOut, ToastText.Crackles, ToastText.Hot, ToastText.Burns,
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
