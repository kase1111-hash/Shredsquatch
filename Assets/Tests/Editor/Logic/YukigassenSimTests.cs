using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The snow gauntlet (YukigassenLayout, YukigassenSim) as it is ridden: one who goes straight on is hit again and
    /// again, one who turns when a ball leaves a hand hardly ever, and only one who throws back can win. Every throw is announced by a
    /// whole wind-up, comes from in front, and never bends.
    /// </summary>
    [TestFixture]
    public class YukigassenSimTests
    {
        private const float Dt = 1f / 60f;
        private static readonly int[] Seeds = { 1, 7, 42, 99, 1234, 777, 2024, 31337 };
        private static readonly float[] Speeds = { 50f, 70f, 90f, 120f };

        private enum Way { Straight, Swerves, Throws, SwervesAndThrows }

        private struct Outcome
        {
            public int Thrown, Close;
            public YukigassenScore Score;
            public YukigassenPhase Phase;
            public List<YukigassenBeat> Beats;
        }

        // A rider: at one speed down the lane. One who swerves turns a quarter of a second after a ball has left a hand, as hard as a board
        // carves, away from where it will pass, and comes back to the middle in between. One who throws hits every other time.
        private static Outcome Ride(int seed, Difficulty difficulty, float kmh, Way way, float dt = Dt, bool light = false, Action<YukigassenSim, float> each = null)
        {
            var sim = new YukigassenSim();
            sim.Begin(new YukigassenLayout(seed, 0, 0), difficulty, light);
            var o = new Outcome { Beats = new List<YukigassenBeat>() };
            float u = 0f, vu = 0f, w = -30f, speed = kmh / 3.6f, time = 0f, nextThrow = 0f;
            bool swerves = way == Way.Swerves || way == Way.SwervesAndThrows, throws = way == Way.Throws || way == Way.SwervesAndThrows;
            var random = new Random(seed);
            while (sim.Phase < YukigassenPhase.Done && time < 120f)
            {
                float wish = swerves ? Dodge(sim, u, w, vu, speed) : 0f;
                vu += Math.Max(-9f * dt, Math.Min(9f * dt, wish - vu));
                u += vu * dt;
                w += speed * dt;
                sim.Step(dt, new YukigassenRider { U = u, W = w, VU = vu, VW = speed, On = true, Vulnerable = true }, false, false);
                time += dt;
                foreach (YukigassenBeat beat in sim.Beats)
                {
                    o.Beats.Add(beat);
                    if (beat.Moment == YukigassenMoment.CloseCall) o.Close++;
                }
                if (throws && time >= nextThrow && w > 0f)
                {
                    int target = Nearest(sim, w);
                    if (target >= 0)
                    {
                        nextThrow = time + 0.9f;
                        if (random.NextDouble() < 0.5) sim.KnockOut(target);
                    }
                }
                each?.Invoke(sim, time);
            }
            o.Thrown = sim.Thrown;
            o.Score = sim.Score;
            o.Phase = sim.Phase;
            return o;
        }

        private static float Dodge(YukigassenSim sim, float u, float w, float vu, float speed)
        {
            float soonest = 9f, wish = Math.Max(-3f, Math.Min(3f, -u * 0.8f));
            foreach (YukigassenBall ball in sim.Balls)
            {
                if (!ball.Live || ball.Judged || ball.Age < 0.25f) continue;
                float when = (ball.W - w) / (speed - ball.VW);
                if (when <= 0f || when >= soonest) continue;
                float passes = ball.U + ball.VU * when - u;
                if (Math.Abs(passes) > 1.8f) continue;
                soonest = when;
                wish = passes > 0f ? -5f : 5f;
                // Not out of the lane
                if (Math.Abs(u) > 5.5f && Math.Sign(wish) == Math.Sign(u)) wish = -wish;
            }
            return wish;
        }

        private static int Nearest(YukigassenSim sim, float w)
        {
            int best = -1;
            for (int i = 0; i < YukigassenLayout.Spots; i++)
            {
                if (!sim.Plays(i) || sim.Throwers[i].Act == YukigassenAct.Out || sim.Throwers[i].Act == YukigassenAct.Pack) continue;
                float gap = sim.Layout.Spot[i].W - w;
                if (gap < 6f || gap > 45f) continue;
                if (best < 0 || sim.Layout.Spot[i].W < sim.Layout.Spot[best].W) best = i;
            }
            return best;
        }

        // Out of all seeds: throws, hits taken, hits landed, games won
        private static void All(Difficulty difficulty, float kmh, Way way, out int thrown, out int taken, out int landed, out int won, bool light = false)
        {
            thrown = taken = landed = won = 0;
            foreach (int seed in Seeds)
            {
                Outcome o = Ride(seed, difficulty, kmh, way, light: light);
                Assert.AreEqual(YukigassenPhase.Done, o.Phase, "the ride came to the finish");
                thrown += o.Thrown;
                taken += o.Score.Taken;
                landed += o.Score.Landed;
                if (o.Score.Result == YukigassenResult.Won) won++;
            }
        }

        [Test]
        public void TheNumbers_AreWorthPlaying()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                foreach (float kmh in Speeds)
                {
                    string at = difficulty + " at " + kmh;
                    All(difficulty, kmh, Way.Straight, out int thrown, out int taken, out _, out _);
                    All(difficulty, kmh, Way.Swerves, out int thrownAtSwerver, out int swerved, out _, out int wonByRiding);
                    All(difficulty, kmh, Way.SwervesAndThrows, out _, out int takenAnswering, out int landed, out int won);
                    All(difficulty, kmh, Way.Throws, out _, out int takenStraight, out int landedStraight, out int wonStraight);
                    int n = Seeds.Length;
                    TestContext.Out.WriteLine($"{at}: thrown {thrown / (float)n:0.0}, straight on takes {taken / (float)n:0.0}, swerving {swerved / (float)n:0.0} of {thrownAtSwerver / (float)n:0.0}; "
                        + $"swerving and throwing {landed / (float)n:0.0} to {takenAnswering / (float)n:0.0}, won {won}/{n}; throwing only {landedStraight / (float)n:0.0} to {takenStraight / (float)n:0.0}, won {wonStraight}/{n}");

                    Assert.GreaterOrEqual(thrown, 7 * n, at + ": too few snowballs for a gauntlet");
                    // Two that come within a second are one hit, so many throws make fewer of theirs count
                    Assert.GreaterOrEqual(taken, thrown * 0.35f, at + ": one who rides straight on is hit by many of them");
                    // Whoever comes at 120 has half a second to see one coming, and is sometimes too late
                    Assert.LessOrEqual(swerved, thrownAtSwerver * (kmh > 100f ? 0.27f : 0.12f), at + ": swerving avoids them");
                    Assert.AreEqual(0, wonByRiding, at + ": nobody wins without throwing");
                    // Flat out there are ten seconds to throw in, and it is close
                    Assert.GreaterOrEqual(won, kmh > 100f ? n / 2 + 1 : n - 1, at + ": one who swerves and throws back wins");
                }
            }
        }

        [Test]
        public void OneWhoGoesSlowly_GetsTwoFromTheSamePerson()
        {
            Outcome slow = Ride(42, Difficulty.Normal, 40f, Way.Swerves), fast = Ride(42, Difficulty.Normal, 100f, Way.Swerves);
            Assert.Greater(slow.Thrown, YukigassenLevel.For(Difficulty.Normal).Throwers * 1.5f);
            Assert.LessOrEqual(fast.Thrown, YukigassenLevel.For(Difficulty.Normal).Throwers);
        }

        [Test]
        public void HarderIsHarder()
        {
            float last = 0f;
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                All(difficulty, 70f, Way.Straight, out _, out int taken, out _, out _);
                Assert.Greater(taken, last, difficulty + " hits one who rides straight on more often than the one before");
                last = taken;
            }
            YukigassenLevel before = default;
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                YukigassenLevel level = YukigassenLevel.For(difficulty);
                Assert.Greater(level.Throwers, before.Throwers);
                Assert.LessOrEqual(level.Throwers, YukigassenLayout.Spots);
                Assert.Less(level.LightThrowers, level.Throwers);
                Assert.Greater(level.LightThrowers, before.LightThrowers);
                Assert.That(level.Keep, Is.InRange(0.85f, 0.96f), "a hit slows a little");
                if (before.Throwers > 0)
                {
                    Assert.Less(level.Apart, before.Apart);
                    Assert.Less(level.Scatter, before.Scatter);
                    Assert.Greater(level.Lead, before.Lead);
                    Assert.Less(level.WindUp, before.WindUp);
                    Assert.Less(level.Keep, before.Keep);
                }
                before = level;
            }
            Assert.IsTrue(YukigassenLevel.For(Difficulty.Normal).Warns);
            Assert.IsFalse(YukigassenLevel.For(Difficulty.Extreme).Warns);
        }

        [Test]
        public void WithFewBodies_ItIsStillAGame()
        {
            All(Difficulty.Normal, 70f, Way.Straight, out int thrown, out int taken, out _, out _, true);
            All(Difficulty.Normal, 70f, Way.SwervesAndThrows, out _, out _, out _, out int won, true);
            Assert.GreaterOrEqual(thrown, 6 * Seeds.Length);
            Assert.GreaterOrEqual(taken, thrown * 0.4f);
            Assert.GreaterOrEqual(won, Seeds.Length - 1);
        }

        [Test]
        public void EveryThrow_IsShownFirst_FromInFront_AndByTurns()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                YukigassenLevel level = YukigassenLevel.For(difficulty);
                foreach (int seed in Seeds)
                {
                    var before = new YukigassenThrower[YukigassenLayout.Spots];
                    float lastThrow = -10f, w = 0f;
                    Ride(seed, difficulty, 80f, Way.Straight, each: (sim, time) =>
                    {
                        foreach (YukigassenBeat beat in sim.Beats)
                        {
                            if (beat.Moment != YukigassenMoment.Thrown) continue;
                            Assert.AreEqual(YukigassenAct.WindUp, before[beat.Who].Act);
                            Assert.GreaterOrEqual(before[beat.Who].Since + Dt, level.WindUp - 1e-3f, "the whole wind-up has been seen");
                            Assert.GreaterOrEqual(time - lastThrow, level.Apart - 1e-3f, "never two at once");
                            lastThrow = time;
                            Assert.Greater(beat.W, w + 3f, "from in front");
                            Assert.Less(beat.VW, 0f, "up the hill, at the rider's face");
                            float across = (float)Math.Sqrt(beat.VU * beat.VU + beat.VW * beat.VW);
                            Assert.Less(across, 45f, "no faster than an arm throws");
                        }
                        Array.Copy(sim.Throwers, before, before.Length);
                        w = sim.Progress * YukigassenLayout.Length;
                    });
                }
            }
        }

        [Test]
        public void ABall_FliesOnAsItWasThrown()
        {
            var thrown = new Dictionary<int, YukigassenBall>();
            Ride(42, Difficulty.Extreme, 80f, Way.Swerves, each: (sim, time) =>
            {
                for (int b = 0; b < sim.Balls.Length; b++)
                {
                    YukigassenBall ball = sim.Balls[b];
                    if (!ball.Live) { thrown.Remove(b); continue; }
                    if (thrown.TryGetValue(b, out YukigassenBall before) && before.From == ball.From && before.Age < ball.Age)
                    {
                        Assert.AreEqual(before.VU, ball.VU);
                        Assert.AreEqual(before.VW, ball.VW);
                        Assert.AreEqual(before.VH - YukigassenSim.Gravity * (ball.Age - before.Age), ball.VH, 1e-3f);
                    }
                    thrown[b] = ball;
                }
            });
        }

        [Test]
        public void TheSameSeed_TheSameGame_AndAnotherSeedAnother()
        {
            Outcome a = Ride(42, Difficulty.Normal, 70f, Way.Swerves), b = Ride(42, Difficulty.Normal, 70f, Way.Swerves), c = Ride(43, Difficulty.Normal, 70f, Way.Swerves);
            Assert.AreEqual(a.Beats.Count, b.Beats.Count);
            for (int i = 0; i < a.Beats.Count; i++)
            {
                Assert.AreEqual(a.Beats[i].Moment, b.Beats[i].Moment);
                Assert.AreEqual(a.Beats[i].U, b.Beats[i].U);
                Assert.AreEqual(a.Beats[i].VU, b.Beats[i].VU);
            }
            bool other = a.Beats.Count != c.Beats.Count;
            for (int i = 0; !other && i < a.Beats.Count; i++) other = a.Beats[i].U != c.Beats[i].U;
            Assert.IsTrue(other);
        }

        [Test]
        public void ItIsTheSameGame_AtAnyFrameRate()
        {
            // A game may turn out a hit or two different, as nobody lets go between two frames; on the whole they are alike
            int thrownAt60 = 0, takenAt60 = 0;
            foreach (float rate in new[] { 60f, 25f, 144f })
            {
                int thrown = 0, taken = 0;
                foreach (int seed in Seeds)
                {
                    Outcome o = Ride(seed, Difficulty.Normal, 100f, Way.Straight, 1f / rate);
                    thrown += o.Thrown;
                    taken += o.Score.Taken;
                }
                if (rate == 60f)
                {
                    thrownAt60 = thrown;
                    takenAt60 = taken;
                    continue;
                }
                Assert.AreEqual(thrownAt60, thrown, thrownAt60 * 0.1, "as many snowballs at " + rate);
                Assert.AreEqual(takenAt60, taken, takenAt60 * 0.15, "no ball steps past the rider at " + rate);
            }
        }

        // One ball at a time at somebody who stands still, given a game that runs
        private static YukigassenSim Running(Difficulty difficulty = Difficulty.Normal)
        {
            var sim = new YukigassenSim();
            sim.Begin(new YukigassenLayout(42, 0, 0), difficulty, false);
            sim.Step(Dt, new YukigassenRider { W = -1f, VW = 10f, On = true, Vulnerable = true }, false, false);
            sim.Step(Dt, new YukigassenRider { W = 0.5f, VW = 10f, On = true, Vulnerable = true }, false, false);
            Assert.AreEqual(YukigassenPhase.Running, sim.Phase);
            Assert.AreEqual(YukigassenMoment.Started, sim.Beats[0].Moment);
            return sim;
        }

        private static void Put(YukigassenSim sim, float u, float w, float h, float vw = -20f, int at = 0)
        {
            sim.Balls[at] = new YukigassenBall { Live = true, From = 0, U = u, W = w, H = h, VW = vw, VH = 1f, Age = 0.3f };
        }

        private static readonly YukigassenRider Still = new YukigassenRider { W = 0.5f, On = true, Vulnerable = true };

        private static bool Hits(YukigassenSim sim, YukigassenRider rider, int steps = 20)
        {
            for (int i = 0; i < steps; i++)
            {
                sim.Step(Dt, rider, false, false);
                foreach (YukigassenBeat beat in sim.Beats) if (beat.Moment == YukigassenMoment.RiderHit) return true;
            }
            return false;
        }

        [Test]
        public void AHit_CountsOnce_AndTheNextOnesPassForAMoment()
        {
            YukigassenSim sim = Running();
            Put(sim, 0f, 3f, 1f);
            Put(sim, 0.1f, 4f, 1f, -20f, 1);
            Assert.IsTrue(Hits(sim, Still));
            Assert.IsFalse(Hits(sim, Still), "the second one, a moment later, is no second hit");
            Assert.AreEqual(1, sim.Score.Taken);
            for (int i = 0; i < 60; i++) sim.Step(Dt, Still, false, false);
            Put(sim, 0f, 3f, 1f);
            Assert.IsTrue(Hits(sim, Still));
            Assert.AreEqual(2, sim.Score.Taken);
        }

        [Test]
        public void OneWhoIsDown_OrOverIt_OrBeside_IsNotHit()
        {
            YukigassenRider down = Still, high = Still, beside = Still;
            down.Vulnerable = false;
            high.H = 2.2f;
            beside.U = YukigassenSim.HitRadius + 0.1f;
            foreach (YukigassenRider rider in new[] { down, high, beside })
            {
                YukigassenSim sim = Running();
                sim.Step(Dt, rider, false, false);
                Put(sim, 0f, 3f, 1f);
                Assert.IsFalse(Hits(sim, rider));
                Assert.AreEqual(0, sim.Score.Taken);
            }
            YukigassenSim close = Running();
            close.Step(Dt, beside, false, false);
            Put(close, 0f, 3f, 1f);
            bool call = false;
            for (int i = 0; i < 20; i++)
            {
                close.Step(Dt, beside, false, false);
                foreach (YukigassenBeat beat in close.Beats) call |= beat.Moment == YukigassenMoment.CloseCall;
            }
            Assert.IsTrue(call, "but it went close by");
        }

        [Test]
        public void TheWayOut_IsAwayFromTheBall()
        {
            YukigassenSim sim = Running();
            Put(sim, 0.3f, 8f, 1f);
            sim.Step(Dt, Still, false, false);
            Assert.AreEqual(-1, sim.Escape, "it passes on the right: go left");
            Put(sim, -0.3f, 8f, 1f);
            sim.Step(Dt, Still, false, false);
            Assert.AreEqual(1, sim.Escape);
            Put(sim, 4f, 8f, 1f);
            sim.Step(Dt, Still, false, false);
            Assert.AreEqual(0, sim.Escape, "one that misses anyway is none to flee from");
        }

        [Test]
        public void OneOfThemHit_IsOut_AndCountsOnce()
        {
            YukigassenSim sim = Running();
            int who = 0;
            while (!sim.Plays(who)) who++;
            Assert.IsTrue(sim.KnockOut(who));
            Assert.IsFalse(sim.KnockOut(who));
            Assert.AreEqual(1, sim.Score.Landed);
            Assert.AreEqual(YukigassenAct.Out, sim.Throwers[who].Act);
            Assert.IsFalse(sim.KnockOut(-1));
        }

        [Test]
        public void TheGame_BeginsAtItsLine_AndEndsAtIt_AndNowhereElse()
        {
            var sim = new YukigassenSim();
            var layout = new YukigassenLayout(42, 0, 0);
            var on = new YukigassenRider { On = true, Vulnerable = true, VW = 20f };

            YukigassenRider At(float w, bool top = true)
            {
                YukigassenRider rider = on;
                rider.W = w;
                rider.On = top;
                return rider;
            }

            // In from below the line, as where a kept run goes on
            sim.Begin(layout, Difficulty.Normal, false);
            sim.Step(Dt, At(80f), false, false);
            sim.Step(Dt, At(80.5f), false, false);
            Assert.AreEqual(YukigassenPhase.Off, sim.Phase);

            // Under the ice
            sim.Begin(layout, Difficulty.Normal, false);
            for (float w = -5f; w < 30f; w += 0.5f) sim.Step(Dt, At(w, false), false, false);
            Assert.AreEqual(YukigassenPhase.Off, sim.Phase);

            // Somebody hurt on the sled
            sim.Begin(layout, Difficulty.Normal, false);
            for (float w = -5f; w < 330f; w += 0.5f)
            {
                sim.Step(Dt, At(w), true, false);
                foreach (YukigassenThrower t in sim.Throwers) Assert.AreEqual(YukigassenAct.Ready, t.Act);
            }
            Assert.AreEqual(0, sim.Thrown);
            Assert.AreEqual(YukigassenPhase.Off, sim.Phase);

            // Off the ice for good, half way down
            sim.Begin(layout, Difficulty.Normal, false);
            for (float w = -5f; w < 100f; w += 0.5f) sim.Step(Dt, At(w), false, false);
            Assert.AreEqual(YukigassenPhase.Running, sim.Phase);
            for (int i = 0; i < 110; i++) sim.Step(Dt, At(100f, false), false, false);
            Assert.AreEqual(YukigassenPhase.Off, sim.Phase);

            // Carried off
            sim.Begin(layout, Difficulty.Normal, false);
            for (float w = -5f; w < 100f; w += 0.5f) sim.Step(Dt, At(w), false, false);
            sim.Step(Dt, At(YukigassenLayout.Length + 5f), false, false);
            Assert.AreEqual(YukigassenPhase.Off, sim.Phase, "nobody is paid for being put down below the finish");
        }

        [Test]
        public void WithTheirHeadsDown_NobodyThrows()
        {
            YukigassenSim sim = Running();
            var rider = new YukigassenRider { W = 0.5f, VW = 20f, On = true, Vulnerable = true };
            for (int i = 0; i < 600; i++)
            {
                rider.W += 20f * Dt;
                sim.Step(Dt, rider, false, true);
            }
            Assert.AreEqual(0, sim.Thrown);
        }

        [Test]
        public void AWall_IsRiddenThrough_NotStoodAgainst()
        {
            YukigassenSim sim = Running();
            YukigassenFort fort = sim.Layout.Fort[3];
            int behind = -1;
            for (int i = 0; i < YukigassenLayout.Spots; i++) if (sim.Plays(i) && sim.Layout.Spot[i].Fort == 3) behind = i;
            var rider = new YukigassenRider { U = fort.U, W = 0.5f, VW = 25f, On = true, Vulnerable = false };
            bool over = false, broke = false;
            for (int pass = 0; pass < 2; pass++)
            {
                rider.W = 0.5f;
                rider.H = pass == 0 ? 1.2f : 0f;
                while (rider.W < fort.W + 6f)
                {
                    rider.W += 25f * Dt;
                    sim.Step(Dt, rider, false, false);
                    foreach (YukigassenBeat beat in sim.Beats)
                    {
                        if (beat.Moment != YukigassenMoment.WallBroken || beat.Who != 3) continue;
                        if (pass == 0) over = true;
                        else broke = true;
                    }
                }
                rider.W = 0.5f;
                for (int i = 0; i < 2 && pass == 0; i++) { rider.W = fort.W - 40f; sim.Step(Dt, rider, false, false); }
            }
            Assert.IsFalse(over, "jumped");
            Assert.IsTrue(broke);
            if (behind >= 0) Assert.AreEqual(YukigassenAct.Out, sim.Throwers[behind].Act);
            Assert.AreEqual(0, sim.Score.Landed, "riding somebody's wall down is no hit");
        }

        // As the forts stand in Avalanche: the game is left before it begins
        [Test]
        public void EveryWall_FallsWithNobodyBehindIt_AndNothingElseHappens()
        {
            for (int f = 0; f < YukigassenLayout.Forts; f++)
            {
                var sim = new YukigassenSim();
                sim.Begin(new YukigassenLayout(42, 0, 0), Difficulty.Extreme, false);
                sim.Leave();
                var rider = new YukigassenRider { U = sim.Layout.Fort[f].U, W = -30f, VW = 25f, On = true, Vulnerable = true };
                bool broke = false;
                for (; rider.W < YukigassenLayout.Length + 10f; rider.W += 25f * Dt)
                {
                    sim.Step(Dt, rider, false, false);
                    foreach (YukigassenBeat beat in sim.Beats)
                    {
                        Assert.AreEqual(YukigassenMoment.WallBroken, beat.Moment);
                        broke |= beat.Who == f;
                    }
                    Assert.IsFalse(sim.Counts);
                    Assert.AreEqual(0, sim.Escape);
                }
                Assert.IsTrue(broke, "fort " + f);
                Assert.AreEqual(0, sim.Thrown);
                Assert.AreEqual(YukigassenPhase.Off, sim.Phase);
            }
        }

        [Test]
        public void WhoeverRidesUnderTheIce_IsNoPartOfIt()
        {
            var sim = new YukigassenSim();
            sim.Begin(new YukigassenLayout(42, 0, 0), Difficulty.Extreme, false);
            YukigassenFort fort = sim.Layout.Fort[2];
            var under = new YukigassenRider { U = fort.U, W = -5f, VW = 25f, H = -11f, On = false, Vulnerable = true };
            for (; under.W < 330f; under.W += 25f * Dt)
            {
                sim.Step(Dt, under, false, false);
                Assert.AreEqual(0, sim.Beats.Count);
            }
            Assert.IsFalse(Array.Exists(sim.Broken, b => b), "their walls stand");
            Assert.AreEqual(YukigassenPhase.Off, sim.Phase);
        }

        [Test]
        public void PutDownAboveTheStartLine_TheGameIsStillToCome()
        {
            var sim = new YukigassenSim();
            sim.Begin(new YukigassenLayout(42, 0, 0), Difficulty.Normal, false);
            var rider = new YukigassenRider { W = -200f, VW = 25f, On = true, Vulnerable = true };
            sim.Step(Dt, rider, false, false);
            rider.W = -10f;
            for (; rider.W < 5f; rider.W += 25f * Dt) sim.Step(Dt, rider, false, false);
            Assert.AreEqual(YukigassenPhase.Running, sim.Phase);
        }

        [Test]
        public void Playing_AllocatesNothing()
        {
            var sim = new YukigassenSim();
            var layout = new YukigassenLayout(42, 0, 0);
            var rider = new YukigassenRider { W = -5f, VW = 20f, On = true, Vulnerable = true };
            sim.Begin(layout, Difficulty.Extreme, false);
            for (int i = 0; i < 1100; i++) { rider.W += 20f * Dt; sim.Step(Dt, rider, false, false); }
            sim.Begin(layout, Difficulty.Extreme, false);
            rider.W = -5f;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 900; i++) { rider.W += 20f * Dt; sim.Step(Dt, rider, false, false); }
            long made = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, made);
        }
    }
}
