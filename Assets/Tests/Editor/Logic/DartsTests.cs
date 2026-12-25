using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The darts: what each ring is worth, a hand that is steady for a while and no longer, whose turn it is, and games
    /// played to their end by simulated hands: anybody has a chance on Easy, and nobody wins the hardest asleep.
    /// </summary>
    [TestFixture]
    public class DartsTests
    {
        private const float Frame = 1f / 60f;

        private static DartsGame Begun(Difficulty difficulty, int seed)
        {
            var game = new DartsGame();
            game.Begin(difficulty, seed);
            return game;
        }

        // Up to the player's own next dart
        private static void ToAim(DartsGame game)
        {
            for (int i = 0; i < 60 * 60 && !game.Aiming && !game.Over; i++) game.Step(Frame, default);
            Assert.IsTrue(game.Aiming);
        }

        private static void Hold(DartsGame game, float seconds)
        {
            var held = new MiniGameInput { Button = true };
            for (float t = 0f; t < seconds; t += Frame) game.Step(Frame, held);
        }

        #region The board

        [Test]
        public void NearerTheMiddle_IsNeverWorse()
        {
            int before = int.MaxValue;
            for (float away = 0f; away < 0.4f; away += 0.0005f)
            {
                int score = DartsBoard.Score(away * 0.6f, -away * 0.8f);
                Assert.LessOrEqual(score, before);
                before = score;
            }
            Assert.AreEqual(0, before);
            Assert.AreEqual(DartsBoard.Bullseye, DartsBoard.Score(0f, 0f));
            Assert.Less(DartsBoard.ReachOf(DartsBoard.Rings - 1), DartsBoard.Radius);
            for (int i = 0; i < DartsBoard.Rings; i++)
            {
                Assert.AreEqual(DartsBoard.PointsOf(i), DartsBoard.Score(DartsBoard.ReachOf(i) - 1e-4f, 0f));
                Assert.Less(DartsBoard.Score(DartsBoard.ReachOf(i) + 1e-4f, 0f), DartsBoard.PointsOf(i));
            }
        }

        #endregion

        #region The hand

        [Test]
        public void HoldingSteadiesTheHand_ForAWhile()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                DartsLevel level = DartsLevel.For(difficulty);
                Assert.AreEqual(1f, DartsHand.Shake(level, 0f));
                Assert.AreEqual(level.Steady, DartsHand.Shake(level, DartsHand.SettleSeconds), 1e-4f);
                Assert.AreEqual(level.Steady, DartsHand.Shake(level, DartsHand.SettleSeconds + level.SteadyFor), 1e-4f);
                Assert.Greater(DartsHand.Shake(level, 9f), 1f, "no arm stays up for ever");
                Assert.Greater(level.Steady, 0.2f, "steady, but alive");
                float before = 1f;
                for (float t = 0f; t < 6f; t += 0.01f)
                {
                    float now = DartsHand.Shake(level, t);
                    Assert.Less(Math.Abs(now - before), 0.05f, "never a jerk");
                    before = now;
                }
            }
        }

        [Test]
        public void ADart_CanAlwaysBeLeantToTheMiddle()
        {
            // Every one comes up off the middle, and nowhere out of reach of an unhurried lean
            var random = new ArtRandom(7);
            for (int i = 0; i < 200; i++)
            {
                var hand = new DartsHand();
                hand.Take(ref random);
                float away = MathF.Sqrt(hand.LeanX * hand.LeanX + hand.LeanY * hand.LeanY);
                Assert.That(away, Is.InRange(DartsHand.StartNear - 1e-4f, DartsHand.StartFar + 1e-4f));
                for (int k = 0; k < 60; k++) hand.Step(Frame, -hand.LeanX * 40f, -hand.LeanY * 40f, 0f, 0f);
                Assert.Less(MathF.Abs(hand.LeanX) + MathF.Abs(hand.LeanY), 0.02f);
                for (int k = 0; k < 600; k++) hand.Step(Frame, 1f, -1f, 0f, 0f);
                Assert.LessOrEqual(hand.LeanX, DartsHand.LeanMost);
                Assert.GreaterOrEqual(hand.LeanY, -DartsHand.LeanMost);
            }
        }

        [Test]
        public void ADrag_MovesTheDartAsFarAsTheFinger()
        {
            DartsGame game = Begun(Difficulty.Normal, 11), still = Begun(Difficulty.Normal, 11);
            ToAim(game);
            ToAim(still);
            game.Stage(false, out _, out _, out float degrees);
            game.Step(Frame, new MiniGameInput { DragX = 0.1f });
            still.Step(Frame, default);
            float seen = 2f * DartsBoard.FaceZ * MathF.Tan(degrees * 0.5f * MathF.PI / 180f) * 0.1f;
            Assert.AreEqual(seen, game.AimX - still.AimX, seen * 0.15f);
            Assert.AreEqual(still.AimY, game.AimY, 1e-4f);
        }

        #endregion

        #region A game

        [Test]
        public void TheRegularThrowsFirst_ThreeEach_ThreeTimes()
        {
            DartsGame game = Begun(Difficulty.Normal, 3);
            Assert.IsFalse(game.MyTurn, "so that the player knows what to beat");
            int his = 0, mine = 0, turns = 1;
            bool turn = game.MyTurn;
            bool held = false;
            for (int i = 0; i < 60 * 300 && !game.Over; i++)
            {
                held = game.Aiming && game.Held < 0.6f;
                game.Step(Frame, new MiniGameInput { Button = held });
                if ((game.TakeNews() & MiniGameNews.Throw) != 0)
                {
                    if (game.MyTurn) mine++;
                    else his++;
                }
                if (game.MyTurn == turn) continue;
                turn = game.MyTurn;
                turns++;
            }
            Assert.IsTrue(game.Over);
            Assert.AreEqual(9, his);
            Assert.AreEqual(9, mine);
            Assert.AreEqual(6, turns);
            MiniGameResult result = game.Result;
            Assert.AreEqual(MiniGameKind.Darts, result.Kind);
            Assert.AreEqual(result.Score > result.Against ? MiniGameOutcome.Won : result.Score == result.Against ? MiniGameOutcome.Even : MiniGameOutcome.Lost, result.Outcome);
        }

        [Test]
        public void ADartGoesExactlyWhereItPointed()
        {
            DartsGame game = Begun(Difficulty.Hard, 5);
            ToAim(game);
            Hold(game, 0.6f);
            game.Step(Frame, default);
            Assert.AreEqual(DartsPhase.Flight, game.Phase);
            DartsHit hit = game.Hit(0);
            Assert.AreEqual(game.AimX, hit.X);
            Assert.AreEqual(game.AimY, hit.Y);
            Assert.AreEqual(DartsBoard.Score(hit.X, hit.Y), hit.Score);
            for (int i = 0; i < 40; i++) game.Step(Frame, default);
            Assert.AreEqual(hit.Score, game.Result.Score);
        }

        [Test]
        public void ATap_ThrowsNothing_AndSaysWhy()
        {
            DartsGame game = Begun(Difficulty.Normal, 5);
            ToAim(game);
            game.TakeNews();
            Hold(game, 0.05f);
            game.Step(Frame, default);
            Assert.AreEqual(DartsPhase.Aim, game.Phase);
            Assert.AreEqual(0, game.Thrown);
            Assert.AreNotEqual(MiniGameNews.None, game.TakeNews() & MiniGameNews.TooShort);
            var view = new MiniGameView();
            game.Tell(ref view);
            Assert.AreEqual(DartsText.HoldLonger, view.Headline);
        }

        [Test]
        public void AButtonHeldThroughTheRegularsTurn_HurriesHim_AndThrowsNoDart()
        {
            var held = new MiniGameInput { Button = true };
            DartsGame hurried = Begun(Difficulty.Normal, 5), waited = Begun(Difficulty.Normal, 5);
            float fast = 0f, slow = 0f;
            hurried.Step(Frame, default);
            waited.Step(Frame, default);
            for (; !hurried.Aiming; fast += Frame) hurried.Step(Frame, held);
            for (; !waited.Aiming; slow += Frame) waited.Step(Frame, default);
            Assert.Less(fast, slow * 0.55f);

            for (int i = 0; i < 90; i++) hurried.Step(Frame, held);
            Assert.AreEqual(0f, hurried.Held, "not before it has been let go");
            hurried.Step(Frame, default);
            Assert.IsTrue(hurried.Aiming);
            Assert.AreEqual(0, hurried.Thrown);
        }

        [Test]
        public void Dropped_NothingIsThrown_AndTheButtonStartsAfresh()
        {
            DartsGame game = Begun(Difficulty.Normal, 5);
            ToAim(game);
            Hold(game, 0.6f);
            game.Drop();
            game.Step(Frame, default);
            Assert.IsTrue(game.Aiming);
            Assert.AreEqual(0, game.Thrown);
            Assert.AreEqual(0f, game.Held);
        }

        [Test]
        public void TheSameSeed_IsTheSameGame()
        {
            foreach (int seed in new[] { 1, -44, int.MinValue, int.MaxValue })
            {
                MiniGameResult a = Played(Difficulty.Normal, seed, Fair, Frame), b = Played(Difficulty.Normal, seed, Fair, Frame);
                Assert.AreEqual(a.Score, b.Score);
                Assert.AreEqual(a.Against, b.Against);
            }
        }

        [Test]
        public void TheRegularsDarts_FallTheSameAtAnyFrameRate()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                DartsGame a = Begun(Difficulty.Normal, seed), b = Begun(Difficulty.Normal, seed);
                for (float t = 0f; t < 20f && !a.MyTurn; t += 1f / 144f) a.Step(1f / 144f, default);
                for (float t = 0f; t < 20f && !b.MyTurn; t += 0.1f) b.Step(0.1f, default);
                Assert.AreEqual(a.Result.Against, b.Result.Against);
                Assert.Greater(a.Result.Against, -1);
            }
        }

        [Test]
        public void TheBar_IsGreenExactlyWhileTheHandIsSteady()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                DartsGame game = Begun(difficulty, 9);
                ToAim(game);
                var held = new MiniGameInput { Button = true };
                int steady = 0;
                for (int i = 0; i < 200; i++)
                {
                    game.Step(Frame, held);
                    var view = new MiniGameView();
                    game.Tell(ref view);
                    Assert.IsTrue(view.HasBar);
                    Assert.That(view.Bar, Is.InRange(0f, 1f));
                    Assert.Less(view.GreenFrom, view.GreenTo);
                    Assert.LessOrEqual(view.GreenTo, 1f);
                    if (MathF.Abs(view.Bar - view.GreenFrom) < 0.002f || MathF.Abs(view.Bar - view.GreenTo) < 0.002f) continue;
                    Assert.AreEqual(game.IsSteady, view.Bar > view.GreenFrom && view.Bar < view.GreenTo, $"{difficulty}, held {game.Held}");
                    if (game.IsSteady) steady++;
                }
                Assert.Greater(steady, 40, "long enough to see and let go");
            }
        }

        #endregion

        #region How hard it is

        // Somebody at the button: how late they see where it points, how well they judge the middle, how long they hold
        private struct Player
        {
            public float Late, Pull, Off, Hold, HoldVaries, Content, Patience;
        }

        private static readonly Player Clumsy = new Player { Late = 0.35f, Pull = 9f, Off = 0.095f, Hold = 0.7f, HoldVaries = 0.55f, Content = 0.09f, Patience = 1.6f };
        private static readonly Player Fair = new Player { Late = 0.25f, Pull = 10f, Off = 0.05f, Hold = 0.7f, HoldVaries = 0.25f, Content = 0.05f, Patience = 2.4f };
        private static readonly Player Good = new Player { Late = 0.18f, Pull = 14f, Off = 0.022f, Hold = 0.6f, HoldVaries = 0.1f, Content = 0.026f, Patience = 3f };

        private static float _seconds;

        private static MiniGameResult Played(Difficulty difficulty, int seed, in Player who, float frame)
        {
            DartsGame game = Begun(difficulty, seed);
            var random = new ArtRandom(seed ^ 0x5A5A);
            for (int i = 0; i < 3; i++) random.Next();
            var seen = new Queue<(float X, float Y)>();
            int dart = -1;
            float offX = 0f, offY = 0f, want = 0f, held = 0f, looking = 0f;
            bool button = false;
            _seconds = 0f;
            for (; !game.Over && _seconds < 400f; _seconds += frame)
            {
                var input = new MiniGameInput();
                if (game.Aiming)
                {
                    if (dart != game.Round * 10 + game.Thrown)
                    {
                        dart = game.Round * 10 + game.Thrown;
                        seen.Clear();
                        button = false;
                        held = looking = 0f;
                        offX = (random.Next() * 2f - 1f) * who.Off;
                        offY = (random.Next() * 2f - 1f) * who.Off;
                    }
                    looking += frame;
                    seen.Enqueue((game.AimX, game.AimY));
                    while (seen.Count > (int)(who.Late / frame) + 1) seen.Dequeue();
                    float x = seen.Peek().X - offX, y = seen.Peek().Y - offY, off = MathF.Sqrt(x * x + y * y);
                    if (off > 0.008f)
                    {
                        float pull = Math.Min(1f, off * who.Pull) / off;
                        input.X = -x * pull;
                        input.Y = -y * pull;
                    }
                    if (!button && looking > 0.4f && (off < who.Content * 1.6f || looking > who.Patience))
                    {
                        button = true;
                        held = 0f;
                        want = who.Hold + who.HoldVaries * (random.Next() * 2f - 1f);
                    }
                    if (button)
                    {
                        held += frame;
                        if (held > want && (off < who.Content || held > want + 0.9f)) button = false;
                    }
                    input.Button = button;
                }
                game.Step(frame, input);
            }
            Assert.IsTrue(game.Over);
            return game.Result;
        }

        private static float WinShare(Difficulty difficulty, in Player who)
        {
            const int games = 150;
            int won = 0;
            for (int i = 0; i < games; i++) won += Played(difficulty, i * 31 + 5, who, Frame).Outcome == MiniGameOutcome.Won ? 1 : 0;
            return won / (float)games;
        }

        [Test]
        public void AnybodyWinsOnEasy_AndItGetsHarderFromThere()
        {
            Player clumsy = Clumsy, fair = Fair, good = Good;
            Assert.Greater(WinShare(Difficulty.Easy, clumsy), 0.6f, "a child's chance is a good one");
            Assert.That(WinShare(Difficulty.Normal, clumsy), Is.InRange(0.02f, 0.4f));
            Assert.That(WinShare(Difficulty.Normal, fair), Is.InRange(0.5f, 0.8f), "a game that can be lost");
            Assert.That(WinShare(Difficulty.Hard, fair), Is.InRange(0.2f, 0.5f));

            Difficulty last = Difficulties.Order[Difficulties.Order.Length - 1];
            Assert.That(WinShare(last, fair), Is.InRange(0.02f, 0.3f));
            Assert.Greater(WinShare(last, good), 0.5f, "nobody is unbeatable");

            foreach (Player who in new[] { clumsy, fair })
            {
                float before = 2f;
                foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, last })
                {
                    float now = WinShare(difficulty, who);
                    Assert.LessOrEqual(now, before + 0.02f, difficulty.ToString());
                    before = now;
                }
            }
        }

        [Test]
        public void ASteadyHand_StillHasToPickItsMoment_ButOnEasy()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                DartsLevel level = DartsLevel.For(difficulty);
                float wanders = level.Wander * level.Steady, bullseye = DartsBoard.ReachOf(0);
                if (difficulty == Difficulty.Easy) Assert.Less(wanders, bullseye);
                else Assert.Greater(wanders, 1.4f * bullseye, difficulty + ": holding on the middle alone is no fifty");
            }
        }

        [Test]
        public void AGame_IsOverInAMinuteOrSo()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                Played(Difficulty.Normal, seed, Clumsy, Frame);
                Assert.That(_seconds, Is.InRange(25f, 90f));
            }
        }

        #endregion

        #region The regular and the darts, as they are drawn

        [Test]
        public void TheRegular_StandsAtTheLineToThrow_AndOutOfTheWayAfter()
        {
            DartsGame game = Begun(Difficulty.Normal, 21);
            var regular = new DartsRegular();
            regular.Reset();
            var pose = new DartsPose();
            float x = regular.X, z = regular.Z;
            for (int i = 0; i < 60 * 200 && !game.Over; i++)
            {
                game.Step(Frame, new MiniGameInput { Button = game.Aiming && game.Held < 0.6f });
                regular.Step(game, Frame);
                pose.Solve(regular.Stance, regular.Time);
                Assert.Less(MathF.Abs(regular.X - x) + MathF.Abs(regular.Z - z), 0.25f, "walks, and never jumps");
                x = regular.X;
                z = regular.Z;
                if (!game.MyTurn && game.Phase == DartsPhase.Aim)
                {
                    Assert.AreEqual(DartsRegular.LineX, x, 0.2f);
                    Assert.AreEqual(DartsRegular.LineZ, z, 0.2f);
                }
                if (game.Aiming) Assert.Greater(x, 0.45f, "never between the player and the board");
            }
        }

        [Test]
        public void ADart_FliesFromTheHandToWhereItSticks()
        {
            DartsGame game = Begun(Difficulty.Normal, 21);
            ToAim(game);
            Hold(game, 0.6f);
            game.Step(1e-4f, default);
            Assert.AreEqual(DartsPhase.Flight, game.Phase);
            float z = -9f;
            Vec3 point = Vec3.Zero;
            while (game.Phase == DartsPhase.Flight)
            {
                DartsLook.Flying(game, out point, out Vec3 along);
                Assert.Greater(point.Z, z);
                Assert.Greater(along.Z, 0.7f, "point first");
                z = point.Z;
                game.Step(0.01f, default);
            }
            DartsLook.Stuck(game.Hit(0), 0f, out Vec3 stuck, out _);
            Vec3 left = stuck - point;
            Assert.Less(left.Length, 0.25f);
            Assert.AreEqual(DartsBoard.FaceZ, stuck.Z, 0.05f);
        }

        #endregion

        [Test]
        public void EverythingItSays_IsInTheFont()
        {
            var said = new HashSet<string>
            {
                DartsText.Regular, DartsText.RegularsTurn, DartsText.YourTurn, DartsText.Lean, DartsText.HoldLonger, DartsText.Steady,
                DartsText.LetGoNow, DartsText.Tired, DartsText.Hold, DartsText.LetGo, DartsText.HoldToHurry
            };
            for (int i = 0; i <= DartsBoard.Rings; i++) said.Add(DartsText.Points(i < DartsBoard.Rings ? DartsBoard.PointsOf(i) : 0));
            for (int i = 0; i <= 150; i += 5)
            {
                said.Add(DartsText.Total(true, i));
                said.Add(DartsText.Total(false, i));
                said.Add(DartsText.Need(i - 20, 3));
            }
            foreach (string line in said)
            {
                foreach (char c in line) Assert.IsTrue(c >= ' ' && c <= '~', line);
                Assert.LessOrEqual(line.Length, 26, line);
            }
        }
    }
}
