using System;
using NUnit.Framework;
using Shredsquatch.Lake.Curling;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// One game against the Keeper of the ice (CurlingGame): the turns, the one button that is held and let go, the pointing,
    /// leaving and looking away, the count back, and how often players of different hands win on each difficulty.
    /// </summary>
    [TestFixture]
    public class CurlingGameTests
    {
        private const float Dt = 1f / 60f;

        private static CurlingGame At(CurlingPhase phase, CurlingLevel level = null, int seed = 3)
        {
            var game = new CurlingGame();
            game.Begin(level ?? CurlingLevel.Normal, seed);
            if (phase == CurlingPhase.Card) return game;
            game.Play();
            if (phase == CurlingPhase.Weight || phase == CurlingPhase.Slide)
            {
                Until(game, CurlingPhase.Aim);
                game.Advance(Dt, 0f, false);
                game.Advance(Dt, 0f, true);
                Assert.AreEqual(CurlingPhase.Weight, game.Phase);
                if (phase == CurlingPhase.Slide) Throw(game, CurlingBar.Middle);
                return game;
            }
            Until(game, phase);
            return game;
        }

        private static void Until(CurlingGame game, CurlingPhase phase)
        {
            for (int i = 0; i < 60 * 60 && game.Phase != phase; i++) game.Advance(Dt, 0f, false);
            Assert.AreEqual(phase, game.Phase);
        }

        // Hold until the bar is there, and let go
        private static void Throw(CurlingGame game, float bar)
        {
            for (int i = 0; i < 600 && game.Bar < bar; i++) game.Advance(Dt, 0f, true);
            game.Advance(Dt, 0f, false);
            Assert.AreEqual(CurlingPhase.Slide, game.Phase);
        }

        [TestCase(false, "TOO FAR. LET GO SOONER!")]
        [TestCase(true, "TOO FAR. SWEEP LESS!")]
        public void AStoneOutOfTheBack_IsPutDownToTheThrow_OrToTheSweeping(bool swept, string says)
        {
            CurlingGame game = At(CurlingPhase.Weight);
            Throw(game, swept ? CurlingBar.For(CurlingSim.SpeedFor(CurlingRink.OutZ - CurlingRink.ReleaseZ)) - 0.04f : 0.98f);
            Assert.AreEqual(swept, game.ThrowStopsAt <= CurlingRink.OutZ);
            game.Advance(Dt, 0f, false); // the button comes up before it can be held to sweep
            for (int i = 0; i < 60 * 60 && game.Phase == CurlingPhase.Slide; i++) game.Advance(Dt, 0f, swept);
            Assert.AreEqual(CurlingPhase.Settle, game.Phase);
            Assert.AreEqual(says, CurlingText.Verdict(game));
        }

        // ---- The turns -------------------------------------------------------------------------

        [Test]
        public void AGame_IsSixStones_TheKeepersFirst_ThePlayersLast()
        {
            var game = At(CurlingPhase.Card);
            Assert.AreEqual((3, 3), (game.PlayerLeft, game.KeeperLeft));
            game.Play();
            var turns = "";
            CurlingNews all = CurlingNews.None;
            float seconds = 0f;
            for (int i = 0; i < 60 * 300 && game.Phase != CurlingPhase.Result; i++)
            {
                bool hold = game.Phase == CurlingPhase.Aim && game.InPhase > 0.2f || game.Phase == CurlingPhase.Weight && game.Bar < CurlingBar.Middle;
                CurlingPhase was = game.Phase;
                if (was == CurlingPhase.Aim) Assert.AreEqual(game.Sim.Thrown / 2 + 1, game.PlayerStone);
                game.Advance(Dt, 0f, hold);
                seconds += Dt;
                all |= game.TakeNews();
                if (game.Phase == CurlingPhase.KeeperSlide && was != game.Phase)
                {
                    turns += "K";
                    Assert.AreEqual(CurlingSide.Keeper, game.Turn);
                }
                if (game.Phase == CurlingPhase.Slide && was != game.Phase)
                {
                    turns += "P";
                    Assert.AreEqual(CurlingSide.Player, game.Turn);
                    Assert.AreEqual(game.Sim.Thrown / 2, game.PlayerStone);
                }
            }

            Assert.AreEqual("KPKPKP", turns);
            Assert.AreEqual(CurlingPhase.Result, game.Phase);
            Assert.IsTrue(game.PlayedOut);
            Assert.AreEqual((0, 0), (game.PlayerLeft, game.KeeperLeft));
            Assert.That(seconds, Is.InRange(30f, 90f), "about a minute");
            foreach (CurlingNews news in new[] { CurlingNews.KeeperThrew, CurlingNews.PlayerThrew, CurlingNews.PlayerTurn, CurlingNews.Finished })
            {
                Assert.AreNotEqual(CurlingNews.None, all & news, news.ToString());
            }

            // It waits at the score for as long as the player likes, then counts back
            for (int i = 0; i < 600; i++) game.Advance(Dt, 0f, true);
            Assert.AreEqual(CurlingPhase.Result, game.Phase);
            Assert.AreEqual(CurlingNews.None, game.TakeNews(), "finished once");
            game.Leave();
            Assert.AreEqual(CurlingPhase.Countdown, game.Phase);
        }

        [Test]
        public void TheFrameRate_DoesNotChangeTheKeepersGame()
        {
            var ends = new (float X, float Z)[3];
            float[] rates = { 30f, 60f, 144f };
            for (int r = 0; r < rates.Length; r++)
            {
                var game = At(CurlingPhase.Card);
                game.Play();
                for (int i = 0; i < 60 * 144 && game.Phase != CurlingPhase.Aim; i++) game.Advance(1f / rates[r], 0f, false);
                ends[r] = (game.Sim.Stones[0].X, game.Sim.Stones[0].Z);
            }
            Assert.AreEqual(ends[0].X, ends[1].X, 1e-3f);
            Assert.AreEqual(ends[1].Z, ends[2].Z, 1e-3f);
        }

        // ---- The button ------------------------------------------------------------------------

        [Test]
        public void ATap_ThrowsNothing_AndSaysSo()
        {
            var game = At(CurlingPhase.Weight);
            game.TakeNews();
            game.Advance(Dt, 0f, true);
            game.Advance(Dt, 0f, false);
            Assert.AreEqual(CurlingPhase.Aim, game.Phase);
            Assert.AreEqual(CurlingNews.TooShort, game.TakeNews());
            Assert.AreEqual(1, game.Sim.Thrown);
        }

        [Test]
        public void AButtonHeldSinceBefore_StartsNothing()
        {
            // SPACE that pressed PLAY, or swept the Keeper's stone home, must not pick up the player's stone
            var game = At(CurlingPhase.Card);
            game.Play();
            for (int i = 0; i < 60 * 40 && game.Phase != CurlingPhase.Aim; i++) game.Advance(Dt, 0f, true);
            for (int i = 0; i < 60; i++) game.Advance(Dt, 0f, true);
            Assert.AreEqual(CurlingPhase.Aim, game.Phase);
            game.Advance(Dt, 0f, false);
            game.Advance(Dt, 0f, true);
            Assert.AreEqual(CurlingPhase.Weight, game.Phase);
        }

        [Test]
        public void HoldingOn_Sweeps_OnlyAfterANewPress()
        {
            var game = At(CurlingPhase.Slide);
            game.Advance(Dt, 0f, false);
            Assert.IsFalse(game.Sweeping);
            game.Advance(Dt, 0f, true);
            Assert.IsTrue(game.Sweeping);
            game.Advance(Dt, 0f, false);
            Assert.IsFalse(game.Sweeping);
        }

        [Test]
        public void HoldingWhileTheKeepersStoneSlides_HurriesIt_AndEndsTheSame()
        {
            CurlingGame patient = At(CurlingPhase.KeeperSlide), hurried = At(CurlingPhase.KeeperSlide);
            int slow = 0, fast = 0;
            for (; patient.Phase == CurlingPhase.KeeperSlide; slow++) patient.Advance(Dt, 0f, false);
            hurried.Advance(Dt, 0f, false);
            for (; hurried.Phase == CurlingPhase.KeeperSlide; fast++) hurried.Advance(Dt, 0f, true);
            Assert.Less(fast, slow / 2);
            Assert.AreEqual(patient.LastStone.Z, hurried.LastStone.Z, 1e-3f);
        }

        // ---- Pointing --------------------------------------------------------------------------

        [Test]
        public void Pointing_GoesToTheSideHeld_SlowlyAtFirst_AndStopsAtItsLimit()
        {
            var game = At(CurlingPhase.Aim);
            float from = game.Aim;
            game.Advance(Dt, 1f, false);
            float touch = game.Aim - from;
            Assert.Greater(touch, 0f);
            for (int i = 0; i < 60; i++) game.Advance(Dt, 1f, false);
            float before = game.Aim;
            game.Advance(Dt, 1f, false);
            if (game.Aim < CurlingGame.MaxAim) Assert.Greater(game.Aim - before, touch * 2f);
            for (int i = 0; i < 300; i++) game.Advance(Dt, 1f, false);
            Assert.AreEqual(CurlingGame.MaxAim, game.Aim, 1e-6f);
            game.PointBy(-10f);
            Assert.AreEqual(-CurlingGame.MaxAim, game.Aim, 1e-6f);
        }

        [Test]
        public void ChangingTheCurl_StillPointsAtTheSamePlace()
        {
            var game = At(CurlingPhase.Aim, CurlingLevel.Easy);
            Assert.IsTrue(game.TryMark(out float x, out float z));
            Assert.Less(MathF.Abs(x) + MathF.Abs(z - CurlingRink.TeeZ), 0.4f, "on Easy a new stone points at the middle");
            game.SwapCurl();
            Assert.AreEqual(-1, game.Curl);
            Assert.IsTrue(game.TryMark(out float other, out _));
            Assert.AreEqual(x, other, 0.25f);

            // Not once it is on its way
            Throw(Held(game), CurlingBar.Middle);
            game.SwapCurl();
            Assert.AreEqual(-1, game.Curl);
        }

        private static CurlingGame Held(CurlingGame game)
        {
            game.Advance(Dt, 0f, false);
            game.Advance(Dt, 0f, true);
            return game;
        }

        [Test]
        public void OneButtonAlone_InTheGreen_ScoresOnEasy()
        {
            int good = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var game = At(CurlingPhase.Slide, CurlingLevel.Easy, seed);
                Until(game, CurlingPhase.Settle);
                if (CurlingScore.Counts(game.LastStone, out _)) good++;
            }
            Assert.GreaterOrEqual(good, 17, "of 20 thrown without pointing at all");
        }

        [Test]
        public void TheMark_IsKeptFromTheHardLevel()
        {
            Assert.IsFalse(At(CurlingPhase.Aim, CurlingLevel.Hard).TryMark(out _, out _));
            Assert.IsTrue(At(CurlingPhase.Slide).TryMark(out _, out _));
            Assert.IsFalse(At(CurlingPhase.KeeperSlide).TryMark(out _, out _));
        }

        [Test]
        public void TheCoach_CallsForSweepingOnlyWhereItHelps()
        {
            var game = At(CurlingPhase.Weight);
            Throw(game, CurlingBar.GreenFrom - 0.1f);
            Assert.AreEqual(CurlingCoach.Sweep, game.Coach);
            game = At(CurlingPhase.Weight);
            Throw(game, CurlingBar.Middle);
            Assert.AreEqual(CurlingCoach.LetItSlide, game.Coach);
            game = At(CurlingPhase.Weight);
            Throw(game, 0.9f);
            Assert.AreEqual(CurlingCoach.TooFast, game.Coach);
            Assert.AreEqual(CurlingCoach.None, At(CurlingPhase.Aim).Coach);
        }

        // ---- Leaving, and looking away ---------------------------------------------------------

        [Test]
        public void Leaving_IsAtOnceFromTheCardAndTheScore_AndAskedInTheMiddle()
        {
            var game = At(CurlingPhase.Card);
            game.Leave();
            Assert.AreEqual(CurlingPhase.Countdown, game.Phase);

            foreach (CurlingPhase phase in new[] { CurlingPhase.KeeperReady, CurlingPhase.KeeperSlide, CurlingPhase.Aim, CurlingPhase.Weight, CurlingPhase.Slide, CurlingPhase.Settle })
            {
                game = At(phase);
                game.Leave();
                Assert.IsTrue(game.Asking, phase.ToString());
                CurlingPhase was = game.Phase;
                for (int i = 0; i < 300; i++) game.Advance(Dt, 1f, true);
                Assert.AreEqual(was, game.Phase, "everything waits for the answer");
                game.Answer(false);
                Assert.IsFalse(game.Asking);
                Assert.AreEqual(was, game.Phase);
                game.Leave();
                game.Leave();
                Assert.IsFalse(game.Asking, "the leave key twice takes it back");
                game.Leave();
                game.Answer(true);
                Assert.AreEqual(CurlingPhase.Countdown, game.Phase, phase.ToString());
                Assert.IsFalse(game.PlayedOut, "and pays nothing");
            }
        }

        [Test]
        public void LookingAway_DropsAHeldBar_AndThrowsNothing()
        {
            var game = At(CurlingPhase.Weight);
            for (int i = 0; i < 40; i++) game.Advance(Dt, 0f, true);
            game.Wait(true);
            for (int i = 0; i < 300; i++) game.Advance(Dt, 0f, false);
            Assert.AreEqual(1, game.Sim.Thrown);
            game.Wait(false);
            Assert.AreEqual(CurlingPhase.Aim, game.Phase);
            game.Advance(Dt, 0f, true);
            Assert.AreEqual(CurlingPhase.Aim, game.Phase, "the tap that went on is not a press");

            game = At(CurlingPhase.Slide);
            float z = game.LastStone.Z;
            game.Wait(true);
            game.Advance(1f, 0f, false);
            Assert.AreEqual(z, game.LastStone.Z, "a stone on its way waits too");
        }

        [Test]
        public void TheCount_Is321_AndThenItIsDone()
        {
            var game = At(CurlingPhase.Card);
            game.Leave();
            int beeps = 0;
            var shown = "";
            float seconds = 0f;
            for (int i = 0; i < 600 && game.Phase == CurlingPhase.Countdown; i++)
            {
                if (!shown.EndsWith(game.CountShown.ToString())) shown += game.CountShown;
                game.Advance(Dt, 0f, false);
                seconds += Dt;
                if ((game.TakeNews() & CurlingNews.Count) != 0) beeps++;
            }
            Assert.AreEqual("321", shown);
            Assert.AreEqual(3, beeps);
            Assert.AreEqual(CurlingPhase.Done, game.Phase);
            Assert.AreEqual(2.1f, seconds, 0.05f);
            game.Advance(1f, 1f, true);
            Assert.AreEqual(CurlingPhase.Done, game.Phase);
        }

        [Test]
        public void TheAchievement_IsForAWinOnly()
        {
            var keeper = new Keeper();
            Assert.IsFalse(CurlingAchievements.OnFinished(CurlingResult.Lost, keeper));
            Assert.IsFalse(CurlingAchievements.OnFinished(CurlingResult.Even, keeper));
            Assert.IsFalse(CurlingAchievements.OnFinished(CurlingResult.Won, null));
            Assert.IsTrue(CurlingAchievements.OnFinished(CurlingResult.Won, keeper));
            Assert.AreEqual(AchievementId.CurlingWin, keeper.Last);
        }

        // ---- Who wins --------------------------------------------------------------------------

        // A player with a hand as unsteady as told: seconds off on the bar, radians off on the aim, sweeping when told to or not
        private static CurlingResult PlayedBy(CurlingLevel level, int seed, float aimOff, float secondsOff, bool sweeps)
        {
            var random = new Random(seed * 31 + 7);
            double Normal() => Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
            var game = At(CurlingPhase.Card, level, seed);
            game.Play();
            float target = 0f, hold = 0f;
            CurlingPhase last = CurlingPhase.Card;
            for (int i = 0; i < 60 * 300 && game.Phase != CurlingPhase.Result; i++)
            {
                if (game.Phase != last && game.Phase == CurlingPhase.Aim)
                {
                    target = CurlingSim.AimAt(0f, CurlingRink.TeeZ, CurlingSim.SpeedFor(CurlingRink.TeeDistance), game.Curl) + aimOff * (float)Normal();
                    hold = Math.Clamp(CurlingBar.Middle * level.FillSeconds + secondsOff * (float)Normal(), CurlingBar.ShortestPress + 0.02f, 2f * level.FillSeconds);
                }
                last = game.Phase;

                float turn = 0f;
                bool button = false;
                if (game.Phase == CurlingPhase.Aim)
                {
                    if (MathF.Abs(target - game.Aim) > 0.004f && game.InPhase < 6f) turn = MathF.Sign(target - game.Aim);
                    else button = game.InPhase > 0.3f;
                }
                else if (game.Phase == CurlingPhase.Weight)
                {
                    button = game.InPhase < hold;
                }
                else if (game.Phase == CurlingPhase.Slide)
                {
                    button = sweeps && game.InPhase > 0.6f && game.Coach == CurlingCoach.Sweep;
                }
                game.Advance(Dt, turn, button);
            }
            Assert.AreEqual(CurlingPhase.Result, game.Phase);
            return game.Score.Result;
        }

        private static float WinShare(CurlingLevel level, float aimOff, float secondsOff, bool sweeps)
        {
            const int games = 300;
            int won = 0;
            for (int i = 0; i < games; i++) if (PlayedBy(level, i, aimOff, secondsOff, sweeps) == CurlingResult.Won) won++;
            return won / (float)games;
        }

        [Test]
        public void AChildWinsMostGamesOnEasy_AndAnAdultHalfOnHard()
        {
            // A child's hand: a quarter of a second off on the bar, two degrees on the aim
            float child = WinShare(CurlingLevel.Easy, 0.035f, 0.25f, false);
            float coached = WinShare(CurlingLevel.Easy, 0.035f, 0.25f, true);
            Assert.That(child, Is.InRange(0.5f, 0.85f), "a child on Easy");
            Assert.Greater(coached, child, "sweeping when told to helps");

            float childNormal = WinShare(CurlingLevel.Normal, 0.035f, 0.25f, true);
            Assert.That(childNormal, Is.InRange(0.3f, 0.75f), "a child on Normal");

            float adult = WinShare(CurlingLevel.Normal, 0.012f, 0.08f, true), adultHard = WinShare(CurlingLevel.Hard, 0.012f, 0.08f, true);
            Assert.That(adult, Is.InRange(0.6f, 0.97f), "an adult on Normal");
            Assert.That(adultHard, Is.InRange(0.35f, 0.75f), "an adult on Hard");
            Assert.Less(adultHard, adult);

            float adultExtreme = WinShare(CurlingLevel.Extreme, 0.012f, 0.08f, true);
            Assert.That(adultExtreme, Is.InRange(0.15f, 0.6f), "an adult on Extreme: some of them");
            Assert.Less(adultExtreme, adultHard);
        }

        private sealed class Keeper : IAchievementKeeper
        {
            public AchievementId Last;
            public bool TryUnlock(AchievementId id)
            {
                Last = id;
                return true;
            }

            public void UpdateProgress(AchievementId id, float currentValue)
            {
            }
        }
    }
}
