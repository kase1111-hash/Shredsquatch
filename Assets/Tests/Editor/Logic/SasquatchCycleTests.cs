using System;
using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The chase's cycle: the first Sasquatch, an escape past 1000 m or a give-up after ten
    /// minutes out of reach, a pause, and a faster one closer behind; the same for the same seed.
    /// </summary>
    [TestFixture]
    public class SasquatchCycleTests
    {
        [Test]
        public void Begin_OnlyOnce()
        {
            var cycle = new ChaseCycle(7);
            Assert.AreEqual(ChasePhase.Waiting, cycle.Phase);
            Assert.IsTrue(cycle.Begin());
            Assert.AreEqual(ChasePhase.Hunting, cycle.Phase);
            Assert.AreEqual(ChaseRules.FirstGap, cycle.StartGap);
            Assert.IsFalse(cycle.Begin());
        }

        [Test]
        public void Escape_PastTheEscapeGap_PaysByGeneration()
        {
            var cycle = new ChaseCycle(7);
            cycle.Begin();
            Assert.AreEqual(ChaseMoment.None, cycle.Tick(0.1f, 1000f, false), "not at 1000 m exactly");
            Assert.AreEqual(ChaseMoment.Escaped, cycle.Tick(0.1f, 1000.1f, false));
            Assert.AreEqual(3000, cycle.LastPoints);
            Assert.AreEqual(1, cycle.Escapes);
            Assert.AreEqual(ChasePhase.Gone, cycle.Phase);

            int[] expected = { 4500, 6000 };
            for (int i = 0; i < expected.Length; i++)
            {
                Respawn(cycle);
                Assert.AreEqual(ChaseMoment.Escaped, cycle.Tick(0.1f, 1200f, false));
                Assert.AreEqual(expected[i], cycle.LastPoints);
            }
            Assert.AreEqual(3, cycle.Escapes);
            Assert.AreEqual(2000, ChaseRules.GiveUpScore(0));
            Assert.AreEqual(3000, ChaseRules.GiveUpScore(1));
        }

        [Test]
        public void GiveUp_OnlyAfterTenMinutesOutOfTheRed()
        {
            var cycle = new ChaseCycle(7);
            cycle.Begin();
            Assert.AreEqual(ChaseMoment.None, cycle.Tick(599f, 400f, false));
            Assert.AreEqual(ChaseMoment.None, cycle.Tick(0.5f, 299f, false), "in the red");
            Assert.AreEqual(ChaseMoment.None, cycle.Tick(0.5f, 601f, false), "out past the give-up gap");
            Assert.AreEqual(ChaseMoment.None, cycle.Tick(0.5f, 400f, true), "the rider is down");
            Assert.AreEqual(ChaseMoment.GaveUp, cycle.Tick(0.1f, 300f, false));
            Assert.AreEqual(2000, cycle.LastPoints);
            Assert.AreEqual(1, cycle.GiveUps);

            Respawn(cycle);
            cycle.Tick(600f, 450f, true);
            Assert.AreEqual(ChaseMoment.GaveUp, cycle.Tick(0.1f, 600f, false), "at the give-up gap");
            Assert.AreEqual(3000, cycle.LastPoints);
        }

        [Test]
        public void Gone_RespawnsWhenItsDelayIsUp_NotWhileTheRiderIsDown()
        {
            var cycle = new ChaseCycle(99);
            cycle.Begin();
            cycle.Tick(0.1f, 1500f, false);
            float delay = cycle.RespawnDelay;
            Assert.That(delay, Is.InRange(ChaseRules.RespawnMinSeconds, ChaseRules.RespawnMaxSeconds));
            Assert.That(cycle.StartGap, Is.InRange(ChaseRules.RespawnMinGap, ChaseRules.RespawnMaxGap));

            Assert.AreEqual(ChaseMoment.None, cycle.Tick(delay - 0.01f, 0f, false));
            Assert.AreEqual(ChaseMoment.None, cycle.Tick(0.02f, 0f, true), "held while the rider is down");
            Assert.AreEqual(ChaseMoment.Respawned, cycle.Tick(0.02f, 0f, false));
            Assert.AreEqual(1, cycle.Generation);
            Assert.AreEqual(ChasePhase.Hunting, cycle.Phase);
        }

        [Test]
        public void AfterAGiveUp_TheNextComesInExactlyAMinute()
        {
            Assert.AreEqual(60f, ChaseRules.GiveUpRestSeconds);
            foreach (ChaseTuning tuning in new[] { ChaseTuning.Easy, ChaseTuning.Normal })
            {
                for (int seed = 0; seed < 200; seed++)
                {
                    var cycle = new ChaseCycle(seed, tuning);
                    cycle.Begin();
                    for (int time = 0; time < 3; time++)
                    {
                        Assert.AreEqual(ChaseMoment.GaveUp, cycle.Tick(600f, 450f, false), "after ten minutes");
                        Assert.AreEqual(60f, cycle.RespawnDelay, "seed " + seed + ", time " + time);
                        Assert.That(cycle.StartGap, Is.InRange(tuning.RespawnMinGap, tuning.RespawnMaxGap));
                        Assert.AreEqual(ChaseMoment.None, cycle.Tick(59.9f, 0f, false), "a minute's peace");
                        Assert.AreEqual(ChaseMoment.Respawned, cycle.Tick(0.2f, 0f, false), "and not more");
                    }
                }
            }
        }

        [Test]
        public void AfterAnEscape_TheBreakIsStillRolled()
        {
            float longest = 0f;
            for (int seed = 0; seed < 200; seed++)
            {
                var cycle = new ChaseCycle(seed);
                cycle.Begin();
                Assert.AreEqual(ChaseMoment.Escaped, cycle.Tick(0.1f, 1100f, false));
                Assert.AreEqual(ChaseRules.RespawnDelay(seed, 1), cycle.RespawnDelay);
                longest = Math.Max(longest, cycle.RespawnDelay);
            }
            Assert.Greater(longest, 110f, "up to two minutes");
        }

        [Test]
        public void OnHard_ItNeverGivesUp_AndTheNextComesSoonerAndCloser()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var cycle = new ChaseCycle(seed, ChaseTuning.Hard);
                Assert.AreEqual(400f, cycle.StartGap);
                cycle.Begin();
                Assert.AreEqual(ChaseMoment.None, cycle.Tick(5000f, 400f, false), "it never tires");
                Assert.AreEqual(ChaseMoment.Escaped, cycle.Tick(0.1f, 1000.1f, false), "it can be shaken off");
                Assert.That(cycle.RespawnDelay, Is.InRange(30f, 60f));
                Assert.That(cycle.StartGap, Is.InRange(300f, 400f));
                Respawn(cycle);
                cycle.Reset();
                Assert.AreEqual(400f, cycle.StartGap);
            }
        }

        [Test]
        public void TheSameSeed_GivesTheSameCycle()
        {
            var a = new ChaseCycle(4242);
            var b = new ChaseCycle(4242);
            a.Begin();
            b.Begin();
            for (int i = 0; i < 5; i++)
            {
                a.Tick(0.1f, 1100f, false);
                b.Tick(0.1f, 1100f, false);
                Assert.AreEqual(a.RespawnDelay, b.RespawnDelay);
                Assert.AreEqual(a.StartGap, b.StartGap);
                Respawn(a);
                Respawn(b);
            }
        }

        [Test]
        public void ManySeeds_StayInRange_AndReachBothEnds()
        {
            float minDelay = float.MaxValue, maxDelay = 0f, minGap = float.MaxValue, maxGap = 0f;
            for (int seed = 0; seed < 1000; seed++)
            {
                for (int lost = 1; lost <= 3; lost++)
                {
                    float delay = ChaseRules.RespawnDelay(seed, lost);
                    float gap = ChaseRules.RespawnGap(seed, lost);
                    Assert.That(delay, Is.InRange(ChaseRules.RespawnMinSeconds, ChaseRules.RespawnMaxSeconds));
                    Assert.That(gap, Is.InRange(ChaseRules.RespawnMinGap, ChaseRules.RespawnMaxGap));
                    minDelay = Math.Min(minDelay, delay);
                    maxDelay = Math.Max(maxDelay, delay);
                    minGap = Math.Min(minGap, gap);
                    maxGap = Math.Max(maxGap, gap);
                }
            }
            float delaySpan = ChaseRules.RespawnMaxSeconds - ChaseRules.RespawnMinSeconds;
            float gapSpan = ChaseRules.RespawnMaxGap - ChaseRules.RespawnMinGap;
            Assert.Less(minDelay, ChaseRules.RespawnMinSeconds + 0.05f * delaySpan);
            Assert.Greater(maxDelay, ChaseRules.RespawnMaxSeconds - 0.05f * delaySpan);
            Assert.Less(minGap, ChaseRules.RespawnMinGap + 0.05f * gapSpan);
            Assert.Greater(maxGap, ChaseRules.RespawnMaxGap - 0.05f * gapSpan);
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            var cycle = new ChaseCycle(3);
            cycle.Begin();
            cycle.Tick(0.1f, 2000f, false);
            Respawn(cycle);
            cycle.Reset();
            Assert.AreEqual(ChasePhase.Waiting, cycle.Phase);
            Assert.AreEqual(0, cycle.Generation);
            Assert.AreEqual(0, cycle.Escapes);
            Assert.AreEqual(0, cycle.GiveUps);
            Assert.AreEqual(0, cycle.LastPoints);
            Assert.AreEqual(0f, cycle.HuntSeconds);
            Assert.AreEqual(ChaseRules.FirstGap, cycle.StartGap);
        }

        [Test]
        public void NoTime_ChangesNothing()
        {
            var cycle = new ChaseCycle(3);
            cycle.Begin();
            Assert.AreEqual(ChaseMoment.None, cycle.Tick(0f, 5000f, false));
            Assert.AreEqual(ChaseMoment.None, cycle.Tick(-1f, 5000f, false));
            Assert.AreEqual(ChaseMoment.None, cycle.Tick(float.NaN, 5000f, false));
            Assert.AreEqual(ChasePhase.Hunting, cycle.Phase);
            Assert.AreEqual(0f, cycle.HuntSeconds);
        }

        [Test]
        public void TheSalts_AreInTheChaseBlock()
        {
            // The chase, HUD and audio block is 220-224 (the salt registry checks ChaseRules';
            // the bells' is named apart from the registry's Town block, so it is checked here)
            Assert.AreEqual(220, ChaseRules.SaltRespawn);
            Assert.AreEqual(221, TownSounds.BellsSalt);
            Assert.That(TownSounds.BellsSalt, Is.InRange(220, 224));
            Assert.AreNotEqual(ChaseRules.SaltRespawn, TownSounds.BellsSalt);
        }

        private static void Respawn(ChaseCycle cycle)
        {
            Assert.AreEqual(ChasePhase.Gone, cycle.Phase);
            Assert.AreEqual(ChaseMoment.Respawned, cycle.Tick(cycle.RespawnDelay + 0.01f, 0f, false));
        }
    }
}
