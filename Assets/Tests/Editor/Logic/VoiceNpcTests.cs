using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The other riders' voices: every voice number sounds like somebody else, every mood has
    /// its own babble, and a line is a short burst, not a speech.
    /// </summary>
    [TestFixture]
    public class VoiceNpcTests
    {
        private static readonly double Semitone = Math.Pow(2.0, 1.0 / 12.0);

        private static NpcMood[] Moods()
        {
            return (NpcMood[])Enum.GetValues(typeof(NpcMood));
        }

        [Test]
        public void EveryVoiceNumber_SoundsLikeSomebodyElse()
        {
            for (int a = 0; a < NpcVoices.Count; a++)
            {
                for (int b = a + 1; b < NpcVoices.Count; b++)
                {
                    NpcVoice first = NpcVoices.Voice(a);
                    NpcVoice second = NpcVoices.Voice(b);
                    if (first.High != second.High) continue;   // the other babble voice altogether

                    double ratio = Math.Max(first.Pitch, second.Pitch) / Math.Min(first.Pitch, second.Pitch);
                    Assert.GreaterOrEqual(ratio, Semitone - 1e-4, "voices " + a + " and " + b + " sound alike");
                }
            }
        }

        [Test]
        public void NeighbouringVoiceNumbers_UseTheOtherBabble()
        {
            // NPCs are numbered as they arrive: the next one along is never the same kind of voice
            for (int voice = 0; voice < NpcVoices.Count; voice++)
            {
                Assert.AreNotEqual(NpcVoices.Voice(voice).High, NpcVoices.Voice(voice + 1).High, "voice " + voice);
            }
        }

        [Test]
        public void VoiceNumbers_WrapRound_NegativesToo()
        {
            for (int voice = 0; voice < NpcVoices.Count; voice++)
            {
                Assert.AreEqual(NpcVoices.Voice(voice), NpcVoices.Voice(voice + NpcVoices.Count), "voice " + voice);
                Assert.AreEqual(NpcVoices.Voice(voice), NpcVoices.Voice(voice - NpcVoices.Count), "voice " + voice);
            }
            Assert.AreEqual(NpcVoices.Voice(NpcVoices.Count - 1), NpcVoices.Voice(-1));
            Assert.AreEqual(NpcVoices.Voice(int.MaxValue % NpcVoices.Count), NpcVoices.Voice(int.MaxValue));
            Assert.AreEqual(NpcVoices.Voice(0), NpcVoices.Voice(int.MinValue));
        }

        [Test]
        public void Pitches_StaySpeechLike()
        {
            for (int voice = 0; voice < NpcVoices.Count; voice++)
            {
                float pitch = NpcVoices.Voice(voice).Pitch;
                Assert.GreaterOrEqual(pitch, 0.8f, "voice " + voice);
                Assert.LessOrEqual(pitch, 1.25f, "voice " + voice);
            }
        }

        [Test]
        public void EveryMood_HasItsOwnBabble_InBothVoices()
        {
            var seen = new HashSet<SoundId>();
            foreach (NpcMood mood in Moods())
            {
                foreach (bool high in new[] { false, true })
                {
                    SoundId id = NpcVoices.Clip(mood, high);
                    Assert.IsTrue(seen.Add(id), mood + (high ? " high" : " low") + " shares a clip");
                    Assert.IsTrue((int)id >= 0 && (int)id < SoundSynth.Count, mood.ToString());
                    Assert.IsFalse(SoundSynth.IsLoop(id), mood.ToString());
                }
            }
            Assert.AreEqual(8, seen.Count);
        }

        [Test]
        public void ALine_IsTheVoicesBabbleForTheMood_AtTheVoicesPitch()
        {
            for (int voice = -3; voice < 2 * NpcVoices.Count; voice++)
            {
                NpcVoice v = NpcVoices.Voice(voice);
                foreach (NpcMood mood in Moods())
                {
                    VoiceClip line = NpcVoices.Line(voice, mood);
                    Assert.AreEqual(NpcVoices.Clip(mood, v.High), line.Id, "voice " + voice + " " + mood);
                    Assert.AreEqual(v.Pitch, line.Pitch, "voice " + voice + " " + mood);
                    Assert.IsFalse(line.IsEmpty);
                }
            }
        }

        [Test]
        public void ALine_IsAShortBurst_AtEveryVoicesPitch()
        {
            // 0.4-1 s as heard, with room for the few percent of pitch spread each shout gets
            foreach (NpcMood mood in Moods())
            {
                foreach (bool high in new[] { false, true })
                {
                    SoundId id = NpcVoices.Clip(mood, high);
                    double seconds = (double)SoundSynth.Render(id).Length / SoundSynth.SampleRate;
                    for (int voice = 0; voice < NpcVoices.Count; voice++)
                    {
                        NpcVoice v = NpcVoices.Voice(voice);
                        if (v.High != high) continue;

                        double heard = seconds / v.Pitch;
                        Assert.GreaterOrEqual(heard, 0.42, id + " in voice " + voice);
                        Assert.LessOrEqual(heard, 0.97, id + " in voice " + voice);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ how the moods sound

        [TestCase(false)]
        [TestCase(true)]
        public void Angry_IsHigherThanChatter(bool high)
        {
            Assert.GreaterOrEqual(Measure(NpcVoices.Clip(NpcMood.Angry, high)).Median,
                1.1 * Measure(NpcVoices.Clip(NpcMood.Chatter, high)).Median);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Scared_Rises(bool high)
        {
            Contour scared = Measure(NpcVoices.Clip(NpcMood.Scared, high));
            Assert.GreaterOrEqual(scared.Last, 1.25 * scared.First);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Cheer_IsBrightAndLifts(bool high)
        {
            Contour cheer = Measure(NpcVoices.Clip(NpcMood.Cheer, high));
            Assert.GreaterOrEqual(cheer.Median, 1.2 * Measure(NpcVoices.Clip(NpcMood.Chatter, high)).Median);
            Assert.GreaterOrEqual(cheer.Last, 1.1 * cheer.First);
        }

        [Test]
        public void TheHighVoice_IsHigherInEveryMood()
        {
            foreach (NpcMood mood in Moods())
            {
                Assert.GreaterOrEqual(Measure(NpcVoices.Clip(mood, true)).Median,
                    1.25 * Measure(NpcVoices.Clip(mood, false)).Median, mood.ToString());
            }
        }

        /// <summary>The pitch of a babble: over all its voiced moments, and over its first and last thirds.</summary>
        private struct Contour
        {
            public double Median;
            public double First;
            public double Last;
        }

        private static readonly Dictionary<SoundId, Contour> Contours = new Dictionary<SoundId, Contour>();

        private static Contour Measure(SoundId id)
        {
            if (Contours.TryGetValue(id, out Contour known)) return known;

            float[] samples = SoundSynth.Render(id);
            int rate = SoundSynth.SampleRate;
            int window = (int)(0.03 * rate);
            int hop = (int)(0.02 * rate);
            int minLag = rate / 800;
            int maxLag = rate / 80;

            double loudest = 0.0;
            for (int start = 0; start + window <= samples.Length; start += hop)
            {
                loudest = Math.Max(loudest, Energy(samples, start, window));
            }

            // Moments more than 20 dB under the loudest are gaps between syllables
            var pitches = new List<double>();
            for (int start = 0; start + window + maxLag + 2 <= samples.Length; start += hop)
            {
                if (Energy(samples, start, window) < 0.01 * loudest) continue;

                double hz = Pitch(samples, start, window, minLag, maxLag);
                if (hz > 0.0) pitches.Add(hz);
            }
            Assert.GreaterOrEqual(pitches.Count, 12, id + " is hardly voiced");

            int third = pitches.Count / 3;
            var contour = new Contour
            {
                Median = Median(pitches),
                First = Median(pitches.GetRange(0, third)),
                Last = Median(pitches.GetRange(pitches.Count - third, third))
            };
            Contours[id] = contour;
            return contour;
        }

        private static double Energy(float[] samples, int start, int count)
        {
            double sum = 0.0;
            for (int i = start; i < start + count; i++)
            {
                sum += (double)samples[i] * samples[i];
            }
            return sum;
        }

        /// <summary>The fundamental of a stretch by normalised autocorrelation, or 0 where it is not voiced.</summary>
        private static double Pitch(float[] samples, int start, int window, int minLag, int maxLag)
        {
            double here = Energy(samples, start, window);
            double shifted = Energy(samples, start + minLag - 1, window);
            var match = new double[maxLag + 2];
            for (int lag = minLag - 1; lag <= maxLag + 1; lag++)
            {
                double sum = 0.0;
                for (int i = start; i < start + window; i++)
                {
                    sum += (double)samples[i] * samples[i + lag];
                }
                match[lag] = sum / (Math.Sqrt(here * Math.Max(shifted, 0.0)) + 1e-20);

                double leaving = samples[start + lag];
                double entering = samples[start + lag + window];
                shifted += entering * entering - leaving * leaving;
            }

            double strongest = 0.0;
            for (int lag = minLag; lag <= maxLag; lag++)
            {
                strongest = Math.Max(strongest, match[lag]);
            }
            if (strongest < 0.5) return 0.0;

            // The period is the first peak nearly as strong as the strongest (its multiples match as well)
            for (int lag = minLag; lag <= maxLag; lag++)
            {
                if (match[lag] >= 0.9 * strongest && match[lag] >= match[lag - 1] && match[lag] >= match[lag + 1])
                {
                    return (double)SoundSynth.SampleRate / lag;
                }
            }
            return 0.0;
        }

        private static double Median(List<double> values)
        {
            if (values.Count == 0) return 0.0;

            var sorted = new List<double>(values);
            sorted.Sort();
            return sorted[sorted.Count / 2];
        }
    }
}
