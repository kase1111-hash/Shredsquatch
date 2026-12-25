using System;
using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When the chase has the music (ChaseMusicRule): as the Sasquatch closes in, for a while, and then the
    /// day's tracks get their turn, so that a hunted rider hears the evening and the night too.
    /// </summary>
    [TestFixture]
    public class ChaseMusicRuleTests
    {
        private const float Dt = 1f / 30f;

        // Seconds of so many that the chase had the music at a gap
        private static float Hold(ChaseMusicRule rule, float gap, float seconds, bool active = true)
        {
            int on = 0, frames = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < frames; i++)
            {
                if (rule.Tick(Dt, active, gap)) on++;
            }
            return on * Dt;
        }

        [Test]
        public void ItComesOnAsItClosesIn_AndGoesOffWhenItFallsBack()
        {
            var rule = new ChaseMusicRule();
            Assert.AreEqual(0f, Hold(rule, 250f, 30f), "not near enough yet");
            Assert.IsTrue(rule.Tick(Dt, true, 199f));
            Assert.AreEqual(10f, Hold(rule, 290f, 10f), 0.01f, "it stays on while the beast is about");
            Assert.IsFalse(rule.Tick(Dt, true, 301f));
            Assert.IsFalse(rule.On);

            Assert.IsTrue(rule.Tick(Dt, true, 50f), "right behind again");
            Assert.IsFalse(rule.Tick(Dt, false, 50f), "and gone: a building, a crevasse, an escape");
        }

        [Test]
        public void AHunterThatStaysClose_SharesTheMusicWithTheDay()
        {
            var rule = new ChaseMusicRule();
            Assert.AreEqual(ChaseMusicRule.PlaySeconds, Hold(rule, 150f, ChaseMusicRule.PlaySeconds + ChaseMusicRule.RestSeconds - 1f), 0.1f);
            float five = Hold(rule, 150f, 500f);
            Assert.AreEqual(200f, five, 2f, "two fifths of the time, for as long as it lasts");
        }

        [Test]
        public void RightBehind_ItAlwaysPlays_AndDoesNotFlapThere()
        {
            var rule = new ChaseMusicRule();
            Assert.AreEqual(120f, Hold(rule, 50f, 120f), 0.1f, "as long as it is that close");
            Assert.AreEqual(5f, Hold(rule, 70f, 5f), 0.1f, "and a little farther");
            Assert.AreEqual(0f, Hold(rule, 120f, 5f), "then it leaves off");
            Assert.IsTrue(rule.Tick(Dt, true, 59f), "rested or not");

            rule.Reset();
            int changes = 0;
            bool was = false;
            for (int i = 0; i < 300 / Dt; i++)
            {
                bool on = rule.Tick(Dt, true, ChaseMusicRule.RightBehindGap + 12f * (float)Math.Sin(i * Dt));
                if (on != was) changes++;
                was = on;
            }
            Assert.AreEqual(1, changes, "a gap that swings about the line switches nothing");
        }

        [Test]
        public void NothingBreaksIt()
        {
            var rule = new ChaseMusicRule();
            Assert.IsFalse(rule.Tick(Dt, true, float.NaN));
            Assert.IsFalse(rule.Tick(Dt, false, float.MaxValue));
            Assert.IsTrue(rule.Tick(0f, true, 10f));
            Assert.IsTrue(rule.Tick(float.NaN, true, 10f));
            Assert.IsFalse(rule.Tick(Dt, true, float.NaN), "no distance is no chase");
            rule.Reset();
            Assert.IsTrue(rule.Tick(Dt, true, 199f), "a new run owes no rest");
        }

        // The seconds of dusk and of night a rider at a steady pace who falls now and then rides through in the first
        // day, and how many of them the day's own tracks play, against the real chase
        private static void Listen(ChaseTuning tuning, float kmh, float fallEvery, int seed, double[] all, double[] heard)
        {
            var rng = new Random(seed);
            var cycle = new ChaseCycle(seed, tuning);
            var rule = new ChaseMusicRule();
            double rider = 0, gap = 0, down = 0, nextFall = -Math.Log(1 - rng.NextDouble()) * fallEvery;
            float pace = 0f;
            for (double t = 0; rider < DayCycle.DayKm * 1000; t += Dt)
            {
                float km = (float)(rider / 1000);
                double speed = down > 0 ? 0 : kmh / 3.6 * (1 + 0.06 * Math.Sin(t / 11));
                if (down > 0) down -= Dt;
                else if ((nextFall -= Dt) <= 0)
                {
                    down = WipeoutRules.LockedSeconds(kmh);
                    nextFall = -Math.Log(1 - rng.NextDouble()) * fallEvery;
                }
                rider += speed * Dt;

                bool hunting = cycle.Phase == ChasePhase.Hunting;
                if (km >= ChaseRules.SpawnKm && cycle.Phase == ChasePhase.Waiting && cycle.Begin())
                {
                    gap = cycle.StartGap;
                    pace = ChaseRules.Pace(km, 0, (float)gap, false, 0.2f, tuning);
                }
                else if (hunting)
                {
                    pace += (ChaseRules.Pace(km, cycle.Generation, (float)gap, down > 0, 0.2f, tuning) - pace) * Math.Min(1f, 2f * Dt);
                    gap += (speed - pace) * Dt;
                    if (gap < 5) return;      // caught
                }
                if (km >= ChaseRules.SpawnKm && cycle.Tick(Dt, (float)gap, down > 0) == ChaseMoment.Respawned) gap = cycle.StartGap;

                bool chase = rule.Tick(Dt, cycle.Phase == ChasePhase.Hunting, (float)gap * 1.026f);
                TimeOfDay phase = DayCycle.PhaseAt(km);
                if (phase != TimeOfDay.Dusk && phase != TimeOfDay.Night) continue;
                int which = phase == TimeOfDay.Dusk ? 0 : 1;
                all[which] += Dt;
                if (!chase) heard[which] += Dt;
            }
        }

        [Test]
        public void TheEveningAndTheNight_AreHeard_WhoeverIsBehind()
        {
            foreach (ChaseTuning tuning in new[] { ChaseTuning.Normal, ChaseTuning.Hard })
            foreach (float kmh in new[] { 90f, 100f, 108f })
            {
                var all = new double[2];
                var heard = new double[2];
                for (int seed = 1; seed <= 40; seed++) Listen(tuning, kmh, 120f, seed, all, heard);
                string at = (tuning == ChaseTuning.Hard ? "Hard" : "Normal") + " at " + kmh;
                Assert.Greater(heard[0] / all[0], 0.45, at + ": the evening's track");
                Assert.Greater(heard[1] / all[1], 0.3, at + ": the night's, with the beast at the heels of the slowest");
            }
        }
    }
}
