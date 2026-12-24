using System;
using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The Sasquatch's meal after a catch: uneven bites, each a sharp crack where the table says,
    /// a body that keeps time with them, and an end. A catch used to leave its breath looping, a
    /// double sound and a rest over and over: nothing here may be taken for that.
    /// </summary>
    [TestFixture]
    public class CatchMealTests
    {
        private const int WindowsPerSecond = 100;

        private static readonly float[] Munch = SoundSynth.Render(SoundId.SasquatchMunch);

        private static float Step(int bite) => CatchMeal.Bite(bite + 1).At - CatchMeal.Bite(bite).At;

        /// <summary>Loudness (RMS) of each hundredth of a second.</summary>
        private static double[] Loudness(float[] samples)
        {
            int window = SoundSynth.SampleRate / WindowsPerSecond;
            var levels = new double[samples.Length / window];
            for (int w = 0; w < levels.Length; w++)
            {
                double sum = 0.0;
                for (int i = 0; i < window; i++) sum += (double)samples[w * window + i] * samples[w * window + i];
                levels[w] = Math.Sqrt(sum / window);
            }
            return levels;
        }

        /// <summary>How well a sound's loudness repeats itself (1 = exactly) at the best period from 0.2 to 1.5 s.</summary>
        private static double Repeats(float[] samples)
        {
            double[] levels = Loudness(samples);
            double mean = 0.0;
            foreach (double level in levels) mean += level / levels.Length;

            double all = 0.0;
            foreach (double level in levels) all += (level - mean) * (level - mean);

            double best = 0.0;
            for (int lag = WindowsPerSecond / 5; lag <= WindowsPerSecond * 3 / 2 && lag < levels.Length; lag++)
            {
                double sum = 0.0;
                for (int i = 0; i + lag < levels.Length; i++) sum += (levels[i] - mean) * (levels[i + lag] - mean);
                best = Math.Max(best, sum / all);
            }
            return best;
        }

        [Test]
        public void Bites_AreInOrder_AndInsideTheMeal()
        {
            Assert.AreEqual(0f, CatchMeal.Bite(0).At, "it starts with a crack");
            for (int i = 0; i < CatchMeal.BiteCount; i++)
            {
                MealBite bite = CatchMeal.Bite(i);
                if (i > 0) Assert.Greater(bite.At, CatchMeal.Bite(i - 1).At);
                foreach (float share in new[] { bite.Force, bite.Crack, bite.Crunch })
                {
                    Assert.Greater(share, 0f, "bite " + i);
                    Assert.LessOrEqual(share, 1f, "bite " + i);
                }
            }
            Assert.Less(CatchMeal.Bite(CatchMeal.BiteCount - 1).At, CatchMeal.Seconds - 0.4f, "the last one dies away inside it");
        }

        [Test]
        public void Bites_NeverFallIntoAnEvenBeat()
        {
            int steps = CatchMeal.BiteCount - 1;
            for (int i = 0; i < steps; i++)
            {
                for (int j = i + 1; j < steps; j++)
                {
                    Assert.Greater(Math.Abs(Step(i) - Step(j)), 0.025f, "steps " + i + " and " + j + " are alike");
                }
            }

            // A close pair with a long rest on both sides is the double sound that was heard before
            for (int i = 1; i + 1 < steps; i++)
            {
                Assert.IsFalse(Step(i - 1) > 1.65f * Step(i) && Step(i + 1) > 1.65f * Step(i), "bites " + i + " and " + (i + 1) + " stand alone as a pair");
            }
        }

        [Test]
        public void TheSequenceAfterACatch_DoesNotPileUp_AndIsOverInSixSeconds()
        {
            float roar = (float)SoundSynth.Render(SoundId.SasquatchCatch).Length / SoundSynth.SampleRate;
            float sting = (float)SoundSynth.Render(SoundId.GameOver).Length / SoundSynth.SampleRate;

            // The roar's last quarter of a second is the tail of its echo
            Assert.GreaterOrEqual(CatchMeal.StartsAt, roar - 0.3f);
            Assert.GreaterOrEqual(CatchMeal.StingAt, CatchMeal.StartsAt + CatchMeal.Seconds - 0.001f);
            Assert.Less(CatchMeal.StingAt + sting, 5.9f);
        }

        [Test]
        public void TheSound_CracksWhereTheTableSays()
        {
            double[] levels = Loudness(Munch);
            for (int i = 0; i < CatchMeal.BiteCount; i++)
            {
                int at = (int)Math.Round(CatchMeal.Bite(i).At * WindowsPerSecond);

                // Out of near silence or the last bits of the bite before, all at once: a breath swells
                Assert.Greater(Math.Max(levels[at], levels[at + 1]), 0.15, "bite " + i);
                if (i > 0) Assert.Greater(Math.Max(levels[at], levels[at + 1]), 3.0 * levels[at - 2], "bite " + i + " is not sharp");
            }
        }

        [Test]
        public void TheSound_IsNoBreathAndNoWalk()
        {
            // The breath's loop is the measure: it repeats itself strongly, the meal does not
            float[] breath = SoundSynth.Render(SoundId.BreathLoop);
            Assert.Greater(Repeats(breath), 0.5);
            Assert.Less(Repeats(Munch), 0.3);

            // Spiky, not smooth
            Assert.Greater(Crest(Munch), 1.25 * Crest(breath));
        }

        private static double Crest(float[] samples)
        {
            double sum = 0.0, peak = 0.0;
            foreach (float sample in samples)
            {
                sum += (double)sample * sample;
                peak = Math.Max(peak, Math.Abs(sample));
            }
            return peak / Math.Sqrt(sum / samples.Length);
        }

        [Test]
        public void TheSound_StopsByItself()
        {
            Assert.IsFalse(SoundSynth.IsLoop(SoundId.SasquatchMunch));
            Assert.AreEqual(CatchMeal.Seconds, (float)Munch.Length / SoundSynth.SampleRate, 0.001f);

            double[] levels = Loudness(Munch);
            for (int w = levels.Length - 8; w < levels.Length; w++) Assert.Less(levels[w], 0.003, "it is over before its end");
        }

        [Test]
        public void TheHead_IsDownAndTheMouthShut_WithEveryBite()
        {
            for (int i = 0; i < CatchMeal.BiteCount; i++)
            {
                MealBite bite = CatchMeal.Bite(i);
                Assert.AreEqual(bite.Force, CatchMeal.Dip(bite.At), 0.001f, "bite " + i);
                Assert.AreEqual(0f, CatchMeal.Jaw(bite.At), 0.25f, "bite " + i);
                Assert.Less(CatchMeal.Dip(bite.At - 0.1f), 0.5f * bite.Force, "up before bite " + i);
                Assert.Greater(CatchMeal.Jaw(bite.At - 0.05f), 0.6f, "open before bite " + i);
            }
        }

        [Test]
        public void TheBody_SitsDownForIt_AndGetsUpAgain()
        {
            Assert.AreEqual(0f, CatchMeal.Seated(-CatchMeal.StartsAt), "still lunging");
            Assert.AreEqual(1f, CatchMeal.Seated(0f), 0.001f);
            Assert.AreEqual(1f, CatchMeal.Seated(CatchMeal.Seconds), 0.001f);
            Assert.IsFalse(CatchMeal.IsOver(CatchMeal.Seconds));

            float end = CatchMeal.Seconds;
            while (!CatchMeal.IsOver(end)) end += 0.01f;
            Assert.AreEqual(0f, CatchMeal.Seated(end), 0.01f);
            Assert.AreEqual(0f, CatchMeal.Dip(end));
            Assert.AreEqual(0f, CatchMeal.Jaw(end));

            // Smooth: no frame of it jumps
            for (float time = -CatchMeal.StartsAt; time < end; time += 0.01f)
            {
                Assert.Less(Math.Abs(CatchMeal.Seated(time + 0.01f) - CatchMeal.Seated(time)), 0.03f, "at " + time);
                Assert.That(CatchMeal.Jaw(time), Is.InRange(0f, 1f));
            }
        }
    }
}
