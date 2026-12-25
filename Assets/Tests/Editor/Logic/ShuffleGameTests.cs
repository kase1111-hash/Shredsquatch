using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Table shuffleboard: how a puck slides, knocks and falls, what counts, the turns, Granny at the table, and the odds.</summary>
    [TestFixture]
    public class ShuffleGameTests
    {
        private const float Frame = 1f / 60f;
        private static readonly MiniGameInput Held = new MiniGameInput { Button = true };

        private static void Settle(ShuffleSim sim)
        {
            for (int i = 0; i < 240 * 20 && sim.Moving; i++) sim.Step(1f / 240f);
            Assert.IsFalse(sim.Moving);
        }

        private static ShuffleGame Mine(int seed = 1, Difficulty difficulty = Difficulty.Normal)
        {
            var game = new ShuffleGame();
            game.Begin(difficulty, seed);
            for (int i = 0; i < 60 * 30 && !(game.MyTurn && game.Phase == ShufflePhase.Aim); i++) game.Step(Frame, default);
            Assert.IsTrue(game.MyTurn);
            return game;
        }

        #region The table

        [Test]
        public void APuck_StopsWhereItsSpeedSays()
        {
            var sim = new ShuffleSim();
            foreach (float z in new[] { 5f, 6.5f, 7.9f, 8.8f })
            {
                sim.Clear();
                sim.Push(1, 0.1f, ShuffleSim.SpeedFor(z));
                Settle(sim);
                Assert.AreEqual(z, sim.Pucks[1].Z, 0.03f);
                Assert.AreEqual(PuckState.OnTable, sim.Pucks[1].State);
            }
        }

        [Test]
        public void TooHard_GoesOverTheEdge_AndTooFarAside_IntoTheGutter()
        {
            var sim = new ShuffleSim();
            sim.Push(1, 0f, ShuffleSim.SpeedFor(9.4f));
            Settle(sim);
            Assert.AreEqual(PuckState.Fallen, sim.Pucks[1].State);
            sim.Push(3, 0.6f, ShuffleSim.SpeedFor(8.5f));
            Settle(sim);
            Assert.AreEqual(PuckState.Gutter, sim.Pucks[3].State);
            Assert.AreEqual(0, sim.Score(true));
        }

        [Test]
        public void AKnock_PassesTheSpeedOn_AndPushesTheOtherOff()
        {
            var sim = new ShuffleSim();
            sim.Push(0, 0f, ShuffleSim.SpeedFor(8.6f));
            Settle(sim);
            Assert.AreEqual(3, sim.Score(false));
            sim.Push(1, 0f, ShuffleSim.SpeedFor(8.6f) + 0.5f);
            Settle(sim);
            Assert.AreEqual(PuckState.Fallen, sim.Pucks[0].State);
            Assert.AreEqual(PuckState.OnTable, sim.Pucks[1].State, "it stays about where the other was");
            Assert.AreEqual(3, sim.Score(true));
            Assert.AreEqual(0, sim.Score(false));
        }

        [Test]
        public void TheNearerTheEdge_TheMoreItCounts_AndOverItNothing()
        {
            int last = 0;
            for (float z = 0f; z <= ShuffleTable.Length; z += 0.01f)
            {
                int points = ShuffleTable.PointsAt(z);
                Assert.That(points - last, Is.InRange(0, 1));
                last = points;
            }
            Assert.AreEqual(ShuffleTable.Most, last);
            Assert.AreEqual(0, ShuffleTable.PointsAt(ShuffleTable.Length + 0.01f));
        }

        [Test]
        public void ItIsAsBigAsTheLodgesTable()
        {
            // The solid one in the lodge's plan: 9 x 1 m, 0.9 m high
            Assert.AreEqual(9f, ShuffleTable.Length, 0.01f);
            Assert.AreEqual(1f, 2 * ShuffleTable.Outer, 0.01f);
            Assert.AreEqual(0.9f, ShuffleTable.Height, 0.01f);
        }

        [Test]
        public void TheGreen_StopsAPuckWhereItCountsTwoOrThree()
        {
            for (float bar = ShuffleLevel.GreenFrom + 0.005f; bar < ShuffleLevel.GreenTo - 0.005f; bar += 0.02f)
            {
                var sim = new ShuffleSim();
                sim.Push(1, 0f, ShuffleLevel.Speed(bar));
                Settle(sim);
                Assert.GreaterOrEqual(sim.Score(true), 2, bar.ToString("0.00"));
            }
        }

        #endregion

        #region The turns

        [Test]
        public void FourEach_ByTurns_HersIsTheFirst_AndTheRestCounts()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var game = new ShuffleGame();
                game.Begin(Difficulty.Normal, seed);
                Assert.IsFalse(game.MyTurn);
                var hand = new Hand(Hand.Fair, seed);
                int now = 0;
                for (int i = 0; i < 60 * 200 && !game.Over; i++)
                {
                    game.Step(Frame, hand.Shuffling(game));
                    Assert.That(game.Now - now, Is.InRange(0, 1));
                    now = game.Now;
                }
                Assert.AreEqual(ShuffleSim.All - 1, now);
                foreach (Puck p in game.Sim.Pucks) Assert.AreNotEqual(PuckState.Waiting, p.State);
                MiniGameResult result = game.Result;
                Assert.AreEqual(game.Sim.Score(true), result.Score);
                Assert.AreEqual(game.Sim.Score(false), result.Against);
                Assert.AreEqual(Math.Sign(result.Score - result.Against), result.Outcome == MiniGameOutcome.Won ? 1 : result.Outcome == MiniGameOutcome.Even ? 0 : -1);
            }
        }

        [Test]
        public void ATap_PushesNothing_AndSaysWhy()
        {
            ShuffleGame game = Mine();
            game.Step(Frame, default);
            for (int i = 0; i < 5; i++) game.Step(Frame, Held);
            Assert.AreEqual(ShufflePhase.Hold, game.Phase);
            game.Step(Frame, default);
            Assert.AreEqual(ShufflePhase.Aim, game.Phase);
            Assert.IsTrue((game.TakeNews() & MiniGameNews.TooShort) != 0);
            var view = new MiniGameView();
            game.Tell(ref view);
            Assert.AreEqual(ShuffleText.Longer, view.Headline);
        }

        [Test]
        public void ItGoes_WhereItPointed_AsHardAsTheBarStood()
        {
            ShuffleGame game = Mine();
            for (int i = 0; i < 20; i++) game.Step(Frame, new MiniGameInput { X = 1f });
            float aim = game.Aim;
            Assert.Greater(aim, 0.05f);
            while (game.Bar < 0.5f) game.Step(Frame, Held);
            Assert.AreEqual(aim, game.Aim, 1e-5f, "the hold does not turn it");
            float bar = game.Bar;
            game.Step(Frame, default);
            Assert.AreEqual(ShufflePhase.Slide, game.Phase);
            Puck p = game.Sim.Pucks[game.Now];
            Assert.AreEqual(ShuffleLevel.Speed(bar), MathF.Sqrt(p.SpeedX * p.SpeedX + p.SpeedZ * p.SpeedZ), 0.03f);
            Assert.AreEqual(aim / (ShuffleTable.Length - ShuffleTable.StartZ), p.SpeedX / p.SpeedZ, 1e-3f);
            Assert.IsTrue((game.TakeNews() & MiniGameNews.Slide) != 0);
        }

        [Test]
        public void HeldThroughHerTurn_ItHurriesHer_AndPushesNothing()
        {
            ShuffleGame waited = new ShuffleGame(), hurried = new ShuffleGame();
            waited.Begin(Difficulty.Normal, 6);
            hurried.Begin(Difficulty.Normal, 6);
            float slow = 0f, fast = 0f;
            waited.Step(Frame, default);
            hurried.Step(Frame, default);
            for (; !waited.MyTurn && slow < 60f; slow += Frame) waited.Step(Frame, default);
            for (; !hurried.MyTurn && fast < 60f; fast += Frame) hurried.Step(Frame, Held);
            Assert.Less(fast, slow * 0.5f);
            Assert.AreEqual(waited.Sim.Pucks[0].State, hurried.Sim.Pucks[0].State);
            Assert.AreEqual(waited.Sim.Pucks[0].Z, hurried.Sim.Pucks[0].Z, 0.01f, "the same push");
            for (int i = 0; i < 120; i++) hurried.Step(Frame, Held);
            Assert.AreEqual(ShufflePhase.Aim, hurried.Phase, "still the old press");
        }

        [Test]
        public void Dropped_NothingIsPushed()
        {
            ShuffleGame game = Mine();
            for (int i = 0; i < 40; i++) game.Step(Frame, Held);
            Assert.AreEqual(ShufflePhase.Hold, game.Phase);
            game.Drop();
            Assert.AreEqual(ShufflePhase.Aim, game.Phase);
            for (int i = 0; i < 40; i++) game.Step(Frame, Held);
            Assert.AreEqual(ShufflePhase.Aim, game.Phase);
            game.Step(Frame, default);
            game.Step(Frame, Held);
            Assert.AreEqual(ShufflePhase.Hold, game.Phase);
        }

        [Test]
        public void HerPucks_LieTheSame_AtAnyFrameRate()
        {
            for (int seed = 1; seed <= 8; seed++)
            {
                ShuffleGame a = new ShuffleGame(), b = new ShuffleGame();
                a.Begin(Difficulty.Hard, seed);
                b.Begin(Difficulty.Hard, seed);
                for (float t = 0f; t < 30f && !a.MyTurn; t += 1f / 144f) a.Step(1f / 144f, default);
                for (float t = 0f; t < 30f && !b.MyTurn; t += 0.1f) b.Step(0.1f, default);
                Assert.IsTrue(a.MyTurn && b.MyTurn);
                Assert.AreEqual(a.Sim.Pucks[0].X, b.Sim.Pucks[0].X, 1e-5f, "seed " + seed);
                Assert.AreEqual(a.Sim.Pucks[0].Z, b.Sim.Pucks[0].Z, 1e-5f, "seed " + seed);
            }
        }

        [Test]
        public void AGame_TakesAMinuteOrTwo()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var game = new ShuffleGame();
                game.Begin(Difficulty.Normal, seed);
                var hand = new Hand(Hand.Fair, seed);
                float t = 0f;
                for (; t < 300f && !game.Over; t += Frame) game.Step(Frame, hand.Shuffling(game));
                Assert.That(t, Is.InRange(40f, 115f), "seed " + seed);
            }
        }

        [Test]
        public void EveryDifficulty_IsHarderThanTheLast_AndNoneIsHopeless()
        {
            MiniGameOdds.Holds((difficulty, skill, seed) => Hand.Shuffle(difficulty, skill, seed), 120,
                clumsyOnEasy: 0.45f, fair: new[] { (0.65f, 0.92f), (0.45f, 0.75f), (0.30f, 0.60f), (0.17f, 0.45f) }, goodOnHardest: 0.28f);
        }

        #endregion

        #region What is seen

        [Test]
        public void TheDots_RunAlongTheWay_AsFarAsTheDifficultyShows()
        {
            float last = 99f;
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme })
            {
                ShuffleGame game = Mine(2, difficulty);
                for (int i = 0; i < 25; i++) game.Step(Frame, new MiniGameInput { X = 1f });
                float far = 0f;
                for (int i = 0; i < ShuffleLook.Dots; i++)
                {
                    if (!ShuffleLook.Dot(game, i, out float x, out float z)) continue;
                    Assert.AreEqual(game.Aim * (z - ShuffleTable.StartZ) / (ShuffleTable.Length - ShuffleTable.StartZ), x, 1e-4f);
                    far = Math.Max(far, z);
                }
                Assert.Greater(far, 1.2f);
                Assert.Less(far, last);
                last = far;
            }
        }

        [Test]
        public void Granny_WalksRoundTheTable_NotThroughIt_AndIsThereToPush()
        {
            foreach (int room in new[] { 1, -1 })
            {
                var rival = new ShuffleRival();
                rival.Reset(room);
                var game = new ShuffleGame();
                game.Begin(Difficulty.Normal, 9);
                var hand = new Hand(Hand.Fair, 9);
                for (int i = 0; i < 60 * 200 && !game.Over; i++)
                {
                    ShufflePhase before = game.Phase;
                    game.Step(Frame, hand.Shuffling(game));
                    if (game.Phase == ShufflePhase.Slide && before == ShufflePhase.Aim && !game.MyTurn)
                    {
                        Assert.Greater(rival.Stance.Ready, 0.9f, "her hand is on it when it goes");
                        Assert.AreEqual(0f, rival.X, 0.05f);
                    }
                    if (game.Phase == ShufflePhase.Hold) Assert.AreEqual(room * ShuffleRival.WaitX, rival.X, 0.02f, "out of the player's way");
                    rival.Step(game, Frame);
                    Assert.IsFalse(Math.Abs(rival.X) < ShuffleTable.Outer + 0.18f && rival.Z > -0.22f, $"in the table at ({rival.X:0.00}, {rival.Z:0.00})");
                    Assert.GreaterOrEqual(rival.X * room, -0.05f, "never on the wall's side");
                }
            }
        }

        [Test]
        public void GrannysHand_IsOnThePuck()
        {
            var pose = new ShufflePose();
            float size = Shredsquatch.Npc.PersonLooks.Get(10).Size;
            var puck = new Vec3(0f, ShuffleTable.Height + ShuffleTable.PuckHeight, ShuffleTable.StartZ - ShuffleRival.EndZ) * (1f / size);
            for (float reach = -0.6f; reach <= 0.01f; reach += 0.3f)
            {
                pose.Solve(new ShuffleStance { Ready = 1f, Reach = reach }, puck, 0.4f);
                Assert.Less((pose.Position[(int)Shredsquatch.Npc.NpcBone.PoleR] - puck).Length, 0.10f, "reach " + reach);
            }
            foreach (Vec3 v in pose.Position) Assert.IsTrue(float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z));
        }

        [Test]
        public void EverythingItSays_IsInTheFont_AndFitsItsLine()
        {
            MiniGameOdds.Fit(25, ShuffleText.RivalsTurn, ShuffleText.YourTurn, ShuffleText.Point, ShuffleText.LetGoGreen, ShuffleText.Slides, ShuffleText.Longer,
                ShuffleText.TooShort, ShuffleText.Over, ShuffleText.Gutter, ShuffleText.KnockedOff);
            MiniGameOdds.Fit(17, ShuffleText.Hold, ShuffleText.LetGo, ShuffleText.HoldToHurry);
            MiniGameOdds.Fit(11, ShuffleText.Rival);
            for (int i = 0; i <= ShuffleTable.Most; i++) MiniGameOdds.Fit(25, ShuffleText.Points(i));
            for (int left = 1; left <= 4; left++) for (int ahead = -1; ahead <= 1; ahead++) MiniGameOdds.Fit(30, ShuffleText.Hint(left, ahead));
        }

        [Test]
        public void NothingIsAllocated_InPlay()
        {
            MiniGameOdds.NoGarbage(new ShuffleGame(), new Hand(Hand.Good, 3).Shuffling);
        }

        #endregion
    }
}
