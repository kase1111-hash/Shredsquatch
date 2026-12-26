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

        private static readonly Difficulty[] Difficulties = { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme };

        private static MiniGameView View(ToastGame game)
        {
            var view = new MiniGameView();
            game.Tell(ref view);
            return view;
        }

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
                for (int i = 0; i < 400 && game.Near < up; i++) game.Step(Frame, new MiniGameInput { Y = 1f });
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

        /// <summary>The press that blew it out, held on: the stick turns with it after a moment, and nobody is told to hold what they hold.</summary>
        [Test]
        public void ThePressThatBlewItOut_HeldOn_TurnsIt()
        {
            ToastGame game = New();
            for (int i = 0; i < 1200 && !game.Burning; i++) game.Step(Frame, new MiniGameInput { Y = 1f });
            Assert.IsTrue(game.Burning);
            Run(game, 0.8f);
            for (int i = 0; i < 90; i++)
            {
                game.Step(Frame, new MiniGameInput { Y = -1f, Button = true });
                Assert.AreNotEqual(ToastText.HoldTheButton, View(game).Headline, "after " + i + " frames");
            }
            Assert.IsFalse(game.Burning);
            Assert.IsTrue(game.Turning);
        }

        /// <summary>One comes off and the next goes on: the button is there all the while, so that a thumb on it stays on it.</summary>
        [Test]
        public void TheButton_StaysBetweenTwoOfThem()
        {
            ToastGame game = New();
            int away = 0;
            for (int i = 0; i < 60 * 40 && game.Done < 2; i++)
            {
                float hot = game.Hot, y = game.AllGolden ? -1f : hot < game.Level.GreenFrom + 0.03f ? 1f : hot > game.Level.GreenTo - 0.03f ? -1f : 0f;
                game.Step(Frame, new MiniGameInput { Y = y, Button = true });
                if (game.Phase == ToastPhase.Away && game.Done < ToastGame.Each) away++;
                if (game.Phase != ToastPhase.Over) Assert.IsNotNull(View(game).Button, game.Phase.ToString());
            }
            Assert.Greater(away, 0, "none came off");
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
                Assert.GreaterOrEqual(flares, 3);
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
        public void GoldenAllRound_IsAHundred()
        {
            foreach (Difficulty difficulty in Difficulties)
            {
                ToastLevel level = ToastLevel.For(difficulty);
                Assert.Less(level.GoldFrom, level.GoldTo);
                Assert.Less(level.GoldTo, ToastGame.BurnsAt - 0.2f, "golden is a good way from burning");
                Assert.Less(level.Target, 3 * 90, "three good ones will do");
            }
        }

        [Test]
        public void TheNeedle_IsTheHand_AndTheGreen_IsTheFire()
        {
            foreach (Difficulty difficulty in Difficulties)
            {
                ToastGame game = New(1, difficulty);
                for (int i = 0; i < 60; i++) game.Step(Frame, new MiniGameInput { X = 1f });
                float at = game.Near, from = 1f, to = 0f, last = View(game).GreenFrom;
                bool inTheGreen = false, out_ = false;
                while (game.Phase == ToastPhase.Toast)
                {
                    game.Step(Frame, default);
                    if (game.Phase != ToastPhase.Toast) break;
                    MiniGameView view = View(game);
                    Assert.IsTrue(view.HasBar);
                    Assert.AreEqual(at, view.Bar, 1e-6f, "nobody touches it, and it stays");
                    Assert.That(view.GreenFrom, Is.InRange(ToastGame.Safe, view.GreenTo - 0.07f), "wide enough to be seen");
                    Assert.LessOrEqual(view.GreenTo, 1f);
                    Assert.AreEqual(last, view.GreenFrom, 0.02f, "it glides");
                    if (!OnTheEdge(view)) Assert.AreEqual(view.Bar > view.GreenFrom && view.Bar < view.GreenTo, game.InGreen, "in the green is just right");
                    last = view.GreenFrom;
                    from = Math.Min(from, view.GreenFrom);
                    to = Math.Max(to, view.GreenFrom);
                    inTheGreen |= game.InGreen;
                    out_ |= !game.InGreen;
                }
                Assert.Greater(to - from, 0.05f, difficulty + ": the green goes with the fire");
                Assert.IsTrue(inTheGreen && out_ || difficulty == Difficulty.Easy, difficulty.ToString());
            }
        }

        private static bool OnTheEdge(in MiniGameView view) => Math.Abs(view.Bar - view.GreenFrom) < 2e-4f || Math.Abs(view.Bar - view.GreenTo) < 2e-4f;

        [Test]
        public void RightAndUp_AreNearer_LeftAndDown_FurtherBack_WhicheverHandDoesIt()
        {
            MiniGameInput[] nearer =
            {
                new MiniGameInput { X = 1f }, new MiniGameInput { Y = 1f }, new MiniGameInput { X = 1f, Y = 1f }, new MiniGameInput { DragX = 0.002f }, new MiniGameInput { DragY = 0.002f }
            };
            foreach (MiniGameInput push in nearer)
            {
                ToastGame game = New();
                Run(game, 0.5f, push);
                float near = game.Near;
                Assert.Greater(near, 0.25f);
                Run(game, 0.3f, new MiniGameInput { X = -push.X, Y = -push.Y, DragX = -push.DragX, DragY = -push.DragY });
                Assert.Less(game.Near, near - 0.03f);
            }
            ToastGame x = New(), y = New(), both = New();
            Run(x, 0.5f, new MiniGameInput { X = 1f });
            Run(y, 0.5f, new MiniGameInput { Y = 1f });
            Run(both, 0.5f, new MiniGameInput { X = 1f, Y = 1f });
            Assert.AreEqual(x.Near, y.Near, 1e-6f);
            Assert.AreEqual(x.Near, both.Near, 1e-6f, "both at once are no quicker");
        }

        [Test]
        public void ATap_IsASmallStep_AndAPush_NeverBolts()
        {
            ToastGame game = New();
            float near = game.Near;
            Run(game, 0.09f, new MiniGameInput { X = 1f });
            Assert.That(game.Near - near, Is.InRange(0.01f, 0.035f), "a fifth of the narrowest green");

            float last = game.Near;
            for (int i = 0; i < 90; i++)
            {
                game.Step(Frame, new MiniGameInput { X = 1f });
                Assert.LessOrEqual((game.Near - last) / Frame, 0.45f, "of the bar in a second");
                last = game.Near;
            }
            Run(game, 0.3f);
            Assert.AreEqual(last, game.Near, 1e-6f, "let go, it stands");
        }

        // The stick wherever it takes to have the heat just so, till it is golden all round: a step back from there takes it home
        private static void Keep(ToastGame game, float hot, float seconds, bool turn)
        {
            for (float t = 0f; t < seconds && game.Phase == ToastPhase.Toast && !game.AllGolden; t += Frame)
            {
                float off = hot - game.Hot;
                game.Step(Frame, new MiniGameInput { Button = turn, DragY = Math.Clamp(off * 0.35f, -0.05f, 0.05f) });
                if (t < 1f) continue;
                Assert.AreEqual(hot, game.Hot, 0.06f, "the stick can follow the fire");
            }
        }

        [Test]
        public void KeptInTheGreen_ItNeverBurns_HoweverLong()
        {
            foreach (Difficulty difficulty in Difficulties)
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
            foreach (Difficulty difficulty in Difficulties)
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
            foreach (Difficulty difficulty in Difficulties)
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

        private static string Says(ToastGame game) => View(game).Headline;

        [Test]
        public void WhatItSays_IsOneThingAtATime_InOrder()
        {
            ToastGame game = new ToastGame();
            game.Begin(Difficulty.Easy, 3);
            game.Step(Frame, default);
            Assert.AreEqual(ToastText.HoldTheButton, Says(game), "the first thing there is to do, and it can be done at once");
            Assert.AreEqual(ToastText.HoldTheKey, View(game).HeadlineKeys);
            Assert.AreEqual(MiniGameButton.Wanted, View(game).ButtonLit);
            Run(game, 1.5f);
            Assert.AreEqual(ToastText.HoldTheButton, Says(game), "too far back, but one thing at a time");
            Assert.AreEqual(1, View(game).Lean, "the arrow says the rest");

            Run(game, 0.8f, Held);
            Assert.AreEqual(ToastText.Nearer, Says(game));
            Assert.IsNull(View(game).HeadlineKeys);
            Assert.AreEqual(MiniGameButton.Held, View(game).ButtonLit);

            var middle = new MiniGameInput { Button = true };
            for (int i = 0; i < 60; i++)
            {
                middle.X = game.Near < 0.5f * (game.GreenFrom + game.GreenTo) ? 1f : 0f;
                game.Step(Frame, middle);
            }
            Run(game, 0.8f, Held);
            Assert.AreEqual(ToastText.JustRight, Says(game));
            Assert.AreEqual(0, View(game).Lean);

            Run(game, 0.9f, new MiniGameInput { X = 1f, Button = true });
            Assert.AreEqual(ToastText.Back, Says(game));
            Assert.AreEqual(-1, View(game).Lean);
            Run(game, 1f);
            Assert.AreEqual(ToastText.HoldTheButton, Says(game), "let go of, and the turning comes first again");

            game = New(3);
            Keep(game, 0.5f * (game.Level.GreenFrom + game.Level.GreenTo), 13f, true);
            Assert.IsTrue(game.AllGolden);
            Assert.AreEqual(ToastText.PullOut, Says(game));
            Assert.AreEqual(-1, View(game).Lean);
            Assert.AreEqual(MiniGameButton.Idle, View(game).ButtonLit);
        }

        [Test]
        public void WhatItSays_StandsStill_AndIsTrue()
        {
            foreach (Difficulty difficulty in Difficulties)
            {
                foreach (Hand.Turns turns in new[] { Hand.Turns.Always, Hand.Turns.WhenTold, Hand.Turns.BetweenMoves })
                {
                    for (int seed = 1; seed <= 12; seed++)
                    {
                        string line = null;
                        float stands = 0f, still = 0f, turned = 0f, off = 0f;
                        bool toasting = false;
                        Hand.ToastOnKeys(difficulty, turns, seed % 2 == 0, seed, (game, view) =>
                        {
                            bool now = game.Phase == ToastPhase.Toast;
                            if (now && toasting && view.Headline != line && line != ToastText.Burns && view.Headline != ToastText.Burns)
                                Assert.GreaterOrEqual(stands, 0.6f, line + " > " + view.Headline);
                            stands = view.Headline == line ? stands + Frame : 0f;
                            line = view.Headline;
                            toasting = now || game.Phase == ToastPhase.Skewer && toasting;
                            if (!now)
                            {
                                still = turned = off = 0f;
                                return;
                            }
                            // (nothing turns one that burns: what is to be done then is another thing)
                            still = game.Turning || game.Burning ? 0f : still + Frame;
                            turned = game.Turning ? turned + Frame : 0f;
                            off = game.InGreen ? 0f : off + Frame;
                            // A line may be a moment late, for it has to stand; never longer
                            if (line == ToastText.JustRight)
                            {
                                Assert.Less(still, 0.95f, "never that it turns when it does not");
                                Assert.Less(off, 0.95f);
                            }
                            if (line == ToastText.HoldTheButton) Assert.Less(turned, 0.95f, "nor to begin what is being done");
                            Assert.IsFalse(view.Lean < 0 && !game.AllGolden && game.Hot < game.Level.GreenFrom || view.Lean > 0 && game.Hot > game.Level.GreenTo, "the arrows never lead out of the green");
                        });
                    }
                }
            }
        }

        [Test]
        public void TheMarks_GoRoundWithTheStick_AndTellHowGoldenItIs()
        {
            ToastGame game = New(3);
            MiniGameView view = View(game);
            for (int i = 0; i < ToastGame.Sides; i++) Assert.AreEqual(MiniGamePip.Pale, view.Pip(i));
            Assert.AreEqual(0, view.PipNow);

            // The next one comes to the fire, and the next: from the left to the right
            int at = 0;
            for (int i = 0; i < 60 * 4; i++)
            {
                game.Step(Frame, Held);
                int now = View(game).PipNow;
                if (now == at) continue;
                Assert.AreEqual((at + 1) % ToastGame.Sides, now);
                at = now;
            }
            Assert.GreaterOrEqual(game.Angle, 0f);

            // Held still where it is right, just that one becomes golden
            game = New(3);
            Keep(game, 0.5f * (game.Level.GreenFrom + game.Level.GreenTo), 6f, false);
            view = View(game);
            Assert.AreEqual(MiniGamePip.Golden, view.Pip(view.PipNow));
            Assert.AreEqual(MiniGamePip.Pale, view.Pip((view.PipNow + 4) % ToastGame.Sides));

            // All of them golden is all golden, and no sooner
            game = New(3);
            for (int i = 0; i < 60 * 14 && !game.AllGolden; i++)
            {
                bool all = true;
                view = View(game);
                for (int k = 0; k < ToastGame.Sides; k++) all &= view.Pip(k) == MiniGamePip.Golden;
                Assert.IsFalse(all);
                Keep(game, 0.5f * (game.Level.GreenFrom + game.Level.GreenTo), Frame, true);
            }
            view = View(game);
            for (int k = 0; k < ToastGame.Sides; k++) Assert.AreEqual(MiniGamePip.Golden, view.Pip(k));
            Assert.GreaterOrEqual(game.Worth(0, out _), 95, "who is told it is golden gets what golden is worth");

            // In the flames they go dark
            game = New(3);
            for (int i = 0; i < 60 * 20 && !game.Burning; i++) game.Step(Frame, new MiniGameInput { X = 1f });
            view = View(game);
            Assert.AreEqual(MiniGamePip.Dark, view.Pip(view.PipNow));
        }

        [Test]
        public void AllGolden_AShortPull_BringsItHome_AndAPaleOne_StaysWhereItIsPulled()
        {
            foreach (MiniGameInput pull in new[] { new MiniGameInput { X = -1f }, new MiniGameInput { Y = -1f }, new MiniGameInput { DragX = -0.004f } })
            {
                ToastGame game = New(3);
                Run(game, 1f, new MiniGameInput { X = 1f });
                float near = game.Near;
                Run(game, 0.25f, pull);
                Run(game, 1f);
                Assert.AreEqual(ToastPhase.Toast, game.Phase);
                Assert.Greater(game.Near, near - 0.2f, "a raw one waits");

                Keep(game, 0.5f * (game.Level.GreenFrom + game.Level.GreenTo), 13f, true);
                Assert.IsTrue(game.AllGolden);
                Assert.AreEqual(ToastPhase.Toast, game.Phase);
                Run(game, 0.25f, pull);
                Run(game, 0.7f);
                Assert.AreEqual(ToastPhase.Away, game.Phase, "home by itself");
                Assert.GreaterOrEqual(game.Points(0), 95);
            }
        }

        [Test]
        public void AButton_HeldFromBeforeTheGame_TurnsItAfterAMoment_AndBlowsNothingOut()
        {
            var game = new ToastGame();
            game.Begin(Difficulty.Normal, 1);
            Run(game, 0.3f, new MiniGameInput { HeldOver = true });
            Assert.IsFalse(game.Turning);
            Run(game, 1f, new MiniGameInput { HeldOver = true });
            Assert.IsTrue(game.Turning, "nobody is told to hold what is being held");
            for (int i = 0; i < 60 * 20 && !game.Burning; i++) game.Step(Frame, new MiniGameInput { X = 1f, HeldOver = true });
            Assert.IsTrue(game.Burning);
            Run(game, 0.5f, new MiniGameInput { HeldOver = true });
            Assert.IsTrue(game.Burning, "that wants a press");
        }

        [Test]
        public void ABurntOne_DoesNotCatchFireAgain_AtTheEdgeOfTheGreen_AndIsNotCalledGolden()
        {
            foreach (Difficulty difficulty in Difficulties)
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
                Assert.AreNotEqual(ToastText.PullOut, Says(game));
                Assert.AreEqual(MiniGamePip.Dark, View(game).Pip(0));
            }
        }

        // The share of games won by somebody at the keys, and of the time the needle was in the green once it had been there
        private static float OnKeys(Difficulty difficulty, Hand.Turns turns, bool taps, out float green)
        {
            const int games = 100;
            int won = 0, all = 0, right = 0;
            for (int seed = 1; seed <= games; seed++)
            {
                bool there = false;
                ToastGame game = Hand.ToastOnKeys(difficulty, turns, taps, seed * 7919, (g, view) =>
                {
                    if (g.Phase != ToastPhase.Toast) there = false;
                    else if (!g.AllGolden && (there |= g.InGreen))
                    {
                        all++;
                        if (g.InGreen) right++;
                    }
                });
                Assert.IsTrue(game.Over);
                if (game.Result.Outcome == MiniGameOutcome.Won) won++;
            }
            green = right / (float)all;
            return won / (float)games;
        }

        [Test]
        public void WhoTurnsWhenTold_CanWinIt_AndWhoNeverTurns_NeverDoes()
        {
            // Of the two ways of doing as one is told and the two of working a key; and the least share of the time in the green
            var fair = new[] { (0.95f, 1f, 0.75f), (0.85f, 1f, 0.70f), (0.60f, 0.88f, 0.62f), (0.30f, 0.60f, 0.52f) };
            for (int d = 0; d < Difficulties.Length; d++)
            {
                float told = 0f, always = 0f, least = 1f;
                string how = Difficulties[d] + ": ";
                foreach (bool taps in new[] { false, true })
                {
                    foreach (Hand.Turns turns in new[] { Hand.Turns.Always, Hand.Turns.WhenTold, Hand.Turns.BetweenMoves })
                    {
                        float won = OnKeys(Difficulties[d], turns, taps, out float green);
                        if (turns == Hand.Turns.Always) always += won / 2f;
                        else told += won / 4f;
                        least = Math.Min(least, green);
                        how += $"{turns}{(taps ? " tapping" : string.Empty)} {won:0.00} (green {green:0.00}); ";
                    }
                    Assert.AreEqual(0f, OnKeys(Difficulties[d], Hand.Turns.Never, taps, out _), how);
                }
                Assert.That(told, Is.InRange(fair[d].Item1, fair[d].Item2), how);
                Assert.GreaterOrEqual(always, told, how);
                Assert.LessOrEqual(always, told + 0.25f, how + "being told is nearly as good as knowing");
                Assert.Greater(least, fair[d].Item3, how);
            }
        }

        [Test]
        public void TheFireBreathes_AndTheStickCanAlwaysMakeUpForIt()
        {
            foreach (Difficulty difficulty in Difficulties)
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
            Run(game, 0.3f, Held);
            float angle = game.Angle;
            Run(game, 0.15f, Held);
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
                clumsyOnEasy: 0.85f, fair: new[] { (0.95f, 1f), (0.85f, 1f), (0.60f, 0.90f), (0.20f, 0.60f) }, goodOnHardest: 0.85f);
        }

        [Test]
        public void EverythingItSays_IsInTheFont_AndFitsItsLine()
        {
            MiniGameOdds.Fit(25, ToastText.HoldTheButton, ToastText.HoldTheKey, ToastText.Nearer, ToastText.Back, ToastText.JustRight, ToastText.Finished, ToastText.PullOut, ToastText.Burns,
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
