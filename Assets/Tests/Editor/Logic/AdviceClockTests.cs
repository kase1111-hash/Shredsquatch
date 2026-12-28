using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The tips at the start of a run: one a stage, in order, far enough apart to be read, and something new every run.</summary>
    [TestFixture]
    public class AdviceClockTests
    {
        private static readonly float[] StageZ = { 0f, 22f, 96f, 165f };

        // When each tip is said to a rider who is at place(t), 0 for one that never is
        private static float[] Ride(Func<float, float> place, float seconds)
        {
            var clock = new AdviceClock();
            const float start = 100f;
            clock.Start(start);
            var said = new float[AdviceClock.Stages + 1];
            for (float t = 0f; t < seconds; t += 1f / 60f)
            {
                for (int stage = 1; stage <= AdviceClock.Stages; stage++)
                {
                    if (!clock.IsDue(stage, StageZ[stage] - place(t), start + t)) continue;
                    Assert.AreEqual(0f, said[stage], "said twice");
                    said[stage] = t;
                    clock.Said(stage, start + t);
                }
            }
            return said;
        }

        // The belt brings a rider to a pace in about 26 m, and they keep it
        private static Func<float, float> AtPace(float speed) => t =>
        {
            float upTo = 2f * 26f / speed;
            return t < upTo ? 26f * (t / upTo) * (t / upTo) : 26f + speed * (t - upTo);
        };

        [Test]
        public void ThreeTips_InOrder_EachWithTimeToReadIt()
        {
            foreach (float speed in new[] { 20f, 25f, 28f })
            {
                float[] said = Ride(AtPace(speed), 30f);
                Assert.AreEqual(AdviceClock.First, said[1], 0.05f);
                for (int stage = 2; stage <= AdviceClock.Stages; stage++) Assert.GreaterOrEqual(said[stage] - said[stage - 1], AdviceClock.Gap - 0.02f, $"at {speed} m/s");
                TestContext.WriteLine($"{speed} m/s: {said[1]:F1}, {said[2]:F1}, {said[3]:F1} s");
            }
            // Two are hardly ever up at once
            Assert.Less(AdviceClock.Seconds - AdviceClock.Gap, 0.5f);
            Assert.Greater(NpcLines.MaxLength / AdviceClock.Seconds, 0f);
            Assert.Less(NpcLines.MaxLength / AdviceClock.Seconds, 12f, "letters a second");
        }

        [Test]
        public void SomebodyInAGreatHurry_StillReadsTheFirstTwoInPeace_AndHasOutrunTheThird()
        {
            float[] said = Ride(AtPace(33f), 30f);
            Assert.GreaterOrEqual(said[2] - said[1], AdviceClock.Gap - 0.02f);
            Assert.AreEqual(0f, said[3], "120 km/h within two seconds: past the ski class before the second tip is read");
        }

        [Test]
        public void ARiderWhoStands_HearsOne()
        {
            float[] said = Ride(t => 0.5f, 60f);
            Assert.Greater(said[1], 0f);
            Assert.AreEqual(0f, said[2]);
            Assert.AreEqual(0f, said[3]);
        }

        [Test]
        public void ATipThatWasRiddenPast_IsLeftOut_AndTheNextStillComes()
        {
            float[] said = Ride(t => 40f + 20f * t, 20f);
            Assert.AreEqual(0f, said[1], "the attendant is behind them");
            Assert.Greater(said[2], 0f);
            Assert.Greater(said[3], said[2]);
        }

        [Test]
        public void NobodyHasAnythingToSay_BeforeAStart_AndAfterAStop()
        {
            var clock = new AdviceClock();
            Assert.IsFalse(clock.IsDue(1, 10f, 50f));
            clock.Start(50f);
            Assert.IsFalse(clock.IsDue(1, 10f, 50f + 0.5f * AdviceClock.First));
            Assert.IsTrue(clock.IsDue(1, 10f, 51f));
            Assert.IsFalse(clock.IsDue(1, AdviceClock.Ahead + 1f, 51f));
            Assert.IsFalse(clock.IsDue(1, -AdviceClock.Past - 1f, 51f));
            Assert.IsFalse(clock.IsDue(4, 10f, 51f));
            Assert.IsFalse(clock.IsDue(0, 10f, 51f), "somebody with no advice");
            clock.Stop();
            Assert.IsFalse(clock.IsDue(1, 10f, 51f));
            clock.Said(1, 51f);
            Assert.IsFalse(clock.IsDue(2, 10f, 60f), "still nothing");
        }

        [Test]
        public void EveryRunHearsSomethingNew_AndNoLineIsLeftOut()
        {
            const AdviceNeeds all = AdviceNeeds.Chase | AdviceNeeds.Moose | AdviceNeeds.Snowballs | AdviceNeeds.NoBike | AdviceNeeds.NoSled;
            var heard = new HashSet<string>();
            string before = null;
            for (int run = 0; run < 24; run++)
            {
                string tips = "";
                for (int stage = 1; stage <= AdviceClock.Stages; stage++)
                {
                    AdviceVoice voice = AdviceClock.VoiceOf(stage, run);
                    string tip = LiftAdvice.Get(voice, all, AdviceClock.TurnOf(voice, run), false);
                    heard.Add(tip);
                    Assert.IsFalse(before != null && before.Contains(tip), "the same tip twice running: " + tip);
                    tips += tip + "|";
                }
                before = tips;
            }
            foreach (LiftAdvice.Line line in LiftAdvice.Lines) Assert.IsTrue(heard.Contains(line.Keys), "never heard: " + line.Keys);

            Assert.AreEqual(LiftAdvice.Lines[0].Keys, LiftAdvice.Get(AdviceClock.VoiceOf(1, 0), AdviceNeeds.Always, AdviceClock.TurnOf(AdviceVoice.Attendant, 0), false), "a first run hears about the belt");
        }

        [Test]
        public void TheTurns_CountEachVoicesOwnRuns()
        {
            var turns = new Dictionary<AdviceVoice, int>();
            for (int run = 0; run < 40; run++)
            {
                for (int stage = 1; stage <= AdviceClock.Stages; stage++)
                {
                    AdviceVoice voice = AdviceClock.VoiceOf(stage, run);
                    turns.TryGetValue(voice, out int turn);
                    Assert.AreEqual(turn, AdviceClock.TurnOf(voice, run), voice + " on run " + run);
                    turns[voice] = turn + 1;
                }
            }
            Assert.AreEqual(AdviceVoice.Attendant, AdviceClock.VoiceOf(1, -3));
            Assert.AreEqual(0, AdviceClock.TurnOf(AdviceVoice.Patrol, -3));
        }
    }
}
