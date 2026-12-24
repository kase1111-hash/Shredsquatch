using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Lake.Curling;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The curling's ice (CurlingSim), its weight bar (CurlingBar) and its score (CurlingScore): the right weight
    /// stops on the middle, a curl to one side mirrors the other, sweeping carries on a few metres, knocks give what
    /// they take, the frame rate changes nothing and every stone comes to rest.
    /// </summary>
    [TestFixture]
    public class CurlingSimTests
    {
        private static readonly float ToTheTee = CurlingSim.SpeedFor(CurlingRink.TeeDistance);

        private static CurlingStone Throw(CurlingThrow how, bool swept = false, float dt = 1f / 60f)
        {
            var sim = new CurlingSim();
            sim.Throw(CurlingSide.Player, how);
            Run(sim, swept, dt);
            return sim.Stones[0];
        }

        private static float Run(CurlingSim sim, bool swept = false, float dt = 1f / 60f)
        {
            float t = 0f;
            for (; sim.Moving && t < 60f; t += dt) sim.Advance(dt, swept);
            Assert.IsFalse(sim.Moving, "a throw ends");
            return t;
        }

        // A stone lying there for others to meet
        private static void Lay(CurlingSim sim, CurlingSide side, float x, float z)
        {
            sim.Throw(side, new CurlingThrow(0f, 4f, 0));
            CurlingStone stone = sim.Stones[sim.Current];
            stone.X = x;
            stone.Z = z;
            stone.VelocityX = stone.VelocityZ = 0f;
            stone.State = CurlingStoneState.Lying;
            sim.Stones[sim.Current] = stone;
        }

        // ---- One stone -------------------------------------------------------------------------

        [Test]
        public void TheRightWeight_StopsOnTheMiddle()
        {
            foreach (int curl in new[] { -1, 1 })
            {
                CurlingStone stone = Throw(new CurlingThrow(CurlingSim.AimAt(0f, CurlingRink.TeeZ, ToTheTee, curl), ToTheTee, curl));
                Assert.AreEqual(CurlingStoneState.Lying, stone.State);
                Assert.Less(stone.FromTee, 0.3f, "curling " + curl);
            }
        }

        [Test]
        public void ACurl_IsDrawnToItsOwnSide_AndMirrors()
        {
            CurlingStone right = Throw(new CurlingThrow(0f, ToTheTee, 1)), left = Throw(new CurlingThrow(0f, ToTheTee, -1));
            Assert.That(right.X, Is.InRange(0.5f, 1.4f), "enough to see, and never off the sheet by itself");
            Assert.AreEqual(-right.X, left.X, 1e-4f);
            Assert.AreEqual(right.Z, left.Z, 1e-4f);
            Assert.AreEqual(right.X, CurlingSim.Drift(ToTheTee, CurlingRink.TeeDistance), 0.05f);
        }

        [Test]
        public void Sweeping_CarriesOnAFewMetres_AndHoldsStraighter()
        {
            var how = new CurlingThrow(0f, CurlingBar.Speed(0.15f), 1);
            CurlingStone alone = Throw(how), swept = Throw(how, true);
            Assert.That(swept.Z - alone.Z, Is.InRange(2.5f, 4.5f));
            Assert.Less(swept.X, alone.X);
            Assert.Greater(alone.Turned, 1f, "a curling stone turns");
        }

        [Test]
        public void TheFrameRate_ChangesNothing()
        {
            var how = new CurlingThrow(-0.03f, 5.2f, 1);
            CurlingStone at60 = Throw(how);
            foreach (float fps in new[] { 20f, 30f, 144f, 240f })
            {
                CurlingStone other = Throw(how, false, 1f / fps);
                Assert.AreEqual(at60.X, other.X, 1e-3f, fps + " fps");
                Assert.AreEqual(at60.Z, other.Z, 1e-3f, fps + " fps");
            }
        }

        [Test]
        public void EveryStone_ComesToRest_AndOneTooLongOrShortOrWide_IsTakenOff()
        {
            for (float bar = 0f; bar <= 1f; bar += 0.1f)
            {
                for (float aim = -CurlingGame.MaxAim; aim <= CurlingGame.MaxAim; aim += CurlingGame.MaxAim / 3f)
                {
                    foreach (bool swept in new[] { false, true })
                    {
                        var sim = new CurlingSim();
                        sim.Throw(CurlingSide.Player, new CurlingThrow(aim, CurlingBar.Speed(bar), 1));
                        Assert.LessOrEqual(Run(sim, swept), 12f, "nobody waits longer than this");
                        Assert.AreNotEqual(CurlingStoneState.Moving, sim.Stones[0].State);
                    }
                }
            }

            Assert.AreEqual(CurlingStoneState.Out, Throw(new CurlingThrow(0f, CurlingBar.Slowest * 0.9f, 1)).State, "short");
            Assert.AreEqual(CurlingStoneState.Out, Throw(new CurlingThrow(0f, CurlingBar.Fastest, 1)).State, "long");
            Assert.AreEqual(CurlingStoneState.Out, Throw(new CurlingThrow(CurlingGame.MaxAim, ToTheTee, 1)).State, "wide");
        }

        [Test]
        public void TheWayDrawnOnTheIce_IsTheWayItGoes()
        {
            var xs = new float[64];
            var zs = new float[64];
            var how = new CurlingThrow(-0.05f, ToTheTee, 1);
            int count = CurlingSim.Path(how, 0.5f, xs, zs);
            CurlingStone stone = Throw(how);
            Assert.That(count, Is.InRange(40, 46), "0.5 m apart over 22 m");
            Assert.AreEqual(stone.X, xs[count - 1], 0.15f);
            Assert.AreEqual(stone.Z, zs[count - 1], 0.55f);

            // A short array is filled and no more
            Assert.AreEqual(3, CurlingSim.Path(how, 0.5f, new float[3], new float[3]));

            CurlingSim.Stop(new CurlingStone
            {
                State = CurlingStoneState.Moving, Z = CurlingRink.ReleaseZ, Curl = 1,
                VelocityX = how.Speed * MathF.Sin(how.Aim), VelocityZ = how.Speed * MathF.Cos(how.Aim)
            }, out float x, out float z);
            Assert.AreEqual(stone.X, x, 0.02f);
            Assert.AreEqual(stone.Z, z, 0.02f);
        }

        // ---- Two stones ------------------------------------------------------------------------

        [Test]
        public void AKnock_GivesWhatItTakes()
        {
            var sim = new CurlingSim();
            Lay(sim, CurlingSide.Keeper, 0.1f, 20f);
            sim.Throw(CurlingSide.Player, new CurlingThrow(0f, 6f, 0));

            float px = 0f, pz = 0f, knock = 0f;
            for (int i = 0; i < 2000 && knock == 0f; i++)
            {
                px = sim.Stones[1].VelocityX;
                pz = sim.Stones[1].VelocityZ;
                sim.Advance(CurlingSim.Step * 1.001f, false);
                knock = sim.TakeKnock();
            }

            Assert.Greater(knock, 2f, "a clean hit");
            Assert.AreEqual(0f, sim.TakeKnock(), "asked once");
            Assert.AreEqual(px, sim.Stones[0].VelocityX + sim.Stones[1].VelocityX, 0.01f);
            Assert.AreEqual(pz, sim.Stones[0].VelocityZ + sim.Stones[1].VelocityZ, 0.02f);
            Assert.Greater(sim.Stones[0].VelocityZ, sim.Stones[1].VelocityZ, "the one struck goes on ahead");
            Assert.Greater(sim.Stones[0].VelocityX, 0f, "...to the side it was struck on");

            Run(sim);
            float dx = sim.Stones[0].X - sim.Stones[1].X, dz = sim.Stones[0].Z - sim.Stones[1].Z;
            if (sim.Stones[0].InPlay && sim.Stones[1].InPlay)
            {
                Assert.GreaterOrEqual(MathF.Sqrt(dx * dx + dz * dz), 2f * CurlingRink.StoneRadius - 0.01f, "never in one another");
            }
        }

        [Test]
        public void SixStonesInAHeap_StillComeToRest()
        {
            var random = new Random(4);
            for (int game = 0; game < 60; game++)
            {
                var sim = new CurlingSim();
                for (int i = 0; i < CurlingRink.Stones; i++)
                {
                    sim.Throw(CurlingSetSide(i), new CurlingThrow((float)(random.NextDouble() - 0.5) * 0.06f, 5f + (float)random.NextDouble(), i % 2 * 2 - 1));
                    Run(sim);
                }
                foreach (CurlingStone stone in sim.Stones)
                {
                    Assert.IsFalse(float.IsNaN(stone.X + stone.Z));
                    Assert.AreNotEqual(CurlingStoneState.Moving, stone.State);
                }
                Assert.DoesNotThrow(() => sim.Throw(CurlingSide.Player, new CurlingThrow(0f, 5f, 1)), "a seventh is not thrown");
                Assert.AreEqual(CurlingRink.Stones, sim.Thrown);
            }
        }

        private static CurlingSide CurlingSetSide(int stone) => (stone & 1) == 0 ? CurlingSide.Keeper : CurlingSide.Player;

        // ---- The bar ---------------------------------------------------------------------------

        [Test]
        public void TheBar_FillsAndEmptiesAgain()
        {
            Assert.AreEqual(0f, CurlingBar.At(0f, 2f));
            Assert.AreEqual(0.5f, CurlingBar.At(1f, 2f), 1e-5f);
            Assert.AreEqual(1f, CurlingBar.At(2f, 2f), 1e-5f);
            Assert.AreEqual(0.5f, CurlingBar.At(3f, 2f), 1e-5f);
            Assert.AreEqual(0.25f, CurlingBar.At(4.5f, 2f), 1e-5f);
            for (float t = 0f; t < 30f; t += 0.07f) Assert.That(CurlingBar.At(t, 1.3f), Is.InRange(0f, 1f));
        }

        [Test]
        public void TheGreen_IsWhatStopsInTheRings()
        {
            Assert.That(CurlingBar.GreenTo - CurlingBar.GreenFrom, Is.InRange(0.15f, 0.25f), "a fifth of the bar");
            Assert.That(CurlingBar.GreenFrom, Is.GreaterThan(0.25f), "not where a tap ends");
            for (float bar = 0f; bar <= 1f; bar += 0.01f)
            {
                float speed = CurlingBar.Speed(bar);
                CurlingStone stone = Throw(new CurlingThrow(CurlingSim.AimAt(0f, CurlingRink.TeeZ, speed, 1), speed, 1));
                bool inTheRings = CurlingScore.Counts(stone, out _);
                if (CurlingBar.IsGreen(bar)) Assert.IsTrue(inTheRings, "green at " + bar);
                else if (bar < CurlingBar.GreenFrom - 0.03f || bar > CurlingBar.GreenTo + 0.04f) Assert.IsFalse(inTheRings, "not green at " + bar);
            }
        }

        [Test]
        public void TheLevels_GetHarderInEveryWay()
        {
            Assert.AreSame(CurlingLevel.Easy, CurlingLevel.For(Difficulty.Easy));
            Assert.AreSame(CurlingLevel.Normal, CurlingLevel.For(Difficulty.Normal));
            Assert.AreSame(CurlingLevel.Hard, CurlingLevel.For(Difficulty.Hard));
            Assert.AreSame(CurlingLevel.Extreme, CurlingLevel.For(Difficulty.Extreme));
            var levels = new[] { CurlingLevel.Easy, CurlingLevel.Normal, CurlingLevel.Hard, CurlingLevel.Extreme };
            for (int i = 1; i < levels.Length; i++)
            {
                Assert.Less(levels[i].FillSeconds, levels[i - 1].FillSeconds);
                Assert.Less(levels[i].LineShown, levels[i - 1].LineShown);
                Assert.Greater(levels[i].StartAim, levels[i - 1].StartAim);
                Assert.Less(levels[i].KeeperAim, levels[i - 1].KeeperAim);
                Assert.Less(levels[i].KeeperSpeed, levels[i - 1].KeeperSpeed);
            }

            // On every level the bar is long enough in the green to let go in it
            foreach (CurlingLevel level in levels)
            {
                Assert.GreaterOrEqual((CurlingBar.GreenTo - CurlingBar.GreenFrom) * level.FillSeconds, 0.2f);
                Assert.Greater(CurlingBar.GreenFrom * level.FillSeconds, CurlingBar.ShortestPress, "a tap is never green");
            }
        }

        // ---- The score -------------------------------------------------------------------------

        [Test]
        public void TheScore_CountsTheStonesCloserThanTheOthersBest()
        {
            const float tee = CurlingRink.TeeZ;
            AssertScore(0, 0, CurlingResult.Even, -1);
            AssertScore(1, 0, CurlingResult.Won, 1, (CurlingSide.Keeper, 1f), (CurlingSide.Player, 0.5f));
            AssertScore(0, 1, CurlingResult.Lost, 0, (CurlingSide.Keeper, 0.3f), (CurlingSide.Player, 0.5f));
            AssertScore(2, 0, CurlingResult.Won, 3, (CurlingSide.Keeper, 1.2f), (CurlingSide.Player, 0.9f), (CurlingSide.Keeper, 1.5f), (CurlingSide.Player, 0.2f));
            AssertScore(0, 3, CurlingResult.Lost, 0, (CurlingSide.Keeper, 0.1f), (CurlingSide.Player, 1.9f), (CurlingSide.Keeper, 0.6f), (CurlingSide.Player, 5f), (CurlingSide.Keeper, 1.1f));
            AssertScore(0, 0, CurlingResult.Even, -1, (CurlingSide.Keeper, 2.4f), (CurlingSide.Player, 3f));
            // Touching the outer ring is enough
            AssertScore(1, 0, CurlingResult.Won, 0, (CurlingSide.Player, CurlingRink.CountsWithin - 0.01f));

            void AssertScore(int player, int keeper, CurlingResult result, int closest, params (CurlingSide Side, float From)[] stones)
            {
                var sim = new CurlingSim();
                foreach ((CurlingSide side, float from) in stones) Lay(sim, side, 0f, tee - from);
                CurlingScore score = CurlingScore.Of(sim);
                Assert.AreEqual((player, keeper), (score.Player, score.Keeper));
                Assert.AreEqual(result, score.Result);
                Assert.AreEqual(closest, score.Closest);
            }
        }

        [Test]
        public void AStoneTakenOff_CountsForNothing()
        {
            var sim = new CurlingSim();
            Lay(sim, CurlingSide.Player, 0f, CurlingRink.TeeZ);
            sim.Stones[0].State = CurlingStoneState.Out;
            Assert.AreEqual(CurlingResult.Even, CurlingScore.Of(sim).Result);
        }

        [Test]
        public void ThePay_IsBestForAWin_AndSomethingForPlayingItOut()
        {
            foreach (Func<CurlingResult, int> pay in new Func<CurlingResult, int>[] { CurlingPay.Points, CurlingPay.Coins })
            {
                Assert.Greater(pay(CurlingResult.Won), pay(CurlingResult.Even));
                Assert.Greater(pay(CurlingResult.Even), pay(CurlingResult.Lost));
                Assert.Greater(pay(CurlingResult.Lost), 0);
            }
            Assert.AreEqual((1500, 25), (CurlingPay.Points(CurlingResult.Won), CurlingPay.Coins(CurlingResult.Won)));
        }
    }
}
